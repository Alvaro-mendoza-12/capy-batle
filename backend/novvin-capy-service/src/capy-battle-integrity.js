'use strict'

const crypto = require('node:crypto')
const { getGoogleAccessToken } = require('./google-oauth')

const PACKAGE_NAME = 'com.novvin.capybattle'
const INTEGRITY_SCOPE = 'https://www.googleapis.com/auth/playintegrity'
const CHALLENGE_TTL_MS = 5 * 60 * 1000
const MAX_VERDICT_AGE_MS = 5 * 60 * 1000
const PLAYER_ID_PATTERN = /^cb_[a-f0-9]{16,64}$/i
const ALLOWED_PURPOSES = new Set(['session', 'purchase', 'cloud_save'])

function safeEqual(a, b) {
  const left = Buffer.from(String(a || ''), 'utf8')
  const right = Buffer.from(String(b || ''), 'utf8')
  return left.length > 0 && left.length === right.length && crypto.timingSafeEqual(left, right)
}

async function defaultDecodePlayIntegrityToken({ packageName = PACKAGE_NAME, integrityToken, env = process.env, fetchImpl = fetch }) {
  const cloudProjectNumber = String(env.GOOGLE_CLOUD_PROJECT_NUMBER || '').trim()
  if (!cloudProjectNumber || !/^\d{6,20}$/.test(cloudProjectNumber)) {
    return { ok: false, status: 503, error: 'PLAY_INTEGRITY_NOT_CONFIGURED' }
  }
  const accessToken = await getGoogleAccessToken(INTEGRITY_SCOPE, { env, fetchImpl })
  if (!accessToken) {
    return { ok: false, status: 503, error: 'PLAY_INTEGRITY_NOT_CONFIGURED' }
  }
  try {
    const url = `https://playintegrity.googleapis.com/v1/${encodeURIComponent(packageName)}:decodeIntegrityToken`
    const res = await fetchImpl(url, {
      method: 'POST',
      headers: {
        Authorization: `Bearer ${accessToken}`,
        'Content-Type': 'application/json',
        Accept: 'application/json',
      },
      body: JSON.stringify({ integrity_token: integrityToken }),
      signal: AbortSignal.timeout(10_000),
    })
    const payload = await res.json().catch(() => ({}))
    if (!res.ok) {
      if (res.status === 400) return { ok: false, status: 422, error: 'PLAY_INTEGRITY_TOKEN_INVALID' }
      return { ok: false, status: 502, error: 'PLAY_INTEGRITY_UPSTREAM_UNAVAILABLE' }
    }
    return { ok: true, tokenPayloadExternal: payload.tokenPayloadExternal || null }
  } catch {
    return { ok: false, status: 502, error: 'PLAY_INTEGRITY_UPSTREAM_UNAVAILABLE' }
  }
}

/**
 * Deterministic Google Play Integrity Risk Policy Engine:
 * - BLOCK: wrong package, nonce mismatch, expired timestamp (>5 min), tampered app, or no device integrity.
 * - WARN_STEP_UP: MEETS_BASIC_INTEGRITY only or UNLICENSED (e.g. emulator / closed sideload).
 * - ALLOW: PLAY_RECOGNIZED + MEETS_DEVICE_INTEGRITY (or STRONG) + LICENSED.
 */
