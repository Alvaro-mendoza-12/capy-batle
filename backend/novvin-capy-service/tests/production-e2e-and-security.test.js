'use strict'

const test = require('node:test')
const assert = require('node:assert/strict')
const crypto = require('node:crypto')
const fs = require('node:fs')
const path = require('node:path')
const { createNovvinCapyServer } = require('../src/server')
const { CAPY_BATTLE_SKUS, getUserEntitlements } = require('../src/capy-battle-purchases')

async function jsonReq(baseUrl, method, path, { token, body, headers = {} } = {}) {
  const reqHeaders = { Accept: 'application/json', ...headers }
  if (token) reqHeaders.Authorization = `Bearer ${token}`
  if (body !== undefined) reqHeaders['Content-Type'] = 'application/json'
  const res = await fetch(baseUrl + path, {
    method,
    headers: reqHeaders,
    body: body !== undefined ? (typeof body === 'string' ? body : JSON.stringify(body)) : undefined,
  })
  const text = await res.text()
  let parsed = null
  try { parsed = text ? JSON.parse(text) : null } catch { parsed = text }
  return { status: res.status, headers: res.headers, body: parsed }
}

function makeRtdnEnvelope(messageId, innerNotification) {
  return {
    message: {
      messageId,
      data: Buffer.from(JSON.stringify(innerNotification), 'utf8').toString('base64'),
    },
  }
}

test('The eight storefront products and server grants use the same amounts and purchase types', () => {
  const asset = path.join(__dirname, '../../../unity_project/Assets/_Project/Resources/CapyData/shop_and_gacha.json')
  const { shop_products: products } = JSON.parse(fs.readFileSync(asset, 'utf8'))
  assert.deepEqual(products.map(p => p.sku).sort(), [...CAPY_BATTLE_SKUS.keys()].sort())
  for (const p of products) {
    const spec = CAPY_BATTLE_SKUS.get(p.sku)
    assert.equal(spec.baseGems, p.base_gems ?? p.gems ?? 0, p.sku)
    assert.equal(spec.firstMultiplier, p.first_purchase_multiplier ?? 1, p.sku)
    assert.equal(spec.gold, p.gold ?? 0, p.sku)
    assert.equal(spec.unitId, p.guaranteed_unit_id ?? '', p.sku)
    assert.equal(spec.oneTime, p.one_time_purchase ?? false, p.sku)
    assert.equal(spec.noAds, p.removes_optional_ads ?? false, p.sku)
  }
})

test('Missing Play credentials keep checkout closed without hiding account entitlements', async () => {
  const srv = createNovvinCapyServer({ env: { CAPY_PLAY_CHECKOUT_ENABLED: 'true' } })
  const { baseUrl } = await srv.listen()
  try {
    const session = srv.seedUserAndSession('reader', 'Piloto', 'cb_1023456789abcdef')
    const response = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/purchases', { token: session.accessToken })
    assert.equal(response.status, 200)
    assert.equal(response.body.checkoutReady, false)
    assert.deepEqual(response.body.entitlements.claimedFirstRechargeSkus, [])
    assert.equal(response.body.entitlements.noAdsPassPurchased, false)
  } finally {
    await srv.close()
  }
})

