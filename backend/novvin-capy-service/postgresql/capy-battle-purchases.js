const crypto = require('crypto')
const { getGoogleAccessToken } = require('./capy-battle-google-oauth')
const { recordCapySecurityEvent } = require('./capy-battle-integrity')

const PACKAGE_NAME = 'com.novvin.capybattle'
const PLAY_SCOPE = 'https://www.googleapis.com/auth/androidpublisher'
const PLAYER_ID_PATTERN = /^cb_[a-f0-9]{16,64}$/i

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

function sha256Hex(value) {
  return crypto.createHash('sha256').update(String(value || ''), 'utf8').digest('hex')
}

async function defaultVerifyGooglePlayPurchase({
  packageName = PACKAGE_NAME,
  sku,
  purchaseToken,
  env = process.env,
  fetchImpl = fetch,
}) {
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

async function defaultFetchVoidedGooglePlayPurchases({
  packageName = PACKAGE_NAME,
  env = process.env,
  fetchImpl = fetch,
} = {}) {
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
    if (!res.ok) {
      return { ok: false, status: 502, error: 'PLAY_VOIDED_SYNC_UNAVAILABLE', voidedPurchases: [] }
    }
    return {
      ok: true,
      voidedPurchases: Array.isArray(payload.voidedPurchases) ? payload.voidedPurchases : [],
    }
  } catch {
    return { ok: false, status: 502, error: 'PLAY_VOIDED_SYNC_UNAVAILABLE', voidedPurchases: [] }
  }
}

async function ensureCapyBattlePurchaseTable(client) {
  await client.query(`
    CREATE TABLE IF NOT EXISTS capy_battle_purchases (
      purchase_token_hash TEXT PRIMARY KEY,
      novvin_user_id TEXT NOT NULL,
      player_id TEXT NOT NULL,
      sku TEXT NOT NULL,
      order_id TEXT NOT NULL DEFAULT '',
      verification_mode TEXT NOT NULL DEFAULT 'google_play_api_v3',
      status TEXT NOT NULL DEFAULT 'verified',
      acknowledged BOOLEAN NOT NULL DEFAULT FALSE,
      granted_gems INTEGER NOT NULL DEFAULT 0,
      granted_gold INTEGER NOT NULL DEFAULT 0,
      granted_unit_id TEXT NOT NULL DEFAULT '',
      no_ads_unlocked BOOLEAN NOT NULL DEFAULT FALSE,
      is_first_recharge BOOLEAN NOT NULL DEFAULT FALSE,
      granted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
      refunded_at TIMESTAMPTZ
    );
  `)
  await client.query(`ALTER TABLE capy_battle_purchases ADD COLUMN IF NOT EXISTS status TEXT NOT NULL DEFAULT 'verified';`)
  await client.query(`ALTER TABLE capy_battle_purchases ADD COLUMN IF NOT EXISTS refunded_at TIMESTAMPTZ;`)
  await client.query(`ALTER TABLE capy_battle_purchases ADD COLUMN IF NOT EXISTS acknowledged BOOLEAN NOT NULL DEFAULT FALSE;`)
  await client.query(`
    CREATE INDEX IF NOT EXISTS idx_capy_purchases_user_sku
      ON capy_battle_purchases (novvin_user_id, sku);
  `)
}

