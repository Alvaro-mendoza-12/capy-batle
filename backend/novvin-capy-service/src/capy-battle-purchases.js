'use strict'

const crypto = require('node:crypto')
const { getGoogleAccessToken } = require('./google-oauth')

const PACKAGE_NAME = 'com.novvin.capybattle'
const PLAY_SCOPE = 'https://www.googleapis.com/auth/androidpublisher'
const PLAYER_ID_PATTERN = /^cb_[a-f0-9]{16,64}$/i
const MAX_RTDN_BYTES = 128 * 1024

const CAPY_BATTLE_SKUS = new Map([
  ['gems_handful_099', { sku: 'gems_handful_099', oneTime: false, baseGems: 60, firstMultiplier: 2, gold: 0, unitId: '', noAds: false }],
  ['gems_bag_199', { sku: 'gems_bag_199', oneTime: false, baseGems: 150, firstMultiplier: 2, gold: 0, unitId: '', noAds: false }],
  ['gems_bag_499', { sku: 'gems_bag_499', oneTime: false, baseGems: 420, firstMultiplier: 2, gold: 0, unitId: '', noAds: false }],
  ['gems_bag_999', { sku: 'gems_bag_999', oneTime: false, baseGems: 950, firstMultiplier: 2, gold: 0, unitId: '', noAds: false }],
  ['gems_chest_2100', { sku: 'gems_chest_2100', oneTime: false, baseGems: 2100, firstMultiplier: 2, gold: 0, unitId: '', noAds: false }],
  ['gems_chest_5500', { sku: 'gems_chest_5500', oneTime: false, baseGems: 5500, firstMultiplier: 2, gold: 0, unitId: '', noAds: false }],
  ['pack_welcome_099', { sku: 'pack_welcome_099', oneTime: true, baseGems: 300, firstMultiplier: 1, gold: 5000, unitId: 'capi_lightning', noAds: false }],
  ['pass_noads_299', { sku: 'pass_noads_299', oneTime: true, baseGems: 0, firstMultiplier: 1, gold: 0, unitId: '', noAds: true }],
])

function safeEqual(a, b) {
  const left = Buffer.from(String(a || ''), 'utf8')
  const right = Buffer.from(String(b || ''), 'utf8')
  return left.length > 0 && left.length === right.length && crypto.timingSafeEqual(left, right)
}

async function defaultVerifyGooglePlayPurchase({ packageName = PACKAGE_NAME, sku, purchaseToken, env = process.env, fetchImpl = fetch }) {
  const accessToken = await getGoogleAccessToken(PLAY_SCOPE, { env, fetchImpl })
  if (!accessToken) {
    return { ok: false, status: 503, error: 'PLAY_VERIFICATION_NOT_CONFIGURED' }
  }
  try {
    const url = `https://androidpublisher.googleapis.com/androidpublisher/v3/applications/${encodeURIComponent(packageName)}/purchases/productsv2/tokens/${encodeURIComponent(purchaseToken)}`
    const res = await fetchImpl(url, {
      headers: { Authorization: `Bearer ${accessToken}`, Accept: 'application/json' },
      signal: AbortSignal.timeout(10_000),
    })
    const payload = await res.json().catch(() => ({}))
    if (!res.ok) {
      if (res.status === 400 || res.status === 404) {
        return { ok: false, status: 422, error: 'PLAY_RECEIPT_INVALID' }
      }
      return { ok: false, status: 502, error: 'PLAY_VERIFICATION_UNAVAILABLE' }
    }
    const purchaseState = payload.purchaseStateContext?.purchaseState
    if (purchaseState === 'CANCELLED') {
      return { ok: false, status: 422, error: 'PLAY_PURCHASE_REFUNDED', refunded: true, orderId: String(payload.orderId || '') }
    }
    if (purchaseState === 'PENDING') {
      return { ok: false, status: 409, error: 'PLAY_PURCHASE_PENDING' }
    }
    if (purchaseState !== 'PURCHASED') {
      return { ok: false, status: 422, error: 'PLAY_PURCHASE_NOT_COMPLETED' }
    }
    const items = Array.isArray(payload.productLineItem) ? payload.productLineItem : []
    if (items.length !== 1 || items[0]?.productId !== sku || Number(items[0]?.productOfferDetails?.quantity ?? 1) !== 1) {
      return { ok: false, status: 422, error: 'PLAY_PRODUCT_MISMATCH' }
    }
    const acknowledged = payload.acknowledgementState === 'ACKNOWLEDGEMENT_STATE_ACKNOWLEDGED'
    return {
      ok: true,
      orderId: String(payload.orderId || ''),
      accountId: String(payload.obfuscatedExternalAccountId || ''),
      acknowledged,
      mode: 'google_play_product_v2',
    }
  } catch {
    return { ok: false, status: 502, error: 'PLAY_VERIFICATION_UNAVAILABLE' }
  }
}

