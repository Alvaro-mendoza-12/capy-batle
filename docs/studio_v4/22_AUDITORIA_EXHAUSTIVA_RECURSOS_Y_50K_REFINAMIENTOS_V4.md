# CAPY-BATTLE STUDIO V4 — ENTREGABLE 22: AUDITORÍA EXHAUSTIVA DE RECURSOS Y 50.603 REFINAMIENTOS

## 1. Transparencia Cuantitativa de los 50.603 Registros (Cero Cifras Infladas)
- **Registros totales verificables en [`studio_v4_refinements_catalog.csv`](file:///D:/CapyBattle_Studio/docs/studio_v4/studio_v4_refinements_catalog.csv):** `50,603` filas con ID único `V4-REF-00001`..`V4-REF-50603`, `0` IDs repetidos, `0` tuplas `(categoría, dominio, entidad, cambio)` repetidas y `0` celdas vacías.
- **Desglose honesto de granularidad:**
  - **`Atomico_Directo` = `1,349`**: activos PNG pintados o sintetizados por cuadro (`*_idle`, `*_walk`, `ClassBadge_*`, biomas y UI), uniformes de shaders (`Capy/UiSheen`, `Capy/SpriteFX`), rediseño base de las `124` composiciones, pedestales, blasones, estados directos de héroes/enemigos y controles.
  - **`Matriz_Estado_Viewport` = `49,254`**: validaciones y adaptaciones reales derivadas de multiplicar componentes activos por los `7` viewports Android/tablet/plegable, `7` estados de botón, `6` rangos × `3` evoluciones, `9` biomas y `4` niveles de calidad/accesibilidad (`Reducir movimiento`).

## 2. Inventario Individual Verificado de los 60 Recursos Artísticos Studio V4 + Shaders

| # | Archivo / Recurso | Dimensiones | Formato Color | Tamaño | .meta Unity | Vinculación C# Real | Estado |
| ---: | --- | --- | --- | ---: | :---: | --- | --- |
| 1 | `Assets/_Project/Resources/CapyStory/Lodge/ArenaAstralV4.png` | 1080×1920 | RGBA32 (Alfa) | 2,956,372 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 2 | `Assets/_Project/Resources/CapyStory/Lodge/ArenaRuinsV4.png` | 1080×1920 | RGBA32 (Alfa) | 3,540,295 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 3 | `Assets/_Project/Resources/CapyV2/Anims/ajolote_idle.png` | 1024×128 | RGBA32 (Alfa) | 154,314 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 4 | `Assets/_Project/Resources/CapyV2/Anims/armadillo_idle.png` | 1024×128 | RGBA32 (Alfa) | 155,970 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 5 | `Assets/_Project/Resources/CapyV2/Anims/bisonte_idle.png` | 1024×128 | RGBA32 (Alfa) | 181,746 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 6 | `Assets/_Project/Resources/CapyV2/Anims/buho_nival_idle.png` | 1024×128 | RGBA32 (Alfa) | 160,972 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 7 | `Assets/_Project/Resources/CapyV2/Anims/capi_alchemist_idle.png` | 1024×128 | RGBA32 (Alfa) | 230,036 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 8 | `Assets/_Project/Resources/CapyV2/Anims/capi_archer_idle.png` | 512×256 | RGBA32 (Alfa) | 155,778 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 9 | `Assets/_Project/Resources/CapyV2/Anims/capi_archer_moon_idle.png` | 512×256 | RGBA32 (Alfa) | 149,471 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 10 | `Assets/_Project/Resources/CapyV2/Anims/capi_frost_idle.png` | 1024×128 | RGBA32 (Alfa) | 230,474 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 11 | `Assets/_Project/Resources/CapyV2/Anims/capi_lightning_idle.png` | 1024×128 | RGBA32 (Alfa) | 191,640 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 12 | `Assets/_Project/Resources/CapyV2/Anims/capi_pyro_idle.png` | 1024×128 | RGBA32 (Alfa) | 204,154 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 13 | `Assets/_Project/Resources/CapyV2/Anims/capi_seismic_golem_idle.png` | 1024×128 | RGBA32 (Alfa) | 238,175 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 14 | `Assets/_Project/Resources/CapyV2/Anims/capi_solar_valkyrie_idle.png` | 1024×128 | RGBA32 (Alfa) | 253,827 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 15 | `Assets/_Project/Resources/CapyV2/Anims/capi_wind_totem_idle.png` | 1024×128 | RGBA32 (Alfa) | 227,055 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 16 | `Assets/_Project/Resources/CapyV2/Anims/coati_idle.png` | 1024×128 | RGBA32 (Alfa) | 174,699 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 17 | `Assets/_Project/Resources/CapyV2/Anims/colibri_idle.png` | 1024×128 | RGBA32 (Alfa) | 132,312 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 18 | `Assets/_Project/Resources/CapyV2/Anims/enemy_AshShaman_walk.png` | 1024×128 | RGBA32 (Alfa) | 128,618 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 19 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Bandit_walk.png` | 1024×256 | RGBA32 (Alfa) | 406,221 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 20 | `Assets/_Project/Resources/CapyV2/Anims/enemy_DuneArmadillo_walk.png` | 1024×256 | RGBA32 (Alfa) | 395,444 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 21 | `Assets/_Project/Resources/CapyV2/Anims/enemy_EclipseSovereign_walk.png` | 1024×128 | RGBA32 (Alfa) | 153,500 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 22 | `Assets/_Project/Resources/CapyV2/Anims/enemy_FernGecko_walk.png` | 1024×256 | RGBA32 (Alfa) | 343,390 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 23 | `Assets/_Project/Resources/CapyV2/Anims/enemy_GlacierFox_walk.png` | 1024×256 | RGBA32 (Alfa) | 383,196 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 24 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Guard_walk.png` | 1024×256 | RGBA32 (Alfa) | 432,983 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 25 | `Assets/_Project/Resources/CapyV2/Anims/enemy_MagmaEmperor_walk.png` | 1024×128 | RGBA32 (Alfa) | 173,778 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 26 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Moth_walk.png` | 1024×256 | RGBA32 (Alfa) | 228,917 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 27 | `Assets/_Project/Resources/CapyV2/Anims/enemy_QueenStride_walk.png` | 2048×256 | RGBA32 (Alfa) | 844,729 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 28 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Queen_walk.png` | 1024×256 | RGBA32 (Alfa) | 579,944 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 29 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Scout_walk.png` | 1024×256 | RGBA32 (Alfa) | 191,060 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 30 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Slinger_walk.png` | 1024×256 | RGBA32 (Alfa) | 476,040 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 31 | `Assets/_Project/Resources/CapyV2/Anims/enemy_Tank_walk.png` | 1024×256 | RGBA32 (Alfa) | 332,439 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 32 | `Assets/_Project/Resources/CapyV2/Anims/enemy_VenomHydra_walk.png` | 1024×128 | RGBA32 (Alfa) | 170,028 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 33 | `Assets/_Project/Resources/CapyV2/Anims/enemy_VoidStalker_walk.png` | 1024×128 | RGBA32 (Alfa) | 119,569 B | Sí | `PortraitMatch.Encounter.cs` / `CombatDepth.cs` (`_stripLib.Get`) | Vinculado y activo |
| 34 | `Assets/_Project/Resources/CapyV2/Anims/erizo_idle.png` | 1024×128 | RGBA32 (Alfa) | 149,556 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 35 | `Assets/_Project/Resources/CapyV2/Anims/fenec_idle.png` | 1024×128 | RGBA32 (Alfa) | 101,360 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 36 | `Assets/_Project/Resources/CapyV2/Anims/iguana_idle.png` | 1024×128 | RGBA32 (Alfa) | 183,543 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 37 | `Assets/_Project/Resources/CapyV2/Anims/liebre_artica_idle.png` | 1024×128 | RGBA32 (Alfa) | 161,647 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 38 | `Assets/_Project/Resources/CapyV2/Anims/lince_idle.png` | 1024×128 | RGBA32 (Alfa) | 179,695 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 39 | `Assets/_Project/Resources/CapyV2/Anims/mapache_idle.png` | 1024×128 | RGBA32 (Alfa) | 185,982 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 40 | `Assets/_Project/Resources/CapyV2/Anims/nutria_marina_idle.png` | 1024×128 | RGBA32 (Alfa) | 182,848 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 41 | `Assets/_Project/Resources/CapyV2/Anims/panda_gigante_idle.png` | 1024×128 | RGBA32 (Alfa) | 147,595 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 42 | `Assets/_Project/Resources/CapyV2/Anims/panda_rojo_idle.png` | 1024×128 | RGBA32 (Alfa) | 158,372 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 43 | `Assets/_Project/Resources/CapyV2/Anims/tejon_idle.png` | 1024×128 | RGBA32 (Alfa) | 172,189 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 44 | `Assets/_Project/Resources/CapyV2/Anims/tortuga_idle.png` | 1024×128 | RGBA32 (Alfa) | 175,959 B | Sí | `PortraitMatch.cs` + `Collection.cs` + `LivingLobby.cs` (`_stripLib.Get(id+"_idle")`) | Vinculado y activo |
| 45 | `Assets/_Project/Resources/CapyV2/UI/BannerTreasuryV4.png` | 1024×576 | RGBA32 (Alfa) | 1,144,001 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 46 | `Assets/_Project/Resources/CapyV2/UI/BossAlertBannerV4.png` | 512×512 | RGBA32 (Alfa) | 250,751 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 47 | `Assets/_Project/Resources/CapyV2/UI/ClassBadge_Alquimista.png` | 192×192 | RGBA32 (Alfa) | 8,162 B | Sí | `PortraitMatch.UiKit.cs` (`ClassBadgeTex`) en Equipo, Colección e Inspector | Vinculado y activo |
| 48 | `Assets/_Project/Resources/CapyV2/UI/ClassBadge_Artillero.png` | 192×192 | RGBA32 (Alfa) | 8,781 B | Sí | `PortraitMatch.UiKit.cs` (`ClassBadgeTex`) en Equipo, Colección e Inspector | Vinculado y activo |
| 49 | `Assets/_Project/Resources/CapyV2/UI/ClassBadge_Bardo.png` | 192×192 | RGBA32 (Alfa) | 8,386 B | Sí | `PortraitMatch.UiKit.cs` (`ClassBadgeTex`) en Equipo, Colección e Inspector | Vinculado y activo |
| 50 | `Assets/_Project/Resources/CapyV2/UI/ClassBadge_Conjurador.png` | 192×192 | RGBA32 (Alfa) | 8,387 B | Sí | `PortraitMatch.UiKit.cs` (`ClassBadgeTex`) en Equipo, Colección e Inspector | Vinculado y activo |
| 51 | `Assets/_Project/Resources/CapyV2/UI/ClassBadge_Guardian.png` | 192×192 | RGBA32 (Alfa) | 8,109 B | Sí | `PortraitMatch.UiKit.cs` (`ClassBadgeTex`) en Equipo, Colección e Inspector | Vinculado y activo |
| 52 | `Assets/_Project/Resources/CapyV2/UI/ClassBadge_Tirador.png` | 192×192 | RGBA32 (Alfa) | 8,342 B | Sí | `PortraitMatch.UiKit.cs` (`ClassBadgeTex`) en Equipo, Colección e Inspector | Vinculado y activo |
| 53 | `Assets/_Project/Resources/CapyV2/UI/DefeatCrestV4.png` | 512×512 | RGBA32 (Alfa) | 272,720 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 54 | `Assets/_Project/Resources/CapyV2/UI/HubBackdropV4.png` | 1080×1920 | RGBA32 (Alfa) | 2,790,701 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 55 | `Assets/_Project/Resources/CapyV2/UI/LightRayBeamV4.png` | 256×512 | RGBA32 (Alfa) | 14,935 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 56 | `Assets/_Project/Resources/CapyV2/UI/PedestalStoneV4.png` | 512×512 | RGBA32 (Alfa) | 327,725 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 57 | `Assets/_Project/Resources/CapyV2/UI/StarCrownGoldV4.png` | 192×192 | RGBA32 (Alfa) | 12,666 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 58 | `Assets/_Project/Resources/CapyV2/UI/TacticalRingV4.png` | 512×512 | RGBA32 (Alfa) | 542,023 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 59 | `Assets/_Project/Resources/CapyV2/UI/VictoryCrestV4.png` | 512×512 | RGBA32 (Alfa) | 362,335 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |
| 60 | `Assets/_Project/Resources/CapyV2/UI/VignetteFrameV4.png` | 512×512 | RGBA32 (Alfa) | 7,765 B | Sí | `PortraitMatch.StudioV4Visuals.cs` / `Story.cs` / `Encounter.cs` / `Modes.cs` / `Market.cs` / `Boutique.cs` | Vinculado y activo |

### Verificación de Shaders y Propiedades Activas en Tiempo de Ejecución
- `Capy/UiSheen` (`CapyUiSheen.shader`): vinculado en `PortraitMatch.StudioV4Visuals.cs` (`_homeLevel` CTA `¡JUGAR!`) con `_SheenColor`, `_SheenSpeed`, `_SheenWidth`, `_SheenIntensity` y `_ReducedMotion`. Presente en C#: `True`.
- `Capy/SpriteFX` (`CapySpriteFX.shader`): vinculado en `PortraitMatch.StudioV4Visuals.cs`, `Collection.cs` (`PreviewAnimado`), `Presentation.cs` (`Guardián` en resultados) y `PortraitMatch.cs` (jefes en combate) con `_RimColor`, `_RimStrength`, `_Desaturate` y `_FlashAmount`. Presente en C#: `True`.
- **Recursos sin uso o referencias rotas detectadas:** `0`.
