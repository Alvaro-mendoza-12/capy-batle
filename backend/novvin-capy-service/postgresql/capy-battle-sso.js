const crypto = require('crypto')
const { avatarRoute, storedAvatarPath, gameAvatarUrl, gamePresentationScopes, readGamePortrait } = require('./capy-battle-avatar')
const { createCapyGameSessions, ensureCapyGameSessionTable } = require('./capy-battle-game-sessions')
const { ensureCapyBattlePurchaseTable, registerCapyBattlePurchaseRoutes } = require('./capy-battle-purchases')
const { ensureCapyBattleIntegrityTables, registerCapyBattleIntegrityRoutes } = require('./capy-battle-integrity')
const { ensureCapyBattleCloudSaveTables, registerCapyBattleCloudSaveRoutes } = require('./capy-battle-cloud-save')
const { ensureCapyBattleAnalyticsTables, registerCapyBattleAnalyticsRoutes } = require('./capy-battle-analytics')

const ALLOWED_CLIENTS = new Map([
  ['capy-battle', {
    scopes: new Set(['profile:read', 'avatar:read', 'game:capy_battle']),
    defaultScopes: ['profile:read', 'avatar:read', 'game:capy_battle'],
  }],
])

const SSO_TTL_SECONDS = 5 * 60
const PLAYER_ID_PATTERN = /^cb_[a-f0-9]{16,64}$/i
const BASE64URL_PATTERN = /^[A-Za-z0-9_-]{43,128}$/

function sha256Hex(value) {
  return crypto.createHash('sha256').update(String(value || ''), 'utf8').digest('hex')
}

function pkceS256Challenge(codeVerifier) {
  return crypto.createHash('sha256').update(String(codeVerifier || ''), 'utf8').digest('base64url')
}

function timingSafeEqualString(a, b) {
  const left = Buffer.from(String(a || ''), 'utf8')
  const right = Buffer.from(String(b || ''), 'utf8')
  if (left.length !== right.length || left.length === 0) return false
  return crypto.timingSafeEqual(left, right)
}

function isAllowedRedirectUri(clientId, redirectUri) {
  const raw = String(redirectUri || '').trim()
  if (!raw || raw.length > 512) return false
  if (clientId !== 'capy-battle') return false
  if (raw === 'capybattle://auth/callback') return true
  try {
    const parsed = new URL(raw)
    if (
      parsed.protocol === 'http:' &&
      parsed.hostname === '127.0.0.1' &&
      parsed.port &&
      Number(parsed.port) >= 1024 &&
      Number(parsed.port) <= 65535 &&
      parsed.pathname === '/capybattle/callback' &&
      !parsed.username && !parsed.password &&
      !parsed.search &&
      !parsed.hash
    ) {
      return true
    }
  } catch {
    return false
  }
  return false
}

function normalizeScopes(clientId, requestedScopes) {
  const client = ALLOWED_CLIENTS.get(clientId)
  if (!client) return null
  if (!Array.isArray(requestedScopes) || requestedScopes.length === 0) {
    return [...client.defaultScopes]
  }
  const clean = []
  for (const item of requestedScopes) {
    const scope = String(item || '').trim()
    if (!client.scopes.has(scope)) return null
    if (!clean.includes(scope)) clean.push(scope)
  }
  return clean.length > 0 ? clean : [...client.defaultScopes]
}

function sanitizeGameUser(user, scopes) {
  return {
    novvinAccountId: String(user.id || ''),
    displayName: scopes.includes('profile:read') ? String(user.displayName || user.username || 'Guardián') : null,
    avatarUrl: scopes.includes('avatar:read') ? gameAvatarUrl(user.avatarUrl) : null,
  }
}

function summarizeSnapshot(playerId, snapshot, updatedAt) {
  const safe = snapshot && typeof snapshot === 'object' ? snapshot : {}
  return {
    playerId: String(playerId || ''),
    displayName: String(safe.displayName || ''),
    guardianLevel: Math.max(1, Math.trunc(Number(safe.guardianLevel || 1) || 1)),
    chapter: Math.max(1, Math.trunc(Number(safe.chapter || 1) || 1)),
    gold: Math.max(0, Math.trunc(Number(safe.gold || 0) || 0)),
    gems: Math.max(0, Math.trunc(Number(safe.gems || 0) || 0)),
    unlockedUnits: Math.max(0, Math.trunc(Number(safe.unlockedUnits || 0) || 0)),
    stars: Math.max(0, Math.trunc(Number(safe.stars || 0) || 0)),
    updatedAt: updatedAt || null,
  }
}

