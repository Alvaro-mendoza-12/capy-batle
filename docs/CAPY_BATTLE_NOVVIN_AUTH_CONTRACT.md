# Contrato de Integración de Identidad y SSO: CAPY-BATTLE ↔ NOVVIN

**Versión:** `1.0` (`CAPY-BATTLE 2.0.0-beta.1`)  
**Repositorio NOVVIN auditado:** `D:\red social - live-gifts` (commit base `50b4c2a5`, rama `feature/live-gifts` = `origin/main`)  
**Origen público verificado en vivo:** `https://novvinapp.com` (Ubuntu API `conectate-local-fallback`, `HTTP 200 /health`)

---

## 1. Arquitectura de Doble Capa (Cero Simulación)

### Sesión de NOVVIN en su propia aplicación o navegador

Las rutas de cuenta de NOVVIN permanecen en su cliente oficial. Unity no recibe contraseñas ni tokens de una sesión social general.
- `POST /v1/auth/login` (`{ email, password, totpCode?, backupCode?, client: "capy-battle" }`) → emite `{ accessToken, refreshToken, tokenType, expiresIn, user }`.
- `POST /v1/auth/refresh` (`{ refreshToken }`) → renueva JWT `accessToken` verificando no-revocación ni suspensión.
- `GET /v1/auth/me` (`Authorization: Bearer <accessToken>`) → sincroniza identidad autorizada y `avatarUrl` más reciente (solo lectura).
- `POST /v1/auth/logout` (`{ refreshToken }`) → revoca la sesión exacta en `fallback_auth_sessions` incluso tras expirar el JWT.

### Autorización del juego en desarrollo local
Implementado en `D:\red social - live-gifts\infrastructure\local-fallback\api\src\capy-battle-sso.js`, montado en `src/server.js` y validado con pruebas reales PGlite + HTTP en `tests/capy-battle-sso.test.js`:

| Endpoint | Autenticación | Propósito y controles de seguridad |
|---|---|---|
| `POST /v1/auth/app-sso/authorize` | Pública (allowlist estricta) | Valida `clientId = "capy-battle"`, `redirectUri` (`capybattle://auth/callback` o `http://127.0.0.1:<1024-65535>/capybattle/callback`), `codeChallengeMethod = "S256"`, `codeChallenge`, `state`, `nonce` y scopes mínimos (`profile:read`, `avatar:read`, `game:capy_battle`). Devuelve `appDeepLink` (`conectate://app-sso?requestId=...`) y `webAuthorizeUrl`. |
| `GET /v1/auth/app-sso/status/:requestId` | Pública (sin exponer `code`) | Consulta estado (`pending`, `approved`, `rejected`, `consumed`, `expired`). |
| `POST /v1/auth/app-sso/approve` | `Bearer` NOVVIN | Usuario ya autenticado en NOVVIN aprueba la solicitud; genera código aleatorio de 32 bytes (almacenado solo como hash SHA-256, caducidad 5 min) y `callbackUrl` con `code` + `state`. |
| `POST /v1/auth/app-sso/reject` | `Bearer` NOVVIN | Cancela explícitamente la autorización devolviendo `error=access_denied`. |
| `POST /v1/auth/app-sso/token` | Pública + prueba PKCE | Verifica `S256`, `clientId` y `redirectUri`, consume el código y devuelve `nonce`, permisos y una sesión opaca del juego. Los datos opcionales dependen del permiso concedido. |
| `POST /v1/games/capy-battle/session/refresh` | Credencial `cbr_` | Rota ambas credenciales, respeta el vencimiento original de 30 días e invalida las anteriores. El acceso dura hasta 15 minutos. |
| `POST /v1/games/capy-battle/session/logout` | Credencial `cbr_` | Revoca la sesión del juego. Repetir el cierre es seguro. |
| `GET /v1/games/capy-battle/profile` | `Bearer cba_` del juego | Devuelve el perfil vinculado a la cuenta autorizada. |
| `POST /v1/games/capy-battle/profile/link` | `Bearer cba_` del juego | Vincula un `playerId`. Devuelve conflicto cuando ya hay otro perfil y archiva el que se reemplaza tras la elección explícita. |
| `PUT /v1/games/capy-battle/profile/sync` | `Bearer cba_` del juego | Sincroniza una instantánea del perfil autorizado. No acredita compras, monedas ni recompensas. |

---

## Estado de validación

El módulo de Express y PostgreSQL pasó con cuentas sintéticas. Se verificaron el canje PKCE, código de un solo uso, rechazo de credenciales del juego en una ruta social, rechazo de credenciales sociales en el perfil del juego, rotación, cierre y conflicto. La página web `/app/capy-battle/authorize` usa el login oficial de NOVVIN y pide aprobación explícita. Pasaron su compilación TypeScript y dos pruebas focalizadas de consentimiento y retorno.

El servidor solo monta las rutas nuevas con `CAPY_BATTLE_SSO_ENABLED=1` en un entorno de pruebas. La candidata Unity conserva el acceso invitado. El acceso NOVVIN requiere conectar el retorno de navegador en Unity, almacenamiento de tokens del sistema y la interfaz de resolución de conflictos, y someterlos a prueba con el proveedor autorizado. No se desplegó el módulo ni se solicitaron contraseñas en el juego.
