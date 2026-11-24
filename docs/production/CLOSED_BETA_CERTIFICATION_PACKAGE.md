# CAPY-BATTLE — Paquete de Certificación de Beta Cerrada y Producción (v2.0.0-beta.15 · v38)

**Fecha:** 2026-11-24  
**Rama oficial:** `main`  
**Package Name:** `com.novvin.capybattle`  
**Versión comercial:** `2.0.0-beta.15` (`AndroidBundleVersionCode: 38`)  
**Motor:** Unity `6000.3.29f1` · IL2CPP ARM64 · `minSdk 25` · `targetSdk 36`

---

## 1. Artefactos Compilados y Verificados

| Artefacto | Ruta | Tamaño | Verificación |
| --- | --- | --- | --- |
| **Android App Bundle firmado (Google Play)** | `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.15-v38.aab` | `82,054,591 bytes` (`78.25 MB`) | `jarsigner -verify -certs` → **`jar verified.`** (`CAPYBATT.RSA`) · ABI `arm64-v8a` |
| **Copia local de compilación AAB** | `D:\CapyBattle_Studio\Builds\CapyBattle-Android-PlayStore-2.0.0-beta.15-v38.aab` | `82,054,591 bytes` (`78.25 MB`) | Idéntico byte a byte |
| **Compilación Windows x64** | `D:\CapyBattle_Studio\Builds\CapyBattle-Windows-2.0.0-beta.15\CapyBattle.exe` | Ejecutable standalone | Smoke test en vivo `5.5 s`: `alive=True`, **`0` errores/excepciones** |
| **Servicio Backend Drop-In NOVVIN** | `backend/novvin-capy-service/` | 0 dependencias externas (Node 26 built-in) | **`5/5 PASS`** (`384.6 ms`) + prueba HTTP en vivo Unity ↔ NOVVIN |

### Inspección binaria de `classes.dex` y `AndroidManifest.xml` dentro del `.aab`
- `CapyPlayIntegrityBridge`: **PRESENT (`True`)**
- `CapyDeviceDiagnosticsBridge`: **PRESENT (`True`)**
- `com/google/android/play/core/integrity` (Play Integrity `1.4.0`): **PRESENT (`True`)**
- `com/android/billingclient` (Google Play Billing `8.3.0`): **PRESENT (`True`)**
- **Permisos declarados en manifest fusionado:** `INTERNET`, `ACCESS_NETWORK_STATE`, `VIBRATE`, `BIND_JOB_SERVICE`, `com.android.vending.BILLING` (**0 permisos peligrosos**).

---

## 2. Resumen de Verificación Automatizada (`154/154 PASS`)

| Suite | Total | Aprobadas | Fallidas | Omitidas | Tiempo | Evidencia |
| --- | :---: | :---: | :---: | :---: | :---: | --- |
| Backend NOVVIN Node.js (P1–P4, P6 PenTest) | 5 | **5** | 0 | 0 | `0.38 s` | `node --test tests/production-e2e-and-security.test.js` |
| Unity EditMode (incl. HTTP en vivo Unity ↔ NOVVIN) | 36 | **36** | 0 | 0 | `33.8 s` | `playtest/logs/cycle13_editmode.xml` |
| Unity PlayMode (15 modos, layout 7 res., compras, celebración, IA) | 113 | **113** | 0 | 0 | `151.4 s` | `playtest/logs/cycle13_playmode_final.xml` |
| Captura visual GPU (`1080×1920`, 10 pantallas AFTER) | 10 PNG | **10** | 0 | 0 | `49.6 s` | `playtest/cycle13_after/after_01..10.png` |
| Escaneo de secretos en repositorio | 1,347 archivos | **0 hallazgos** | 0 | 0 | `< 1 s` | `SECURITY_AUDIT_CYCLE12_13.md` |

---

## 3. Protocolo de Pruebas en Dispositivos Físicos Android (Beta Cerrada)
> **Nota de transparencia técnica:** Durante esta sesión no hubo dispositivos físicos Android conectados por USB (`adb devices` = 0). La instrumentación nativa (`CapyDeviceDiagnosticsBridge.java` + `RuntimePerformanceProfiler.cs`) ya está compilada dentro del `.aab` `v38`, por lo que cada tester humano puede copiar su reporte completo en 1 toque desde *Ajustes → Cuenta → QA / Métricas → Copiar reporte QA*.