async function defaultFetchVoidedGooglePlayPurchases({ packageName = PACKAGE_NAME, env = process.env, fetchImpl = fetch } = {}) {
  const accessToken = await getGoogleAccessToken(PLAY_SCOPE, { env, fetchImpl })
  if (!accessToken) {
    return { ok: false, status: 503, error: 'PLAY_VERIFICATION_NOT_CONFIGURED', voidedPurchases: [] }
  }
  try {
    const url = `https://androidpublisher.googleapis.com/androidpublisher/v3/applications/${encodeURIComponent(packageName)}/purchases/voidedpurchases`
    const res = await fetchImpl(url, {
      headers: { Authorization: `Bearer ${accessToken}`, Accept: 'application/json' },
      signal: AbortSignal.timeout(10_000),
    })
    const payload = await res.json().catch(() => ({}))
    if (!res.ok) return { ok: false, status: 502, error: 'PLAY_VOIDED_SYNC_UNAVAILABLE', voidedPurchases: [] }
    return { ok: true, voidedPurchases: Array.isArray(payload.voidedPurchases) ? payload.voidedPurchases : [] }
  } catch {
    return { ok: false, status: 502, error: 'PLAY_VOIDED_SYNC_UNAVAILABLE', voidedPurchases: [] }
  }
}

function getUserEntitlements(store, novvinUserId) {
  const rows = store.db.prepare(`
    SELECT purchase_token_hash, sku, order_id, status, granted_gems, granted_gold,
           granted_unit_id, no_ads_unlocked, is_first_recharge, granted_at, refunded_at
    FROM capy_battle_purchases
    WHERE novvin_user_id = ?
    ORDER BY granted_at DESC, purchase_token_hash
    LIMIT 200
  `).all(novvinUserId)

  // History is paged for display. Permanent ownership and the introductory bonus
  // belong to the account for its entire lifetime, including older purchases.
  const bySku = store.db.prepare(`
    SELECT sku, MAX(CASE WHEN status = 'verified' THEN 1 ELSE 0 END) AS active,
           MAX(is_first_recharge) AS claimed_first,
           MAX(CASE WHEN status IN ('refunded', 'revoked') THEN 1 ELSE 0 END) AS revoked
    FROM capy_battle_purchases WHERE novvin_user_id = ? GROUP BY sku ORDER BY sku
  `).all(novvinUserId)
  const owns = sku => bySku.some(row => row.sku === sku && row.active)

  return {
    entitlements: {
      welcomePackPurchased: owns('pack_welcome_099'),
      noAdsPassPurchased: owns('pass_noads_299'),
      claimedFirstRechargeSkus: bySku.filter(row => row.claimed_first).map(row => row.sku),
      revokedSkus: bySku.filter(row => row.revoked && !(CAPY_BATTLE_SKUS.get(row.sku)?.oneTime && row.active)).map(row => row.sku),
      // Unity persists BitConverter hex with uppercase letters. Keep DB keys untouched.
      activeReceiptHashes: rows.filter(row => row.status === 'verified').map(row => row.purchase_token_hash.toUpperCase()),
    },
    purchases: rows.map(r => ({
      sku: r.sku,
      orderId: r.order_id,
      status: r.status,
      grantedGems: r.granted_gems,
      grantedGold: r.granted_gold,
      grantedUnitId: r.granted_unit_id,
      noAdsUnlocked: Boolean(r.no_ads_unlocked),
      isFirstRecharge: Boolean(r.is_first_recharge),
      grantedAt: r.granted_at,
      refundedAt: r.refunded_at || null,
    })),
  }
}

