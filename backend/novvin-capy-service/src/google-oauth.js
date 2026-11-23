'use strict'

const crypto = require('node:crypto')
const fs = require('node:fs')

const tokenCache = new Map()

function loadGoogleServiceAccount(env = process.env) {
  const inline = String(env.GOOGLE_PLAY_SERVICE_ACCOUNT_JSON || '').trim()
  if (inline) {
    try {
      const parsed = JSON.parse(inline)
      if (parsed && parsed.client_email && parsed.private_key) return parsed
    } catch {
      return null
    }
  }
  const filePath = String(env.GOOGLE_PLAY_SERVICE_ACCOUNT_FILE || '').trim()
  if (filePath && fs.existsSync(filePath)) {
    try {
      const parsed = JSON.parse(fs.readFileSync(filePath, 'utf8'))
      if (parsed && parsed.client_email && parsed.private_key) return parsed
    } catch {
      return null
    }
  }
  return null
}

async function getGoogleAccessToken(scope, { env = process.env, fetchImpl = fetch } = {}) {
  const sa = loadGoogleServiceAccount(env)
  if (!sa) return null

  const cacheKey = `${sa.client_email}|${scope}`
  const cached = tokenCache.get(cacheKey)
  if (cached && cached.expiresAtMs > Date.now() + 60_000) {
    return cached.token
  }

  const nowSec = Math.floor(Date.now() / 1000)
  const tokenUri = sa.token_uri || 'https://oauth2.googleapis.com/token'
  const header = Buffer.from(JSON.stringify({ alg: 'RS256', typ: 'JWT' })).toString('base64url')
  const claim = Buffer.from(JSON.stringify({
    iss: sa.client_email,
    scope,
    aud: tokenUri,
    iat: nowSec,
    exp: nowSec + 3600,
  })).toString('base64url')

  const signer = crypto.createSign('RSA-SHA256')
  signer.update(`${header}.${claim}`)
  signer.end()
  const sig = signer.sign(sa.private_key).toString('base64url')
  const assertion = `${header}.${claim}.${sig}`

  const res = await fetchImpl(tokenUri, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body: new URLSearchParams({
      grant_type: 'urn:ietf:params:oauth:grant-type:jwt-bearer',
      assertion,
    }),
    signal: AbortSignal.timeout(10_000),
  })
  const data = await res.json().catch(() => ({}))
  if (!res.ok || !data.access_token) {
    throw new Error('GOOGLE_OAUTH_TOKEN_FAILED')
  }

  tokenCache.set(cacheKey, {
    token: data.access_token,
    expiresAtMs: Date.now() + Math.max(300, Number(data.expires_in || 3600)) * 1000,
  })
  return data.access_token
}

function clearTokenCache() {
  tokenCache.clear()
}

module.exports = {
  loadGoogleServiceAccount,
  getGoogleAccessToken,
  clearTokenCache,
}
