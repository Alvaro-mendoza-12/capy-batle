'use strict'

const http = require('node:http')
const crypto = require('node:crypto')
const { createSqliteStore } = require('./storage')
const { createPurchasesHandlers } = require('./capy-battle-purchases')
const { createIntegrityHandlers } = require('./capy-battle-integrity')
const { createCloudSaveHandlers } = require('./capy-battle-cloud-save')
const { createAnalyticsHandlers } = require('./capy-battle-analytics')

const ACCESS_PATTERN = /^cba_[A-Za-z0-9_-]{43}$/
const REFRESH_PATTERN = /^cbr_[A-Za-z0-9_-]{43}$/
const PLAYER_ID_PATTERN = /^cb_[a-f0-9]{16,64}$/i
const BASE64URL_PATTERN = /^[A-Za-z0-9_-]{43,128}$/
const MAX_BODY_BYTES = 300 * 1024

function stripPrototypePollution(obj) {
  if (!obj || typeof obj !== 'object') return obj
  if (Array.isArray(obj)) return obj.map(stripPrototypePollution)
  const clean = {}
  for (const [k, v] of Object.entries(obj)) {
    if (k === '__proto__' || k === 'constructor' || k === 'prototype') continue
    clean[k] = stripPrototypePollution(v)
  }
  return clean
}

function readJsonBody(req) {
  return new Promise((resolve, reject) => {
    const cl = Number(req.headers['content-length'] || 0)
    if (Number.isFinite(cl) && cl > MAX_BODY_BYTES) {
      req.resume()
      const err = new Error('PAYLOAD_TOO_LARGE')
      err.status = 413
      reject(err)
      return
    }
    let total = 0
    let overflow = false
    const chunks = []
    req.on('data', chunk => {
      total += chunk.length
      if (total > MAX_BODY_BYTES) {
        overflow = true
        chunks.length = 0
        if (total > MAX_BODY_BYTES * 4) req.destroy()
        return
      }
      chunks.push(chunk)
    })
    req.on('end', () => {
      if (overflow) {
        const err = new Error('PAYLOAD_TOO_LARGE')
        err.status = 413
        reject(err)
        return
      }
      if (chunks.length === 0) return resolve({})
      try {
        const raw = Buffer.concat(chunks).toString('utf8')
        resolve(stripPrototypePollution(JSON.parse(raw)))
      } catch {
        const err = new Error('INVALID_JSON_BODY')
        err.status = 400
        reject(err)
      }
    })
    req.on('error', reject)
  })
}

function sendJson(res, status, payload) {
  res.setHeader('X-Content-Type-Options', 'nosniff')
  res.setHeader('X-Frame-Options', 'DENY')
  res.setHeader('Referrer-Policy', 'no-referrer')
  res.setHeader('Cache-Control', 'no-store')
  if (status === 204 || payload === null) {
    res.writeHead(status)
    res.end()
    return
  }
  const text = JSON.stringify(payload)
  res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8' })
  res.end(text)
}

/**
 * Creates a full runnable NOVVIN-compatible CAPY-BATTLE backend server instance
 * implementing the EXACT same URL surface & security semantics as novvinapp.com:
 * - PKCE S256 SSO + opaque game sessions (cba_ / cbr_)
 * - P1: Google Play Billing v3 server verification + voided purchases + RTDN webhook
 * - P2: Google Play Integrity nonce challenges + decode + risk policy + security events
 * - P3: Full-state Cloud Save (capy-cloud-v1) with optimistic concurrency + authoritative UTC time
 * - P4: Opt-in remote analytics ingestion with PII stripping + origin-isolated retention summary
 */
