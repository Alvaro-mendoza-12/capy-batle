# CAPY-BATTLE — Reporte de Aseguramiento de Calidad (QA) — Fase 16

**Fecha:** 2026-11-22  
**Versión auditada:** `2.0.0-beta.8` (`AndroidBundleVersionCode: 31`)  
**Rama:** `studio/beta-transformation` (basada en `origin/main` `8f45734`)  
**Evidencia verificada:** `playtest/logs/Final-v31-EditMode.xml`, `playtest/logs/Final-v31-PlayMode.xml`, `playtest/audit-before/` (69 capturas GPU), `playtest/audit-after/` (69 capturas GPU)

---

## 1. Resumen de Ejecución de Pruebas Automatizadas (Unity `6000.3.29f1`)

| Suite | Total | Aprobadas | Fallidas | Omitidas | Resultado |
|---|---:|---:|---:|---:|---|
| **EditMode** (`Final-v31-EditMode.xml`) | **25** | **25** | 0 | 0 | **100% PASS** |
| **PlayMode** (`Final-v31-PlayMode.xml`) | **98** | **98** | 0 | 0 | **100% PASS** |
| **TOTAL** | **123** | **123** | **0** | **0** | **100% PASS** |

---

## 2. Cobertura Verificada por Subsistemas

| Subsistema | Pruebas Clave Ejecutadas y Verificadas | Estado |
|---|---|---|
| **Compilación y Arquitectura C#** | Cero errores `CS`, cero referencias rotas tras reparar `CS1061` en `JourneyProfile.cs` | **PASS** |
| **Auditoría Geométrica UI (27 pantallas)** | `UiLayoutAuditPlaytest.AllPrimaryScreensHaveZeroButtonOverlapsAndValidTouchBounds` — verifica 0 solapamientos, márgenes `1080×1920` y área táctil mínima (`>= 54×50 px`) en Inicio, Modos, Defensa, Desafíos, Huerto, Equipo, Colección, Maestría, Eventos, Biomas, Liga, Mercado, Vestidor, Recarga, Ajustes (Sonido/Pantalla/Cuenta), Perfil, Avatares, Jardín, Paseo, Ficha Mascota, Ruta, Taller, Tómbola, Duelo de Liga y Asedio Solar | **PASS** |
| **Combate, Fusión, Arrastre y Pausa** | `DragAndDropFusesIntoTheCellUnderThePointer`, `PausingDragClearsGuideAndIgnoresOldReleaseAfterResume`, `OnlyArcherIsUnlockedForNewPlayersAndPauseCloseResumes`, `TwoTapsFuseOpeningPairAndPauseStopsCombat`, `ThermalPulseHitsNearbyEnemiesAndStopsDuringPause`, `FiftyDefeatsAndRestartsReuseTheEnemyPool` | **PASS** |
| **Balance de Campaña (`1-01` → `1-04` + `2-04`)** | `FullDefenseCanBeatTheBossAndPersistRewards` (5 semillas), `FirstDefenseCanBeWonWithTwoArchersAndNoPermanentUpgrades`, `CampaignTwoTowersChangesTheRulesAndPersistsTheCampaignOutcome`, `CampaignProgressionCurveStages1To4DeterministicSimulation` (8 corridas across `1-01..1-04`) | **PASS** |
| **Modos Especiales y Minijuegos** | `WaveCardsModeDeploysChosenCardAndAiCommanderPlaysAutonomously`, `BossRushAndCollectionAndFrameStripsAndAudioAreReady`, `FloodKeepsItsDailyRewardAfterClosingTheResults`, `TowersSpawnOnSeparateLanesAndCoopAidHasACooldown`, `JuncoJumpUsesSolidPlatformsAndSavesUnlocksWithoutRepeatingTheDailyPrize`, `RiverCrossingHasDistinctControlsThreeStagesAndDailyReward`, `GardenTrailValidatesMovesAndAwardsOnlyOnceAfterReturningHome`, `DailyWheelAwardsOneSavedPrizeAndDoesNotSpendASeed` | **PASS** |
| **SSO NOVVIN, Identidad y Avatares** | `CapyBattleAuthAndIdentityTests` + `CapyBattleBetaScenariosPlaytest` (Escenarios A–G: Invitado, PKCE SSO, foto NOVVIN de solo lectura independiente de avatares de juego, conflicto 409 con resolución segura, cierre de sesión no destructivo, gracia offline y migración de respaldo) | **PASS** |
| **Monetización Google Play Billing 8.3.0** | `CurrencyButtonsAndMarketReachFunctionalActions`, `MarketOfferShowsItsBenefitsAndCanOpenTheFeaturedCharacter`, verificación honesta sin anuncios falsos (`AdsReadinessService`) y verificación del `.aab` firmado con `billing.properties = 8.3.0` | **PASS** |
| **AudioMixer, Canvas Split y Telemetría** | `StudioArchitectureAudioMixerAndDynamicCanvasVerified` (`CapyMixer.mixer` 4 buses, `Recorte de la arena` con `Canvas` aislado, sombras activas, anti-recorte en `Invocar` y `Perfil`) + `LiveCombatPerformanceAndProfilerBenchmark` (180 fotogramas reales) | **PASS** |