function evaluateIntegrityRiskPolicy(payload, { expectedNonce, expectedPackage = PACKAGE_NAME, nowMs = Date.now() }) {
  const reasons = []
  if (!payload || typeof payload !== 'object') {
    return { decision: 'BLOCK', riskScore: 100, reasons: ['PAYLOAD_MISSING'], verdicts: {} }
  }

  const reqDetails = payload.requestDetails || {}
  const appIntegrity = payload.appIntegrity || {}
  const deviceIntegrity = payload.deviceIntegrity || {}
  const accountDetails = payload.accountDetails || {}

  const pkg = String(reqDetails.requestPackageName || '')
  const nonce = String(reqDetails.nonce || '')
  const ts = Number(reqDetails.timestampMillis || 0)

  if (pkg !== expectedPackage) reasons.push('PACKAGE_MISMATCH')
  if (!safeEqual(nonce, expectedNonce)) reasons.push('NONCE_MISMATCH')
  if (!Number.isFinite(ts) || Math.abs(nowMs - ts) > MAX_VERDICT_AGE_MS) reasons.push('TIMESTAMP_OUT_OF_WINDOW')

  const appVerdict = String(appIntegrity.appRecognitionVerdict || 'UNEVALUATED')
  const deviceVerdicts = Array.isArray(deviceIntegrity.deviceRecognitionVerdict)
    ? deviceIntegrity.deviceRecognitionVerdict.map(String)
    : []
  const licenseVerdict = String(accountDetails.appLicensingVerdict || 'UNEVALUATED')

  const hasStrongOrDevice = deviceVerdicts.includes('MEETS_STRONG_INTEGRITY') || deviceVerdicts.includes('MEETS_DEVICE_INTEGRITY')
  const hasBasicOnly = !hasStrongOrDevice && deviceVerdicts.includes('MEETS_BASIC_INTEGRITY')

  let riskScore = 0
  if (reasons.length > 0) {
    riskScore = 100
  } else {
    if (appVerdict !== 'PLAY_RECOGNIZED') {
      reasons.push(`APP_VERDICT_${appVerdict}`)
      riskScore += appVerdict === 'UNRECOGNIZED_VERSION' ? 70 : 45
    }
    if (!hasStrongOrDevice) {
      if (hasBasicOnly) {
        reasons.push('DEVICE_BASIC_INTEGRITY_ONLY')
        riskScore += 35
      } else {
        reasons.push('DEVICE_INTEGRITY_FAILED')
        riskScore += 80
      }
    }
    if (licenseVerdict !== 'LICENSED') {
      reasons.push(`LICENSE_${licenseVerdict}`)
      riskScore += 20
    }
  }

  riskScore = Math.min(100, riskScore)
  let decision = 'ALLOW'
  if (reasons.includes('PACKAGE_MISMATCH') || reasons.includes('NONCE_MISMATCH') ||
      reasons.includes('TIMESTAMP_OUT_OF_WINDOW') || reasons.includes('DEVICE_INTEGRITY_FAILED') ||
      riskScore >= 70) {
    decision = 'BLOCK'
  } else if (riskScore >= 20) {
    decision = 'WARN_STEP_UP'
  }

  return {
    decision,
    riskScore,
    reasons,
    verdicts: {
      packageName: pkg,
      appRecognitionVerdict: appVerdict,
      deviceRecognitionVerdict: deviceVerdicts,
      appLicensingVerdict: licenseVerdict,
    },
  }
}