test('Concurrent purchase and restore return one grant, preserve the first bonus and enforce account ownership', { timeout: 7000 }, async () => {
  const playerId = 'cb_1023456789abcdef'
  const accountId = crypto.createHash('sha256').update('capy-battle:' + playerId).digest('hex')
  let pair
  const srv = createNovvinCapyServer({ env: {}, verifyGooglePlayPurchase: async () => {
    if (pair) {
      const waiting = pair
      if (++waiting.arrivals === 2) { pair = null; waiting.release() }
      await waiting.gate
    }
    return { ok: true, accountId, orderId: 'GPA.TEST', acknowledged: false }
  } })
  const { baseUrl } = await srv.listen()
  try {
    const user = srv.seedUserAndSession('buyer', 'Guardian', playerId)
    const catalog = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/purchases', { token: user.accessToken })
    assert.equal(catalog.status, 200)
    assert.equal(catalog.body.checkoutReady, false)
    const verify = (sku, receipt, session = user, id = playerId) => jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: session.accessToken, body: { playerId: id, sku, purchaseToken: receipt },
    })
    const deliverTogether = (sku, first, second) => {
      let release
      const gate = new Promise(resolve => { release = resolve })
      pair = { arrivals: 0, gate, release }
      return Promise.all([verify(sku, first), verify(sku, second)])
    }

    const same = await deliverTogether('gems_handful_099', 'test_purchase_100', 'test_purchase_100')
    assert.deepEqual(same.map(r => r.body.status).sort(), ['already_granted', 'granted'])
    assert.ok(same.every(r => r.status === 200 && r.body.grantedGems === 120))
    const history = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/purchases', { token: user.accessToken })
    const unityDigest = crypto.createHash('sha256').update('test_purchase_100').digest('hex').toUpperCase()
    assert.deepEqual(history.body.entitlements.activeReceiptHashes, [unityDigest])
    const packs = await deliverTogether('pack_welcome_099', 'test_purchase_101', 'test_purchase_102')
    assert.deepEqual(packs.map(r => r.status).sort(), [200, 409])
    const gems = await deliverTogether('gems_bag_199', 'test_purchase_103', 'test_purchase_104')
    assert.deepEqual(gems.map(r => r.body.grantedGems).sort((a, b) => a - b), [150, 300])
    assert.equal((await verify('pass_noads_299', 'test_purchase_100')).body.error, 'PLAY_PRODUCT_MISMATCH')
    const otherId = 'cb_eeddaa9988776655'
    const other = srv.seedUserAndSession('second', 'Guardian', otherId)
    assert.equal((await verify('gems_bag_499', 'test_purchase_105', other, otherId)).body.error, 'PLAY_ACCOUNT_MISMATCH')
    assert.equal((await verify('gems_bag_499', 'test_purchase_105')).body.grantedGems, 840)
  } finally {
    if (pair) pair.release()
    await srv.close()
  }
})

test('History display limit preserves lifetime passes and spent introductory bonuses', () => {
  const srv = createNovvinCapyServer({ env: {} })
  try {
    const insert = srv.store.db.prepare(`INSERT INTO capy_battle_purchases
      (purchase_token_hash, novvin_user_id, player_id, sku, status, is_first_recharge, granted_at)
      VALUES (?, 'history_user', 'cb_1023456789abcdef', ?, ?, ?, ?)`)
    insert.run('pass', 'pass_noads_299', 'verified', 0, '2026-01-01')
    insert.run('welcome', 'pack_welcome_099', 'verified', 0, '2026-01-01')
    insert.run('first', 'gems_handful_099', 'refunded', 1, '2026-01-02')
    for (let i = 0; i < 202; ++i) insert.run('gem-' + i, 'gems_bag_199', 'verified', 0, '2026-01-03')
    const { purchases, entitlements } = getUserEntitlements(srv.store, 'history_user')
    assert.equal(purchases.length, 200)
    assert.ok(purchases.every(p => p.sku === 'gems_bag_199'))
    assert.equal(entitlements.welcomePackPurchased, true)
    assert.equal(entitlements.noAdsPassPurchased, true)
    assert.deepEqual(entitlements.claimedFirstRechargeSkus, ['gems_handful_099'])
  } finally { srv.store.close() }
})