async function ensureCapyBattleSsoTables(client) {
  await ensureCapyGameSessionTable(client)
  await ensureCapyBattlePurchaseTable(client)
  await ensureCapyBattleIntegrityTables(client)
  await ensureCapyBattleCloudSaveTables(client)
  await ensureCapyBattleAnalyticsTables(client)
  await client.query(`
    CREATE TABLE IF NOT EXISTS capy_battle_sso_requests (
      id TEXT PRIMARY KEY,
      client_id TEXT NOT NULL,
      redirect_uri TEXT NOT NULL,
      code_challenge TEXT NOT NULL,
      code_challenge_method TEXT NOT NULL DEFAULT 'S256',
      state TEXT NOT NULL,
      nonce TEXT NOT NULL,
      scopes TEXT NOT NULL,
      status TEXT NOT NULL DEFAULT 'pending',
      code_hash TEXT,
      approved_by_user_id TEXT,
      approved_at TIMESTAMPTZ,
      rejected_at TIMESTAMPTZ,
      consumed_at TIMESTAMPTZ,
      expires_at TIMESTAMPTZ NOT NULL,
      created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
      updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
    );
  `)
  await client.query(`
    CREATE INDEX IF NOT EXISTS idx_capy_sso_code_hash
      ON capy_battle_sso_requests (code_hash)
      WHERE code_hash IS NOT NULL;
  `)
  await client.query(`
    CREATE TABLE IF NOT EXISTS capy_battle_player_links (
      novvin_user_id TEXT PRIMARY KEY,
      player_id TEXT NOT NULL UNIQUE,
      display_name TEXT NOT NULL DEFAULT '',
      avatar_source TEXT NOT NULL DEFAULT 'novvin',
      selected_avatar_id TEXT NOT NULL DEFAULT 'capi_archer',
      snapshot_json JSONB NOT NULL DEFAULT '{}'::jsonb,
      revision INTEGER NOT NULL DEFAULT 1,
      linked_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
      updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
    );
  `)
  await client.query(`
    CREATE TABLE IF NOT EXISTS capy_battle_profile_archives (
      id BIGSERIAL PRIMARY KEY,
      novvin_user_id TEXT NOT NULL,
      player_id TEXT NOT NULL,
      reason TEXT NOT NULL,
      snapshot_json JSONB NOT NULL DEFAULT '{}'::jsonb,
      archived_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
    );
  `)
}