### Matriz recomendada de testers (Pista de Prueba Cerrada en Google Play Console)
1. **Gama baja (Android 8–11, 3–4 GB RAM):** Validar arranque frío `< 8 s`, estabilidad en oleadas 5–10 (`FPS >= 30`, `Hitches` bajos), temperatura `< 42 °C` y cero cierres por memoria (`OOM`).
2. **Gama media (Android 12–14, 6–8 GB RAM):** Validar `60 FPS` estables en Lobby vivo y Combate, fluidez de arrastre/fusión táctil, modal `¡FELICIDADES!` al comprar gemas (tarjeta de prueba de licencia Google Play) y cosméticos, y botón `¡Oleada ya! (+5)`.
3. **Gama alta / pantalla alargada 20:9–21:9 (Android 14–16):** Validar safe-area con notch/cámara frontal, cero solapamientos en Lobby/Perfil/Mercado/Batalla y estado térmico (`NONE`/`LIGHT`).
4. **Checklist funcional para testers:**
   - [ ] Iniciar Campaña 1-01 y verificar tablero vacío (`0` capibaras automáticos) y ventana de preparación (`¡Oleada ya! (+5)`).
   - [ ] Invocar 2 capibaras y verificar que los enemigos salen visiblemente del portal antes de recibir disparos.
   - [ ] Comprar un pack de gemas con cuenta de prueba de Google Play → verificar modal `¡FELICIDADES!` + acreditación.
   - [ ] Comprar una skin en Boutique → verificar modal `¡FELICIDADES!`, pulsar `Ver equipado en el Refugio` y confirmar persistencia tras reiniciar la app.
   - [ ] Vincular cuenta NOVVIN en 2 teléfonos → comprobar sincronización Cloud Save sin pérdida de compras.
   - [ ] Abrir *Ajustes → Cuenta → QA / Métricas → Copiar reporte QA* y pegar el diagnóstico en el formulario de Beta.

---

## 4. Plan de Rollback y Criterios de Promoción a Producción
- **Criterios Go / No-Go tras 14 días de Beta Cerrada (>= 20 testers activos):**
  - Crash-free sessions `>= 99.5%` y ANR rate `< 0.47%` en Android Vitals.
  - `0` incidencias de compra cobrada sin entrega o duplicada tras validar RTDN en `novvinapp.com`.
  - Retención real humana medida (`REAL_HUMAN_SESSION`, aislada de tests) con D1 `>= 30%` y D7 `>= 10%`.
  - Balance verificado: tasa de victoria en Etapa 1-01 entre `65%` y `85%`, cero bloqueos en tutorial.
- **Procedimiento de Rollback:**
  - En Google Play Console: pausar despliegue escalonado (`10% → 25% → 50% → 100%`) o publicar una versión con `versionCode` superior revertida al commit estable anterior en `main`.
  - En servidor NOVVIN: los cambios de BD en `NOVVIN_POSTGRES_MIGRATION_AND_DEPLOY.md` son 100% aditivos (`CREATE TABLE IF NOT EXISTS`), por lo que el rollback de aplicación no rompe tablas existentes.

---

## 5. Checklist de Aprovisionamiento Externo Pendiente (Operador NOVVIN / Google Play)
1. Subir `00_CapyBattle-PlayStore-2.0.0-beta.15-v38.aab` a la pista de **Prueba Cerrada** en Google Play Console.
2. Desplegar los módulos de `backend/novvin-capy-service/` y la migración PostgreSQL en `novvinapp.com` con las variables `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`, `GOOGLE_CLOUD_PROJECT_NUMBER` y `GOOGLE_PLAY_RTDN_*`.
3. En Google Play Console → *Configuración de monetización*, activar el tema Pub/Sub de RTDN apuntando a `https://novvinapp.com/webhooks/google-play/rtdn`.
4. Publicar el enlace de la Política de Privacidad (`PRIVACY_POLICY_ES_EN.md`) y completar la declaración de *Seguridad de los datos* en Google Play Console.
5. Ejecutar la ronda real de testers humanos en dispositivos físicos Android (gama baja/media/alta) y recoger reportes reales de retención D1/D7/D30.
