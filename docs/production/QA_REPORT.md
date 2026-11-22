# CAPY-BATTLE — Reporte de Aseguramiento de Calidad (QA) — Consolidación `main` y `2.0.0-beta.9`

**Fecha:** 2026-11-22  
**Versión auditada:** `2.0.0-beta.9` (`AndroidBundleVersionCode: 32`)  
**Rama:** `main` (consolidada con las cuatro ramas: `main`, `capy-perfil-guia-tablero`, `capy-r2-perfil-y-modos`, `studio/beta-transformation`)  
**Evidencia verificada:** `playtest/logs/Final-v32-EditMode.xml`, `playtest/logs/Final-v32-PlayMode.xml`, `playtest/logs/Win64-v32-smoke.log`, `playtest/logs/v32-aab-manifest.xml`, `playtest/audit-before/` (69 capturas GPU), `playtest/audit-after/` (69 capturas GPU), `playtest/audit-minigames-before/` (11 capturas GPU), `playtest/audit-minigames-after/` (15 capturas GPU)

---

## 1. Resumen de Ejecución de Pruebas Automatizadas (Unity `6000.3.29f1` + Backend Node)

| Suite | Total | Aprobadas | Fallidas | Omitidas | Duración | Resultado |
|---|---:|---:|---:|---:|---:|---|
| **Unity EditMode** (`Final-v32-EditMode.xml`) | **25** | **25** | 0 | 0 | `0,44 s` | **100% PASS** |
| **Unity PlayMode** (`Final-v32-PlayMode.xml`) | **101** | **101** | 0 | 0 | `79,25 s` | **100% PASS** |
| **TOTAL UNITY** | **126** | **126** | **0** | **0** | **`79,69 s`** | **100% PASS** |
| **Contrato Backend NOVVIN SSO + Compras** (`capy-battle-sso.test.js`) | Suite completa | **PASS** | 0 | 0 | Local Node | **100% PASS** |
| **Humo Runtime Windows x64** (`CapyBattle.exe` 5 s vivo) | Arranque + 5 s | **PASS** | 0 | 0 | `5,0 s` | **0 errores / 0 excepciones** |

---

## 2. Cobertura Verificada por Subsistemas

