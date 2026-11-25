# CAPY-BATTLE STUDIO V4 — ENTREGABLE 25: INFORME MAESTRO DE CAMBIOS Y EVIDENCIAS

**Proyecto:** `CAPY-BATTLE` (`com.novvin.capybattle`) · Unity `6000.3.29f1` · Rama `main`  
**Dirección Artística:** *Santuario Imperial de Jade, Cedro y Ámbar*  
**Garantía de Invariantes:** `0` alteraciones a daño, HP, cadencias, costos de maná, oleadas, precios, probabilidades gacha, esquema `PlayerSavePayload`, checksum HMAC o contratos de servidor `https://conectate.tail9b267c.ts.net`.  
**Estado:** Certificado Studio V4 final (`2.0.0-beta.19`, `versionCode 42`) · Pruebas `169 / 169` aprobadas · Emulador Android API 36 verificado.

---

## 1. Resumen Ejecutivo Cuantitativo

| Indicador Verificado | Resultado Real Medido | Evidencia |
| --- | --- | --- |
| **Casos de la matriz visual** | **`50,603` registros únicos** (`1,349` atómicos directos + `49,254` matriz estado/viewport/bioma/calidad en **16 categorías**; `0` duplicados, `0` celdas vacías) | [`studio_v4_refinements_catalog.csv`](file:///D:/CapyBattle_Studio/docs/studio_v4/studio_v4_refinements_catalog.csv) · [`21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md) |
| **Composiciones / estados auditados** | **124 composiciones** (`COMP-001` .. `COMP-124`) + 14 problemas raíz | [`01_AUDITORIA_VISUAL_TOTAL_E_INVENTARIO_120_ESTADOS.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/01_AUDITORIA_VISUAL_TOTAL_E_INVENTARIO_120_ESTADOS.md) |
| **Nuevas animaciones de héroes (`*_idle`)** | **24 nuevas tiras 8-frame** (25/25 héroes con ciclo idle real) | [`StudioV4ArtSynthesizer.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/StudioV4ArtSynthesizer.cs) |
| **Nuevas animaciones enemigos/jefes (`*_walk`)** | **5 tiras 8-frame** (*AshShaman, VoidStalker, VenomHydra, MagmaEmperor, EclipseSovereign*) | [`PortraitMatch.CombatDepth.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.CombatDepth.cs) |
| **Nuevas arenas 2.5D y arte UI pintado** | `ArenaRuinsV4`, `ArenaAstralV4`, `HubBackdropV4`, `PedestalStoneV4`, `TacticalRingV4`, 6×`ClassBadge_*`, `VictoryCrestV4`, `DefeatCrestV4`, `BossAlertBannerV4`, `BannerTreasuryV4`, `LightRayBeamV4`, `VignetteFrameV4`, `StarCrownGoldV4` (`0` activos sin uso) | [`CapyArtImporter.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/CapyArtImporter.cs) · [`22_AUDITORIA_EXHAUSTIVA_RECURSOS_Y_50K_REFINAMIENTOS_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/22_AUDITORIA_EXHAUSTIVA_RECURSOS_Y_50K_REFINAMIENTOS_V4.md) |
| **Pruebas Automatizadas Totales** | **169 / 169 aprobadas (0 fallos, 0 omitidas)**: Backend `5/5` (`762.6 ms`), EditMode `43/43` (vs servidor HTTP efímero NOVVIN, `1.45 s`), PlayMode GPU `121/121` (`170.46 s`) | [`StudioV4VisualAuditEditTests.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Tests/EditMode/StudioV4VisualAuditEditTests.cs) · [`StudioV4VisualOverhaulPlaytest.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Tests/PlayMode/StudioV4VisualOverhaulPlaytest.cs) |
| **Capturas GPU `1080×1920` Verificadas** | **20 / 20 capturas regeneradas** e inspeccionadas visualmente + **4 capturas Android OS 16 (API 36)** `1080×2340` en [`android_runtime_v4`](file:///D:/CapyBattle_Studio/playtest/android_runtime_v4) | [`VISOR_COMPARATIVO_STUDIO_V4.html`](file:///D:/CapyBattle_Studio/playtest/studio_v4_comparison/VISOR_COMPARATIVO_STUDIO_V4.html) |

---

## 2. Desglose de Entregables Studio V4

1. **Auditoría, Sistema de Diseño y Prototipos Interactivos:**
   - [`01_AUDITORIA_VISUAL_TOTAL_E_INVENTARIO_120_ESTADOS.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/01_AUDITORIA_VISUAL_TOTAL_E_INVENTARIO_120_ESTADOS.md)
   - [`02_DIRECCION_ARTISTICA_DESIGN_SYSTEM_Y_REFERENCIAS.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/02_DIRECCION_ARTISTICA_DESIGN_SYSTEM_Y_REFERENCIAS.md)
   - [`03_WIREFRAMES_MOCKUPS_Y_PROTOTIPOS_V4.html`](file:///D:/CapyBattle_Studio/docs/studio_v4/03_WIREFRAMES_MOCKUPS_Y_PROTOTIPOS_V4.html)
2. **Pipeline de Arte, Shaders y Sintetizador Editorial:**
   - [`CapyUiSheen.shader`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Resources/CapyStory/Shaders/CapyUiSheen.shader) (shader UGUI con `_ClipRect`, `_SheenColor`, `_SheenSpeed`, `_SheenIntensity` y `_ReducedMotion`)
   - [`CapySpriteFX.shader`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Resources/CapyStory/Shaders/CapySpriteFX.shader) (conserva `_FlashAmount` e incorpora `_RimColor`, `_RimStrength`, `_Desaturate`)
   - [`CapyArtImporter.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/CapyArtImporter.cs) (compresión Android `ASTC_6x6` a `2048px` para `ArenaRuinsV4`, `ArenaAstralV4`, `HubBackdropV4`)
   - [`StudioV4ArtSynthesizer.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/StudioV4ArtSynthesizer.cs)
3. **Núcleo UI & Combate Visual en Unity (`CapyMergeDefense.Core`):**
   - [`PortraitMatch.CombatHud.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.CombatHud.cs): Malla única esculpida de **7 capas 2.5D** en `CombatPlateGraphic` (contorno obsidiana, bisel dorado metálico, labio inferior 3D, gradiente vertical de 2 paradas, surco interior, bisel especular superior y 4 remaches diamante).
   - [`PortraitMatch.UiKit.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.UiKit.cs): `EnhancedButtonMotion` de **7 estados** (`Normal`, `Hover`, `Pressed`, `Selected`, `Disabled`, `Charging`, `Confirmed`) respetando `IsReducedMotionPreferred` + ayudas `ClassBadgeKey`, `ClassBadgeTex` y `CreateUiSheenMaterial`.
   - [`PortraitMatch.StudioV4Visuals.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.StudioV4Visuals.cs): Controlador maestro Studio V4 — toggle persistente `Reducir movimiento` (`CAPY_REDUCED_MOTION`), haces volumétricos y viñeta de Lobby/Arena, sheen en botón principal `¡JUGAR!`, anillo arcano rotatorio, modulador determinista de **14 estados** de héroe (sin `UnityEngine.Random`), Heraldo de Jefe (`BossAlertBannerV4`) y Teatro de Resultados (`VictoryCrestV4` / `DefeatCrestV4` / 3× `StarCrownGoldV4`).
   - Integraciones directas en [`Market.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Market.cs), [`Boutique.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Boutique.cs), [`Collection.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Collection.cs), [`Presentation.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Presentation.cs), [`ProgressionAndEconomy.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.ProgressionAndEconomy.cs), [`PurchaseCelebration.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.PurchaseCelebration.cs), [`Refuge.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Refuge.cs), [`Story.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Story.cs), [`Encounter.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Encounter.cs), [`Modes.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Modes.cs), [`CombatDepth.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.CombatDepth.cs) y [`PortraitMatch.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.cs).
4. **Registro Cuantitativo, Comparativa Interactiva y Auditoría Técnica:**
   - [`studio_v4_refinements_catalog.csv`](file:///D:/CapyBattle_Studio/docs/studio_v4/studio_v4_refinements_catalog.csv) (`50,603` filas únicas: `1,349` atómicos directos + `49,254` matriz)
   - [`21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md)
   - [`22_AUDITORIA_EXHAUSTIVA_RECURSOS_Y_50K_REFINAMIENTOS_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/22_AUDITORIA_EXHAUSTIVA_RECURSOS_Y_50K_REFINAMIENTOS_V4.md)
   - [`23_AUDITORIA_DE_RENDIMIENTO_Y_CALIDAD_TECNICA_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/23_AUDITORIA_DE_RENDIMIENTO_Y_CALIDAD_TECNICA_V4.md)
   - [`VISOR_COMPARATIVO_STUDIO_V4.html`](file:///D:/CapyBattle_Studio/playtest/studio_v4_comparison/VISOR_COMPARATIVO_STUDIO_V4.html)

---

## 3. Empaquetado Android Verificado (`v42` · `2.0.0-beta.19`) y Pruebas Reales en Emulador API 36

El último `versionCode` subido en Google Play Console comprobado es `37` (`2.0.0-beta.14`), por lo que **`versionCode 42` (`2.0.0-beta.19`)** queda disponible y libre de colisiones.

| Artefacto | Ruta | Tamaño | SHA-256 | Verificación |
| --- | --- | ---: | --- | --- |
| **Bundle Play Store (`.aab` firmado `ARM64`)** | [`00_CapyBattle-PlayStore-2.0.0-beta.19-v42.aab`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/00_CapyBattle-PlayStore-2.0.0-beta.19-v42.aab) | `89,087,080` bytes (`84.96 MB`) | `fea6ded5daa02862f0724a48dba8bd45cf85373c4a6114154571c054948ffb1a` | `jarsigner -verify`: `jar verified.` · `base/lib/arm64-v8a/libil2cpp.so` presente (`x86_64` ausente) · `dependencies.pb`: `androidx.fragment:1.6.2` |
| **Instalable Híbrido Pruebas (`.apk` `ARM64 \| x86_64`)** | [`CapyBattle-StudioV4-Playtest-2.0.0-beta.19-v42.apk`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/CapyBattle-StudioV4-Playtest-2.0.0-beta.19-v42.apk) | `108,981,287` bytes (`103.93 MB`) | `dfec83d87d92011fd9067dbca7212fc7e20f7845fdba430958fa5831c20bace9` | Copia idéntica en `CapyBattle-Playtest-2.0.0-beta.19-v42.apk` · `apksigner verify` `RC=0` (esquema v2, 1 firmante) · `aapt2`: `com.novvin.capybattle` `versionCode=42` `targetSdk=36` |

- **Verificación en vivo en `NovvinPlay182Api36` (Android 16, API 36, `1080×2340`, `x86_64`):** `PID 5001` activo sin cierres (`0` crashes, `0` errores Unity en `logcat`), `TOTAL PSS: 165,823 KiB`, `Native Heap: 30,900 KiB`, capturas inspeccionadas en [`android_runtime_v4`](file:///D:/CapyBattle_Studio/playtest/android_runtime_v4).
- **Notas para subida:** [`LEEME_SUBIR_A_GOOGLE_PLAY.txt`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/LEEME_SUBIR_A_GOOGLE_PLAY.txt)