function decodeRtdnEnvelope(body) {
  const message = body && body.message
  if (!message || typeof message !== 'object') {
    return { error: 'GOOGLE_PLAY_RTDN_INVALID_ENVELOPE', status: 400 }
  }
  const messageId = String(message.messageId || message.message_id || '').trim()
  if (!messageId || messageId.length > 256) {
    return { error: 'GOOGLE_PLAY_RTDN_MESSAGE_ID_REQUIRED', status: 400 }
  }
  const rawB64 = String(message.data || '').trim()
  if (!rawB64 || rawB64.length > Math.ceil((MAX_RTDN_BYTES * 4) / 3) + 8) {
    return { error: 'GOOGLE_PLAY_RTDN_INVALID_DATA', status: 400 }
  }
  let notification
  try {
    const buf = Buffer.from(rawB64, 'base64')
    if (buf.length === 0 || buf.length > MAX_RTDN_BYTES) {
      return { error: 'GOOGLE_PLAY_RTDN_INVALID_DATA', status: 400 }
    }
    notification = JSON.parse(buf.toString('utf8'))
  } catch {
    return { error: 'GOOGLE_PLAY_RTDN_INVALID_JSON', status: 400 }
  }

  const packageName = String(notification.packageName || '').trim()
  if (!packageName) return { error: 'GOOGLE_PLAY_RTDN_PACKAGE_REQUIRED', status: 400 }

  const candidates = [
    ['one_time_product', notification.oneTimeProductNotification],
    ['voided_purchase', notification.voidedPurchaseNotification],
    ['test', notification.testNotification],
  ].filter(([, val]) => val && typeof val === 'object')
  if (candidates.length !== 1) {
    return { error: 'GOOGLE_PLAY_RTDN_NOTIFICATION_TYPE_INVALID', status: 400 }
  }
  const [kind, payload] = candidates[0]
  const purchaseToken = String(payload.purchaseToken || '').trim()
  const orderId = String(payload.orderId || '').trim()
  const productId = String(payload.sku || payload.productId || '').trim()
  const notificationType = Number.isFinite(Number(payload.notificationType))
    ? Math.trunc(Number(payload.notificationType))
    : null
  if (['one_time_product', 'voided_purchase'].includes(kind) && !purchaseToken) {
    return { error: 'GOOGLE_PLAY_RTDN_PURCHASE_TOKEN_REQUIRED', status: 400 }
  }
  return { ok: true, messageId, packageName, kind, notificationType, purchaseToken, orderId, productId }
}

