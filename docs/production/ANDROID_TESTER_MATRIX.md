# CAPY-BATTLE — Matriz de Pruebas en Hardware Android Físico y Estado Moto G04

**Fecha:** 2026-11-22  
**Versión Release Candidate:** `2.0.0-beta.11` (`AndroidBundleVersionCode: 34`)  
**Paquete:** `com.novvin.capybattle`  
**Rama:** `studio/cycle-6-gameplay-economy` (desde `studio/commercial-transformation` `7a0237c`, preservando `main` `77ed038`)  
**Artefacto `.aab` firmado:** `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.11-v34.aab` (`jar verified.`)

---

## 1. Estado Honesto de la Prueba en Dispositivo Físico Conectado (`Moto G04`)

Durante el ciclo de certificación de `2.0.0-beta.9 (v32)` se detectó un dispositivo Android físico conectado por USB (`adb devices`):

| Propiedad Real Consultada (`adb`) | Valor Verificado |
|---|---|
| **Dispositivo / Serial** | Motorola **Moto G04** (`ZY22JSH8CF`) |
| **Resolución física / Densidad** | `720 × 1612` (`20.15:9` ultra-alto) · `280 dpi` |
| **Recorte de cámara (`DisplayCutout`)** | Superior **`79 px`** |
| **Generación de APKs por `bundletool`** | **COMPLETADO (`exit=0`)** — `bundletool build-apks --connected-device` generó correctamente los splits `arm64-v8a` para el dispositivo |
| **Instalación directa por `adb / bundletool`** | **BLOQUEADO** por `INSTALL_FAILED_UPDATE_INCOMPATIBLE` (la app `com.novvin.capybattle` ya instalada en el teléfono está firmada con la clave de distribución de **Google Play App Signing** o una firma previa distinta a la *Upload Keystore* local) **+ dispositivo en pantalla bloqueada** (`mWakefulness=Asleep`, `mDreamingLockscreen=true`, batería `17%`) |

> **Política de respeto al dispositivo del usuario:** No se desinstaló `com.novvin.capybattle` del Moto G04 (para no borrar la partida local del usuario sin autorización) ni se intentó desbloquear la pantalla. Como mitigación técnica inmediata, el perfil exacto del Moto G04 (`720×1612` + `DisplayCutout 79 px` + `androidMaxAspectRatio = 2.5`) se incorporó y aprobó matemáticamente en la suite automatizada `MinigamesAndResponsiveAuditPlaytest.ResponsiveLayoutPassesAcrossAll7ResolutionsAndSafeAreas`.

---

## 2. Cómo Probar `v32` en el Moto G04 (Dos Vías Oficiales)

### Opción A — Recomendada (Conserva datos locales y firma Google Play)
1. Subir `00_CapyBattle-PlayStore-2.0.0-beta.9-v32.aab` manualmente al track **Prueba cerrada (Alpha)** de Google Play Console (`App ID 4975611871161262626`).
2. Actualizar `Capy Battle` directamente desde Google Play Store en el Moto G04.
3. Esta vía valida además la firma real de **Google Play App Signing** y la conexión real con **Google Play Billing 8.3.0** usando una cuenta de tester de licencia.

### Opción B — Instalación local por USB con `bundletool` (Requiere desinstalar primero la copia previa)
1. Desbloquear el Moto G04 y asegurarse de tener respaldada o vinculada la partida si desea conservarla.
2. Desinstalar la versión anterior de Play Store (`adb uninstall com.novvin.capybattle`).
3. Generar e instalar splits locales desde el `.aab` v32 usando `bundletool build-apks` + `bundletool install-apks`.

---

## 3. Matriz de Dispositivos y Resoluciones Objetivo

| Perfil | Resolución | Relación | Recorte / Safe Area | Estado en Suite Automatizada | Estado en Hardware Físico |
|---|---:|---|---|---|---|
| **Gama baja compacto** | `720 × 1280` | `16:9` | `0 px` | **PASS** (`0` solapamientos) | **PENDIENTE** (Prueba Cerrada) |
| **Referencia estándar** | `1080 × 1920` | `16:9` | `0 px` | **PASS** (`0` solapamientos + 15 capturas GPU) | **PENDIENTE** (Prueba Cerrada) |
| **Móvil moderno con notch** | `1080 × 2340` | `19.5:9` | Superior `88 px` + Inferior `44 px` | **PASS** (`0` solapamientos) | **PENDIENTE** (Prueba Cerrada) |
| **Móvil alto 20:9 con punch-hole** | `1080 × 2400` | `20:9` | Superior `96 px` + Inferior `52 px` | **PASS** (`0` solapamientos + capturas GPU `12` y `14`) | **PENDIENTE** (Prueba Cerrada) |
| **Moto G04 real (hardware del usuario)** | `720 × 1612` | `20.15:9` | Superior `79 px` + Inferior `36 px` | **PASS** (`androidMaxAspectRatio=2.5`, sin franjas) | **BLOQUEADO** (firma Play + bloqueo de pantalla) |
| **Tablet 4:3** | `1536 × 2048` | `3:4` | Superior `36 px` + Inferior `28 px` | **PASS** (`0` solapamientos + captura GPU `13`) | **PENDIENTE** (Prueba Cerrada) |
| **Escritorio Windows** | `1280 × 720` | `16:9` (redimensionable) | `0 px` | **PASS** + `Win64-v32-smoke.log` (`0` errores) | **COMPLETADO Y VERIFICADO** (Windows x64) |

---

## 4. Lista de Verificación Obligatoria para Testers Humanos (Sesión 15–30 min)

1. **Instalación y arranque en frío:** Verificar icono adaptativo, ausencia de franjas negras en pantallas `20:9` / `20.15:9`, y tiempo de carga hasta el Lobby `< 5 s`.
2. **Los 10 minijuegos en pantalla completa (`Modos → Huerto`):** Abrir cada uno (*Cosecha de temporada*, *Taller frutal*, *Tómbola*, *Rescate de luciérnagas*, *Saltos del Junco*, *Cruce de corrientes*, *Memoria del refugio*, *Sigilo en la Mansión*, *Incursión Vikinga*, *Paseo de huellas*); comprobar controles en zona de pulgar, pausa real (congela temporizador) y entrega de recompensa sin duplicados al reentrar.
3. **Combate y progresión real (15–30 min):** Completar `1-01` → `1-04`, subir mejoras/evoluciones/armas y comprobar aumento de daño/velocidad, sin tirones térmicos ni pérdida de FPS tras 15 min continuos.
4. **Suspensión, bloqueo y reconexión:** Bloquear pantalla en mitad de combate y en mitad de un minijuego, reanudar 30 s después y comprobar estado íntegro sin bloqueos táctiles ni audio desfasado.
5. **Modo sin conexión y reconexión:** Activar Modo Avión, jugar campaña y minijuegos, desactivar Modo Avión y comprobar persistencia local intacta.
6. **Monetización Google Play Billing `8.3.0` y Reembolsos:** Con cuenta de tester de licencia, verificar consulta de los 8 SKUs activos, modal de confirmación explícito, entrega acreditada y botón **Reembolsos**.
7. **Inicio de sesión NOVVIN SSO:** Verificar flujo completo en cuanto el backend en la Mini-PC (`192.168.18.22`) tenga desplegados `capy-battle-sso.js` + `CAPY_BATTLE_SSO_ENABLED=1`.