| Subsistema | Pruebas Clave Ejecutadas y Verificadas | Estado |
|---|---|---|
| **Consolidación de las 4 ramas en `main`** | `backup/main-before-consolidation` (`8f45734`), merges `--no-ff` `2775adb` (`capy-r2-perfil-y-modos`) y `4b676bd` (`studio/beta-transformation`); `git branch -r --merged main` incluye las 4 ramas, 0 conflictos, 0 sistemas duplicados | **PASS** |
| **Rediseño Pantalla Completa de los 10 Minijuegos** | `MinigamesAndResponsiveAuditPlaytest.All10MinigamesFillPlayfieldSupportPauseAndConnectToProgression` — verifica que los 10 campos de juego ocupan pantalla completa (`>= 1000×1000 px`), cuentan con pausa funcional que detiene temporizadores, entregan recompensas conectadas al inventario sin duplicación y las mejoras/evoluciones/armas elevan estadísticas reales | **PASS** |
| **Auditoría Responsive en 7 Resoluciones + Safe Area** | `MinigamesAndResponsiveAuditPlaytest.ResponsiveLayoutPassesAcrossAll7ResolutionsAndSafeAreas` — `720×1280`, `1080×1920`, `1080×2340 + notch`, `1080×2400 + punch-hole`, **Moto G04 `720×1612 + 79 px cutout`**, `1536×2048` Tablet y `1280×720` Windows: 0 solapamientos, 0 invasiones de zona segura y expansión vertical `> 150 px` en pantallas `20:9` | **PASS** |
| **Auditoría Geométrica UI (27 pantallas principales)** | `UiLayoutAuditPlaytest.AllPrimaryScreensHaveZeroButtonOverlapsAndValidTouchBounds` (con verificación de capa hermana activa `SameActiveTopLayer` para overlays sobre `_hubNav`) | **PASS** |
| **Combate, Fusión, Arrastre, Alquimista y Pausa** | `DragAndDropFusesIntoTheCellUnderThePointer`, `PausingDragClearsGuideAndIgnoresOldReleaseAfterResume`, `MovingAlchemistPreservesManaGenerationProgress`, `FiftyDefeatsAndRestartsReuseTheEnemyPool`, `ThermalPulseHitsNearbyEnemiesAndStopsDuringPause` | **PASS** |
| **Balance de Campaña (`1-01` → `1-04` + `2-04`)** | `CampaignProgressionCurveStages1To4DeterministicSimulation` (`8/8` victorias, vidas `10 → 10 → 7 → 5`), `FullDefenseCanBeatTheBossAndPersistRewards` (5 semillas), `CampaignTwoTowersChangesTheRulesAndPersistsTheCampaignOutcome` | **PASS** |
| **SSO NOVVIN, Identidad y Avatares** | `CapyBattleAuthAndIdentityTests`, `CapyBattleBetaScenariosPlaytest` (Escenarios A–I) y `capy-battle-sso.test.js` (PKCE, credenciales exclusivas `cba_`/`cbr_`, rotación, logout, conflicto 409 y ledger de compras/reembolsos en servidor) | **PASS** |
| **Google Play Billing 8.3.0 y Empaquetado `.aab` v32** | `jarsigner -verify -certs` (`jar verified.`), `bundletool dump manifest` (`versionCode=32`, `versionName=2.0.0-beta.9`, `targetSdk=36`, `minSdk=25`, `arm64-v8a`, `billing_client=8.3.0`, `unity.render-outside-safearea=true`, solo 4 permisos) | **PASS** |
| **AudioMixer, Canvas Split y Telemetría** | `StudioArchitectureAudioMixerAndDynamicCanvasVerified` + `LiveCombatPerformanceAndProfilerBenchmark` (180 frames: `14,47 ms` avg / `69,1 FPS`, `250,48 MB` asignados, 2 canvases, `CapyMixer` 4 buses) | **PASS** |

---

## 3. Defectos Críticos Detectados y Resueltos en Ambos Ciclos

| ID | Severidad | Hallazgo Real | Causa Raíz | Resolución Verificada |
|---|---|---|---|---|
| **QA-001** | **P0 Bloqueante** | Error `CS1061` al compilar `origin/main` (`8f45734`) | `PortraitMatch.JourneyProfile.cs:51` asignaba `preserveAspect` sobre `RawImage` en lugar de `PortraitArtwork` | Asignación sobre `PortraitArtwork` antes de guardar en `_profileAvatar`. **Verificado 25/25 EditMode.** |
| **QA-002** | **P0 Crítico UX** | Botón **`Invocar`** ocultaba texto y coste; `Perfil` ocultaba **8 etiquetas** | `resizeTextMinSize` rígido con `VerticalWrapMode.Truncate` | Ajustado `resizeTextMinSize` + `Overflow` + maquetación calibrada. **Verificado visualmente en `audit-after/`.** |
| **QA-003** | **P0 Crítico UX** | Los 10 minijuegos (en especial *Cosecha de frutas* y *Memoria*) quedaban encerrados en recuadros pequeños con **35%–55% de vacío oscuro** inferior | `HubDestination` fijaba `AlignCloseToTop = true`, desplazando todo el bloque hacia arriba sin expandir la banda central | Nuevo sistema compartido `PortraitMatch.MinigameKit.cs` + `StretchPortraitBand` en `PortraitMatch.Presentation.cs` aplicado a los **10 minijuegos** + pausa modal + dock inferior de pulgar. **Verificado en 15 capturas GPU `audit-minigames-after/` y `101/101` PlayMode.** |
| **QA-004** | **P1 Móvil** | Posibles bandas negras (letterboxing) en pantallas `20:9` y **Moto G04 (`20.15:9`)** | `ProjectSettings.asset` tenía `androidMaxAspectRatio: 2.1` | Elevado a **`androidMaxAspectRatio: 2.5`** y habilitado **`resizableWindow: 1`**. **Verificado en perfil `720×1612` y `1080×2400`.** |
| **QA-005** | **P1 Visual** | *Sigilo en la Mansión* usaba rectángulos naranjas planos como conos de visión; *Memoria* usaba fichas pequeñas planas; *Cosecha* y *Paseo* no eran accesibles desde `Modos → Huerto` | Faltaban conos con gradiente suave, cartas ilustradas de formato completo y tarjetas en el listado de Huerto | Generado `GetSpotlightConeTexture()` con haz triangular difuminado (liberado en `ReleasePresentationAssets`), cartas doradas `224×386` en *Memoria* y añadidos los 10 juegos unificados en `Modos → Huerto`. **Verificado visualmente en `audit-minigames-after/00..14`.** |
| **QA-006** | **P1 QA Test** | Al capturar resoluciones personalizadas en test aparecía aviso `Releasing render texture that is set as Camera.targetTexture` | `customRt.Release()` se llamaba antes de limpiar `cam.targetTexture = null` | Se restablece `cam.targetTexture = null` antes de liberar el `RenderTexture`. **Verificado: 0 errores de consola en 101/101 PlayMode.** |