---

## 3. Defectos Críticos Encontrados en Auditoría Real y Resueltos

| ID | Severidad | Hallazgo (Evidencia Real) | Causa Raíz | Resolución Verificada |
|---|---|---|---|---|
| **QA-001** | **P0 Bloqueante** | Error `CS1061` al compilar `origin/main` (`8f45734`) | `PortraitMatch.JourneyProfile.cs:51` asignaba `preserveAspect` sobre `RawImage` en lugar de `PortraitArtwork` | Asignación sobre `var profileAvatarArt = AddArt(...)` antes de guardarlo en `_profileAvatar`. **Verificado en EditMode 25/25.** |
| **QA-002** | **P0 Crítico UX** | Botón **`Invocar`** en combate y tutorial (`61_guia_invocar.png`, `06_campana_batalla_vfx.png`, `69_reina_con_escolta.png`) mostraba vacío `"Invocar"` y `"Costo: X maná"` | `resizeTextMinSize` (`34`/`24`) excedía la altura del `RectTransform` (`42`/`30`) con `VerticalWrapMode.Truncate` | Ajustadas alturas, `resizeTextMinSize` (`20`/`16`/`14`) y `VerticalWrapMode.Overflow` + contraste por estado. **Verificado visualmente en `audit-after/06`, `61`, `69` y por aserto automático.** |
| **QA-003** | **P0 Crítico UX** | **8 etiquetas invisibles** en `Perfil de guardián` (`36_perfil_guardian.png` BEFORE): `"GUARDIÁN DE JUNCO"`, `"Guardián · Nivel 1"`, `"Invitado"`, `"0 / 40 EXP"`, `"RUTA"`, `"ESTRELLAS"`, `"TROFEOS"`, `"Aguas de Junco"` y línea 2 de ID | `ProfileText` fijaba `resizeTextMinSize = resizeTextMaxSize = fontSize` en cajas bajas | Reemplazado por `resizeTextMinSize <= 15`, `VerticalWrapMode.Overflow` y maquetación calibrada dentro de `PanelFeatured`. **Verificado visualmente en `audit-after/36_perfil_guardian.png`.** |
| **QA-004** | **P1 Visual** | `Perfil` (bloques verdes CSS), `Avatares` (sin medallón), `Bandeja de combate` (teal plano) y `ArcadeKey` rompían cohesión artística | Componentes añadidos en sprints previos sin usar `CapyV2/UI` ni `StudioMedallion` | Unificados con `CreateStudioMedallion`, `HubCard`, `MakeButton`, `CombatPlateGraphic` índigo/oro y `AddHeaderRibbon` en `Ajustes`. **Verificado visualmente en `audit-after/`.** |
| **QA-005** | **P1 Combate** | Defensores/enemigos sin sombras de contacto y barras de vida enemigas casi invisibles sobre camino rosado | Faltaba `GroundShadow` en slots/enemigos y respaldo oscuro en `Salud` | Añadidas sombras en `_units[i]` y `_enemyShadowLayer`, marcos oscuros `PlumInk` con color dinámico (`Mint → Gold → Clay`) en barras de vida enemigas y velo de contraste de arena (`0.08` alfa sin romper pruebas de `_battleBackdrop.color`). **Verificado en `audit-after/69_reina_con_escolta.png` y 98/98 PlayMode.** |
| **QA-006** | **P1 Audio/Mobile** | `CapyMixer` inexistente (`null`), 2 SFX sin cablear (`sfx_summon`, `sfx_enemy_hit`), 432 PNGs sin override ASTC en `.meta` y 13 BGM/Amb en `DecompressOnLoad` | Postprocesador no reejecutado tras añadir overrides y sin asset `.mixer` | Creado `CapyMixer.mixer` (4 buses), cableados todos los SFX + cooldown anti-spam + `StudioMobileOptimizer`. **Verificado en runtime.** |
| **QA-007** | **P1 Balance** | Salto brusco `1-01 → 1-02` (+117% enemigos) | `BeginWave` abría `1-02` con `10, 12, 14, 16` | Suavizado `1-02` a `8, 10, 12, 14` (`44` total). **Verificado 8/8 en `balance_sim.json`.** |