test('P1 Google Play Billing Real: unconfigured SA returns honest 503, verified grants x2/1x, blocks replay & cross-account theft, processes RTDN refund & revocation', async () => {
  // 1. Honest 503 when no Google Service Account is configured
  const unconfSrv = createNovvinCapyServer({ env: {} })
  const unconfAddr = await unconfSrv.listen()
  try {
    const sess = unconfSrv.seedUserAndSession('usr_unconf', 'TestUnconf', 'cb_1111222233334444')
    const res = await jsonReq(unconfAddr.baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sess.accessToken,
      body: { playerId: 'cb_1111222233334444', sku: 'gems_handful_099', purchaseToken: 'tok_unconf_1234567890' },
    })
    assert.equal(res.status, 503)
    assert.equal(res.body.error, 'PLAY_VERIFICATION_NOT_CONFIGURED')
    assert.equal(res.body.verifiedByServer, false)
  } finally {
    await unconfSrv.close()
  }

  // 2. Full verified Billing + RTDN flow using controlled verifier stub simulating Google Play Developer API responses
  const validTokens = new Map([
    ['tok_gem_first_00001', { ok: true, orderId: 'GPA.1000-0001', acknowledged: true, mode: 'google_play_product_v2' }],
    ['tok_gem_second_0002', { ok: true, orderId: 'GPA.1000-0002', acknowledged: true, mode: 'google_play_product_v2' }],
    ['tok_noads_pass_0003', { ok: true, orderId: 'GPA.1000-0003', acknowledged: true, mode: 'google_play_product_v2' }],
    ['tok_pending_0000004', { ok: false, status: 409, error: 'PLAY_PURCHASE_PENDING' }],
    ['tok_forged_00000005', { ok: false, status: 422, error: 'PLAY_RECEIPT_INVALID' }],
  ])

  const rtdnEnv = {
    GOOGLE_PLAY_RTDN_ENABLED: 'true',
    GOOGLE_PLAY_RTDN_AUDIENCE: 'https://novvinapp.com/webhooks/google-play/rtdn',
    GOOGLE_PLAY_RTDN_PUSH_SERVICE_ACCOUNT_EMAIL: 'rtdn-push@capy-prod.iam.gserviceaccount.com',
    GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN: 'rtdn_secret_verify_token_32bytes',
  }

  const srv = createNovvinCapyServer({
    env: rtdnEnv,
    verifyGooglePlayPurchase: async ({ purchaseToken }) =>
      validTokens.get(purchaseToken) || { ok: false, status: 422, error: 'PLAY_RECEIPT_INVALID' },
    verifyRtdnOidcToken: async (idToken, audience) => {
      if (idToken !== 'valid_google_pubsub_oidc_jwt') throw new Error('BAD_JWT')
      assert.equal(audience, rtdnEnv.GOOGLE_PLAY_RTDN_AUDIENCE)
      return { iss: 'https://accounts.google.com', email_verified: true, email: rtdnEnv.GOOGLE_PLAY_RTDN_PUSH_SERVICE_ACCOUNT_EMAIL }
    },
  })
  const { baseUrl } = await srv.listen()

  try {
    const sessA = srv.seedUserAndSession('usr_a', 'CapiA', 'cb_aaaa111122223333')
    const sessB = srv.seedUserAndSession('usr_b', 'CapiB', 'cb_bbbb111122223333')

    // Pending & forged receipts must NEVER grant
    const pendingRes = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'gems_handful_099', purchaseToken: 'tok_pending_0000004' },
    })
    assert.equal(pendingRes.status, 409)
    assert.equal(pendingRes.body.error, 'PLAY_PURCHASE_PENDING')

    const forgedRes = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'gems_handful_099', purchaseToken: 'tok_forged_00000005' },
    })
    assert.equal(forgedRes.status, 422)
    assert.equal(forgedRes.body.error, 'PLAY_RECEIPT_INVALID')

    // First consumable purchase -> 60 * 2 = 120 gems (server decides x2, never client!)
    const firstBuy = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'gems_handful_099', purchaseToken: 'tok_gem_first_00001' },
    })
    assert.equal(firstBuy.status, 200)
    assert.equal(firstBuy.body.status, 'granted')
    assert.equal(firstBuy.body.grantedGems, 120)
    assert.equal(firstBuy.body.isFirstRecharge, true)
    assert.equal(firstBuy.body.verifiedByServer, true)

    // Replay same token by Account A -> idempotent already_granted
    const replayA = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'gems_handful_099', purchaseToken: 'tok_gem_first_00001' },
    })
    assert.equal(replayA.status, 200)
    assert.equal(replayA.body.status, 'already_granted')

    // Replay Account A's token by Account B -> 403 theft blocked!
    const theftB = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessB.accessToken,
      body: { playerId: 'cb_bbbb111122223333', sku: 'gems_handful_099', purchaseToken: 'tok_gem_first_00001' },
    })
    assert.equal(theftB.status, 403)
    assert.equal(theftB.body.error, 'PURCHASE_TOKEN_OWNED_BY_ANOTHER_ACCOUNT')

    // Second consumable purchase of same SKU -> 1x (60 gems)
    const secondBuy = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'gems_handful_099', purchaseToken: 'tok_gem_second_0002' },
    })
    assert.equal(secondBuy.status, 200)
    assert.equal(secondBuy.body.grantedGems, 60)
    assert.equal(secondBuy.body.isFirstRecharge, false)

    // One-time No Ads Pass purchase + duplicate one-time purchase blocked (409)
    const passBuy = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'pass_noads_299', purchaseToken: 'tok_noads_pass_0003' },
    })
    assert.equal(passBuy.status, 200)
    assert.equal(passBuy.body.noAdsUnlocked, true)

    const dupOneTime = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'pass_noads_299', purchaseToken: 'tok_noads_pass_different_9999' },
    })
    assert.equal(dupOneTime.status, 409)
    assert.equal(dupOneTime.body.error, 'ONE_TIME_SKU_ALREADY_OWNED')

    // RTDN Webhook security: bad token -> 403, missing OIDC -> 401, bad package -> 400
    const badTok = await jsonReq(baseUrl, 'POST', '/webhooks/google-play/rtdn?token=wrong', {
      headers: { Authorization: 'Bearer valid_google_pubsub_oidc_jwt' },
      body: makeRtdnEnvelope('msg_bad_tok', { packageName: 'com.novvin.capybattle', testNotification: { version: '1.0' } }),
    })
    assert.equal(badTok.status, 403)

    const noOidc = await jsonReq(baseUrl, 'POST', `/webhooks/google-play/rtdn?token=${rtdnEnv.GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN}`, {
      body: makeRtdnEnvelope('msg_no_oidc', { packageName: 'com.novvin.capybattle', testNotification: { version: '1.0' } }),
    })
    assert.equal(noOidc.status, 401)

    const wrongPkg = await jsonReq(baseUrl, 'POST', `/webhooks/google-play/rtdn?token=${rtdnEnv.GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN}`, {
      headers: { Authorization: 'Bearer valid_google_pubsub_oidc_jwt' },
      body: makeRtdnEnvelope('msg_wrong_pkg', { packageName: 'com.evil.clone', testNotification: { version: '1.0' } }),
    })
    assert.equal(wrongPkg.status, 400)

    // RTDN Voided Purchase revokes pass_noads_299 cleanly and idempotently!
    const rtdnVoid = await jsonReq(baseUrl, 'POST', `/webhooks/google-play/rtdn?token=${rtdnEnv.GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN}`, {
      headers: { Authorization: 'Bearer valid_google_pubsub_oidc_jwt' },
      body: makeRtdnEnvelope('msg_void_noads_1', {
        packageName: 'com.novvin.capybattle',
        voidedPurchaseNotification: { purchaseToken: 'tok_noads_pass_0003', orderId: 'GPA.1000-0003' },
      }),
    })
    assert.equal(rtdnVoid.status, 204)

    // Duplicate RTDN messageId returns 204 idempotently
    const rtdnDup = await jsonReq(baseUrl, 'POST', `/webhooks/google-play/rtdn?token=${rtdnEnv.GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN}`, {
      headers: { Authorization: 'Bearer valid_google_pubsub_oidc_jwt' },
      body: makeRtdnEnvelope('msg_void_noads_1', {
        packageName: 'com.novvin.capybattle',
        voidedPurchaseNotification: { purchaseToken: 'tok_noads_pass_0003', orderId: 'GPA.1000-0003' },
      }),
    })
    assert.equal(rtdnDup.status, 204)

    // Entitlements now show noAdsPassPurchased=false AND pass_noads_299 in revokedSkus!
    const entRes = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/purchases', { token: sessA.accessToken })
    assert.equal(entRes.status, 200)
    assert.equal(entRes.body.entitlements.noAdsPassPurchased, false)
    assert.ok(entRes.body.entitlements.revokedSkus.includes('pass_noads_299'))

    // Re-verifying refunded token must be blocked (422 PLAY_PURCHASE_REFUNDED)
    const reVerify = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sessA.accessToken,
      body: { playerId: 'cb_aaaa111122223333', sku: 'pass_noads_299', purchaseToken: 'tok_noads_pass_0003' },
    })
    assert.equal(reVerify.status, 422)
    assert.equal(reVerify.body.error, 'PLAY_PURCHASE_REFUNDED')
  } finally {
    await srv.close()
  }
})

