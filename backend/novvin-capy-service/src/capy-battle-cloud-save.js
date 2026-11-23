'use strict'

const crypto = require('node:crypto')
const { getUserEntitlements } = require('./capy-battle-purchases')

const PLAYER_ID_PATTERN = /^cb_[a-f0-9]{16,64}$/i
const MAX_SAVE_JSON_BYTES = 256 * 1024
const CLOCK_ROLLBACK_TOLERANCE_SEC = 300
const MAX_SINGLE_SYNC_GEM_SPIKE_WITHOUT_RECEIPT = 50000

function computeEtag(saveRevision, hmacTag, signedSaveJson) {
  return crypto
    .createHash('sha256')
    .update(`${saveRevision}|${hmacTag}|${signedSaveJson}`, 'utf8')
    .digest('hex')
    .slice(0, 32)
}

function validateInnerSaveStructure(signedSaveJson) {
  if (typeof signedSaveJson !== 'string' || signedSaveJson.length < 2 || Buffer.byteLength(signedSaveJson, 'utf8') > MAX_SAVE_JSON_BYTES) {
    return { ok: false, error: 'INVALID_SAVE_PAYLOAD_SIZE' }
  }
  let parsed
  try {
    parsed = JSON.parse(signedSaveJson)
  } catch {
    return { ok: false, error: 'INVALID_SAVE_JSON' }
  }
  if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
    return { ok: false, error: 'INVALID_SAVE_OBJECT' }
  }
  if (Number(parsed.gold || 0) < 0 || Number(parsed.gems || 0) < 0 || Number(parsed.chapter || 1) < 1) {
    return { ok: false, error: 'INVALID_NEGATIVE_RESOURCES' }
  }
  return { ok: true, parsed }
}