---

## 4. Comparativa Visual GPU Inspeccionada (`audit-minigames-before/` vs. `audit-minigames-after/`)

Se capturaron e inspeccionaron visualmente las **11 capturas ANTES** y **15 capturas DESPUÉS** (`00_huerto_modos.png` a `14_sigilo_1080x2400_tall.png`):
- **Cosecha de temporada (`01`, `11`, `12`, `13`):** pasó de una caja comprimida en la mitad superior con enorme vacío inferior a un huerto a pantalla completa (`1044×1344+`), pausa modal completa (`11`), expansión limpia en móvil `1080×2400` (`12`) y encuadre equilibrado en tablet `1536×2048` (`13`).
- **Memoria del refugio (`07`):** pasó de 8 cuadritos turquesa a 8 naipes coleccionables dorados `224×386` sobre el interior ilustrado del refugio.
- **Sigilo en la Mansión (`08`, `14`):** los haces de linterna son ahora conos triangulares suaves y translúcidos sobre arquitectura gótica a pantalla completa, con botón `Capa de sombra` en zona de pulgar.
- **Taller, Tómbola, Luciérnagas, Saltos del Junco, Cruce de corrientes, Incursión Vikinga y Paseo de huellas (`02..06`, `09`, `10`):** todos lucen cabecera segura con título alineado a la izquierda, pausa + cerrar accesibles, área jugable estirada al centro y controles principales en el dock inferior de pulgar.

---

## 5. Limitaciones Honestas de QA

1. **Instalación en Moto G04 físico (`ZY22JSH8CF`) — `BLOQUEADO`:** `bundletool build-apks` generó los splits del dispositivo correctamente, pero `bundletool install-apks` devolvió `INSTALL_FAILED_UPDATE_INCOMPATIBLE` (la versión instalada actualmente proviene de firma Play Store distinta a la Upload Keystore) y el dispositivo se encontraba con pantalla bloqueada (`mDreamingLockscreen=true`). Ver plan completo en [ANDROID_TESTER_MATRIX.md](file:///D:/CapyBattle_Studio/docs/production/ANDROID_TESTER_MATRIX.md).
2. **Despliegue backend SSO NOVVIN en Mini-PC (`192.168.18.22`) — `PENDIENTE`:** La web de consentimiento `/app/capy-battle/authorize` está activa en producción en Vercel (`https://novvinapp.com`) y las pruebas locales del servidor aprueban (`PASS`), pero el despliegue por SSH a la Mini-PC requiere la clave `conectate_mini_ed25519` y las variables `CAPY_BATTLE_SSO_ENABLED=1` / `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`.