test('P2 Google Play Integrity API: unconfigured 503, single-use nonce anti-replay, ALLOW / WARN_STEP_UP / BLOCK risk policies & security event logging', async () => {
  // 1. Unconfigured returns honest 503
  const unconfSrv = createNovvinCapyServer({ env: {} })
  const unconfAddr = await unconfSrv.listen()
  try {
    const sess = unconfSrv.seedUserAndSession('usr_int_u', 'IntU', 'cb_cccc111122223333')
    const ch = await jsonReq(unconfAddr.baseUrl, 'POST', '/v1/games/capy-battle/integrity/challenge', {
      token: sess.accessToken,
      body: { playerId: 'cb_cccc111122223333', purpose: 'session' },
    })
    assert.equal(ch.status, 200)
    assert.equal(ch.body.cloudProjectNumberConfigured, false)
    const ver = await jsonReq(unconfAddr.baseUrl, 'POST', '/v1/games/capy-battle/integrity/verify', {
      token: sess.accessToken,
      body: { challengeId: ch.body.challengeId, nonce: ch.body.nonce, integrityToken: 'x'.repeat(64) },
    })
    assert.equal(ver.status, 503)
    assert.equal(ver.body.error, 'PLAY_INTEGRITY_NOT_CONFIGURED')
    assert.equal(ver.body.attested, false)
  } finally {
    await unconfSrv.close()
  }

  // 2. Full risk policy evaluation + replay protection
  let nextDecodedPayload = null
  const srv = createNovvinCapyServer({
    env: { GOOGLE_CLOUD_PROJECT_NUMBER: '123456789012' },
    decodePlayIntegrityToken: async () => ({ ok: true, tokenPayloadExternal: nextDecodedPayload }),
  })
  const { baseUrl } = await srv.listen()

  try {
    const sess = srv.seedUserAndSession('usr_int', 'IntTester', 'cb_dddd111122223333')

    // ALLOW verdict
    const ch1 = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/integrity/challenge', {
      token: sess.accessToken,
      body: { playerId: 'cb_dddd111122223333', purpose: 'purchase' },
    })
    assert.equal(ch1.body.cloudProjectNumberConfigured, true)
    nextDecodedPayload = {
      requestDetails: { requestPackageName: 'com.novvin.capybattle', nonce: ch1.body.nonce, timestampMillis: Date.now() },
      appIntegrity: { appRecognitionVerdict: 'PLAY_RECOGNIZED' },
      deviceIntegrity: { deviceRecognitionVerdict: ['MEETS_DEVICE_INTEGRITY'] },
      accountDetails: { appLicensingVerdict: 'LICENSED' },
    }
    const okRes = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/integrity/verify', {
      token: sess.accessToken,
      body: { challengeId: ch1.body.challengeId, nonce: ch1.body.nonce, integrityToken: 'jwe_valid_token_payload_1234567890' },
    })
    assert.equal(okRes.status, 200)
    assert.equal(okRes.body.decision, 'ALLOW')
    assert.equal(okRes.body.attested, true)
    assert.equal(okRes.body.riskScore, 0)

    // Replay same challenge -> 409 INTEGRITY_NONCE_ALREADY_USED
    const replayRes = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/integrity/verify', {
      token: sess.accessToken,
      body: { challengeId: ch1.body.challengeId, nonce: ch1.body.nonce, integrityToken: 'jwe_valid_token_payload_1234567890' },
    })
    assert.equal(replayRes.status, 409)
    assert.equal(replayRes.body.error, 'INTEGRITY_NONCE_ALREADY_USED')

    // Tampered app / rooted device -> 403 BLOCK
    const ch2 = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/integrity/challenge', {
      token: sess.accessToken,
      body: { playerId: 'cb_dddd111122223333', purpose: 'purchase' },
    })
    nextDecodedPayload = {
      requestDetails: { requestPackageName: 'com.novvin.capybattle', nonce: ch2.body.nonce, timestampMillis: Date.now() },
      appIntegrity: { appRecognitionVerdict: 'UNRECOGNIZED_VERSION' },
      deviceIntegrity: { deviceRecognitionVerdict: [] },
      accountDetails: { appLicensingVerdict: 'UNLICENSED' },
    }
    const blockRes = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/integrity/verify', {
      token: sess.accessToken,
      body: { challengeId: ch2.body.challengeId, nonce: ch2.body.nonce, integrityToken: 'jwe_rooted_tampered_1234567890' },
    })
    assert.equal(blockRes.status, 403)
    assert.equal(blockRes.body.decision, 'BLOCK')
    assert.equal(blockRes.body.attested, false)

    // Verify security events were recorded
    const secRows = srv.store.db.prepare('SELECT event_type, severity FROM capy_battle_security_events').all()
    assert.ok(secRows.some(r => r.event_type === 'integrity_nonce_replay' && r.severity === 'high'))
    assert.ok(secRows.some(r => r.event_type === 'play_integrity_evaluated' && r.severity === 'high'))
  } finally {
    await srv.close()
  }
})