function createCloudSaveHandlers({ store, strictEntitlements = false }) {
  async function getAuthoritativeTime() {
    const nowMs = Date.now()
    const serverUnixUtc = Math.floor(nowMs / 1000)
    return {
      status: 200,
      body: {
        serverUnixUtc,
        utcIso: new Date(nowMs).toISOString(),
        utcDay: Math.floor(serverUnixUtc / 86400),
      },
    }
  }

  async function getCloudSave(req) {
    const row = store.db.prepare(
      'SELECT * FROM capy_battle_cloud_saves WHERE novvin_user_id = ? LIMIT 1',
    ).get(req.auth.sub)
    const { entitlements } = getUserEntitlements(store, req.auth.sub)
    const serverUnixUtc = Math.floor(Date.now() / 1000)

    if (!row) {
      return {
        status: 200,
        body: {
          hasCloudSave: false,
          cloudEnvelope: null,
          entitlements,
          serverUnixUtc,
        },
      }
    }

    return {
      status: 200,
      body: {
        hasCloudSave: true,
        cloudEnvelope: {
          schemaVersion: 'capy-cloud-v1',
          playerId: row.player_id,
          saveRevision: row.save_revision,
          etag: row.etag,
          highWaterUnixUtc: row.high_water_unix_utc,
          hmacIntegrityTag: row.hmac_integrity_tag,
          signedSaveJson: row.signed_save_json,
          updatedAt: row.updated_at,
        },
        entitlements,
        serverUnixUtc,
      },
    }
  }

  async function putCloudSave(req) {
    const schemaVersion = String(req.body?.schemaVersion || '').trim()
    const playerId = String(req.body?.playerId || '').trim()
    const hmacIntegrityTag = String(req.body?.hmacIntegrityTag || '').trim()
    const signedSaveJson = req.body?.signedSaveJson
    const expectedRevision = Number.isFinite(Number(req.body?.expectedRevision))
      ? Math.trunc(Number(req.body.expectedRevision))
      : 0
    const clientHighWater = Math.max(0, Math.trunc(Number(req.body?.highWaterUnixUtc || 0)))

    if (schemaVersion !== 'capy-cloud-v1') {
      return { status: 400, body: { error: 'UNSUPPORTED_CLOUD_SCHEMA' } }
    }
    if (!PLAYER_ID_PATTERN.test(playerId)) {
      return { status: 400, body: { error: 'INVALID_PLAYER_ID' } }
    }
    if (!hmacIntegrityTag || hmacIntegrityTag.length < 32 || hmacIntegrityTag.length > 128) {
      return { status: 400, body: { error: 'INVALID_HMAC_TAG' } }
    }

    const link = store.db.prepare(
      'SELECT player_id FROM capy_battle_player_links WHERE novvin_user_id = ? AND player_id = ? LIMIT 1',
    ).get(req.auth.sub, playerId)
    if (!link) {
      store.recordSecurityEvent('cloud_save_unlinked_player', 'high', req.auth.sub, playerId, {})
      return { status: 403, body: { error: 'PLAYER_ID_MISMATCH_OR_NOT_LINKED' } }
    }

    const validation = validateInnerSaveStructure(signedSaveJson)
    if (!validation.ok) {
      store.recordSecurityEvent('cloud_save_invalid_payload', 'warn', req.auth.sub, playerId, { error: validation.error })
      return { status: 400, body: { error: validation.error } }
    }
    const inner = validation.parsed
    if (inner.playerId && inner.playerId !== playerId) {
      store.recordSecurityEvent('cloud_save_player_id_spoof', 'high', req.auth.sub, playerId, { innerPlayerId: inner.playerId })
      return { status: 403, body: { error: 'SAVE_PLAYER_ID_MISMATCH' } }
    }

    const existing = store.db.prepare(
      'SELECT * FROM capy_battle_cloud_saves WHERE novvin_user_id = ? LIMIT 1',
    ).get(req.auth.sub)
    const { entitlements } = getUserEntitlements(store, req.auth.sub)
    const serverUnixUtc = Math.floor(Date.now() / 1000)

    // Strict entitlement tamper detection
    if (strictEntitlements) {
      if (inner.noAdsPassPurchased && !entitlements.noAdsPassPurchased) {
        store.recordSecurityEvent('cloud_save_forged_noads_entitlement', 'high', req.auth.sub, playerId, {})
        return { status: 403, body: { error: 'UNVERIFIED_ENTITLEMENT_INJECTION' } }
      }
      if (inner.welcomePackPurchased && !entitlements.welcomePackPurchased) {
        store.recordSecurityEvent('cloud_save_forged_welcome_entitlement', 'high', req.auth.sub, playerId, {})
        return { status: 403, body: { error: 'UNVERIFIED_ENTITLEMENT_INJECTION' } }
      }
    }

    // Optimistic concurrency conflict check (2-device synchronization safety!)
    if (existing && expectedRevision !== existing.save_revision) {
      return {
        status: 409,
        body: {
          error: 'CLOUD_SAVE_CONFLICT',
          message: 'Existe una revisión más reciente en la nube. Fusiona preservando tus compras y reintenta.',
          cloudEnvelope: {
            schemaVersion: 'capy-cloud-v1',
            playerId: existing.player_id,
            saveRevision: existing.save_revision,
            etag: existing.etag,
            highWaterUnixUtc: existing.high_water_unix_utc,
            hmacIntegrityTag: existing.hmac_integrity_tag,
            signedSaveJson: existing.signed_save_json,
            updatedAt: existing.updated_at,
          },
          entitlements,
          serverUnixUtc,
        },
      }
    }

    // Server-side anomaly checks: clock rollback & impossible single-sync gem spike
    let anomalyFlagged = false
    if (existing) {
      if (clientHighWater > 0 && clientHighWater + CLOCK_ROLLBACK_TOLERANCE_SEC < existing.high_water_unix_utc) {
        anomalyFlagged = true
        store.recordSecurityEvent('cloud_save_clock_rollback_detected', 'warn', req.auth.sub, playerId, {
          previousHighWater: existing.high_water_unix_utc,
          clientHighWater,
        })
      }
      try {
        const prevInner = JSON.parse(existing.signed_save_json)
        const gemDelta = Number(inner.gems || 0) - Number(prevInner.gems || 0)
        if (gemDelta > MAX_SINGLE_SYNC_GEM_SPIKE_WITHOUT_RECEIPT) {
          anomalyFlagged = true
          store.recordSecurityEvent('cloud_save_suspicious_gem_spike', 'high', req.auth.sub, playerId, { gemDelta })
        }
      } catch {}
    }

    // Clamp high-water mark to authoritative server time ceiling (never trust future device clock!)
    const nextHighWater = Math.max(
      existing ? existing.high_water_unix_utc : 0,
      Math.min(clientHighWater || serverUnixUtc, serverUnixUtc + CLOCK_ROLLBACK_TOLERANCE_SEC),
      serverUnixUtc,
    )
    const nextRevision = existing ? existing.save_revision + 1 : 1
    const nextEtag = computeEtag(nextRevision, hmacIntegrityTag, signedSaveJson)
    const nowIso = new Date().toISOString()

    if (existing) {
      // Archive previous revision before updating
      store.db.prepare(`
        INSERT INTO capy_battle_cloud_save_archives
          (novvin_user_id, player_id, save_revision, reason, signed_save_json, archived_at)
        VALUES (?, ?, ?, 'supersede_sync', ?, ?)
      `).run(req.auth.sub, existing.player_id, existing.save_revision, existing.signed_save_json, nowIso)

      const upd = store.db.prepare(`
        UPDATE capy_battle_cloud_saves
        SET save_revision = ?, etag = ?, hmac_integrity_tag = ?, high_water_unix_utc = ?,
            signed_save_json = ?, updated_at = ?
        WHERE novvin_user_id = ? AND save_revision = ?
      `).run(nextRevision, nextEtag, hmacIntegrityTag, nextHighWater, signedSaveJson, nowIso, req.auth.sub, existing.save_revision)

      if (upd.changes !== 1) {
        // Race condition between two concurrent requests: return 409 cleanly!
        const latest = store.db.prepare('SELECT * FROM capy_battle_cloud_saves WHERE novvin_user_id = ? LIMIT 1').get(req.auth.sub)
        return {
          status: 409,
          body: {
            error: 'CLOUD_SAVE_CONFLICT',
            cloudEnvelope: latest ? {
              schemaVersion: 'capy-cloud-v1',
              playerId: latest.player_id,
              saveRevision: latest.save_revision,
              etag: latest.etag,
              highWaterUnixUtc: latest.high_water_unix_utc,
              hmacIntegrityTag: latest.hmac_integrity_tag,
              signedSaveJson: latest.signed_save_json,
              updatedAt: latest.updated_at,
            } : null,
            entitlements,
            serverUnixUtc,
          },
        }
      }
    } else {
      store.db.prepare(`
        INSERT INTO capy_battle_cloud_saves
          (novvin_user_id, player_id, save_revision, etag, hmac_integrity_tag, high_water_unix_utc, signed_save_json, updated_at)
        VALUES (?, ?, ?, ?, ?, ?, ?, ?)
      `).run(req.auth.sub, playerId, nextRevision, nextEtag, hmacIntegrityTag, nextHighWater, signedSaveJson, nowIso)
    }

    return {
      status: 200,
      body: {
        ok: true,
        saveRevision: nextRevision,
        etag: nextEtag,
        highWaterUnixUtc: nextHighWater,
        serverUnixUtc,
        anomalyFlagged,
        entitlements,
      },
    }
  }

  return {
    getAuthoritativeTime,
    getCloudSave,
    putCloudSave,
  }
}

module.exports = {
  createCloudSaveHandlers,
  computeEtag,
  validateInnerSaveStructure,
}
