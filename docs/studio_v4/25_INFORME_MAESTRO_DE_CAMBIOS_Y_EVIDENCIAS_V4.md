# CAPY-BATTLE STUDIO V4 — ENTREGABLE 25: INFORME MAESTRO DE CAMBIOS Y EVIDENCIAS

**Proyecto:** `CAPY-BATTLE` (`com.novvin.capybattle`) · Unity `6000.3.29f1` · Rama `main`  
**Dirección Artística:** *Santuario Imperial de Jade, Cedro y Ámbar*  
**Garantía de Invariantes:** `0` alteraciones a daño, HP, cadencias, costos de maná, oleadas, precios, probabilidades gacha, esquema `PlayerSavePayload`, checksum HMAC o contratos de servidor `https://conectate.tail9b267c.ts.net`.  
**Estado:** Informe histórico de `fdf0f21` y empaquetado de la v41. La auditoría de entrega registra las verificaciones de la revisión actual.

---

## 1. Resumen Ejecutivo Cuantitativo

| Indicador Verificado | Resultado Real Medido | Evidencia |
| --- | --- | --- |
| **Casos de la matriz visual** | **`50,479` IDs de casos** (`V4-REF-00001` .. `V4-REF-50479`) | [`studio_v4_refinements_catalog.csv`](file:///D:/CapyBattle_Studio/docs/studio_v4/studio_v4_refinements_catalog.csv) · [`21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md) |
| **Composiciones / estados auditados** | **124 composiciones** (`COMP-001` .. `COMP-124`) + 14 problemas raíz | [`01_AUDITORIA_VISUAL_TOTAL_E_INVENTARIO_120_ESTADOS.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/01_AUDITORIA_VISUAL_TOTAL_E_INVENTARIO_120_ESTADOS.md) |
| **Nuevas animaciones de héroes (`*_idle`)** | **24 nuevas tiras 8-frame** (25/25 héroes con ciclo idle real) | [`StudioV4ArtSynthesizer.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/StudioV4ArtSynthesizer.cs) |
| **Nuevas animaciones enemigos/jefes (`*_walk`)** | **5 tiras 8-frame** (*AshShaman, VoidStalker, VenomHydra, MagmaEmperor, EclipseSovereign*) | [`PortraitMatch.CombatDepth.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Scripts/Core/PortraitMatch.CombatDepth.cs) |
| **Nuevas arenas 2.5D y arte UI pintado** | `ArenaRuinsV4`, `ArenaAstralV4`, `HubBackdropV4`, `PedestalStoneV4`, `TacticalRingV4`, 6×`ClassBadge_*`, `VictoryCrestV4`, `DefeatCrestV4`, `BossAlertBannerV4`, `BannerTreasuryV4`, `LightRayBeamV4`, `VignetteFrameV4`, `StarCrownGoldV4` | [`CapyArtImporter.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/CapyArtImporter.cs) |
| **Pruebas Automatizadas Totales** | **167 / 167 aprobadas (0 fallos, 0 omitidas)**: Backend `5/5`, EditMode `43/43`, PlayMode `119/119` | [`StudioV4VisualAuditEditTests.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Tests/EditMode/StudioV4VisualAuditEditTests.cs) · [`StudioV4VisualOverhaulPlaytest.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Tests/PlayMode/StudioV4VisualOverhaulPlaytest.cs) |
| **Capturas GPU `1080×1920` Verificadas** | **20 / 20 capturas de referencia** disponibles en Git | [`VISOR_COMPARATIVO_STUDIO_V4.html`](file:///D:/CapyBattle_Studio/playtest/studio_v4_comparison/VISOR_COMPARATIVO_STUDIO_V4.html) |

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
   - [`studio_v4_refinements_catalog.csv`](file:///D:/CapyBattle_Studio/docs/studio_v4/studio_v4_refinements_catalog.csv) (`50,479` filas)
   - [`21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md)
   - [`23_AUDITORIA_DE_RENDIMIENTO_Y_CALIDAD_TECNICA_V4.md`](file:///D:/CapyBattle_Studio/docs/studio_v4/23_AUDITORIA_DE_RENDIMIENTO_Y_CALIDAD_TECNICA_V4.md)
   - [`VISOR_COMPARATIVO_STUDIO_V4.html`](file:///D:/CapyBattle_Studio/playtest/studio_v4_comparison/VISOR_COMPARATIVO_STUDIO_V4.html)

---

## 3. Empaquetado Android Verificado (`v41` · `2.0.0-beta.18`)

| Artefacto | Ruta | Tamaño | SHA-256 | Verificación |
| --- | --- | ---: | --- | --- |
| **Bundle Play Store (`.aab` firmado)** | [`00_CapyBattle-PlayStore-2.0.0-beta.18-v41.aab`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/00_CapyBattle-PlayStore-2.0.0-beta.18-v41.aab) | `89,086,927` bytes (`84.96 MB`) | `32c6b461276744df3d3de31925df13cd01b4b0f7bf1eedc6787ef7939aeda35c` | `jarsigner -verify`: `jar verified.` · `dependencies.pb`: `androidx.fragment:1.6.2` presente (`1.0.0`/`1.1.0` ausentes) |
| **Instalable Pruebas (`.apk` Studio V4)** | [`CapyBattle-StudioV4-Playtest-2.0.0-beta.18-v41.apk`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/CapyBattle-StudioV4-Playtest-2.0.0-beta.18-v41.apk) | `89,137,055` bytes (`85.01 MB`) | `0b03ca9d7c7bbcd11e87f3f6352951a0115732e1b8b1fb6bb6ca818d19a7fbfe` | Copia idéntica en `CapyBattle-Playtest-2.0.0-beta.18-v41.apk` |

- Notas para subida: [`LEEME_SUBIR_A_GOOGLE_PLAY.txt`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/LEEME_SUBIR_A_GOOGLE_PLAY.txt)