test('P3 Cloud Save Full-State Sync, Two-Device Optimistic Concurrency Conflict, Entitlement Preservation & Authoritative UTC Clock', async () => {
  const srv = createNovvinCapyServer({
    strictEntitlements: true,
    verifyGooglePlayPurchase: async () => ({ ok: true, orderId: 'GPA.CLOUD.1', acknowledged: true }),
  })
  const { baseUrl } = await srv.listen()

  try {
    const sess = srv.seedUserAndSession('usr_cloud', 'CloudCapi', 'cb_eeee111122223333')

    // Authoritative UTC time endpoint
    const timeRes = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/time')
    assert.equal(timeRes.status, 200)
    assert.ok(timeRes.body.serverUnixUtc > 1700000000)
    assert.equal(timeRes.headers.get('cache-control'), 'no-store')

    // Forged noAdsPassPurchased without verified receipt must be blocked in strict mode!
    const forgedSave = JSON.stringify({
      playerId: 'cb_eeee111122223333',
      chapter: 10,
      gold: 1500,
      gems: 100,
      noAdsPassPurchased: true,
    })
    const forgedPut = await jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
      token: sess.accessToken,
      body: {
        schemaVersion: 'capy-cloud-v1',
        playerId: 'cb_eeee111122223333',
        expectedRevision: 0,
        highWaterUnixUtc: timeRes.body.serverUnixUtc,
        hmacIntegrityTag: crypto.createHash('sha256').update(forgedSave).digest('hex'),
        signedSaveJson: forgedSave,
      },
    })
    assert.equal(forgedPut.status, 403)
    assert.equal(forgedPut.body.error, 'UNVERIFIED_ENTITLEMENT_INJECTION')

    // Legit purchase on Device 1 -> now noAdsPassPurchased is server-verified!
    const buy = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/purchases/verify', {
      token: sess.accessToken,
      body: { playerId: 'cb_eeee111122223333', sku: 'pass_noads_299', purchaseToken: 'tok_cloud_legit_noads_123' },
    })
    assert.equal(buy.status, 200)

    // Device 1 uploads complete 14-domain save (characters, levels, XP, coins, gems, fruits, fragments, evolutions, relics, collections, purchases, campaign, Eclipse Tower, achievements)
    const fullSaveD1 = JSON.stringify({
      playerId: 'cb_eeee111122223333',
      chapter: 24,
      gold: 8400,
      gems: 320,
      evolutionEssence: 14,
      noAdsPassPurchased: true,
      deliveredPlayReceipts: ['receipt_hash_1'],
      units: [{ unitId: 'capi_archer', level: 11, fragments: 42, evolutionStage: 3 }],
      equippedRelic: 2,
      journey: { experience: 5400, food: 95, stages: [{ stage: 24, stars: 3 }] },
      commercial: { ascensionNectar: 5, eclipseTowerBestFloor: 9, ownedCosmetics: ['skin_samurai'], claimedAchievements: ['ach_boss_1'] },
    })
    const putD1 = await jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
      token: sess.accessToken,
      body: {
        schemaVersion: 'capy-cloud-v1',
        playerId: 'cb_eeee111122223333',
        expectedRevision: 0,
        highWaterUnixUtc: timeRes.body.serverUnixUtc,
        hmacIntegrityTag: crypto.createHash('sha256').update(fullSaveD1).digest('hex'),
        signedSaveJson: fullSaveD1,
      },
    })
    assert.equal(putD1.status, 200)
    assert.equal(putD1.body.saveRevision, 1)
    assert.equal(putD1.body.entitlements.noAdsPassPurchased, true)

    // Device 2 (stale expectedRevision=0) tries to push an older save -> 409 CLOUD_SAVE_CONFLICT with full cloud envelope!
    const staleSaveD2 = JSON.stringify({ playerId: 'cb_eeee111122223333', chapter: 12, gold: 900, gems: 50, noAdsPassPurchased: false })
    const putD2Conflict = await jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
      token: sess.accessToken,
      body: {
        schemaVersion: 'capy-cloud-v1',
        playerId: 'cb_eeee111122223333',
        expectedRevision: 0,
        highWaterUnixUtc: timeRes.body.serverUnixUtc,
        hmacIntegrityTag: crypto.createHash('sha256').update(staleSaveD2).digest('hex'),
        signedSaveJson: staleSaveD2,
      },
    })
    assert.equal(putD2Conflict.status, 409)
    assert.equal(putD2Conflict.body.error, 'CLOUD_SAVE_CONFLICT')
    assert.equal(putD2Conflict.body.cloudEnvelope.saveRevision, 1)
    assert.equal(putD2Conflict.body.entitlements.noAdsPassPurchased, true)
    assert.ok(putD2Conflict.body.cloudEnvelope.signedSaveJson.includes('eclipseTowerBestFloor'))

    // Concurrent race condition: 2 devices both submit expectedRevision=1 simultaneously -> exactly ONE succeeds (200) and ONE gets 409!
    const mergedSave = JSON.stringify({
      playerId: 'cb_eeee111122223333',
      chapter: 26,
      gold: 9100,
      gems: 320,
      noAdsPassPurchased: true,
      commercial: { eclipseTowerBestFloor: 11 },
    })
    const [r1, r2] = await Promise.all([
      jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
        token: sess.accessToken,
        body: {
          schemaVersion: 'capy-cloud-v1',
          playerId: 'cb_eeee111122223333',
          expectedRevision: 1,
          highWaterUnixUtc: timeRes.body.serverUnixUtc,
          hmacIntegrityTag: crypto.createHash('sha256').update(mergedSave).digest('hex'),
          signedSaveJson: mergedSave,
        },
      }),
      jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
        token: sess.accessToken,
        body: {
          schemaVersion: 'capy-cloud-v1',
          playerId: 'cb_eeee111122223333',
          expectedRevision: 1,
          highWaterUnixUtc: timeRes.body.serverUnixUtc,
          hmacIntegrityTag: crypto.createHash('sha256').update(mergedSave).digest('hex'),
          signedSaveJson: mergedSave,
        },
      }),
    ])
    const statuses = [r1.status, r2.status].sort((a, b) => a - b)
    assert.deepEqual(statuses, [200, 409])
  } finally {
    await srv.close()
  }
})