async function getUserEntitlements(pool, novvinUserId) {
  const { rows } = await pool.query(
    `SELECT purchase_token_hash, sku, order_id, status, granted_gems, granted_gold,
            granted_unit_id, no_ads_unlocked, is_first_recharge, granted_at, refunded_at
     FROM capy_battle_purchases
     WHERE novvin_user_id = $1
     ORDER BY granted_at DESC, purchase_token_hash
     LIMIT 200`,
    [novvinUserId],
  )
  // Keep the last 200 orders for display; permanent benefits cover the whole ledger.
  const { rows: bySku } = await pool.query(
    `SELECT sku, BOOL_OR(status = 'verified') AS active,
            BOOL_OR(is_first_recharge) AS claimed_first,
            BOOL_OR(status IN ('refunded', 'revoked')) AS revoked
     FROM capy_battle_purchases WHERE novvin_user_id = $1 GROUP BY sku ORDER BY sku`,
    [novvinUserId],
  )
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
    purchases: rows.map((r) => ({
      sku: r.sku,
      orderId: r.order_id,
      status: r.status || 'verified',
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

async function processCapyBattleRtdnNotification(pool, event, recordAudit = async () => {}) {
  if (!event || event.packageName !== PACKAGE_NAME) {
    return { action: 'ignored_wrong_package' }
  }
  const shouldRevoke = event.kind === 'voided_purchase' ||
    (event.kind === 'one_time_product' && event.notificationType === 2)

  if (shouldRevoke && (event.purchaseTokenHash || event.orderId)) {
    const tokenHash = event.purchaseTokenHash || ''
    const orderId = String(event.orderId || '').trim()
    const upd = await pool.query(
      `UPDATE capy_battle_purchases
       SET status = 'refunded', refunded_at = COALESCE(refunded_at, NOW())
       WHERE status = 'verified'
         AND (
           ($1 <> '' AND purchase_token_hash = $1)
           OR ($2 <> '' AND order_id = $2)
         )
       RETURNING novvin_user_id, player_id, sku, order_id`,
      [tokenHash, orderId],
    )
    if (upd.rows.length > 0) {
      for (const target of upd.rows) {
        await recordCapySecurityEvent(pool, 'rtdn_purchase_revoked', 'warn', target.novvin_user_id, target.player_id, {
          messageId: event.messageId,
          kind: event.kind,
          sku: target.sku,
          orderId: target.order_id,
        })
        await recordAudit('capy_battle_purchase_rtdn_revoked', target.novvin_user_id, {
          messageId: event.messageId,
          sku: target.sku,
          orderId: target.order_id,
        })
      }
      return { action: 'revoked', count: upd.rows.length, skus: upd.rows.map(r => r.sku) }
    }
    return { action: 'no_matching_verified_purchase' }
  }

  if (event.kind === 'test') {
    return { action: 'test_notification_acknowledged' }
  }
  if (event.kind === 'one_time_product' && event.notificationType === 1) {
    return { action: 'one_time_purchase_noted', sku: event.productId || '' }
  }
  return { action: 'ignored', kind: event.kind }
}

async function previousPurchase(client, userId, playerId, spec, tokenHash) {
  const { rows: [row] } = await client.query('SELECT * FROM capy_battle_purchases WHERE purchase_token_hash = $1', [tokenHash])
  if (row) {
    if (row.novvin_user_id !== userId || row.player_id !== playerId) {
      await recordCapySecurityEvent(client, 'purchase_token_theft_attempt', 'high', userId, playerId, { sku: spec.sku })
      return { code: 403, body: { error: 'PURCHASE_TOKEN_OWNED_BY_ANOTHER_ACCOUNT' } }
    }
    if (row.sku !== spec.sku) return { code: 422, body: { error: 'PLAY_PRODUCT_MISMATCH' } }
    if ((row.status || 'verified') !== 'verified') return { code: 422, body: { error: 'PLAY_PURCHASE_REFUNDED', verifiedByServer: false } }
    return purchaseResponse(row, 'already_granted')
  }
  if (spec.oneTime) {
    const owned = await client.query("SELECT 1 FROM capy_battle_purchases WHERE novvin_user_id = $1 AND sku = $2 AND status = 'verified' LIMIT 1", [userId, spec.sku])
    if (owned.rowCount) return { code: 409, body: { error: 'ONE_TIME_SKU_ALREADY_OWNED' } }
  }
  return null
}

function purchaseResponse(row, status) {
  return { code: 200, body: {
    status, sku: row.sku, orderId: row.order_id, grantedGems: row.granted_gems,
    grantedGold: row.granted_gold, grantedUnitId: row.granted_unit_id, noAdsUnlocked: Boolean(row.no_ads_unlocked),
    isFirstRecharge: Boolean(row.is_first_recharge), verifiedByServer: true, serverUnixUtc: Math.floor(Date.now() / 1000),
  } }
}

async function writeGrant(client, userId, playerId, spec, tokenHash, verification) {
  const sku = spec.sku
  let isFirstRecharge = false
  if (!spec.oneTime && spec.firstMultiplier > 1) {
    const prior = await client.query('SELECT 1 FROM capy_battle_purchases WHERE novvin_user_id = $1 AND sku = $2 LIMIT 1', [userId, sku])
    isFirstRecharge = prior.rowCount === 0
  }
  const grantedGems = spec.baseGems * (isFirstRecharge ? spec.firstMultiplier : 1)
  const orderId = String(verification.orderId || '').slice(0, 128)
  const mode = String(verification.mode || 'google_play_product_v2').slice(0, 48)
  const { rows: [row] } = await client.query(
    `INSERT INTO capy_battle_purchases (
       purchase_token_hash, novvin_user_id, player_id, sku, order_id, verification_mode,
       acknowledged, granted_gems, granted_gold, granted_unit_id, no_ads_unlocked, is_first_recharge
     ) VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12) RETURNING *`,
    [tokenHash, userId, playerId, sku, orderId, mode, Boolean(verification.acknowledged),
      grantedGems, spec.gold, spec.unitId, spec.noAds, isFirstRecharge],
  )
  await recordCapySecurityEvent(client, 'purchase_verified_and_granted', 'info', userId, playerId, {
    sku, orderId, grantedGems, grantedGold: spec.gold, isFirstRecharge, mode,
  })
  return purchaseResponse(row, 'granted')
}

function registerCapyBattlePurchaseRoutes(app, deps) {
  const {
    pool,
    requireGameSession,
    recordAudit = async () => {},
    verifyGooglePlayPurchase = defaultVerifyGooglePlayPurchase,
    fetchVoidedGooglePlayPurchases = defaultFetchVoidedGooglePlayPurchases,
  } = deps

  app.get('/v1/games/capy-battle/purchases', requireGameSession, async (req, res, next) => {
    try {
      const data = await getUserEntitlements(pool, req.auth.sub)
      const checkoutReady = process.env.CAPY_PLAY_CHECKOUT_ENABLED === 'true' &&
        Boolean(await getGoogleAccessToken(PLAY_SCOPE, { env: process.env }).catch(() => null))
      return res.set('Cache-Control', 'no-store').json({
        ...data,
        checkoutReady,
        serverUnixUtc: Math.floor(Date.now() / 1000),
      })
    } catch (error) {
      return next(error)
    }
  })

  app.post('/v1/games/capy-battle/purchases/sync-voided', requireGameSession, async (req, res, next) => {
    try {
      const voidedRes = await fetchVoidedGooglePlayPurchases({ packageName: PACKAGE_NAME })
      if (!voidedRes || !voidedRes.ok) {
        return res.status(voidedRes?.status || 502).json({
          error: voidedRes?.error || 'PLAY_VOIDED_SYNC_UNAVAILABLE',
        })
      }
      let refundedCount = 0
      for (const item of voidedRes.voidedPurchases || []) {
        const tokenHash = item?.purchaseToken ? sha256Hex(item.purchaseToken) : ''
        const orderId = String(item?.orderId || '').trim()
        if (!tokenHash && !orderId) continue
        const upd = await pool.query(
          `UPDATE capy_battle_purchases
           SET status = 'refunded', refunded_at = COALESCE(refunded_at, NOW())
           WHERE novvin_user_id = $1
             AND status = 'verified'
             AND (
               ($2 <> '' AND purchase_token_hash = $2)
               OR ($3 <> '' AND order_id = $3)
             )
           RETURNING sku, order_id`,
          [req.auth.sub, tokenHash, orderId],
        )
        for (const r of upd.rows) {
          refundedCount++
          await recordCapySecurityEvent(pool, 'purchase_refunded_voided_sync', 'info', req.auth.sub, null, {
            sku: r.sku,
            orderId: r.order_id,
          })
          await recordAudit('capy_battle_purchase_refunded', req.auth.sub, {
            sku: r.sku,
            orderId: r.order_id,
          })
        }
      }
      const data = await getUserEntitlements(pool, req.auth.sub)
      return res.set('Cache-Control', 'no-store').json({
        ok: true,
        refundedCount,
        ...data,
        serverUnixUtc: Math.floor(Date.now() / 1000),
      })
    } catch (error) {
      return next(error)
    }
  })

  app.post('/v1/games/capy-battle/purchases/verify', requireGameSession, async (req, res, next) => {
    try {
      const sku = String(req.body?.sku || '').trim()
      const purchaseToken = String(req.body?.purchaseToken || '').trim()
      const playerId = String(req.body?.playerId || '').trim()

      const spec = CAPY_BATTLE_SKUS.get(sku)
      if (!spec) {
        await recordCapySecurityEvent(pool, 'purchase_invalid_sku', 'warn', req.auth.sub, playerId, { sku })
        return res.status(400).json({ error: 'INVALID_SKU' })
      }
      if (!purchaseToken || purchaseToken.length < 12 || purchaseToken.length > 512) {
        return res.status(400).json({ error: 'INVALID_PURCHASE_TOKEN' })
      }
      if (!PLAYER_ID_PATTERN.test(playerId)) {
        return res.status(400).json({ error: 'INVALID_PLAYER_ID' })
      }

      // Ensure playerId is linked to this authenticated NOVVIN account
      const linkCheck = await pool.query(
        `SELECT player_id FROM capy_battle_player_links WHERE novvin_user_id = $1 AND player_id = $2 LIMIT 1`,
        [req.auth.sub, playerId],
      )
      if (!linkCheck.rows[0]) {
        await recordCapySecurityEvent(pool, 'purchase_unlinked_player', 'warn', req.auth.sub, playerId, { sku })
        return res.status(403).json({ error: 'PLAYER_ID_MISMATCH_OR_NOT_LINKED' })
      }

      const tokenHash = sha256Hex(purchaseToken)
      const userId = req.auth.sub
      const previous = await previousPurchase(pool, userId, playerId, spec, tokenHash)
      if (previous) return res.status(previous.code).set('Cache-Control', 'no-store').json(previous.body)

      const verification = await verifyGooglePlayPurchase({
        packageName: PACKAGE_NAME,
        sku,
        purchaseToken,
      })
      if (!verification || !verification.ok) {
        await recordCapySecurityEvent(pool, 'purchase_verification_rejected', 'warn', req.auth.sub, playerId, {
          sku,
          reason: verification?.error || 'PLAY_RECEIPT_INVALID',
        })
        return res.status(verification?.status || 422).json({
          error: verification?.error || 'PLAY_RECEIPT_INVALID',
          verifiedByServer: false,
        })
      }

      if (verification.accountId && verification.accountId !== sha256Hex('capy-battle:' + playerId)) {
        return res.status(403).json({ error: 'PLAY_ACCOUNT_MISMATCH', verifiedByServer: false })
      }
      const client = await pool.connect()
      let result
      try {
        await client.query('BEGIN')
        // All retries acquire the token lock before the account/product lock. Keep
        // the network lookup outside this transaction so it never holds a DB lock.
        await client.query('SELECT pg_advisory_xact_lock(101, hashtext($1))', [tokenHash])
        await client.query('SELECT pg_advisory_xact_lock(102, hashtext($1))', [userId + ':' + sku])
        result = await previousPurchase(client, userId, playerId, spec, tokenHash)
          || await writeGrant(client, userId, playerId, spec, tokenHash, verification)
        await client.query('COMMIT')
      } catch (err) {
        await client.query('ROLLBACK')
        throw err
      } finally {
        client.release()
      }

      if (result.body.status === 'granted') {
        await recordAudit('capy_battle_purchase_verified', userId, {
          playerId, sku, orderId: result.body.orderId, grantedGems: result.body.grantedGems,
          grantedGold: spec.gold, isFirstRecharge: result.body.isFirstRecharge,
          mode: verification.mode || 'google_play_product_v2',
        })
      }
      return res.status(result.code).set('Cache-Control', 'no-store').json(result.body)
    } catch (error) {
      return next(error)
    }
  })
}

module.exports = {
  PACKAGE_NAME,
  CAPY_BATTLE_SKUS,
  ensureCapyBattlePurchaseTable,
  getUserEntitlements,
  processCapyBattleRtdnNotification,
  registerCapyBattlePurchaseRoutes,
  defaultVerifyGooglePlayPurchase,
  defaultFetchVoidedGooglePlayPurchases,
}
