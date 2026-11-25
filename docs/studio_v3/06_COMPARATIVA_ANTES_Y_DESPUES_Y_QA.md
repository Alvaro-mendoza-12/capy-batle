# FASE 4–5 — COMPARATIVA ANTES vs. DESPUÉS, AUDITORÍA QA INTEGRAL Y ENTREGABLES PLAY STORE (`v41`)

**Versión compilada y firmada:** `2.0.0-beta.18` (`versionCode: 41`) · **Paquete:** `com.novvin.capybattle`  
**Motor:** `Unity 6000.3.29f1` (IL2CPP `arm64-v8a`) · **Backend en vivo preservado:** `https://conectate.tail9b267c.ts.net`

---

## 1. Resultados Verificados de Pruebas Automatizadas (`162 / 162` aprobadas)

| Suite de Verificación | Resultado Exacto | Detalles Clave Verificados |
|---|---|---|
| **Backend NOVVIN Node.js** (`backend/novvin-capy-service/tests/production-e2e-and-security.test.js`) | **`5 / 5 Passed`** (`0 Failed`, `0 Skipped`) | Google Play Billing v2 server-side + RTDN, Play Integrity anti-replay, Cloud Save `409` auto-merge, analítica opt-in sin PII, suite de penetración (413/429/headers). |
| **Unity EditMode** (`playtest/logs/studio_v3_editmode.xml`) | **`40 / 40 Passed`** (`0 Failed`, `0 Skipped`) | Revalidado tras edición final de `mainTemplate.gradle`. Incluye prueba E2E HTTP real contra backend local NOVVIN, validación de 6 Clases + 25 Firmas sincronizadas en JSON/Resources, cumplimiento Android Play Console y simulador económico determinista 6×6 + pacing 60s/120s/300s. |
| **Unity PlayMode + Capturas GPU** (`playtest/logs/studio_v3_playmode.xml`) | **`117 / 117 Passed`** (`0 Failed`, `0 Skipped`) | Flujo completo Campaña (1-01..2-04 Dos Torres), Eventos (Crecida/Asedio/Jefes/Torre Eclipse), Huerto, Boutique + Celebración, Multi-resolución 7 viewports móvil/tablet/foldable, `Splitter` → 2 `MiniSplit`, Runas, Nodos de bioma, `Sobrecarga del Líder` y seguridad de `Time.timeScale == 1f`. |
| **Total General** | **`162 / 162 Passed` (`100%`)** | **0 fallos · 0 pruebas omitidas** |

---

## 2. Comparativa Visual y Jugable: ANTES (`v40` / Cycle 13) vs. DESPUÉS (`v41` / Studio V3)

Consulta la galería interactiva lado a lado en [`COMPARATIVA_STUDIO_V3.html`](../../playtest/studio_v3_comparison/COMPARATIVA_STUDIO_V3.html), contrastando [`playtest/cycle13_after/`](../../playtest/cycle13_after/) frente a [`playtest/studio_v3_after/`](../../playtest/studio_v3_after/):