---

## 4. Comparativa Visual GPU Verificada (`audit-before/` vs. `audit-after/`)

Todas las capturas clave se inspeccionaron directamente en render real `1080×1920` (sin inferir desde código):
- `02_lobby_living_t0.png`: Medallón dorado en chip de identidad + `"Ver estado"` del botón `Cofre` limpio y con contorno legible.
- `06_campana_batalla_vfx.png` & `61_guia_invocar.png`: Botón `Invocar` 100% legible en estado bloqueado y disponible; muelle inferior armonizado en índigo real + bisel dorado; sombras de contacto bajo los arqueros.
- `69_reina_con_escolta.png`: Sombras bajo todos los enemigos + barras de vida con marco oscuro perfectamente legibles sobre el camino rosado + botón `Invocar` claro.
- `36_perfil_guardian.png`: Transformación completa de bloques verdes con 8 textos invisibles a tarjeta de guardián comercial en índigo/oro con Medallón `Nv. 1`, todas las métricas visibles y cero desbordamientos en los marcos dorados.
- `74_galeria_de_avatares.png`: Medallón central con insignia `EVO I` y medallones por rareza/NOVVIN en toda la lista.
- `09_ajustes_novvin.png`: Nueva cinta ilustrada `Ajustes` y versión visible `CAPY-BATTLE · 2.0.0-beta.8`.

---

## 5. Limitaciones Honestas de QA (Pruebas Pendientes en Hardware Físico)

- **Dispositivos físicos Android variados (gama baja/media/alta y pantallas notch/plegables):** Todas las pruebas automatizadas y capturas GPU (`1080×1920`) corrieron en Unity `6000.3.29f1` bajo Windows GPU; falta prueba táctil directa en teléfonos Android físicos a través del track de **Prueba Cerrada de Google Play** para validar termales, audio físico y compra real con cuenta de tester de licencia.
- **Servidor NOVVIN en Mini-PC (`192.168.18.22`):** El SSO web está en producción en Vercel (`https://novvinapp.com/app/capy-battle/authorize`), y las rutas backend pasaron pruebas locales, pero el despliegue en la Mini-PC del usuario requiere la llave SSH `conectate_mini_ed25519` en su equipo.
