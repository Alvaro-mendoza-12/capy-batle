# CAPY-BATTLE — Lista de Verificación de Preparación para Lanzamiento Beta (`2.0.0-beta.9`)

**Fecha:** 2026-11-22  
**Producto:** `Capy Battle` (`com.novvin.capybattle`)  
**Versión Release Candidate:** **`2.0.0-beta.9`** (`AndroidBundleVersionCode: 32`)  
**Rama Git Consolidada:** `main` (integra `main`, `capy-perfil-guia-tablero`, `capy-r2-perfil-y-modos` y `studio/beta-transformation`; respaldo local `backup/main-before-consolidation` en `8f45734`)  
**Google Play Console App ID:** `4975611871161262626` · Developer ID: `5025597328346542588`

---

## 1. Requisitos Técnicos y de Políticas Google Play (2026)

| Requisito | Estado | Evidencia Verificada en `v32` |
|---|---|---|
| **Target SDK Android 16 (API 36)** | **COMPLETADO Y VERIFICADO** | `bundletool dump manifest` (`v32-aab-manifest.xml`): `targetSdkVersion="36"`, `minSdkVersion="25"` |
| **Arquitectura ARM64 (64-bit) + IL2CPP** | **COMPLETADO Y VERIFICADO** | `Native ABIs: ['arm64-v8a']` |
| **Google Play Billing Library ≥ 8.0** | **COMPLETADO Y VERIFICADO** | `billing.properties = 8.3.0` verificado dentro del `.aab` v32 |
| **8 Productos Únicos ACTIVOS en Play Console** | **COMPLETADO Y VERIFICADO** | `gems_handful_099`, `gems_bag_199`, `gems_bag_499`, `gems_bag_999`, `gems_chest_2100`, `gems_chest_5500`, `pack_welcome_099`, `pass_noads_299` |
| **Confirmación explícita + entrega antes de consumir + reembolsos** | **COMPLETADO Y VERIFICADO** | Modal `"¿Estás seguro de realizar esta compra?"`, `deliveredPlayReceipts` v21 antes de `consume`, botón `"Reembolsos"` en `Recarga de gemas` |
| **Pantallas ultra-altas, tablets y sin bloqueo portrait** | **COMPLETADO Y VERIFICADO** | `androidMaxAspectRatio=2.5`, `unity.render-outside-safearea=true`, `notch.config=portrait|landscape`, `android.hardware.screen.portrait required="false"` |
| **Permisos mínimos estrictos** | **COMPLETADO Y VERIFICADO** | Solo 4 permisos en manifiesto final: `INTERNET`, `ACCESS_NETWORK_STATE`, `com.android.vending.BILLING`, `VIBRATE` |
| **Firma criptográfica con Upload Keystore (fuera de Git)** | **COMPLETADO Y VERIFICADO** | `jarsigner -verify -certs` = **`jar verified.`** (certificado válido hasta `2054-04-08`, 0 secretos en el repositorio) |
| **Icono Adaptativo Android 13+ y Store Kit** | **COMPLETADO Y VERIFICADO** | `ic_launcher_foreground/background` configurados + carpeta `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\` |
| **Privacidad, transparencia Gacha y anuncios honestos** | **COMPLETADO Y VERIFICADO** | Tasas Gacha visibles (`65%/25%/8,5%/1,5%`, Pity `30`), cero anuncios falsos (`AdsReadinessService`) |

---

## 2. Estado de Calidad y Compilación de `2.0.0-beta.9 (v32)`

- **Consolidación Git (`main`):** Las 4 ramas (`main`, `capy-perfil-guia-tablero`, `capy-r2-perfil-y-modos`, `studio/beta-transformation`) consolidadas limpiamente sin pérdida de funcionalidades ni duplicaciones; ramas originales conservadas intactas.
- **Pruebas automatizadas:** **25/25 EditMode + 101/101 PlayMode = 126/126 PASS** (`0` fallos, `0` omitidas) + contrato backend NOVVIN SSO `capy-battle-sso.test.js` **PASS**.
- **Los 10 minijuegos a pantalla completa:** Rediseñados con `PortraitMatch.MinigameKit.cs` + `StretchPortraitBand`, pausa funcional, controles en zona de pulgar, recompensas conectadas y accesibles desde `Modos → Huerto`; verificados visualmente en **11 capturas ANTES** y **15 capturas DESPUÉS**.
- **Responsive 7 perfiles:** Validados matemáticamente `720×1280`, `1080×1920`, `1080×2340 + notch`, `1080×2400 + punch-hole`, Moto G04 `720×1612 + 79 px cutout`, `1536×2048` Tablet y `1280×720` Windows.
- **Artefactos compilados:**
  - **Android `.aab` firmado (listo para Play Console):** `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.9-v32.aab` (`78.625.817 bytes` / `74,98 MB`, `jar verified.`).
  - **Windows x64 ejecutable:** `D:\CapyBattle_Studio\playtest\CapyBattle-Windows-2.0.0-beta.9\CapyBattle.exe` (`238,28 MB` carpeta, humo 5 s **PASS** con `0` errores).

---

## 3. Pendientes Explícitos Antes de Promover de Beta Cerrada a Producción Pública

1. **Subida manual de `v32` a Prueba Cerrada (Alpha) en Google Play Console (`PENDIENTE`):** Por política de seguridad no se publica automáticamente; el `.aab` firmado está listo en `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.9-v32.aab`.
2. **Sesión de prueba física en Moto G04 y gama variada (`BLOQUEADO` / `PENDIENTE`):** La instalación directa por `adb` en el Moto G04 conectado falló por `INSTALL_FAILED_UPDATE_INCOMPATIBLE` (firma de Play Store ya instalada) + pantalla bloqueada; se recomienda actualizar vía **Prueba Cerrada de Play Store** siguiendo [ANDROID_TESTER_MATRIX.md](file:///D:/CapyBattle_Studio/docs/production/ANDROID_TESTER_MATRIX.md).
3. **Despliegue backend SSO NOVVIN en la Mini-PC `192.168.18.22` (`PENDIENTE`):** Requiere ejecutar el despliegue desde un equipo con la clave SSH `conectate_mini_ed25519` y activar `CAPY_BATTLE_SSO_ENABLED=1` + `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.

---

## 4. Veredicto Honesto de Preparación para Beta

- **Beta Cerrada (Google Play Closed Testing + Windows x64):** **LISTO PARA SUBIR Y PROBAR CON TESTERS (`2.0.0-beta.9` / `versionCode 32`).**
- **Producción Pública masiva:** **PARCIAL / PENDIENTE** de completar la sesión física de 15–30 min en Android desde Prueba Cerrada (incluyendo compra sandbox y termales) y la activación del backend NOVVIN SSO en la Mini-PC.