function registerCapyBattleSsoRoutes(app, deps) {
  const {
    pool,
    authRequired,
    loadUserById,
    canUseGameAccount = async id => Boolean(await loadUserById(id)),
    recordAudit = async () => {},
    publicWebOrigin = 'https://novvinapp.com',
    verifyGooglePlayPurchase,
    fetchVoidedGooglePlayPurchases,
    decodePlayIntegrityToken,
    strictEntitlements,
    authorizeAnalyticsSummary,
  } = deps

  const gameSessions = createCapyGameSessions(pool, canUseGameAccount)
  app.post('/v1/games/capy-battle/session/refresh', gameSessions.refresh)
  app.post('/v1/games/capy-battle/session/logout', gameSessions.logout)
  registerCapyBattlePurchaseRoutes(app, {
    pool,
    requireGameSession: gameSessions.requireGameSession,
    recordAudit,
    ...(verifyGooglePlayPurchase ? { verifyGooglePlayPurchase } : {}),
    ...(fetchVoidedGooglePlayPurchases ? { fetchVoidedGooglePlayPurchases } : {}),
  })
  registerCapyBattleIntegrityRoutes(app, {
    pool,
    requireGameSession: gameSessions.requireGameSession,
    recordAudit,
    ...(decodePlayIntegrityToken ? { decodePlayIntegrityToken } : {}),
  })
  registerCapyBattleCloudSaveRoutes(app, {
    pool,
    requireGameSession: gameSessions.requireGameSession,
    ...(typeof strictEntitlements === 'boolean' ? { strictEntitlements } : {}),
  })
  registerCapyBattleAnalyticsRoutes(app, {
    pool,
    ...(authorizeAnalyticsSummary ? { authorizeAnalyticsSummary } : {}),
  })

  // 1. Create PKCE S256 authorization request
  app.post('/v1/auth/app-sso/authorize', async (req, res, next) => {
    try {
      const clientId = String(req.body?.clientId || '').trim()
      const redirectUri = String(req.body?.redirectUri || '').trim()
      const codeChallenge = String(req.body?.codeChallenge || '').trim()
      const codeChallengeMethod = String(req.body?.codeChallengeMethod || 'S256').trim()
      const state = String(req.body?.state || '').trim()
      const nonce = String(req.body?.nonce || '').trim()

      if (!ALLOWED_CLIENTS.has(clientId)) {
        return res.status(400).json({ error: 'INVALID_CLIENT_ID' })
      }
      if (!isAllowedRedirectUri(clientId, redirectUri)) {
        return res.status(400).json({ error: 'INVALID_REDIRECT_URI' })
      }
      if (codeChallengeMethod !== 'S256' || !BASE64URL_PATTERN.test(codeChallenge)) {
        return res.status(400).json({ error: 'PKCE_S256_REQUIRED' })
      }
      if (state.length < 16 || state.length > 128) {
        return res.status(400).json({ error: 'INVALID_STATE' })
      }
      if (nonce.length < 16 || nonce.length > 128) {
        return res.status(400).json({ error: 'INVALID_NONCE' })
      }
      const scopes = normalizeScopes(clientId, req.body?.scopes)
      if (!scopes) {
        return res.status(400).json({ error: 'INVALID_SCOPES' })
      }

      const requestId = `sso_${crypto.randomBytes(18).toString('base64url')}`
      const expiresAt = new Date(Date.now() + SSO_TTL_SECONDS * 1000)

      await pool.query(
        `INSERT INTO capy_battle_sso_requests (
            id, client_id, redirect_uri, code_challenge, code_challenge_method,
            state, nonce, scopes, status, expires_at
         )
         VALUES ($1, $2, $3, $4, 'S256', $5, $6, $7, 'pending', $8)`,
        [requestId, clientId, redirectUri, codeChallenge, state, nonce, scopes.join(' '), expiresAt.toISOString()],
      )

      const appDeepLink = `conectate://app-sso?requestId=${encodeURIComponent(requestId)}&client=${encodeURIComponent(clientId)}`
      // The branded homepage forwards only its root. The actual NOVVIN browser session and player consent live here.
      const configuredWebOrigin = String(publicWebOrigin).replace(/\/$/, '')
      const consentOrigin = ['https://novvinapp.com', 'https://www.novvinapp.com'].includes(configuredWebOrigin)
        ? 'https://conectate.tail9b267c.ts.net' : configuredWebOrigin
      const webAuthorizeUrl = `${consentOrigin}/app/capy-battle/authorize?requestId=${encodeURIComponent(requestId)}&client=${encodeURIComponent(clientId)}`
      await recordAudit('auth_app_sso_requested', null, { requestId, clientId, scopes })

      return res.status(200).json({
        requestId,
        clientId,
        status: 'pending',
        scopes,
        expiresAt: expiresAt.toISOString(),
        appDeepLink,
        webAuthorizeUrl,
      })
    } catch (error) {
      return next(error)
    }
  })

  // 2. Check SSO status (does NOT expose authorization code to unauthenticated callers)
  app.get('/v1/auth/app-sso/status/:requestId', async (req, res, next) => {
    try {
      const requestId = String(req.params?.requestId || '').trim()
      if (!requestId) return res.status(400).json({ error: 'REQUEST_ID_REQUIRED' })
      const { rows } = await pool.query(
        `SELECT id, client_id, status, state, scopes, expires_at, approved_at, rejected_at, consumed_at
         FROM capy_battle_sso_requests WHERE id = $1 LIMIT 1`,
        [requestId],
      )
      const row = rows[0]
      if (!row) return res.status(404).json({ error: 'SSO_REQUEST_NOT_FOUND' })

      const expired = row.status === 'pending' && new Date(row.expires_at).getTime() <= Date.now()
      return res.json({
        requestId: row.id,
        clientId: row.client_id,
        status: expired ? 'expired' : row.status,
        state: row.state,
        scopes: String(row.scopes || '').split(' ').filter(Boolean),
        expiresAt: row.expires_at,
        approvedAt: row.approved_at || null,
        rejectedAt: row.rejected_at || null,
        consumedAt: row.consumed_at || null,
      })
    } catch (error) {
      return next(error)
    }
  })

  // 3. Approve SSO request by authenticated NOVVIN user (Android app or Web)
  app.post('/v1/auth/app-sso/approve', authRequired, async (req, res, next) => {
    try {
      const requestId = String(req.body?.requestId || '').trim()
      if (!requestId) return res.status(400).json({ error: 'REQUEST_ID_REQUIRED' })

      const code = crypto.randomBytes(32).toString('base64url')
      const codeHash = sha256Hex(code)

      const { rows } = await pool.query(
        `UPDATE capy_battle_sso_requests
         SET status = 'approved',
             code_hash = $2,
             approved_by_user_id = $3,
             approved_at = NOW(),
             updated_at = NOW()
         WHERE id = $1
           AND status = 'pending'
           AND expires_at > NOW()
         RETURNING id, client_id, redirect_uri, state, scopes, expires_at`,
        [requestId, codeHash, req.auth.sub],
      )
      const row = rows[0]
      if (!row) {
        return res.status(409).json({ error: 'SSO_REQUEST_NOT_PENDING_OR_EXPIRED' })
      }

      const separator = row.redirect_uri.includes('?') ? '&' : '?'
      const callbackUrl = `${row.redirect_uri}${separator}code=${encodeURIComponent(code)}&state=${encodeURIComponent(row.state)}`
      await recordAudit('auth_app_sso_approved', req.auth.sub, { requestId: row.id, clientId: row.client_id })

      return res.json({
        requestId: row.id,
        status: 'approved',
        code,
        state: row.state,
        callbackUrl,
        expiresAt: row.expires_at,
      })
    } catch (error) {
      return next(error)
    }
  })

  // 4. Reject / cancel SSO request explicitly
  app.post('/v1/auth/app-sso/reject', authRequired, async (req, res, next) => {
    try {
      const requestId = String(req.body?.requestId || '').trim()
      if (!requestId) return res.status(400).json({ error: 'REQUEST_ID_REQUIRED' })
      const { rows } = await pool.query(
        `UPDATE capy_battle_sso_requests
         SET status = 'rejected',
             approved_by_user_id = $2,
             rejected_at = NOW(),
             updated_at = NOW()
         WHERE id = $1 AND status = 'pending'
         RETURNING id, redirect_uri, state`,
        [requestId, req.auth.sub],
      )
      const row = rows[0]
      if (!row) return res.status(409).json({ error: 'SSO_REQUEST_NOT_PENDING' })

      const separator = row.redirect_uri.includes('?') ? '&' : '?'
      const callbackUrl = `${row.redirect_uri}${separator}error=access_denied&state=${encodeURIComponent(row.state)}`
      await recordAudit('auth_app_sso_rejected', req.auth.sub, { requestId: row.id })

      return res.json({ requestId: row.id, status: 'rejected', state: row.state, callbackUrl })
    } catch (error) {
      return next(error)
    }
  })

  // 5. Exchange one-time authorization code + PKCE code_verifier for real NOVVIN tokens
  app.post('/v1/auth/app-sso/token', async (req, res, next) => {
    try {
      const clientId = String(req.body?.clientId || '').trim()
      const redirectUri = String(req.body?.redirectUri || '').trim()
      const code = String(req.body?.code || '').trim()
      const codeVerifier = String(req.body?.codeVerifier || '').trim()

      if (!ALLOWED_CLIENTS.has(clientId)) return res.status(400).json({ error: 'INVALID_CLIENT_ID' })
      if (!code || code.length < 24 || code.length > 256) return res.status(400).json({ error: 'INVALID_AUTH_CODE' })
      if (!BASE64URL_PATTERN.test(codeVerifier)) return res.status(400).json({ error: 'INVALID_CODE_VERIFIER' })

      const codeHash = sha256Hex(code)
      const { rows } = await pool.query(
        `SELECT * FROM capy_battle_sso_requests WHERE code_hash = $1 LIMIT 1`,
        [codeHash],
      )
      const row = rows[0]
      if (!row) return res.status(401).json({ error: 'INVALID_AUTH_CODE' })
      if (row.client_id !== clientId || row.redirect_uri !== redirectUri) {
        return res.status(401).json({ error: 'SSO_CLIENT_OR_REDIRECT_MISMATCH' })
      }
      if (row.status === 'consumed' || row.consumed_at) {
        return res.status(409).json({ error: 'AUTH_CODE_ALREADY_USED' })
      }
      if (row.status !== 'approved' || !row.approved_by_user_id) {
        return res.status(401).json({ error: 'AUTH_CODE_NOT_APPROVED' })
      }
      if (new Date(row.expires_at).getTime() <= Date.now()) {
        return res.status(410).json({ error: 'AUTH_CODE_EXPIRED' })
      }

      const computedChallenge = pkceS256Challenge(codeVerifier)
      if (!timingSafeEqualString(computedChallenge, row.code_challenge)) {
        return res.status(401).json({ error: 'PKCE_VERIFICATION_FAILED' })
      }

      const consumed = await pool.query(
        `UPDATE capy_battle_sso_requests
         SET status = 'consumed',
             consumed_at = NOW(),
             updated_at = NOW()
         WHERE id = $1
           AND status = 'approved'
           AND consumed_at IS NULL
         RETURNING id`,
        [row.id],
      )
      if (!consumed.rows[0]) {
        return res.status(409).json({ error: 'AUTH_CODE_ALREADY_USED' })
      }

      const user = await loadUserById(row.approved_by_user_id)
      if (!user) return res.status(404).json({ error: 'USER_NOT_FOUND' })

      if (!await canUseGameAccount(user.id)) return res.status(403).json({ error: 'GAME_ACCOUNT_UNAVAILABLE' })
      const scopes = String(row.scopes || '').split(' ').filter(Boolean)
      const session = await gameSessions.issueFor(user.id, row.scopes)
      await recordAudit('auth_app_sso_token_issued', user.id, { requestId: row.id, clientId, scopes })

      return res.json({
        accessToken: session.accessToken,
        refreshToken: session.refreshToken,
        tokenType: session.tokenType || 'Bearer',
        expiresIn: session.expiresIn,
        nonce: row.nonce,
        scopes,
        user: sanitizeGameUser(user, scopes),
      })
    } catch (error) {
      return next(error)
    }
  })

  // 6. Retrieve linked CAPY-BATTLE profile strictly for authenticated NOVVIN user
  app.get(avatarRoute, gameSessions.requireGameSession, async (req, res, next) => {
    try {
      const scopes = await gamePresentationScopes(pool, req)
      if (!scopes.includes('avatar:read')) return res.status(403).end()
      const user = await loadUserById(req.auth.sub)
      const object = storedAvatarPath(user?.avatarUrl)
      if (!object) return res.status(404).end()
      const portrait = await (deps.readGamePortrait || readGamePortrait)(object)
      if (!portrait) return res.status(404).end()
      return res.set('Cache-Control', 'private, no-store').set('X-Content-Type-Options', 'nosniff')
        .vary('Authorization').type('png').send(portrait)
    } catch (error) { return next(error) }
  })
  app.get('/v1/games/capy-battle/profile', gameSessions.requireGameSession, async (req, res, next) => {
    try {
      const { rows } = await pool.query(
        `SELECT * FROM capy_battle_player_links WHERE novvin_user_id = $1 LIMIT 1`,
        [req.auth.sub],
      )
      const row = rows[0]
      const [owner, scopes] = await Promise.all([loadUserById(req.auth.sub), gamePresentationScopes(pool, req)])
      const user = owner ? sanitizeGameUser(owner, scopes) : null
      res.set('Cache-Control', 'private, no-store').vary('Authorization')
      if (!row) {
        return res.json({ linked: false, profile: null, user })
      }
      return res.json({
        linked: true, user,
        profile: {
          playerId: row.player_id,
          novvinAccountId: row.novvin_user_id,
          displayName: row.display_name,
          avatarSource: row.avatar_source,
          selectedAvatarId: row.selected_avatar_id,
          snapshot: row.snapshot_json || {},
          summary: summarizeSnapshot(row.player_id, row.snapshot_json, row.updated_at),
          revision: row.revision,
          linkedAt: row.linked_at,
          updatedAt: row.updated_at,
        },
      })
    } catch (error) {
      return next(error)
    }
  })

  // 7. Link Guest playerId -> NOVVIN account with explicit conflict detection & zero data loss
  app.post('/v1/games/capy-battle/profile/link', gameSessions.requireGameSession, async (req, res, next) => {
    try {
      const playerId = String(req.body?.playerId || '').trim()
      const resolution = String(req.body?.resolution || '').trim().toLowerCase()
      const displayName = String(req.body?.displayName || '').trim().slice(0, 40)
      const avatarSource = String(req.body?.avatarSource || 'novvin').trim() === 'game' ? 'game' : 'novvin'
      const selectedAvatarId = String(req.body?.selectedAvatarId || 'capi_archer').trim().slice(0, 64)
      const localSnapshot = req.body?.snapshot && typeof req.body.snapshot === 'object' ? req.body.snapshot : {}

      if (!PLAYER_ID_PATTERN.test(playerId)) {
        return res.status(400).json({ error: 'INVALID_PLAYER_ID' })
      }
      if (resolution && !['keep_cloud', 'keep_local'].includes(resolution)) {
        return res.status(400).json({ error: 'INVALID_CONFLICT_RESOLUTION' })
      }

      // Guard: prevent hijacking a playerId already linked to a different NOVVIN user
      const ownerCheck = await pool.query(
        `SELECT novvin_user_id FROM capy_battle_player_links WHERE player_id = $1 LIMIT 1`,
        [playerId],
      )
      if (ownerCheck.rows[0] && ownerCheck.rows[0].novvin_user_id !== req.auth.sub) {
        return res.status(403).json({ error: 'PLAYER_ID_OWNED_BY_ANOTHER_ACCOUNT' })
      }

      const existingRes = await pool.query(
        `SELECT * FROM capy_battle_player_links WHERE novvin_user_id = $1 LIMIT 1`,
        [req.auth.sub],
      )
      const existing = existingRes.rows[0]

      if (!existing) {
        const inserted = await pool.query(
          `INSERT INTO capy_battle_player_links (
              novvin_user_id, player_id, display_name, avatar_source, selected_avatar_id, snapshot_json, revision
           )
           VALUES ($1, $2, $3, $4, $5, $6::jsonb, 1)
           RETURNING *`,
          [req.auth.sub, playerId, displayName, avatarSource, selectedAvatarId, JSON.stringify(localSnapshot)],
        )
        const row = inserted.rows[0]
        await recordAudit('capy_battle_profile_linked', req.auth.sub, { playerId })
        return res.json({
          status: 'linked',
          profile: {
            playerId: row.player_id,
            novvinAccountId: row.novvin_user_id,
            displayName: row.display_name,
            avatarSource: row.avatar_source,
            selectedAvatarId: row.selected_avatar_id,
            snapshot: row.snapshot_json || {},
            summary: summarizeSnapshot(row.player_id, row.snapshot_json, row.updated_at),
            revision: row.revision,
            linkedAt: row.linked_at,
            updatedAt: row.updated_at,
          },
        })
      }

      // Idempotent link if same playerId
      if (existing.player_id === playerId) {
        return res.json({
          status: 'already_linked',
          profile: {
            playerId: existing.player_id,
            novvinAccountId: existing.novvin_user_id,
            displayName: existing.display_name,
            avatarSource: existing.avatar_source,
            selectedAvatarId: existing.selected_avatar_id,
            snapshot: existing.snapshot_json || {},
            summary: summarizeSnapshot(existing.player_id, existing.snapshot_json, existing.updated_at),
            revision: existing.revision,
            linkedAt: existing.linked_at,
            updatedAt: existing.updated_at,
          },
        })
      }

      // Different playerId already bound to this NOVVIN account -> explicit conflict policy!
      if (!resolution) {
        return res.status(409).json({
          error: 'PROFILE_LINK_CONFLICT',
          message: 'Esta cuenta NOVVIN ya tiene un perfil de CAPY-BATTLE. Elige qué progreso conservar.',
          cloudSummary: summarizeSnapshot(existing.player_id, existing.snapshot_json, existing.updated_at),
          localSummary: summarizeSnapshot(playerId, localSnapshot, new Date().toISOString()),
        })
      }

      if (resolution === 'keep_cloud') {
        await pool.query(
          `INSERT INTO capy_battle_profile_archives (novvin_user_id, player_id, reason, snapshot_json)
           VALUES ($1, $2, 'conflict_kept_cloud_archived_guest', $3::jsonb)`,
          [req.auth.sub, playerId, JSON.stringify(localSnapshot)],
        )
        await recordAudit('capy_battle_link_conflict_resolved', req.auth.sub, { resolution: 'keep_cloud', kept: existing.player_id, archived: playerId })
        return res.json({
          status: 'resolved_keep_cloud',
          profile: {
            playerId: existing.player_id,
            novvinAccountId: existing.novvin_user_id,
            displayName: existing.display_name,
            avatarSource: existing.avatar_source,
            selectedAvatarId: existing.selected_avatar_id,
            snapshot: existing.snapshot_json || {},
            summary: summarizeSnapshot(existing.player_id, existing.snapshot_json, existing.updated_at),
            revision: existing.revision,
            linkedAt: existing.linked_at,
            updatedAt: existing.updated_at,
          },
        })
      }

      // resolution === 'keep_local': archive previous cloud profile before switching to guest playerId
      await pool.query(
        `INSERT INTO capy_battle_profile_archives (novvin_user_id, player_id, reason, snapshot_json)
         VALUES ($1, $2, 'conflict_kept_local_archived_cloud', $3::jsonb)`,
        [req.auth.sub, existing.player_id, JSON.stringify(existing.snapshot_json || {})],
      )
      const replaced = await pool.query(
        `UPDATE capy_battle_player_links
         SET player_id = $2,
             display_name = $3,
             avatar_source = $4,
             selected_avatar_id = $5,
             snapshot_json = $6::jsonb,
             revision = revision + 1,
             updated_at = NOW()
         WHERE novvin_user_id = $1
         RETURNING *`,
        [req.auth.sub, playerId, displayName || existing.display_name, avatarSource, selectedAvatarId, JSON.stringify(localSnapshot)],
      )
      const row = replaced.rows[0]
      await recordAudit('capy_battle_link_conflict_resolved', req.auth.sub, { resolution: 'keep_local', kept: playerId, archived: existing.player_id })
      return res.json({
        status: 'resolved_keep_local',
        profile: {
          playerId: row.player_id,
          novvinAccountId: row.novvin_user_id,
          displayName: row.display_name,
          avatarSource: row.avatar_source,
          selectedAvatarId: row.selected_avatar_id,
          snapshot: row.snapshot_json || {},
          summary: summarizeSnapshot(row.player_id, row.snapshot_json, row.updated_at),
          revision: row.revision,
          linkedAt: row.linked_at,
          updatedAt: row.updated_at,
        },
      })
    } catch (error) {
      return next(error)
    }
  })

  // 8. Sync CAPY-BATTLE profile strictly for the authenticated owner's linked playerId
  app.put('/v1/games/capy-battle/profile/sync', gameSessions.requireGameSession, async (req, res, next) => {
    try {
      const playerId = String(req.body?.playerId || '').trim()
      const displayName = String(req.body?.displayName || '').trim().slice(0, 40)
      const avatarSource = String(req.body?.avatarSource || 'novvin').trim() === 'game' ? 'game' : 'novvin'
      const selectedAvatarId = String(req.body?.selectedAvatarId || 'capi_archer').trim().slice(0, 64)
      const snapshot = req.body?.snapshot && typeof req.body.snapshot === 'object' ? req.body.snapshot : {}

      if (!PLAYER_ID_PATTERN.test(playerId)) {
        return res.status(400).json({ error: 'INVALID_PLAYER_ID' })
      }
      const { rows } = await pool.query(
        `UPDATE capy_battle_player_links
         SET display_name = $3,
             avatar_source = $4,
             selected_avatar_id = $5,
             snapshot_json = $6::jsonb,
             revision = revision + 1,
             updated_at = NOW()
         WHERE novvin_user_id = $1
           AND player_id = $2
         RETURNING *`,
        [req.auth.sub, playerId, displayName, avatarSource, selectedAvatarId, JSON.stringify(snapshot)],
      )
      if (!rows[0]) {
        return res.status(403).json({ error: 'PLAYER_ID_MISMATCH_OR_NOT_LINKED' })
      }
      const row = rows[0]
      return res.json({
        ok: true,
        revision: row.revision,
        updatedAt: row.updated_at,
      })
    } catch (error) {
      return next(error)
    }
  })
}

module.exports = {
  ensureCapyBattleSsoTables,
  registerCapyBattleSsoRoutes,
  pkceS256Challenge,
  isAllowedRedirectUri,
}
