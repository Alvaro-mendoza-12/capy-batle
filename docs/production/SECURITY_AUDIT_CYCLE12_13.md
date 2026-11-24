# CAPY-BATTLE — Auditoría de Seguridad, Integridad y Anti-Fraude (Ciclos 12–13)

**Fecha:** 2026-11-24  
**Rama oficial:** `main` · **Versión:** `2.0.0-beta.15` (`versionCode 38`)  
**Alcance:** Cliente Unity (`com.novvin.capybattle`), puentes nativos Android (`.java`), servicio backend drop-in NOVVIN (`backend/novvin-capy-service/`) y repositorio Git completo.

---

## 1. Escaneo de Credenciales y Secretos en el Repositorio
- **Archivos de texto inspeccionados:** `1,347` (código C#, Java, Node.js, Gradle, JSON, Markdown, HTML, configuraciones Unity; excluyendo binarios y `.git`/`Library`).
- **Patrones verificados:** Claves privadas RSA/EC/OpenSSH, Google API Keys (`AIza...`), AWS Keys (`AKIA...`), contraseñas hardcodeadas de keystore (`keystorePass`/`keyaliasPass`).
- **Resultado:** **`0` hallazgos de secretos expuestos.**
- **Keystore de Google Play:** Aislado fuera del repositorio en `D:\Respaldo_CapyBattle_Seguro\CapyBattle_PlayKeys\`. `BuildPlaytest.cs` limpia explícitamente `PlayerSettings.Android.keystorePass`, `keyaliasPass`, `keystoreName` y `useCustomKeystore` en un bloque `finally` tras cada compilación.

---

## 2. Matriz de Amenazas y Mitigaciones Implementadas

| Superficie | Amenaza | Mitigación implementada y verificada | Evidencia automatizada |
| --- | --- | --- | --- |
| **Google Play Billing** | Recibo falsificado o alterado desde cliente | Verificación server-first `POST /v1/games/capy-battle/purchases/verify` vía Google Play Developer API `productsv2` antes de entregar gemas/paquetes | Node P1 + Unity EditMode Live HTTP E2E |
| **Google Play Billing** | Replay del mismo `purchaseToken` o robo entre cuentas | Tabla `capy_battle_purchases` con índice único sobre `SHA-256(purchaseToken)` + vinculación estricta a `novvin_user_id` (`409 PURCHASE_OWNED_BY_OTHER_ACCOUNT`) | Node P1 (`PASS`) |
| **Google Play Billing** | Abuso de reembolso (comprar, reclamar y reembolsar) | Webhook `POST /webhooks/google-play/rtdn` autenticado con Google Pub/Sub OIDC JWT + verificación de audiencia/email + tabla `capy_battle_rtdn_events` idempotente + revocación automática en `entitlements.revokedSkus` | Node P1 + Unity `ReconcileServerEntitlements` (`PASS`) |
| **Google Play Billing** | Doble bono ×2 en primera recarga entre 2 dispositivos | `claimedFirstRechargeSkus` autoritativo en servidor + unión bitmask `firstRechargeMask` en resolución de conflictos Cloud Save | Node P1 + Unity EditMode (`PASS`) |
| **Google Play Integrity** | Dispositivo rooteado/emulador manipulado o app reempaquetada | SDK oficial `com.google.android.play:integrity:1.4.0` + `CapyPlayIntegrityBridge.java` + desafíos `nonce` de un solo uso con expiración (`5 min`) + decodificación `decodeIntegrityToken` + política `ALLOW` / `WARN_STEP_UP` / `BLOCK` + registro en `capy_battle_security_events` | Node P2 + Unity EditMode Live HTTP E2E (`PASS`) |
| **Cloud Save & Reloj** | Sobrescritura destructiva entre 2 dispositivos o pérdida de compras | Control de concurrencia optimista (`expectedRevision` → `409 CLOUD_SAVE_CONFLICT`) + fusión profunda en 14 dominios preservando SIEMPRE derechos pagados y recibos | Node P3 + Unity EditMode (`PASS`) |
| **Cloud Save & Reloj** | Alteración del reloj del dispositivo para farmear cofres diarios | Endpoint `GET /v1/games/capy-battle/time` + `AuthoritativeClockGuard` (monotónico con `realtimeSinceStartup` + detección de desvío > 5 min) + detector de rollback de reloj en servidor | Node P3 + Unity EditMode (`PASS`) |
| **Guardado local** | Edición manual de `PlayerPrefs` (oro/gemas negativos o alterados) | Checksum SHA-256 + etiqueta HMAC-SHA256 + copia de respaldo `_backup` + contador sombra `_rev` para detección de rollback | Unity EditMode + `AuditLocalSaveSecurity` (`PASS`) |
| **API HTTP & DoS** | Bypass de autenticación, sesiones revocadas, body gigante, prototype pollution, brute force | Tokens opacos `cba_`/`cbr_` con hash SHA-256 en BD, rechazo `401/403` sin token válido, rechazo `413 PAYLOAD_TOO_LARGE` (>300 KB), limpieza recursiva de `__proto__`/`constructor`/`prototype`, cabeceras `nosniff`/`DENY`/`no-referrer`/`no-store`, rate limiting `429 RATE_LIMITED` | Node P6 Penetration Suite (`PASS`) |
| **Privacidad / PII** | Filtración de correo, teléfono o tokens en telemetría | Consentimiento opt-in estricto (`consentGranted === true` obligatorio en cliente y servidor), sanitizador PII cliente (`SanitizeJsonNoPii`) + filtro servidor, separación estricta `dataOrigin` (`REAL_HUMAN_SESSION` vs `AUTOMATED_TEST_RUN`) | Node P4 + Unity EditMode (`PASS`) |

---

## 3. Controles Pendientes de Aprovisionamiento Externo (Despliegue Real en Servidor NOVVIN)
Los siguientes controles están **100% implementados en código y verificados en pruebas**, pero requieren credenciales reales en el servidor Ubuntu de producción (`novvinapp.com`) — nunca deben subirse a Git:
1. Montar los 5 módulos de `backend/novvin-capy-service/src/` en el servidor productivo de NOVVIN y ejecutar la migración SQL de `NOVVIN_POSTGRES_MIGRATION_AND_DEPLOY.md`.
2. Cargar en variables de entorno seguras de producción: `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` (o `GOOGLE_PLAY_SERVICE_ACCOUNT_FILE`), `GOOGLE_CLOUD_PROJECT_NUMBER`, `GOOGLE_PLAY_RTDN_ENABLED=true`, `GOOGLE_PLAY_RTDN_AUDIENCE`, `GOOGLE_PLAY_RTDN_PUSH_SERVICE_ACCOUNT_EMAIL` y `GOOGLE_PLAY_RTDN_VERIFICATION_TOKEN`.
3. Configurar la suscripción Push de Google Cloud Pub/Sub en Google Play Console apuntando a `https://novvinapp.com/webhooks/google-play/rtdn` para `com.novvin.capybattle`.
4. Habilitar `CAPY_ANALYTICS_ENDPOINT` en el cliente cuando el colector productivo esté montado en `novvinapp.com`.
