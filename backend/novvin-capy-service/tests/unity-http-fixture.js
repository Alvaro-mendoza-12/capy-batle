'use strict'

// Runs the existing Unity client tests against an isolated in-memory instance.
// Google is simulated. No external accounts, credentials or servers are used.
const { spawn } = require('node:child_process')
const { once } = require('node:events')
const path = require('node:path')
const { createNovvinCapyServer } = require('../src/server')

async function run() {
  const [, , editor, reportDir] = process.argv
  if (!editor || !reportDir) throw new Error('Expected Unity executable and existing report directory')
  // Same 32 hexadecimal digits as CapyPlayerIdentity.NewPlayerId().
  const playerId = 'cb_0123456789abcdef0123456789abcdef'
  const prefix = 'jwe_unity_live_token_'
  const server = createNovvinCapyServer({
    env: {},
    verifyGooglePlayPurchase: async ({ sku, purchaseToken }) =>
      sku === 'gems_handful_099' && purchaseToken === 'tok_unity_valid_first_001'
        ? { ok: true, orderId: 'GPA.OK.1', acknowledged: false }
        : { ok: false, status: 422, error: 'PLAY_RECEIPT_INVALID' },
    decodePlayIntegrityToken: async ({ packageName, integrityToken }) => {
      if (!integrityToken.startsWith(prefix)) return { ok: false }
      return {
        ok: true,
        tokenPayloadExternal: {
          requestDetails: { requestPackageName: packageName, nonce: integrityToken.slice(prefix.length), timestampMillis: Date.now() },
          appIntegrity: { appRecognitionVerdict: 'PLAY_RECOGNIZED' },
          deviceIntegrity: { deviceRecognitionVerdict: ['MEETS_DEVICE_INTEGRITY'] },
          accountDetails: { appLicensingVerdict: 'LICENSED' },
        },
      }
    },
  })
  server.server.prependListener('request', (req, res) => {
    const end = res.end
    res.end = function (body, ...rest) {
      let reason = ''
      if (res.statusCode >= 400) {
        try { reason = JSON.parse(String(body)).error || '' } catch {}
      }
      console.log(req.method, req.url.split('?')[0], res.statusCode, reason)
      return end.call(this, body, ...rest)
    }
  })
  const { baseUrl } = await server.listen(0, '127.0.0.1')
  try {
    const session = server.seedUserAndSession('unity-test', 'Piloto', playerId)
    const child = spawn(editor, [
      '-batchmode', '-projectPath', path.resolve(__dirname, '../../../unity_project'),
      '-buildTarget', 'StandaloneWindows64', '-logFile', path.resolve(reportDir, 'unity-http.log'),
      '-runTests', '-testPlatform', 'EditMode', '-testResults', path.resolve(reportDir, 'unity-http.xml'),
    ], {
      windowsHide: true,
      stdio: 'ignore',
      env: {
        ...process.env,
        CAPY_LIVE_BACKEND_URL: baseUrl,
        CAPY_LIVE_BACKEND_TOKEN: session.accessToken,
        CAPY_LIVE_BACKEND_PLAYER_ID: playerId,
      },
    })
    const [code] = await once(child, 'exit')
    process.exitCode = code ?? 1
  } finally {
    await server.close()
  }
}

run().catch(error => { console.error(error.message); process.exitCode = 1 })