test('P4 Remote Analytics: strict opt-in consent, PII stripping, origin isolation & D1/D7/D30 funnel computation', async () => {
  const srv = createNovvinCapyServer()
  const { baseUrl } = await srv.listen()

  try {
    const installHash = crypto.createHash('sha256').update('anon_install_device_1').digest('hex')

    // Without explicit consent -> 403 ANALYTICS_CONSENT_REQUIRED
    const noConsent = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/analytics/events', {
      body: {
        consentGranted: false,
        installHash,
        dataOrigin: 'REAL_HUMAN_SESSION',
        events: [{ eventName: 'session_start', utcDay: 20700, payload: {} }],
      },
    })
    assert.equal(noConsent.status, 403)
    assert.equal(noConsent.body.error, 'ANALYTICS_CONSENT_REQUIRED')

    // With consent + sneaky PII fields -> accepted, PII stripped!
    const ingestReal = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/analytics/events', {
      body: {
        consentGranted: true,
        installHash,
        dataOrigin: 'REAL_HUMAN_SESSION',
        events: [
          { eventName: 'session_start', utcDay: 20700, payload: { email: 'user@example.com', phone: '999999999', note: 'contact@test.com', platform: 'android' } },
          { eventName: 'tutorial_progress', utcDay: 20700, payload: { step: 2, completed: true } },
          { eventName: 'stage_start', utcDay: 20700, payload: { stage: 4 } },
          { eventName: 'stage_end', utcDay: 20700, payload: { stage: 4, won: false, abandoned: true } },
          { eventName: 'match_completed', utcDay: 20700, payload: { durationSec: 185 } },
          { eventName: 'hero_deployed', utcDay: 20700, payload: { unitId: 'capi_pyro' } },
          { eventName: 'perf_snapshot', utcDay: 20700, payload: { fps: 58.5, p95Ms: 18.2, tempC: 35.4, errors: 0 } },
          { eventName: 'product_view', utcDay: 20700, payload: { productId: 'pass_noads_299' } },
          { eventName: 'real_iap_completed', utcDay: 20701, payload: { sku: 'pass_noads_299' } },
          { eventName: 'session_start', utcDay: 20707, payload: { platform: 'android' } },
        ],
      },
    })
    assert.equal(ingestReal.status, 200)
    assert.equal(ingestReal.body.acceptedCount, 10)
    assert.equal(ingestReal.body.strippedPiiFields, 3)

    // Inject AUTOMATED_TEST_RUN events on another install -> must NEVER pollute REAL_HUMAN_SESSION summary!
    const testHash = crypto.createHash('sha256').update('ci_bot_install').digest('hex')
    await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/analytics/events', {
      body: {
        consentGranted: true,
        installHash: testHash,
        dataOrigin: 'AUTOMATED_TEST_RUN',
        events: [{ eventName: 'real_iap_completed', utcDay: 20700, payload: { sku: 'gems_chest_5500' } }],
      },
    })

    const summary = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/analytics/summary?origin=REAL_HUMAN_SESSION')
    assert.equal(summary.status, 200)
    assert.equal(summary.body.uniqueInstalls, 1)
    assert.equal(summary.body.retention.d1Percent, 100)
    assert.equal(summary.body.retention.d7Percent, 100)
    assert.equal(summary.body.retention.d30Percent, 0)
    assert.equal(summary.body.tutorial.completionRatePercent, 100)
    assert.equal(summary.body.matchDurationAvgSec, 185)
    assert.equal(summary.body.heroUsage.capi_pyro, 1)
    assert.equal(summary.body.storeProductViews.pass_noads_299, 1)
    assert.equal(summary.body.completedRealIapCount, 1)
    assert.equal(summary.body.performance.avgFps, 58.5)
    assert.equal(summary.body.stageFunnel[0].abandoned, 1)
  } finally {
    await srv.close()
  }
})

