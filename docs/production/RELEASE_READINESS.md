# CAPY-BATTLE — Lista de Verificación de Preparación para Lanzamiento (Fase 19)

**Fecha:** 2026-11-22  
**Producto:** `Capy Battle` (`com.novvin.capybattle`)  
**Versión Release Candidate:** **`2.0.0-beta.8`** (`AndroidBundleVersionCode: 31`)  
**Rama Git:** `studio/beta-transformation` (basada en `origin/main` `8f45734`, sin sobrescribir `main`)  
**Google Play Console App ID:** `4975611871161262626` · Developer ID: `5025597328346542588`

---

## 1. Requisitos Técnicos y de Políticas Google Play (2026)

| Requisito | Estado | Evidencia Verificada |
|---|---|---|
| **Target SDK Android 16 (API 36)** *(obligatorio desde 31 ago 2026)* | **LISTO** | `BuildPlaytest.cs:98` fuerza `targetSdkVersion >= 36` |
| **Arquitectura ARM64 (64-bit) + IL2CPP** | **LISTO** | `PlayerSettings.Android.targetArchitectures = ARM64`, `native ABIs: ['arm64-v8a']` |
| **Google Play Billing Library ≥ 8.0** | **LISTO** | `mainTemplate.gradle` + `billing.properties` en `.aab` verificado: **`8.3.0`** |
| **8 Productos Únicos creados y ACTIVOS en Play Console** | **LISTO** | `gems_handful_099`, `gems_bag_199`, `gems_bag_499`, `gems_bag_999`, `gems_chest_2100`, `gems_chest_5500`, `pack_welcome_099`, `pass_noads_299` (opción `compra`) |
| **Confirmación explícita + persistencia antes de consumir + reembolsos** | **LISTO** | Modal `"¿Estás seguro de realizar esta compra?"`, `deliveredPlayReceipts` v21 antes de `consume`, botón `"Reembolsos"` en `Recarga de gemas` |
| **Sin restricción obligatoria de hardware portrait** | **LISTO** | `<uses-feature android:name="android.hardware.screen.portrait" android:required="false" />` en `AndroidManifest.xml` |
| **Firma criptográfica con Upload Keystore (fuera de Git)** | **LISTO** | `D:\Respaldo_CapyBattle_Seguro\CapyBattle_PlayKeys\capy-battle-upload.keystore` (verificado con `jarsigner -verify -certs`, 0 credenciales en repo) |
| **Icono Adaptativo Android 13+ y Store Kit** | **LISTO** | `ic_launcher_foreground/background` configurados en `BuildPlaytest.cs`; icono `512×512`, banner `1024×500` y capturas en `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\` |
| **Contenido de la app y clasificación en Play Console** | **LISTO** | 0 tareas pendientes en Play Console; 178 países habilitados en Prueba Cerrada |
| **Privacidad, transparencia Gacha y anuncios honestos** | **LISTO** | Tasas Gacha visibles (`65%/25%/8,5%/1,5%`, Pity `30`); cero anuncios falsos (`AdsReadinessService`); privacidad sin lectura de archivos privados |

---

## 2. Estado de Calidad y Compilación del Release Candidate

- **Pruebas automatizadas:** **25/25 EditMode** + **98/98 PlayMode** = **123/123 PASS (0 fallos, 0 omitidas)**.
- **Auditoría UI 0 solapamientos:** **27/27 pantallas** verificadas por `UiLayoutAuditPlaytest` + **69 capturas GPU** antes/después inspeccionadas.
- **AudioMixer & Optimización Móvil:** `CapyMixer.mixer` real (4 buses), `432` PNGs en `ASTC_4x4`/`ASTC_6x6`, `47` WAVs en `Streaming+Vorbis`/`ADPCM`, `Canvas` dinámico aislado en combate, y `SentisUnusedShaderStripper` eliminando >4.200 variantes no usadas.
- **Paquete firmado `.aab`:** **`00_CapyBattle-PlayStore-2.0.0-beta.8-v31.aab`** (`85.691.686 bytes` / `81,72 MB`, compilado en `323,1 s` con `-job-worker-count 2`) — verificado con **`jarsigner -verify -certs` (`jar verified.`)**, `Native ABIs: ['arm64-v8a']`, **`billing_client=8.3.0`** y copiado en `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.8-v31.aab`.

---

## 3. Pendientes Explícitos Antes de Promover a Producción Pública

1. **Subida manual a Prueba Cerrada (Alpha) en Google Play Console:** El archivo firmado `00_CapyBattle-PlayStore-2.0.0-beta.8-v31.aab` queda listo y verificado localmente en `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\`; **no se sube automáticamente** a Play Store sin revisión del titular de la cuenta.
2. **Validación en hardware Android físico con testers humanos:** Probar instalación desde Prueba Cerrada, fluidez térmica en gama media/baja, audio en altavoz/auriculares, compra de prueba con cuenta de licencia y flujo de reembolso real.
3. **Activación del backend SSO NOVVIN en la Mini-PC (`192.168.18.22`):** La web de consentimiento `/app/capy-battle/authorize` ya está live en Vercel (`https://novvinapp.com`) y los módulos backend (`capy-battle-sso.js`, `capy-battle-purchases.js`) están probados en local (`PASS`), pero el despliegue por SSH en la Mini-PC requiere la clave privada `conectate_mini_ed25519` en el equipo del usuario + `CAPY_BATTLE_SSO_ENABLED=1` y `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.

---

## 4. Clasificación Honesta Global del Proyecto

| Bloque | Clasificación | Motivo |
|---|---|---|
| Fase 0 — Recuperación Git (`8f45734`) y rama segura | **COMPLETADO Y VERIFICADO** | Repo clonado en `D:\CapyBattle_Studio`, commit `8f45734` verificado, rama `studio/beta-transformation` limpia, `main` intacta |
| Fases 1–3 — Auditoría GPU, Benchmarking, Art Bible, GDD y UI/UX | **COMPLETADO Y VERIFICADO** | 69 capturas BEFORE reales analizadas, 6 búsquedas reales de mercado, 5 documentos base escritos |
| Fases 4–10 — Transformación Visual, Medallones, Sombras, Combate y Fix P0 textos | **COMPLETADO Y VERIFICADO** | Fix `CS1061`, fix P0 `Invocar` y 8 textos invisibles de `Perfil`, medallones comerciales, barras HP enemigas, sombras, Canvas Split; verificado visualmente en `audit-after/` |
| Fases 11 & 15 — AudioMixer real, SFX, ASTC, Streaming Vorbis y Shader Stripping | **COMPLETADO Y VERIFICADO** | `CapyMixer.mixer` (4 buses), 432 PNGs ASTC, 47 WAVs optimizados, `SentisUnusedShaderStripper`, 67,5 FPS / 14,81 ms avg en benchmark 180 frames |
| Fases 12–13 — Curva `1-01 → 1-02`, Balance y Simulación Determinista | **COMPLETADO Y VERIFICADO** *(simulación)* / **PENDIENTE DE VALIDACIÓN** *(jugadores humanos)* | 8/8 simulaciones deterministas `1-01..1-04` con escalado `10→10→7→5` vidas; pendiente feedback humano en móvil físico |
| Fases 16–19 — QA 123/123, Documentación Completa y Build `.aab` v31 | **COMPLETADO CON LIMITACIONES** | 123/123 pruebas PASS y `.aab` firmado verificado; pendiente prueba física en dispositivos Android y despliegue SSH de Mini-PC NOVVIN |