| Área | Estado ANTES (`v40`) | Mejora Implementada DESPUÉS (`v41` / Studio V3) | Captura Verificada |
|---|---|---|---|
| **Inicio de Partida y Ritmo** | Tablero plano de 12 casillas idénticas; velocidad fija `×1`; hueco derecho vacío en bandeja inferior sin reliquia; sin tira previa de oleada. | **0 unidades auto-colocadas** al abrir; **3 Casillas Rúnicas** por mapa (`+VEL +22%`, `+ATQ +24%/+15% alcance`, `+HP +4%/s y limpia barro`); botón **`×1 / ×1.5 / ×2`**; **`Sobrecarga del Líder`** cargada al 20% inicial; tira **`INTEL OL.1`** en preparación que se **auto-oculta** al emerger enemigos para cero solapamiento. | [`04_battle_prep_rune_tiles_v3.png`](../../playtest/studio_v3_after/04_battle_prep_rune_tiles_v3.png) |
| **Combate Activo, Sinergias e IA** | 17/25 héroes compartían comportamiento base; enemigos voladores en el mismo plano; sin divisor o telegrafía visible de apuntado. | **6 Clases Tácticas** (*Tirador, Artillero, Conjurador, Guardián, Bardo, Alquimista*) con sinergias combinables en tablero + **25 Firmas Únicas** ejecutables; **`Splitter`** genera 2 `MiniSplit` en cola segura; **`Flyer`** con elevación visual `+26px` y sombra separada; **`Protector`** irradia vínculo de `-22%` daño; **`Slinger`** muestra anillo telegrafiado `¡Apuntando!`; fantasmas de convergencia al fusionar (`BattleVfx`). | [`05_battle_active_overdrive_hazards_splitter_v3.png`](../../playtest/studio_v3_after/05_battle_active_overdrive_hazards_splitter_v3.png) |
| **Biomas Interactivos y Peligros** | 5 biomas únicamente estéticos en fondo y tintes. | Botón activo por bioma (**Géiser Termal** +6 Maná, **Cristal Polar**, **Cepa Enredadora**, **Falla Magmática**, **Obelisco Astral**), más **Ventisca** en *Valle Nevado* y **Meteoro Telegráfico** 2,5s en *Volcán* (mover o fusionar a tiempo otorga `+8 Maná` táctico). | [`04`](../../playtest/studio_v3_after/04_battle_prep_rune_tiles_v3.png) / [`05`](../../playtest/studio_v3_after/05_battle_active_overdrive_hazards_splitter_v3.png) |
| **Modos e Inspector de Héroes** | Lista menos agrupada; inspector mostraba daño/alcance pero no clase táctica ni mecánica exclusiva. | Selector categorizado en pestañas **Defensa / Desafíos / Huerto** + Inspector mostrando **Clase Táctica**, **PWR actual → siguiente**, y **Firma Única** nominal por héroe. | [`02_modes_categorized_v3.png`](../../playtest/studio_v3_after/02_modes_categorized_v3.png) · [`03_hero_inspector_classes_signatures_v3.png`](../../playtest/studio_v3_after/03_hero_inspector_classes_signatures_v3.png) |
| **Pausa Táctica y Resultados MVP** | Pausa simple sin contexto de tablero; resultados sin atribución por héroe. | **Pausa Táctica** con resumen vivo de *Sinergias Activas*, *Runas del Mapa*, *Intel de Oleada* y switch de *Vibración Háptica*; **Resultados** con retrato y atribución de **★ Héroe MVP (% daño y bajas)**. | [`06_pause_tactical_intel_v3.png`](../../playtest/studio_v3_after/06_pause_tactical_intel_v3.png) · [`07_results_mvp_hero_v3.png`](../../playtest/studio_v3_after/07_results_mvp_hero_v3.png) |
| **Refugio y Celebración Comercial** | Flujo funcional de compras con modal base. | Botones despejados en pradera viva del Refugio y modal **`¡FELICIDADES!`** validado con confirmación persistente de saldo y cosmético equipado. | [`01_lobby_studio_v3.png`](../../playtest/studio_v3_after/01_lobby_studio_v3.png) · [`08_shop_and_celebration_v3.png`](../../playtest/studio_v3_after/08_shop_and_celebration_v3.png) |

---

## 3. Verificación de Compilación Android y Cumplimiento Google Play Console (`v41`)

| Artefacto | Tamaño Exacto | SHA-256 | Estado |
|---|---|---|---|
| **Google Play Store App Bundle firmado (`.aab`)**<br>`D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\00_CapyBattle-PlayStore-2.0.0-beta.18-v41.aab` | `82.755.374 bytes` (`78,92 MB`) | `8a4a353ab83bc3afb5e58c23b98998ac3d0958a23b46eb2719aeaa90d1110c6c` | **`Unity exit=0` · `jarsigner -verify`: `jar verified.`** |
| **APK Android Instalable de Pruebas (`.apk`)**<br>`D:\Respaldo_CapyBattle_Seguro\CapyBattle_SubirPlayStore\CapyBattle-Playtest-2.0.0-beta.18-v41.apk` | `82.811.827 bytes` (`78,98 MB`) | `3e83246ed74e6addc8c8cf3d882a64d15cbfdf72d84d816658f229f498e7ac57` | **`Unity exit=0` (ARM64 IL2CPP)** |

### Controles Técnicos Confirmados dentro del `.aab` (`v41`)
1. **Mitigación SDK obsoleto `androidx.fragment` (`dependencies.pb`):** Resuelto a **`androidx.fragment:fragment:1.6.2`** (`0` ocurrencias de `fragment:1.1.0`; `kotlin-stdlib-jdk7` / `kotlin-stdlib-jdk8` deduplicados limpiamente en `mainTemplate.gradle`).
2. **Pantallas Grandes / Plegables / Android 16 (`base/manifest/AndroidManifest.xml`):** Contiene `package="com.novvin.capybattle"`, `versionName="2.0.0-beta.18"`, `versionCode="41"`, `android:resizeableActivity="true"`, `android:screenOrientation="fullUser"` (`GameBootstrap.cs` adapta retrato en móviles `<600 dp` y autorrotación en tablets/plegables `>=600 dp` vía `CapyDeviceDiagnosticsBridge.getSmallestScreenWidthDp`).
3. **Permisos y Háptica:** `Assets/Plugins/Android/AndroidManifest.xml` y `CapyDeviceDiagnosticsBridge.performHaptic()` usan `HapticFeedbackConstants` nativo **sin permisos adicionales** (`v41` no agrega ningún permiso nuevo respecto a `v40`; Unity `unityLibrary` conserva únicamente los base del motor).