test('P6 Security Penetration Suite: auth bypass, token revocation, negative resources, oversized body 413, prototype pollution, security headers & rate limiting 429', async () => {
  const srv = createNovvinCapyServer({ rateLimitMax: 20, rateLimitWindowMs: 60_000 })
  const { baseUrl } = await srv.listen()

  try {
    const sess = srv.seedUserAndSession('usr_sec', 'SecUser', 'cb_ffff111122223333')

    // 1. Missing & forged bearer tokens -> 401
    assert.equal((await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/cloud-save')).status, 401)
    assert.equal((await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/cloud-save', { token: 'social_jwt_not_cba' })).status, 401)

    // 2. Security headers present on every response
    const health = await jsonReq(baseUrl, 'GET', '/health')
    assert.equal(health.headers.get('x-content-type-options'), 'nosniff')
    assert.equal(health.headers.get('x-frame-options'), 'DENY')
    assert.equal(health.headers.get('cache-control'), 'no-store')

    // 3. Negative resources rejected (400)
    const negSave = JSON.stringify({ playerId: 'cb_ffff111122223333', gold: -500, gems: 10, chapter: 1 })
    const negRes = await jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
      token: sess.accessToken,
      body: {
        schemaVersion: 'capy-cloud-v1',
        playerId: 'cb_ffff111122223333',
        expectedRevision: 0,
        hmacIntegrityTag: 'a'.repeat(64),
        signedSaveJson: negSave,
      },
    })
    assert.equal(negRes.status, 400)
    assert.equal(negRes.body.error, 'INVALID_NEGATIVE_RESOURCES')

    // 4. Prototype pollution payload safely stripped without crashing or polluting Object.prototype
    await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/analytics/events', {
      body: '{"consentGranted":true,"installHash":"0123456789abcdef0123456789abcdef","dataOrigin":"AUTOMATED_TEST_RUN","__proto__":{"polluted":true},"events":[{"eventName":"session_start","utcDay":20700,"payload":{"__proto__":{"x":1}}}]}',
    })
    assert.equal(({}).polluted, undefined)

    // 5. Oversized payload > 300KB -> 413 PAYLOAD_TOO_LARGE
    const hugeRes = await jsonReq(baseUrl, 'PUT', '/v1/games/capy-battle/cloud-save', {
      token: sess.accessToken,
      body: JSON.stringify({ filler: 'A'.repeat(320 * 1024) }),
    })
    assert.equal(hugeRes.status, 413)

    // 6. Logout revokes session -> subsequent access token rejected 401
    const logoutRes = await jsonReq(baseUrl, 'POST', '/v1/games/capy-battle/session/logout', {
      body: { refreshToken: sess.refreshToken },
    })
    assert.equal(logoutRes.status, 204)
    const afterLogout = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/cloud-save', { token: sess.accessToken })
    assert.equal(afterLogout.status, 401)

    // 7. Rate limiter triggers 429 on rapid burst
    let saw429 = false
    for (let i = 0; i < 25; i++) {
      const r = await jsonReq(baseUrl, 'GET', '/v1/games/capy-battle/time')
      if (r.status === 429) { saw429 = true; break }
    }
    assert.equal(saw429, true, 'Rate limiter must enforce 429 on excessive burst')
  } finally {
    await srv.close()
  }
})
