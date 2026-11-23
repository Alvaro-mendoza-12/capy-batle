# CAPY-BATTLE — Lista de Verificación de Preparación para Lanzamiento Beta (`2.0.0-beta.11` / `v34`)

**Fecha:** 2026-11-22  
**Producto:** `Capy Battle` (`com.novvin.capybattle`)  
**Versión Release Candidate:** **`2.0.0-beta.11`** (`AndroidBundleVersionCode: 34`)  
**Rama Git:** `studio/cycle-6-gameplay-economy` (desde `studio/commercial-transformation` `7a0237c`, preservando `main` `77ed038`)  
**Google Play Console App ID:** `4975611871161262626` · Developer ID: `5025597328346542588`

---

## 1. Requisitos Técnicos y de Políticas Google Play (2026)

| Requisito | Estado | Evidencia Verificada en `v33` |
|---|---|---|
| **Target SDK Android 16 (API 36)** | **COMPLETADO Y VERIFICADO** | `v33-aab-manifest.xml`: `targetSdkVersion="36"`, `minSdkVersion="25"` |
| **Arquitectura ARM64 (64-bit) + IL2CPP** | **COMPLETADO Y VERIFICADO** | `Native ABIs: ['arm64-v8a']` |
| **Google Play Billing Library ≥ 8.0** | **COMPLETADO Y VERIFICADO** | `billing.properties`: **`billing_client=8.3.0`** |
| **8 Productos Únicos ACTIVOS + Boutique 18 Cosméticos (0 azar pago)** | **COMPLETADO Y VERIFICADO** | 8 SKUs activos en Play Console + 18 cosméticos directos con vista previa en vivo, 0 cajas aleatorias de pago, sin muros P2W |
| **Confirmación explícita + persistencia antes de consumir + reembolsos** | **COMPLETADO Y VERIFICADO** | Modal de confirmación previo, recibos v21/v22 antes de `consume`, botón `Reembolsos` visible |
| **Pantallas ultra-altas, tablets y sin bloqueo portrait** | **COMPLETADO Y VERIFICADO** | `androidMaxAspectRatio=2.5`, `unity.render-outside-safearea=true`, `android.hardware.screen.portrait required="false"` |
| **Permisos mínimos estrictos** | **COMPLETADO Y VERIFICADO** | Solo 4 permisos: `VIBRATE`, `INTERNET`, `ACCESS_NETWORK_STATE`, `com.android.vending.BILLING` |
| **Firma criptográfica Upload Keystore (fuera de Git)** | **COMPLETADO Y VERIFICADO** | `jarsigner -verify -certs` = **`exit=0`** (`jar verified.`), 0 secretos en repo |

---

## 2. Artefactos Listos para Evaluación Beta (`2.0.0-beta.11` / `v34`)

- **Android `.aab` firmado (listo para subir manualmente a Prueba Cerrada en Play Console):**  
  `D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.11-v34.aab` (`jar verified.`, API 36, ARM64, Billing `8.3.0`).
- **Windows x64 ejecutable (listo para pruebas en PC):**  
  `D:\CapyBattle_Studio\playtest\CapyBattle-Windows-2.0.0-beta.11\CapyBattle.exe` (humo 5 s PASS con `0` errores).
- **Evidencia QA y visual:** **138/138 pruebas PASS** (`31` EditMode + `107` PlayMode) + `13` capturas GPU comerciales (`playtest/audit-commercial-after/01..13.png`) + simulación determinista `6×6` (`playtest/logs/economy_simulation_6x6.json`) + simulación de maná `60/120/300 s` (`playtest/logs/mana_pacing_60_120_300.json`).

---

## 3. Pendientes Externos Explícitos (Requieren Acción Humana)

1. **Subida manual de `v33` a Prueba Cerrada (Alpha) en Google Play Console (`PENDIENTE`).**
2. **Pruebas humanas en dispositivos físicos Android (Moto G04 + gama variada — `PENDIENTE` / `BLOQUEADO` por firma Play previa en USB):** evaluar sesiones de 15–30 min, claridad de mecánicas sin guía externa, termales y compra de prueba con cuenta de licencia Google Play.
3. **Despliegue por SSH del backend SSO NOVVIN en Mini-PC `192.168.18.22` (`PENDIENTE`):** requiere clave `conectate_mini_ed25519` + `CAPY_BATTLE_SSO_ENABLED=1` + `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.
4. **Opcional futuro (P3):** animaciones cuadro por cuadro dedicadas para el caminar de las 3 nuevas skins (*Samurái/Astral/Pirata*) y generación de 3 stickers ilustrados propios para Emotes cuando se renueve la cuota de generación de imágenes (actualmente los 3 Emotes funcionan en vivo con arte temático + burbuja animada + audio propio).
