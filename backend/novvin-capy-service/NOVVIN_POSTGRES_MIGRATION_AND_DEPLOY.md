# Integración Drop-In con la Infraestructura Existente de NOVVIN (`conectate-local-fallback`)

La validación de compras en producción, el catálogo y el consentimiento web de la beta se comprobaron el 27 de noviembre de 2026. El juego usa `conectate.tail9b267c.ts.net` para autenticación y facturación. La página principal del dominio de marca redirige al sitio de NOVVIN. [Entrega de compras de Capy Battle](PURCHASE_FULFILLMENT.md) · [Consentimiento web y rutas verificadas](NOVVIN_SSO_WEB.md)

Esta carpeta (`backend/novvin-capy-service/`) **no duplica la infraestructura de NOVVIN**: extiende exactamente el mismo espacio de rutas (`/v1/games/capy-battle/*` y `/webhooks/google-play/rtdn`), el mismo esquema de sesiones de juego opacas (`cba_` / `cbr_`) y el mismo vínculo `capy_battle_player_links` ya desplegado en `https://novvinapp.com`.

---

## 1. Inventario de Infraestructura NOVVIN Auditada (Sin Duplicación)

| Componente | Estado Actual en `https://novvinapp.com` | Brecha Cerrada en Ciclo 12 (`novvin-capy-service`) |
| :--- | :--- | :--- |
| **SSO PKCE S256 (`capy-battle-sso.js`)** | **Desplegado y activo** (`/v1/auth/app-sso/*`, `/v1/games/capy-battle/profile`) | Conservado sin duplicación. |
| **Sesiones de Juego (`capy-battle-game-sessions.js`)** | **Desplegado y activo** (`cba_` 15 min / `cbr_` 30 días rotativo) | Conservado sin duplicación. |
| **Compras Google Play (`capy-battle-purchases.js`)** | Desplegado `/v1/games/capy-battle/purchases*` y verificada la consulta autenticada a Google Play para los ocho productos de Capy Battle | Recibos vinculados al jugador, entrega transaccional, primera recarga por paquete y reconciliación de pedidos anteriores. |
| **Webhook RTDN (`google-play-rtdn.js`)** | Desplegado para `conectate.com`, pero `server.js:4210` rechazaba `com.novvin.capybattle` por `packageName` único | Extendido para aceptar `com.novvin.capybattle`, revocar compras (`voided_purchase` y `one_time_product` tipo `2`) y actualizar `capy_battle_purchases.status = 'refunded'`. |
| **Google Play Integrity API** | No existía en backend ni en `mainTemplate.gradle` | Implementado `/v1/games/capy-battle/integrity/challenge` + `/verify` con nonces de un solo uso, decodificación real contra `playintegrity.googleapis.com`, motor de riesgo (`ALLOW`/`WARN_STEP_UP`/`BLOCK`) y tabla `capy_battle_security_events`. |
| **Cloud Save Completo + Reloj UTC** | `PUT /profile/sync` solo guardaba 8 campos resumen (sin personajes, niveles, frutas, reliquias, evoluciones, Torre Eclipse ni control de conflictos) | Implementado `GET /time`, `GET/PUT /cloud-save` (`capy-cloud-v1`), concurrencia optimista (`409 CLOUD_SAVE_CONFLICT`), archivo histórico, guarda anti-rollback y preservación/validación de compras. |
| **Analítica Remota Opt-in** | No existía colector remoto | Implementado `POST /analytics/events` (exige `consentGranted === true`, elimina PII automáticamente, separa `dataOrigin`) y `GET /analytics/summary` (retención D1/D7/D30, tutorial, abandono de niveles, duración, héroes, rendimiento, tienda e IAP). |

---

## 2. Variables de Entorno Externas Necesarias en el Servidor Ubuntu de NOVVIN

Ninguna credencial secreta está almacenada en este repositorio. Para activar la validación real contra Google Cloud / Google Play en producción (`https://novvinapp.com`), configura en el servidor Ubuntu:

