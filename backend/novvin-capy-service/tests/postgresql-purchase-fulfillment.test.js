const test = require('node:test')
const assert = require('node:assert/strict')
const { createHash, randomUUID } = require('node:crypto')
const { createRequire } = require('node:module')
const path = require('node:path')
const fs = require('node:fs/promises')
const os = require('node:os')
const { once } = require('node:events')

const endpoint = '/v1/games/capy-battle/purchases'
const gems = 'gems_handful_099'
const welcome = 'pack_welcome_099'
const noAds = 'pass_noads_299'
const playerId = 'cb_0123456789abcdef'
const secondPlayer = 'cb_fedcba9876543210'
const hash = value => createHash('sha256').update(value).digest('hex')

test('Production PostgreSQL purchase adapter', { timeout: 30_000 }, async t => {
  const database = new URL(process.env.CAPY_TEST_PG_URL)
  assert.equal(database.hostname, '127.0.0.1')
  assert.equal(database.pathname, '/capy_checkout_qa')
  const novvinApi = path.resolve(process.env.CAPY_TEST_NOVVIN_API)
  const deps = createRequire(path.join(novvinApi, 'package.json'))
  const { Pool } = deps('pg')
  const express = deps('express')
  const fixture = await fs.mkdtemp(path.join(os.tmpdir(), 'capy-purchases-'))
  const purchases = 'capy-battle-purchases.js'
  const hostModules = ['capy-battle-google-oauth.js', 'capy-battle-integrity.js']
  t.after(async () => {
    for (const file of [purchases, ...hostModules]) await fs.rm(path.join(fixture, file), { force: true })
    await fs.rmdir(fixture)
  })
  await fs.copyFile(path.resolve(__dirname, '../postgresql', purchases), path.join(fixture, purchases))
  for (const file of hostModules) await fs.copyFile(path.join(novvinApi, 'src', file), path.join(fixture, file))
  const api = require(path.join(fixture, purchases))
  const { ensureCapyBattleIntegrityTables } = require(path.join(fixture, 'capy-battle-integrity.js'))
  const pool = new Pool({ connectionString: database.href })
  const uniqueSchema = 'purchase_test_' + randomUUID().replaceAll('-', '')
  let scoped
  let server
  let createdSchema = false
  t.after(async () => {
    if (server) await new Promise(resolve => server.close(resolve))
    if (scoped) await scoped.end()
    try {
      if (createdSchema) await pool.query('DROP SCHEMA ' + uniqueSchema + ' CASCADE')
    } finally {
      await pool.end()
    }
  })
  await pool.query('CREATE SCHEMA ' + uniqueSchema)
  createdSchema = true
  scoped = new Pool({ connectionString: database.href, options: '-c search_path=' + uniqueSchema })
  await api.ensureCapyBattlePurchaseTable(scoped)
  await ensureCapyBattleIntegrityTables(scoped)
  await scoped.query('CREATE TABLE capy_battle_player_links (novvin_user_id text PRIMARY KEY, player_id text UNIQUE NOT NULL)')
  await scoped.query('INSERT INTO capy_battle_player_links VALUES ($1,$2), ($3,$4)', ['qa-one', playerId, 'qa-two', secondPlayer])

  // Simulate overlapping Android callbacks and their independent Google responses before the database transaction.
  let waitForReceipts = 0
  let waiters = []
  let externalCalls = 0
  async function verifyGooglePlayPurchase({ purchaseToken }) {
    externalCalls++
    if (waitForReceipts) {
      await new Promise(resolve => {
        waiters.push(resolve)
        if (waiters.length === waitForReceipts) {
          waitForReceipts = 0
          for (const waiting of waiters.splice(0)) waiting()
        }
      })
    }
    return { ok: true, accountId: purchaseToken.startsWith('legacy') ? '' : hash('capy-battle:' + playerId), orderId: 'QA.' + purchaseToken }
  }
  const app = express()
  app.use(express.json())
  api.registerCapyBattlePurchaseRoutes(app, {
    pool: scoped,
    requireGameSession(req, res, next) {
      const mockSession = req.get('X-Test-Account')
      if (!['qa-one', 'qa-two'].includes(mockSession)) return res.sendStatus(401)
      req.auth = { sub: mockSession }
      next()
    },
    verifyGooglePlayPurchase,
  })
  server = app.listen(0, '127.0.0.1')
  await once(server, 'listening')
  const url = 'http://127.0.0.1:' + server.address().port + endpoint
  async function verify(purchaseToken, sku = gems, account = 'qa-one', player = playerId) {
    const reply = await fetch(url + '/verify', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-Test-Account': account },
      body: JSON.stringify({ purchaseToken, sku, playerId: player }),
    })
    return { code: reply.status, ...await reply.json() }
  }

  await t.test('one introductory bonus across distinct simultaneous orders, duplicate restore returns its original receipt', async () => {
    waitForReceipts = 3
    const firstToken = 'fixture-purchase-001'
    const secondToken = 'fixture-purchase-002'
    const replies = await Promise.all([verify(firstToken), verify(firstToken), verify(secondToken)])
    assert.ok(replies.every(reply => reply.code === 200 && reply.sku === gems && reply.verifiedByServer === true))
    assert.deepEqual(replies.filter(reply => reply.status === 'granted').map(reply => reply.grantedGems).sort((a, b) => a - b), [60, 120])
    assert.equal(replies.filter(reply => reply.status === 'already_granted').length, 1)
    assert.equal(replies[0].grantedGems, replies[1].grantedGems)
    const before = externalCalls
    const replay = await verify(firstToken)
    assert.equal(replay.grantedGems, replies[0].grantedGems)
    assert.equal(replay.status, 'already_granted')
    assert.equal((await verify(firstToken, welcome)).code, 422)
    assert.equal((await verify(firstToken, gems, 'qa-two', secondPlayer)).code, 403)
    assert.equal(externalCalls, before)
    const differentPlayer = await verify('new-player-binding-check', gems, 'qa-two', secondPlayer)
    assert.equal(differentPlayer.error, 'PLAY_ACCOUNT_MISMATCH')
    assert.equal(differentPlayer.verifiedByServer, false)
  })

  await t.test('legacy verified v42 receipts restore their exact response, one-time pack remains unique', async () => {
    const old = await verify('legacy-v42-welcome-001', welcome)
    assert.equal(old.code, 200)
    const expected = { sku: welcome, grantedGems: 300, grantedGold: 5000, grantedUnitId: 'capi_lightning', noAdsUnlocked: false, isFirstRecharge: false, verifiedByServer: true }
    for (const [key, value] of Object.entries(expected)) assert.equal(old[key], value, key)
    const replay = await verify('legacy-v42-welcome-001', welcome)
    assert.equal(replay.status, 'already_granted')
    for (const [key, value] of Object.entries(expected)) assert.equal(replay[key], value, key)
    assert.equal((await verify('legacy-second-welcome-001', welcome)).code, 409)
    const competing = await Promise.all([verify('legacy-entitlement-purchase-a', noAds), verify('legacy-entitlement-purchase-b', noAds)])
    assert.deepEqual(competing.map(reply => reply.code).sort(), [200, 409])
  })

  await t.test('older permanent benefits and introductory claims survive 205 later orders and refunds', async () => {
    const early = await scoped.query('SELECT purchase_token_hash FROM capy_battle_purchases WHERE sku = $1 AND is_first_recharge', [gems])
    await api.processCapyBattleRtdnNotification(scoped, { packageName: api.PACKAGE_NAME, kind: 'voided_purchase', purchaseTokenHash: early.rows[0].purchase_token_hash })
    const inserted = await scoped.query(
      "INSERT INTO capy_battle_purchases(purchase_token_hash,novvin_user_id,player_id,sku,granted_at) SELECT 'history-'||i,$1,$2,'gems_bag_199',now()+interval '1 minute' FROM generate_series(1,205) AS i",
      ['qa-one', playerId],
    )
    assert.equal(inserted.rowCount, 205)
    const response = await fetch(url, { headers: { 'X-Test-Account': 'qa-one' } })
    assert.equal(response.status, 200)
    const data = await response.json()
    assert.equal(data.purchases.length, 200)
    assert.equal(data.entitlements.welcomePackPurchased, true)
    assert.equal(data.entitlements.noAdsPassPurchased, true)
    assert.ok(data.entitlements.claimedFirstRechargeSkus.includes(gems))
    assert.ok(data.entitlements.revokedSkus.includes(gems))
    const replacement = await verify('qa-refill-after-refund')
    assert.equal(replacement.grantedGems, 60)
  })
})