function createNovvinCapyServer(options = {}) {
  const store = options.store || createSqliteStore(options.dbPath || ':memory:')
  const env = options.env || process.env
  const rateLimitMax = options.rateLimitMax ?? 120
  const rateLimitWindowMs = options.rateLimitWindowMs ?? 60_000
  const rateBuckets = new Map()

  const purchases = createPurchasesHandlers({
    store,
    verifyGooglePlayPurchase: options.verifyGooglePlayPurchase,
    fetchVoidedGooglePlayPurchases: options.fetchVoidedGooglePlayPurchases,
    verifyRtdnOidcToken: options.verifyRtdnOidcToken,
    env,
  })
  const integrity = createIntegrityHandlers({
    store,
    decodePlayIntegrityToken: options.decodePlayIntegrityToken,
    env,
  })
  const cloudSave = createCloudSaveHandlers({
    store,
    strictEntitlements: Boolean(options.strictEntitlements),
  })
  const analytics = createAnalyticsHandlers({ store })

  function issueGameSession(userId, scopes = 'profile:read avatar:read game:capy_battle') {
    const accessToken = 'cba_' + crypto.randomBytes(32).toString('base64url')
    const refreshToken = 'cbr_' + crypto.randomBytes(32).toString('base64url')
    const nowMs = Date.now()
    store.db.prepare(`
      INSERT INTO capy_battle_game_sessions
        (access_hash, refresh_hash, novvin_user_id, scopes, access_expires_at_ms, refresh_expires_at_ms)
      VALUES (?, ?, ?, ?, ?, ?)
    `).run(
      store.sha256Hex(accessToken),
      store.sha256Hex(refreshToken),
      userId,
      scopes,
      nowMs + 15 * 60 * 1000,
      nowMs + 30 * 24 * 60 * 60 * 1000,
    )
    return { accessToken, refreshToken, tokenType: 'Bearer', expiresIn: 900 }
  }

  function seedUserAndSession(userId, displayName, playerId = null) {
    store.db.prepare(
      'INSERT OR REPLACE INTO capy_battle_users (id, display_name, avatar_url, suspended) VALUES (?, ?, ?, 0)',
    ).run(userId, displayName, '')
    if (playerId) {
      const nowIso = new Date().toISOString()
      store.db.prepare(`
        INSERT OR REPLACE INTO capy_battle_player_links
          (novvin_user_id, player_id, display_name, avatar_source, selected_avatar_id, snapshot_json, revision, linked_at, updated_at)
        VALUES (?, ?, ?, 'game', 'capi_archer', '{}', 1, ?, ?)
      `).run(userId, playerId, displayName, nowIso, nowIso)
    }
    return issueGameSession(userId)
  }

  function authenticateGameSession(req) {
    const match = /^Bearer\s+(\S+)$/i.exec(req.headers.authorization || '')
    const token = match && match[1]
    if (!token || !ACCESS_PATTERN.test(token)) {
      return { ok: false, status: 401, error: 'GAME_SESSION_REQUIRED' }
    }
    const row = store.db.prepare(`
      SELECT s.novvin_user_id, s.scopes, s.access_expires_at_ms, s.refresh_expires_at_ms, u.suspended
      FROM capy_battle_game_sessions s
      LEFT JOIN capy_battle_users u ON u.id = s.novvin_user_id
      WHERE s.access_hash = ?
      LIMIT 1
    `).get(store.sha256Hex(token))
    const now = Date.now()
    if (!row || row.suspended || row.access_expires_at_ms <= now || row.refresh_expires_at_ms <= now) {
      return { ok: false, status: 401, error: 'GAME_SESSION_INVALID' }
    }
    if (!String(row.scopes || '').split(' ').includes('game:capy_battle')) {
      return { ok: false, status: 403, error: 'GAME_SCOPE_REQUIRED' }
    }
    return { ok: true, auth: { sub: row.novvin_user_id, scopes: row.scopes } }
  }

  function checkRateLimit(req) {
    const ip = String(req.socket?.remoteAddress || 'local')
    const now = Date.now()
    let bucket = rateBuckets.get(ip)
    if (!bucket || now - bucket.startMs > rateLimitWindowMs) {
      bucket = { startMs: now, count: 0 }
      rateBuckets.set(ip, bucket)
    }
    bucket.count++
    return bucket.count <= rateLimitMax
  }

  const server = http.createServer(async (req, res) => {
    try {
      if (!checkRateLimit(req)) {
        return sendJson(res, 429, { error: 'RATE_LIMITED' })
      }
      const url = new URL(req.url, 'http://127.0.0.1')
      const pathname = url.pathname
      const method = req.method.toUpperCase()
      const query = Object.fromEntries(url.searchParams.entries())
      const body = ['POST', 'PUT', 'PATCH'].includes(method) ? await readJsonBody(req) : {}
      const ctx = { method, pathname, query, headers: req.headers, body, auth: null }

      if (method === 'GET' && pathname === '/health') {
        return sendJson(res, 200, {
          ok: true,
          service: 'novvin-capy-battle-service',
          time: new Date().toISOString(),
          serverUnixUtc: Math.floor(Date.now() / 1000),
        })
      }

      if (method === 'GET' && pathname === '/v1/games/capy-battle/time') {
        const out = await cloudSave.getAuthoritativeTime(ctx)
        return sendJson(res, out.status, out.body)
      }

      if (method === 'POST' && pathname === '/webhooks/google-play/rtdn') {
        const out = await purchases.handleRtdnWebhook(ctx)
        return sendJson(res, out.status, out.body)
      }

      // Analytics ingestion (device-level opt-in anonymous batch, no PII)
      if (method === 'POST' && pathname === '/v1/games/capy-battle/analytics/events') {
        const out = await analytics.ingestEvents(ctx)
        return sendJson(res, out.status, out.body)
      }
      if (method === 'GET' && pathname === '/v1/games/capy-battle/analytics/summary') {
        const out = await analytics.getSummary(ctx)
        return sendJson(res, out.status, out.body)
      }

      // Session refresh / logout
      if (method === 'POST' && pathname === '/v1/games/capy-battle/session/refresh') {
        const token = String(body.refreshToken || '')
        if (!REFRESH_PATTERN.test(token)) return sendJson(res, 401, { error: 'GAME_REFRESH_INVALID' })
        const hash = store.sha256Hex(token)
        const existing = store.db.prepare(
          'SELECT novvin_user_id, scopes, refresh_expires_at_ms FROM capy_battle_game_sessions WHERE refresh_hash = ? LIMIT 1',
        ).get(hash)
        if (!existing || existing.refresh_expires_at_ms <= Date.now()) {
          return sendJson(res, 401, { error: 'GAME_REFRESH_INVALID' })
        }
        const nextAccess = 'cba_' + crypto.randomBytes(32).toString('base64url')
        const nextRefresh = 'cbr_' + crypto.randomBytes(32).toString('base64url')
        const nextAccessExp = Math.min(existing.refresh_expires_at_ms, Date.now() + 15 * 60 * 1000)
        store.db.prepare(
          'UPDATE capy_battle_game_sessions SET access_hash = ?, refresh_hash = ?, access_expires_at_ms = ? WHERE refresh_hash = ?',
        ).run(store.sha256Hex(nextAccess), store.sha256Hex(nextRefresh), nextAccessExp, hash)
        return sendJson(res, 200, { accessToken: nextAccess, refreshToken: nextRefresh, tokenType: 'Bearer', expiresIn: 900 })
      }
      if (method === 'POST' && pathname === '/v1/games/capy-battle/session/logout') {
        const token = String(body.refreshToken || '')
        if (REFRESH_PATTERN.test(token)) {
          store.db.prepare('DELETE FROM capy_battle_game_sessions WHERE refresh_hash = ?').run(store.sha256Hex(token))
        }
        return sendJson(res, 204, null)
      }

      // Authenticated game routes (strictly require cba_ game session!)
      if (pathname.startsWith('/v1/games/capy-battle/')) {
        const authCheck = authenticateGameSession(req)
        if (!authCheck.ok) return sendJson(res, authCheck.status, { error: authCheck.error })
        ctx.auth = authCheck.auth

        if (method === 'GET' && pathname === '/v1/games/capy-battle/profile') {
          const row = store.db.prepare('SELECT * FROM capy_battle_player_links WHERE novvin_user_id = ? LIMIT 1').get(ctx.auth.sub)
          if (!row) return sendJson(res, 200, { linked: false, profile: null })
          return sendJson(res, 200, {
            linked: true,
            profile: {
              playerId: row.player_id,
              novvinAccountId: row.novvin_user_id,
              displayName: row.display_name,
              avatarSource: row.avatar_source,
              selectedAvatarId: row.selected_avatar_id,
              summary: JSON.parse(row.snapshot_json || '{}'),
              revision: row.revision,
              linkedAt: row.linked_at,
              updatedAt: row.updated_at,
            },
          })
        }

        if (method === 'POST' && pathname === '/v1/games/capy-battle/profile/link') {
          const playerId = String(body.playerId || '').trim()
          if (!PLAYER_ID_PATTERN.test(playerId)) return sendJson(res, 400, { error: 'INVALID_PLAYER_ID' })
          const owner = store.db.prepare('SELECT novvin_user_id FROM capy_battle_player_links WHERE player_id = ? LIMIT 1').get(playerId)
          if (owner && owner.novvin_user_id !== ctx.auth.sub) {
            return sendJson(res, 403, { error: 'PLAYER_ID_OWNED_BY_ANOTHER_ACCOUNT' })
          }
          const nowIso = new Date().toISOString()
          const existing = store.db.prepare('SELECT * FROM capy_battle_player_links WHERE novvin_user_id = ? LIMIT 1').get(ctx.auth.sub)
          if (!existing) {
            store.db.prepare(`
              INSERT INTO capy_battle_player_links
                (novvin_user_id, player_id, display_name, avatar_source, selected_avatar_id, snapshot_json, revision, linked_at, updated_at)
              VALUES (?, ?, ?, ?, ?, ?, 1, ?, ?)
            `).run(ctx.auth.sub, playerId, String(body.displayName || '').slice(0, 40), 'game', 'capi_archer', JSON.stringify(body.snapshot || {}), nowIso, nowIso)
            return sendJson(res, 200, { status: 'linked', profile: { playerId, novvinAccountId: ctx.auth.sub, revision: 1 } })
          }
          if (existing.player_id === playerId) {
            return sendJson(res, 200, { status: 'already_linked', profile: { playerId, novvinAccountId: ctx.auth.sub, revision: existing.revision } })
          }
          return sendJson(res, 409, { error: 'PROFILE_LINK_CONFLICT' })
        }

        if (method === 'GET' && pathname === '/v1/games/capy-battle/purchases') {
          const out = await purchases.listPurchases(ctx)
          return sendJson(res, out.status, out.body)
        }
        if (method === 'POST' && pathname === '/v1/games/capy-battle/purchases/verify') {
          const out = await purchases.verifyPurchase(ctx)
          return sendJson(res, out.status, out.body)
        }
        if (method === 'POST' && pathname === '/v1/games/capy-battle/purchases/sync-voided') {
          const out = await purchases.syncVoidedPurchases(ctx)
          return sendJson(res, out.status, out.body)
        }
        if (method === 'POST' && pathname === '/v1/games/capy-battle/integrity/challenge') {
          const out = await integrity.issueChallenge(ctx)
          return sendJson(res, out.status, out.body)
        }
        if (method === 'POST' && pathname === '/v1/games/capy-battle/integrity/verify') {
          const out = await integrity.verifyIntegrity(ctx)
          return sendJson(res, out.status, out.body)
        }
        if (method === 'GET' && pathname === '/v1/games/capy-battle/cloud-save') {
          const out = await cloudSave.getCloudSave(ctx)
          return sendJson(res, out.status, out.body)
        }
        if (method === 'PUT' && pathname === '/v1/games/capy-battle/cloud-save') {
          const out = await cloudSave.putCloudSave(ctx)
          return sendJson(res, out.status, out.body)
        }
      }

      return sendJson(res, 404, { error: 'NOT_FOUND' })
    } catch (err) {
      const status = err && Number.isInteger(err.status) ? err.status : 500
      const code = status < 500 && err?.message ? err.message : 'INTERNAL_ERROR'
      return sendJson(res, status, { error: code })
    }
  })

  async function listen(port = 0, host = '127.0.0.1') {
    await new Promise(resolve => server.listen(port, host, resolve))
    const addr = server.address()
    return { port: addr.port, baseUrl: `http://${host}:${addr.port}` }
  }

  async function close() {
    await new Promise(resolve => server.close(resolve))
    store.close()
  }

  return { server, store, listen, close, issueGameSession, seedUserAndSession }
}

if (require.main === module) {
  const port = Number(process.env.PORT || 8787)
  const dbPath = process.env.CAPY_DB_PATH || './capy-battle.sqlite'
  const srv = createNovvinCapyServer({ dbPath })
  srv.listen(port, '127.0.0.1').then(({ baseUrl }) => {
    console.log(`[novvin-capy-service] listening at ${baseUrl}`)
  })
}

module.exports = { createNovvinCapyServer, BASE64URL_PATTERN }