```bash
# 1. Cuenta de servicio de Google Cloud vinculada a Google Play Console
#    Permisos mínimos en Play Console: "Ver datos financieros", "Administrar pedidos y suscripciones"
#    APIs habilitadas en Google Cloud: "Google Play Android Developer API" + "Google Play Integrity API"
GOOGLE_PLAY_SERVICE_ACCOUNT_FILE=/etc/novvin/secrets/capy-battle-play-sa.json

# 2. Google Cloud Project Number (numérico, 10-12 dígitos) para Play Integrity API
GOOGLE_CLOUD_PROJECT_NUMBER=<TU_GOOGLE_CLOUD_PROJECT_NUMBER>

# 3. Real-Time Developer Notifications (Google Cloud Pub/Sub Push hacia /webhooks/google-play/rtdn)
GOOGLE_PLAY_RTDN_ENABLED=true
GOOGLE_PLAY_RTDN_AUDIENCE=https://novvinapp.com/webhooks/google-play/rtdn
GOOGLE_PLAY_RTDN_PUSH_SERVICE_ACCOUNT_EMAIL=<pubsub-push-sa>@<project-id>.iam.gserviceaccount.com
GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN=<token-aleatorio-de-32-bytes>

# 4. Habilitación de rutas CAPY-BATTLE en NOVVIN
CAPY_BATTLE_SSO_ENABLED=1
```

---

## 3. DDL PostgreSQL Adicional para NOVVIN Producción

Además de las tablas ya creadas por `ensureCapyBattleSsoTables` (`capy_battle_sso_requests`, `capy_battle_game_sessions`, `capy_battle_player_links`, `capy_battle_purchases`, `google_play_rtdn_events`), añadir en PostgreSQL:

```sql
CREATE TABLE IF NOT EXISTS capy_battle_integrity_challenges (
  challenge_id TEXT PRIMARY KEY,
  nonce_hash TEXT NOT NULL UNIQUE,
  novvin_user_id TEXT NOT NULL,
  player_id TEXT NOT NULL,
  purpose TEXT NOT NULL,
  expires_at TIMESTAMPTZ NOT NULL,
  consumed_at TIMESTAMPTZ,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS capy_battle_security_events (
  id BIGSERIAL PRIMARY KEY,
  event_type TEXT NOT NULL,
  severity TEXT NOT NULL,
  novvin_user_id TEXT,
  player_id TEXT,
  details_json JSONB NOT NULL DEFAULT '{}'::jsonb,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS capy_battle_cloud_saves (
  novvin_user_id TEXT PRIMARY KEY,
  player_id TEXT NOT NULL UNIQUE,
  save_revision INTEGER NOT NULL DEFAULT 1,
  etag TEXT NOT NULL,
  hmac_integrity_tag TEXT NOT NULL,
  high_water_unix_utc BIGINT NOT NULL DEFAULT 0,
  signed_save_json TEXT NOT NULL,
  updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS capy_battle_cloud_save_archives (
  id BIGSERIAL PRIMARY KEY,
  novvin_user_id TEXT NOT NULL,
  player_id TEXT NOT NULL,
  save_revision INTEGER NOT NULL,
  reason TEXT NOT NULL,
  signed_save_json TEXT NOT NULL,
  archived_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS capy_battle_analytics_events (
  id BIGSERIAL PRIMARY KEY,
  install_hash TEXT NOT NULL,
  data_origin TEXT NOT NULL,
  event_name TEXT NOT NULL,
  event_utc_day INTEGER NOT NULL,
  session_id TEXT NOT NULL DEFAULT '',
  payload_json JSONB NOT NULL DEFAULT '{}'::jsonb,
  received_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS idx_cb_analytics_origin_day ON capy_battle_analytics_events (data_origin, event_utc_day);
CREATE INDEX IF NOT EXISTS idx_cb_analytics_origin_install ON capy_battle_analytics_events (data_origin, install_hash);
```