function createIntegrityHandlers({
  store,
  decodePlayIntegrityToken = defaultDecodePlayIntegrityToken,
  env = process.env,
}) {
  async function issueChallenge(req) {
    const playerId = String(req.body?.playerId || '').trim()
    const purpose = String(req.body?.purpose || 'session').trim().toLowerCase()
    if (!PLAYER_ID_PATTERN.test(playerId)) {
      return { status: 400, body: { error: 'INVALID_PLAYER_ID' } }
    }
    if (!ALLOWED_PURPOSES.has(purpose)) {
      return { status: 400, body: { error: 'INVALID_INTEGRITY_PURPOSE' } }
    }

    const challengeId = `int_${crypto.randomBytes(16).toString('base64url')}`
    const nonce = crypto.randomBytes(32).toString('base64url')
    const nonceHash = store.sha256Hex(nonce)
    const nowMs = Date.now()
    const expiresAtMs = nowMs + CHALLENGE_TTL_MS

    store.db.prepare(`
      INSERT INTO capy_battle_integrity_challenges
        (challenge_id, nonce_hash, novvin_user_id, player_id, purpose, expires_at_ms, created_at_ms)
      VALUES (?, ?, ?, ?, ?, ?, ?)
    `).run(challengeId, nonceHash, req.auth.sub, playerId, purpose, expiresAtMs, nowMs)

    const cloudProjectNumber = String(env.GOOGLE_CLOUD_PROJECT_NUMBER || '').trim()
    return {
      status: 200,
      body: {
        challengeId,
        nonce,
        purpose,
        expiresAt: new Date(expiresAtMs).toISOString(),
        cloudProjectNumberConfigured: /^\d{6,20}$/.test(cloudProjectNumber),
        serverUnixUtc: Math.floor(nowMs / 1000),
      },
    }
  }

  async function verifyIntegrity(req) {
    const challengeId = String(req.body?.challengeId || '').trim()
    const nonce = String(req.body?.nonce || '').trim()
    const integrityToken = String(req.body?.integrityToken || '').trim()

    if (!challengeId || !nonce || !integrityToken || integrityToken.length < 24 || integrityToken.length > 16384) {
      return { status: 400, body: { error: 'INVALID_INTEGRITY_REQUEST' } }
    }

    const row = store.db.prepare(
      'SELECT * FROM capy_battle_integrity_challenges WHERE challenge_id = ? LIMIT 1',
    ).get(challengeId)
    if (!row || row.novvin_user_id !== req.auth.sub) {
      store.recordSecurityEvent('integrity_challenge_invalid', 'high', req.auth.sub, null, { challengeId })
      return { status: 401, body: { error: 'INTEGRITY_CHALLENGE_INVALID' } }
    }
    if (row.consumed_at_ms) {
      store.recordSecurityEvent('integrity_nonce_replay', 'high', req.auth.sub, row.player_id, { challengeId })
      return { status: 409, body: { error: 'INTEGRITY_NONCE_ALREADY_USED' } }
    }
    if (Date.now() > row.expires_at_ms) {
      return { status: 410, body: { error: 'INTEGRITY_CHALLENGE_EXPIRED' } }
    }
    if (!safeEqual(store.sha256Hex(nonce), row.nonce_hash)) {
      store.recordSecurityEvent('integrity_nonce_mismatch', 'high', req.auth.sub, row.player_id, { challengeId })
      return { status: 401, body: { error: 'INTEGRITY_NONCE_MISMATCH' } }
    }

    // Consume nonce atomically before calling Google decode endpoint (prevents concurrent replay)
    const upd = store.db.prepare(
      'UPDATE capy_battle_integrity_challenges SET consumed_at_ms = ? WHERE challenge_id = ? AND consumed_at_ms IS NULL',
    ).run(Date.now(), challengeId)
    if (upd.changes !== 1) {
      return { status: 409, body: { error: 'INTEGRITY_NONCE_ALREADY_USED' } }
    }

    const decoded = await decodePlayIntegrityToken({ packageName: PACKAGE_NAME, integrityToken, env })
    if (!decoded || !decoded.ok) {
      store.recordSecurityEvent('integrity_decode_failed', 'warn', req.auth.sub, row.player_id, {
        challengeId,
        error: decoded?.error || 'PLAY_INTEGRITY_UPSTREAM_UNAVAILABLE',
      })
      return {
        status: decoded?.status || 502,
        body: { ok: false, attested: false, error: decoded?.error || 'PLAY_INTEGRITY_UPSTREAM_UNAVAILABLE' },
      }
    }

    const evaluation = evaluateIntegrityRiskPolicy(decoded.tokenPayloadExternal, {
      expectedNonce: nonce,
      expectedPackage: PACKAGE_NAME,
    })

    const severity = evaluation.decision === 'BLOCK' ? 'high' : evaluation.decision === 'WARN_STEP_UP' ? 'warn' : 'info'
    store.recordSecurityEvent('play_integrity_evaluated', severity, req.auth.sub, row.player_id, {
      purpose: row.purpose,
      decision: evaluation.decision,
      riskScore: evaluation.riskScore,
      reasons: evaluation.reasons,
      verdicts: evaluation.verdicts,
    })

    const httpStatus = evaluation.decision === 'BLOCK' ? 403 : 200
    return {
      status: httpStatus,
      body: {
        ok: evaluation.decision !== 'BLOCK',
        attested: evaluation.decision === 'ALLOW',
        decision: evaluation.decision,
        riskScore: evaluation.riskScore,
        reasons: evaluation.reasons,
        verdicts: evaluation.verdicts,
        serverUnixUtc: Math.floor(Date.now() / 1000),
      },
    }
  }

  return { issueChallenge, verifyIntegrity }
}

module.exports = {
  PACKAGE_NAME,
  defaultDecodePlayIntegrityToken,
  evaluateIntegrityRiskPolicy,
  createIntegrityHandlers,
}
