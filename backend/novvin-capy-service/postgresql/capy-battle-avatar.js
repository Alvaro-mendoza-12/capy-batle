const { createHash } = require('node:crypto')

const avatarRoute = '/v1/games/capy-battle/profile/avatar'
const publicStorage = '/storage/v1/object/public/avatars/'
const productionOrigin = 'https://conectate.tail9b267c.ts.net'
const limit = 2 * 1024 * 1024

function storedAvatarPath(source) {
  if (typeof source !== 'string' || source.length > 4096 || source.includes('\\')) return null
  try {
    const url = new URL(source, productionOrigin)
    if (![productionOrigin, productionOrigin + ':8443', 'https://novvinapp.com'].includes(url.origin) ||
        url.username || url.password || !url.pathname.startsWith(publicStorage)) return null
    const parts = url.pathname.slice(publicStorage.length).split('/').map(decodeURIComponent)
    if (parts.some(part => !part || part === '.' || part === '..' || /[/%\\\u0000-\u001f]/.test(part))) return null
    return publicStorage + parts.map(encodeURIComponent).join('/')
  } catch { return null }
}

function gameAvatarUrl(source) {
  const object = storedAvatarPath(source)
  if (object) return avatarRoute + '?v=' + createHash('sha256').update(object).digest('hex').slice(0, 20)
  try {
    const url = new URL(source)
    if (url.protocol === 'https:' && !url.username && !url.password && !url.port &&
        url.hostname.endsWith('.googleusercontent.com') && !url.search && !url.hash) return url.href
  } catch { /* Missing or obsolete social media reference. */ }
  return null
}

async function gamePresentationScopes(pool, req) {
  const digest = createHash('sha256').update(req.get('authorization').slice(7)).digest('hex')
  const result = await pool.query('SELECT scopes FROM capy_battle_game_sessions WHERE access_hash=$1 AND novvin_user_id=$2 AND access_expires_at>NOW()', [digest, req.auth.sub])
  return String(result.rows[0]?.scopes || '').split(' ').filter(Boolean)
}

async function readGamePortrait(object, { port = process.env.PORT || 3001, fetchImpl = fetch, image } = {}) {
  const objectPath = storedAvatarPath(object)
  if (!objectPath || !/^\d{1,5}$/.test(String(port))) return null
  const local = new URL(objectPath, 'http://127.0.0.1:' + port)
  local.search = new URLSearchParams({ width:'320', quality:'78', poster:'1', animated:'1' }).toString()
  // The normal public storage reader enforces publication and supplies a video poster when needed.
  const response = await fetchImpl(local, { redirect: 'error', signal: AbortSignal.timeout(8000) })
  const type = (response.headers.get('content-type') || '').split(';')[0].trim().toLowerCase()
  if (!response.ok || !['image/jpeg','image/png','image/webp','image/gif'].includes(type) ||
      Number(response.headers.get('content-length')) > limit) {
    await response.body?.cancel()
    return null
  }
  const data = []
  let size = 0
  for await (const part of response.body) {
    size += part.length
    if (size > limit) return null
    data.push(part)
  }
  if (!size) return null
  const decode = image || require('sharp')
  return decode(Buffer.concat(data, size), { animated:false, limitInputPixels:4_194_304, failOn:'error' })
    .timeout({seconds: 4}).rotate().resize(256, 256, { fit:'cover' }).png().toBuffer()
}

module.exports = { avatarRoute, storedAvatarPath, gameAvatarUrl, gamePresentationScopes, readGamePortrait }