function createPurchasesHandlers({
  store,
  verifyGooglePlayPurchase = defaultVerifyGooglePlayPurchase,
  fetchVoidedGooglePlayPurchases = defaultFetchVoidedGooglePlayPurchases,
  verifyRtdnOidcToken = null,
  env = process.env,
}) {
  async function listPurchases(req) {
    const data = getUserEntitlements(store, req.auth.sub)
    return {
      status: 200,
      body: {
        ...data,
        // A disabled storefront must still verify previously paid orders.
        checkoutReady: env.CAPY_PLAY_CHECKOUT_ENABLED === 'true' &&
          Boolean(await getGoogleAccessToken(PLAY_SCOPE, { env }).catch(() => null)),
        serverUnixUtc: Math.floor(Date.now() / 1000),
      },
    }
  }

  async function verifyPurchase(req) {
    const sku = String(req.body?.sku || '').trim()
    const purchaseToken = String(req.body?.purchaseToken || '').trim()
    const playerId = String(req.body?.playerId || '').trim()

    const spec = CAPY_BATTLE_SKUS.get(sku)
    if (!spec) {
      store.recordSecurityEvent('purchase_invalid_sku', 'warn', req.auth.sub, playerId, { sku })
      return { status: 400, body: { error: 'INVALID_SKU' } }
    }
    if (!purchaseToken || purchaseToken.length < 12 || purchaseToken.length > 512) {
      return { status: 400, body: { error: 'INVALID_PURCHASE_TOKEN' } }
    }
    if (!PLAYER_ID_PATTERN.test(playerId)) {
      return { status: 400, body: { error: 'INVALID_PLAYER_ID' } }
    }

    const link = store.db.prepare(
      'SELECT player_id FROM capy_battle_player_links WHERE novvin_user_id = ? AND player_id = ? LIMIT 1',
    ).get(req.auth.sub, playerId)
    if (!link) {
      store.recordSecurityEvent('purchase_unlinked_player', 'warn', req.auth.sub, playerId, { sku })
      return { status: 403, body: { error: 'PLAYER_ID_MISMATCH_OR_NOT_LINKED' } }
    }

    const tokenHash = store.sha256Hex(purchaseToken)
    const previous = previousPurchase(req.auth.sub, playerId, spec, tokenHash)
    if (previous) return previous

    const verification = await verifyGooglePlayPurchase({ packageName: PACKAGE_NAME, sku, purchaseToken, env })
    if (!verification || !verification.ok) {
      store.recordSecurityEvent('purchase_verification_rejected', 'warn', req.auth.sub, playerId, {
        sku,
        reason: verification?.error || 'PLAY_RECEIPT_INVALID',
      })
      return {
        status: verification?.status || 422,
        body: { error: verification?.error || 'PLAY_RECEIPT_INVALID', verifiedByServer: false },
      }
    }
    // Older Play purchases predate account attribution; their stored owner still applies.
    if (verification.accountId && !safeEqual(verification.accountId, store.sha256Hex('capy-battle:' + playerId))) {
      return { status: 403, body: { error: 'PLAY_ACCOUNT_MISMATCH', verifiedByServer: false } }
    }

    // The lookup on Google can overlap another restore, even on one server.
    // Reserve the writer only for the local read, bonus calculation and grant.
    store.db.exec('BEGIN IMMEDIATE')
    try {
      const result = previousPurchase(req.auth.sub, playerId, spec, tokenHash)
        || recordGrant(req.auth.sub, playerId, spec, tokenHash, verification)
      store.db.exec('COMMIT')
      return result
    } catch (err) {
      store.db.exec('ROLLBACK')
      throw err
    }
  }

  function previousPurchase(userId, playerId, spec, tokenHash) {
    const existing = store.db.prepare('SELECT * FROM capy_battle_purchases WHERE purchase_token_hash = ?').get(tokenHash)
    if (existing) {
      if (existing.novvin_user_id !== userId || existing.player_id !== playerId) {
        store.recordSecurityEvent('purchase_token_theft_attempt', 'high', userId, playerId, { sku: spec.sku, tokenHashPrefix: tokenHash.slice(0, 12) })
        return { status: 403, body: { error: 'PURCHASE_TOKEN_OWNED_BY_ANOTHER_ACCOUNT' } }
      }
      if (existing.sku !== spec.sku) return { status: 422, body: { error: 'PLAY_PRODUCT_MISMATCH' } }
      if (existing.status !== 'verified') return { status: 422, body: { error: 'PLAY_PURCHASE_REFUNDED' } }
      return {
        status: 200,
        body: {
          status: 'already_granted', sku: existing.sku, orderId: existing.order_id,
          grantedGems: existing.granted_gems, grantedGold: existing.granted_gold,
          grantedUnitId: existing.granted_unit_id, noAdsUnlocked: Boolean(existing.no_ads_unlocked),
          isFirstRecharge: Boolean(existing.is_first_recharge), verifiedByServer: true,
          serverUnixUtc: Math.floor(Date.now() / 1000),
        },
      }
    }
    if (spec.oneTime && store.db.prepare(
      "SELECT 1 FROM capy_battle_purchases WHERE novvin_user_id = ? AND sku = ? AND status = 'verified' LIMIT 1",
    ).get(userId, spec.sku)) return { status: 409, body: { error: 'ONE_TIME_SKU_ALREADY_OWNED' } }
    return null
  }

  function recordGrant(userId, playerId, spec, tokenHash, verification) {
    const sku = spec.sku
    let isFirstRecharge = false
    let grantedGems = spec.baseGems
    if (!spec.oneTime && spec.firstMultiplier > 1) {
      const prior = store.db.prepare(
        'SELECT 1 FROM capy_battle_purchases WHERE novvin_user_id = ? AND sku = ? LIMIT 1',
      ).get(userId, sku)
      if (!prior) {
        isFirstRecharge = true
        grantedGems = Math.round(spec.baseGems * spec.firstMultiplier)
      }
    }

    const orderId = String(verification.orderId || '').slice(0, 128)
    const mode = String(verification.mode || 'google_play_product_v2').slice(0, 48)
    store.db.prepare(`
      INSERT INTO capy_battle_purchases (
        purchase_token_hash, novvin_user_id, player_id, sku, order_id, verification_mode,
        status, acknowledged, granted_gems, granted_gold, granted_unit_id, no_ads_unlocked,
        is_first_recharge, granted_at
      ) VALUES (?, ?, ?, ?, ?, ?, 'verified', ?, ?, ?, ?, ?, ?, ?)
    `).run(
      tokenHash, userId, playerId, sku, orderId, mode,
      verification.acknowledged ? 1 : 0,
      grantedGems, spec.gold, spec.unitId, spec.noAds ? 1 : 0, isFirstRecharge ? 1 : 0,
      new Date().toISOString(),
    )

    store.recordSecurityEvent('purchase_verified_and_granted', 'info', userId, playerId, {
      sku, orderId, grantedGems, grantedGold: spec.gold, isFirstRecharge, mode,
    })

    return {
      status: 200,
      body: {
        status: 'granted',
        sku,
        orderId,
        grantedGems,
        grantedGold: spec.gold,
        grantedUnitId: spec.unitId,
        noAdsUnlocked: spec.noAds,
        isFirstRecharge,
        verifiedByServer: true,
        serverUnixUtc: Math.floor(Date.now() / 1000),
      },
    }
  }

  async function syncVoidedPurchases(req) {
    const voidedRes = await fetchVoidedGooglePlayPurchases({ packageName: PACKAGE_NAME, env })
    if (!voidedRes || !voidedRes.ok) {
      return { status: voidedRes?.status || 502, body: { error: voidedRes?.error || 'PLAY_VOIDED_SYNC_UNAVAILABLE' } }
    }
    let refundedCount = 0
    const nowIso = new Date().toISOString()
    for (const item of voidedRes.voidedPurchases || []) {
      const tokenHash = item?.purchaseToken ? store.sha256Hex(item.purchaseToken) : ''
      const orderId = String(item?.orderId || '').trim()
      if (!tokenHash && !orderId) continue
      const row = store.db.prepare(`
        SELECT purchase_token_hash, sku, order_id FROM capy_battle_purchases
        WHERE novvin_user_id = ? AND status = 'verified'
          AND ((? <> '' AND purchase_token_hash = ?) OR (? <> '' AND order_id = ?))
        LIMIT 1
      `).get(req.auth.sub, tokenHash, tokenHash, orderId, orderId)
      if (!row) continue
      store.db.prepare(`
        UPDATE capy_battle_purchases
        SET status = 'refunded', refunded_at = COALESCE(refunded_at, ?)
        WHERE purchase_token_hash = ?
      `).run(nowIso, row.purchase_token_hash)
      refundedCount++
      store.recordSecurityEvent('purchase_refunded_voided_sync', 'info', req.auth.sub, null, { sku: row.sku, orderId: row.order_id })
    }
    return {
      status: 200,
      body: { ok: true, refundedCount, ...getUserEntitlements(store, req.auth.sub) },
    }
  }

  async function handleRtdnWebhook(req) {
    const enabled = ['1', 'true', 'yes', 'on'].includes(String(env.GOOGLE_PLAY_RTDN_ENABLED || '').trim().toLowerCase())
    if (!enabled) {
      return { status: 503, body: { error: 'GOOGLE_PLAY_RTDN_DISABLED' } }
    }
    const expectedToken = String(env.GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN || '').trim()
    const audience = String(env.GOOGLE_PLAY_RTDN_AUDIENCE || '').trim()
    const pushEmail = String(env.GOOGLE_PLAY_RTDN_PUSH_SERVICE_ACCOUNT_EMAIL || '').trim().toLowerCase()
    if (!audience || !pushEmail) {
      return { status: 503, body: { error: 'GOOGLE_PLAY_RTDN_NOT_CONFIGURED' } }
    }
    if (expectedToken && !safeEqual(req.query?.token, expectedToken)) {
      store.recordSecurityEvent('rtdn_invalid_verification_token', 'high', null, null, {})
      return { status: 403, body: { error: 'GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN_INVALID' } }
    }
    const authHeader = String(req.headers?.authorization || '')
    const match = authHeader.match(/^Bearer\s+(.+)$/i)
    if (!match) {
      return { status: 401, body: { error: 'GOOGLE_PLAY_RTDN_AUTH_REQUIRED' } }
    }
    if (typeof verifyRtdnOidcToken !== 'function') {
      return { status: 503, body: { error: 'GOOGLE_PLAY_RTDN_OIDC_VERIFIER_REQUIRED' } }
    }
    let claims
    try {
      claims = await verifyRtdnOidcToken(match[1], audience)
    } catch {
      store.recordSecurityEvent('rtdn_invalid_oidc_jwt', 'high', null, null, {})
      return { status: 401, body: { error: 'GOOGLE_PLAY_RTDN_AUTH_INVALID' } }
    }
    const issuer = String(claims?.iss || '')
    const email = String(claims?.email || '').trim().toLowerCase()
    if (!['https://accounts.google.com', 'accounts.google.com'].includes(issuer) ||
        claims?.email_verified !== true ||
        !safeEqual(email, pushEmail)) {
      store.recordSecurityEvent('rtdn_caller_forbidden', 'high', null, null, { email })
      return { status: 403, body: { error: 'GOOGLE_PLAY_RTDN_CALLER_FORBIDDEN' } }
    }

    const decoded = decodeRtdnEnvelope(req.body)
    if (!decoded.ok) {
      return { status: decoded.status, body: { error: decoded.error } }
    }
    if (decoded.packageName !== PACKAGE_NAME) {
      return { status: 400, body: { error: 'GOOGLE_PLAY_RTDN_PACKAGE_MISMATCH' } }
    }

    const tokenHash = decoded.purchaseToken ? store.sha256Hex(decoded.purchaseToken) : null
    const orderHash = decoded.orderId ? store.sha256Hex(decoded.orderId) : null
    const already = store.db.prepare('SELECT status FROM google_play_rtdn_events WHERE message_id = ? LIMIT 1').get(decoded.messageId)
    if (already && already.status === 'processed') {
      return { status: 204, body: null }
    }

    const nowIso = new Date().toISOString()
    store.db.prepare(`
      INSERT OR REPLACE INTO google_play_rtdn_events
        (message_id, package_name, notification_kind, notification_type, purchase_token_hash, order_id_hash, product_id, status, received_at)
      VALUES (?, ?, ?, ?, ?, ?, ?, 'processing', ?)
    `).run(decoded.messageId, decoded.packageName, decoded.kind, decoded.notificationType, tokenHash, orderHash, decoded.productId || null, nowIso)

    let actionResult = { action: 'ignored' }
    const shouldRevoke = decoded.kind === 'voided_purchase' ||
      (decoded.kind === 'one_time_product' && decoded.notificationType === 2)

    if (shouldRevoke && tokenHash) {
      const target = store.db.prepare(
        "SELECT novvin_user_id, player_id, sku, order_id FROM capy_battle_purchases WHERE purchase_token_hash = ? AND status = 'verified' LIMIT 1",
      ).get(tokenHash)
      if (target) {
        store.db.prepare(`
          UPDATE capy_battle_purchases
          SET status = 'refunded', refunded_at = COALESCE(refunded_at, ?)
          WHERE purchase_token_hash = ?
        `).run(nowIso, tokenHash)
        store.recordSecurityEvent('rtdn_purchase_revoked', 'warn', target.novvin_user_id, target.player_id, {
          messageId: decoded.messageId,
          kind: decoded.kind,
          sku: target.sku,
          orderId: target.order_id,
        })
        actionResult = { action: 'revoked', sku: target.sku }
      } else {
        actionResult = { action: 'no_matching_verified_purchase' }
      }
    } else if (decoded.kind === 'test') {
      actionResult = { action: 'test_notification_acknowledged' }
    } else if (decoded.kind === 'one_time_product' && decoded.notificationType === 1) {
      actionResult = { action: 'one_time_purchase_noted', sku: decoded.productId }
    }

    store.db.prepare(`
      UPDATE google_play_rtdn_events
      SET status = 'processed', result_json = ?, processed_at = ?
      WHERE message_id = ?
    `).run(JSON.stringify(actionResult), new Date().toISOString(), decoded.messageId)

    return { status: 204, body: null }
  }

  return {
    listPurchases,
    verifyPurchase,
    syncVoidedPurchases,
    handleRtdnWebhook,
    getUserEntitlements: userId => getUserEntitlements(store, userId),
  }
}

module.exports = {
  PACKAGE_NAME,
  CAPY_BATTLE_SKUS,
  defaultVerifyGooglePlayPurchase,
  defaultFetchVoidedGooglePlayPurchases,
  getUserEntitlements,
  decodeRtdnEnvelope,
  createPurchasesHandlers,
}
