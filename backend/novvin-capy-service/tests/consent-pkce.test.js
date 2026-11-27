const test = require('node:test')
const assert = require('node:assert/strict')
const { createHash, randomBytes, randomUUID } = require('node:crypto')
const { createRequire } = require('node:module')
const { once } = require('node:events')
const fs = require('node:fs/promises')
const os = require('node:os')
const path = require('node:path')

test('Web consent, existing NOVVIN session and one-time Android PKCE', { timeout: 30_000 }, async t => {
  const { readRequest, callbackFor, consentController } = await import('../web/consent.mjs')
  const url = new URL(process.env.CAPY_TEST_PG_URL)
  assert.equal(url.hostname, '127.0.0.1')
  assert.equal(url.pathname, '/capy_checkout_qa')
  const api = path.resolve(process.env.CAPY_TEST_NOVVIN_API)
  const dependencies = createRequire(path.join(api, 'package.json'))
  const { Pool } = dependencies('pg')
  const express = dependencies('express')
  const dir = await fs.mkdtemp(path.join(os.tmpdir(), 'capy-consent-test-'))
  const files = ['sso', 'purchases', 'google-oauth', 'game-sessions', 'integrity', 'cloud-save', 'analytics']
  t.after(async () => {
    for (const name of files) await fs.rm(path.join(dir, 'capy-battle-' + name + '.js'), { force: true })
    await fs.rmdir(dir)
  })
  for (const name of files) {
    const file = 'capy-battle-' + name + '.js'
    const root = ['sso', 'purchases'].includes(name) ? path.join(__dirname, '../postgresql') : path.join(api, 'src')
    await fs.copyFile(path.join(root, file), path.join(dir, file))
  }
  const routes = require(path.join(dir, 'capy-battle-sso.js'))
  const db = new Pool({ connectionString: url.href })
  const schema = 'consent_test_' + randomUUID().replaceAll('-', '')
  let scope, server, created = false
  t.after(async () => {
    if (server) await new Promise(resolve => server.close(resolve))
    if (scope) await scope.end()
    try { if (created) await db.query('DROP SCHEMA ' + schema + ' CASCADE') }
    finally { await db.end() }
  })
  await db.query('CREATE SCHEMA ' + schema)
  created = true
  scope = new Pool({ connectionString: url.href, options: '-c search_path=' + schema })
  await routes.ensureCapyBattleSsoTables(scope)
  const app = express()
  app.use(express.json())
  const id = 'synthetic-consent-player'
  routes.registerCapyBattleSsoRoutes(app, {
    pool: scope, publicWebOrigin: 'https://novvinapp.com', loadUserById: async uid => uid === id ? {id, displayName: 'QA'} : null,
    authRequired(req, res, next) {
      if (req.get('authorization') !== 'Bearer isolated-web-session') return res.sendStatus(401)
      req.auth = { sub: id }; next()
    }
  })
  server = app.listen(0, '127.0.0.1')
  await once(server, 'listening')
  const host = 'http://127.0.0.1:' + server.address().port
  async function postApi(endpoint, data, token) {
    const response = await fetch(host + '/v1/auth/app-sso/' + endpoint, { method: 'POST',
      headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) },
      body: JSON.stringify(data) })
    const text = await response.text()
    return { status: response.status, data: text.startsWith('{') ? JSON.parse(text) : {} }
  }
  const random = () => randomBytes(32).toString('base64url')
  const redirectUri = 'capybattle://auth/callback'
  async function begin() {
    const state = random(), nonce = random(), verifier = random()
    const result = await postApi('authorize', {clientId: 'capy-battle', redirectUri, state, nonce,
      codeChallenge: createHash('sha256').update(verifier).digest('base64url'), codeChallengeMethod: 'S256' })
    assert.equal(result.status, 200)
    const web = new URL(result.data.webAuthorizeUrl)
    const requestId = readRequest(web.search)
    assert.equal(web.origin, 'https://conectate.tail9b267c.ts.net')
    assert.equal(web.pathname, '/app/capy-battle/authorize')
    assert.equal(result.data.requestId, requestId)
    return { state, nonce, verifier, requestId }
  }
  const request = rid => fetch(host + '/v1/auth/app-sso/status/' + rid).then(response => response.json())
  const realSession = { user: { id, displayName: 'QA' }, accessToken: 'isolated-web-session' }
  const decide = async (rid, allow, token) => (await postApi(allow ? 'approve' : 'reject', {requestId: rid}, token)).data

  await t.test('login opens standard session and user approves before Android receives the code', async () => {
    const flow = await begin()
    let active = null
    const controller = consentController({request, decide, session: async () => active})
    assert.equal(await controller.load(flow.requestId), null)
    assert.equal((await postApi('approve', {requestId: flow.requestId})).status, 401)
    active = realSession
    assert.equal(await controller.load(flow.requestId), 'QA')
    const callback = new URL(await controller.submit(true))
    assert.equal(callback.protocol, 'capybattle:')
    assert.equal(callback.searchParams.get('state'), flow.state)
    const dto = {clientId: 'capy-battle', redirectUri, code: callback.searchParams.get('code'), codeVerifier: flow.verifier}
    assert.equal((await postApi('token', {...dto, codeVerifier: random()})).status, 401)
    const exchange = await postApi('token', dto)
    assert.equal(exchange.status, 200)
    assert.ok(exchange.data.accessToken.startsWith('cba_'))
    assert.equal(exchange.data.nonce, flow.nonce)
    assert.equal((await postApi('token', dto)).status, 409)
    assert.equal(await controller.submit(true), null)
  })
  await t.test('switching account requires fresh consent and rejection returns original state', async () => {
    const flow = await begin()
    let active = realSession, count = 0
    const controller = consentController({request, session: async () => active, decide: (...args) => { count++; return decide(...args) }})
    await controller.load(flow.requestId)
    active = { ...realSession, user: {id:'different'} }
    await assert.rejects(controller.submit(true), /sesión cambió/)
    assert.equal(count, 0)
    active = realSession
    await controller.load(flow.requestId)
    const callback = new URL(await controller.submit(false))
    assert.equal(callback.searchParams.get('error'), 'access_denied')
    assert.equal(callback.searchParams.get('state'), flow.state)
  })
  await t.test('an arbitrary web callback, mismatched state or nested return are rejected', () => {
    const rid = 'sso_' + 'q'.repeat(24), state = 's'.repeat(32)
    const data = { requestId: rid, status: 'approved', callbackUrl:'https://example.invalid/?code=' + 'a'.repeat(32) + '&state=' + state }
    assert.equal(callbackFor(data, {requestId:rid, state}, true), null)
    data.callbackUrl = 'capybattle://auth/callback?code=' + 'a'.repeat(32) + '&state=wrong'
    assert.equal(callbackFor(data, {requestId:rid, state}, true), null)
    assert.equal(readRequest('?client=capy-battle&requestId=' + rid + '&next=https://example.invalid'), null)
  })
})
