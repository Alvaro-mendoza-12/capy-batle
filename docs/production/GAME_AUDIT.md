# CAPY-BATTLE — Auditoría Profesional del Videojuego (Fase 1)

**Fecha de auditoría:** 2026-11-22  
**Repositorio y commit base verificado:** `origin/main` = `8f45734` (`Merge pull request #2 from Alvaro-mendoza-12/capy-perfil-guia-tablero`), rama de trabajo independiente `studio/beta-transformation`  
**Motor y SDK:** Unity `6000.3.29f1` · uGUI `2.0.0` · Google Play Billing `8.3.0` · Package `com.novvin.capybattle` · Android Target API 36  
**Método de inspección:** Auditoría real en Unity (`EditMode` + `PlayMode` + captura GPU `1080×1920` de 69 pantallas en `playtest/audit-before/` + inspección visual directa de renders + análisis cuantitativo de los 451 PNGs, 47 WAVs, 92 scripts C#, 4 shaders y escenas).

---

## 1. Resumen Ejecutivo

`CAPY-BATTLE` posee una base jugable ambiciosa y rica en contenido (14 modos de defensa, 25 personajes coleccionables con 4 etapas de evolución, 8 minijuegos/experiencias del huerto, SSO PKCE con NOVVIN, Billing 8.3.0 conectado y 108 pruebas automatizadas).

Sin embargo, la auditoría real en ejecución GPU reveló **3 fallos críticos de producción** presentes en el último commit (`8f45734`) junto con **deficiencias estructurales de cohesión artística, lectura de combate, arquitectura de audio y optimización móvil Android**:

1. **Error de compilación en `origin/main` (`8f45734`) — CRÍTICO (BLOQUEANTE):**
   - `PortraitMatch.JourneyProfile.cs:51` asignaba `_profileAvatar.preserveAspect = true` sobre `RawImage` (propiedad exclusiva de `PortraitArtwork`), produciendo `CS1061` e impidiendo compilar o ejecutar el proyecto antes de su corrección inicial.
2. **Textos invisibles en GPU por recorte vertical (`VerticalWrapMode.Truncate` + `resizeTextMinSize` excesivo) — CRÍTICO (UX/PRODUCCIÓN):**
   - **Evidencia GPU (`playtest/audit-before/06_campana_batalla_vfx.png`, `61_guia_invocar.png`, `69_reina_con_escolta.png`):** En el botón principal **`Invocar`** de combate —incluso durante el tutorial de primera partida *"1 de 3 · Invoca — Toca Invocar"*— los textos **`"Invocar"`** (`height = 42, resizeTextMinSize = 34`) y **`"Costo: 10 maná"`** (`height = 30, resizeTextMinSize = 24`) desaparecen por completo en pantalla, dejando un rectángulo amarillo prácticamente vacío con solo `"Disponible"` en el borde inferior.
   - **Evidencia GPU (`playtest/audit-before/36_perfil_guardian.png`):** En el perfil recién rediseñado de PR #1/#2, `ProfileText(...)` fija `resizeTextMinSize = resizeTextMaxSize = fontSize` dentro de contenedores demasiado bajos, provocando que **8 etiquetas clave desaparezcan totalmente en GPU**: `"GUARDIÁN DE JUNCO"`, `"Guardián · Nivel 1"`, `"Invitado · Progreso local"`, `"0 / 40 EXP"`, `"RUTA"`, `"ESTRELLAS"`, `"TROFEOS"`, el valor de `"Cambiar Inicio"` (`"Aguas de Junco"`), y la segunda línea `"ID capy_..."` de `_profileSummary`.
3. **Fragmentación visual, arquitectura de UI de un solo Canvas y falta de optimización móvil:**
   - **Cohesión visual:** Mientras `Inicio`, `Equipo`, `Colección`, `Mercado`, `Modos -> Defensa` y `Recarga` usan la dirección artística ilustrada `CapyV2/UI` (índigo real + filigrana dorada + gemas aguamarina + botones 9-slice brillantes), **`Perfil` (`36_perfil_guardian.png`)**, **`Bandeja de combate` (`06_campana_batalla_vfx.png`)**, **`Galería de avatares` (`74_galeria_de_avatares.png`)** y **`ArcadeKey` (`Modos -> Huerto`)** rompen la coherencia con bloques rectangulares planos verde oscuro / teal sin contornos consistentes ni medallones de avatar.
   - **Lectura en combate:** Defensores y enemigos carecen de **sombras de contacto en el suelo** (`69_reina_con_escolta.png`), las barras de vida de los enemigos son trazos verdes claros sin fondo oscuro ni borde (casi invisibles sobre el camino rosado), y el tablero completo (`_battleWorld`) vive dentro del mismo `Canvas` raíz que todo el Hub estático, causando reconstrucción global de mallas UI en cada fotograma de combate.
   - **Audio:** `CapyAudioManager.cs:50` intenta cargar `Resources.Load<AudioMixer>("CapyAudio/CapyMixer")`, pero existen **0 archivos `.mixer`** en el proyecto. Además, 2 clips grabados (`sfx_summon.wav`, `sfx_enemy_hit.wav`) nunca se reproducen, falta enrutamiento de bus `UI` / anti-spam de polyphony, y los 13 temas largos `bgm_*` / `amb_*` están importados con `loadType: 0` (`DecompressOnLoad` en RAM) en lugar de `Streaming`.
   - **VRAM / Texturas Android:** `451/451` archivos PNG (`165.50 MB` en origen) tienen **0 overrides de compresión Android ASTC** y `maxTextureSize >= 2048`.

---

## 2. Inventario Técnico Base (Medido en Disco y Unity)

| Categoría | Conteo / Medida Real | Observación Técnica |
|---|---:|---|
| Escenas (`.unity`) | 2 (`ThermalGrove.unity` + `_Recovery/0.unity`) | Todo el juego se construye proceduralmente sobre `ThermalGrove.unity` |
| Scripts C# (`.cs`) | 92 (`1.16 MB`) | Arquitectura `partial class PortraitMatch` bien modularizada por subsistemas |
| Texturas / Sprites (`.png`) | 451 (`165.50 MB` fuente) | **0/451 con override Android ASTC**; 451/451 con `maxTextureSize >= 2048` |
| Audio (`.wav`) | 47 (`6.57 MB`) | 13 pistas largas (`bgm_*`, `amb_*`) en `DecompressOnLoad`; 2 SFX sin usar |
| AudioMixers (`.mixer`) | 0 | `CapyAudioManager` busca `CapyAudio/CapyMixer` inexistente (`null`) |
| Prefabs / Materials / AnimatorControllers / SpriteAtlas | 0 / 0 / 0 / 0 | Shaders instanciados por código (`RefugeMotion`, `CapyWater2D`, `CapyFoliageWind`) |
| Pruebas EditMode (tras fix CS1061) | **25/25 PASS** | `playtest/logs/EditMode-Baseline.xml` |
| Pruebas PlayMode (tras fix CS1061) | **83/83 PASS** | `playtest/logs/PlayMode-Baseline-Visual.xml` (incluye `UiLayoutAuditPlaytest` y 69 capturas GPU) |

---

## 3. Clasificación por Área y Diagnóstico Detallado

### Tabla Maestra de Estado

| Área | Clasificación | Problemas de Diseño | Problemas Técnicos | Prioridad |
|---|---|---|---|---|
| **Compilación Base (`8f45734`)** | Técnicamente defectuoso *(corregido en rama)* | — | `CS1061` en `PortraitMatch.JourneyProfile.cs:51` (`RawImage.preserveAspect`) | P0 |
| **Perfil de Guardián (`36_perfil_guardian.png`)** | Visualmente incompleto y técnicamente defectuoso | Paleta verde plana rectangular choca con identidad índigo/dorada; avatar sin marco medallón ni nivel visible | **8 textos recortados a invisibles** por `ProfileText` (`resizeTextMinSize == fontSize` > altura de caja) | P0 |
| **HUD de Combate (`06_campana`, `61_guia`, `69_reina`)** | Técnicamente defectuoso | Bandeja teal plana contrasta con encabezado índigo/oro; barras de vida enemigas sin fondo oscuro | **Botón `Invocar` muestra vacío `"Invocar"` y `"Costo: X maná"`** en tutorial y combate; 1 solo `Canvas` global | P0 |
| **Galería de Avatares y Chip de Lobby (`74_galeria`, `02_lobby`)** | Visualmente incompleto | Retrato preview y lista de avatares flotan sin medallón ni aro de rareza/evolución/NOVVIN; etiqueta `"Ver estado"` del cofre muy pegada al borde inferior | Sin componente reutilizable `StudioMedallion` | P1 |
| **Legibilidad de Arena y Animaciones de Combate** | Funcional, pero necesita mejoras | Defensores y enemigos flotan sin sombra de contacto en suelo; falta retroceso/lunge de ataque, hit-squash enemigo y celebración de victoria | Solo 1/25 héroes tiene `v2_idle`; 17 mascotas no tienen carpeta `CapyArt/Units` | P1 |
| **Modos de Juego y Minijuegos (`Modos -> Huerto`)** | Funcional, pero necesita mejoras | `ArcadeKey` plano sin relieve ni `EnhancedButtonMotion` en tarjetas del Huerto | Variedad alta (14 defensa + 8 huerto), falta cohesión de botones | P1 |
| **Audio y Mezcla (`CapyAudioManager`)** | Parcialmente implementado | Faltan sonidos al invocar (`sfx_summon`), al impactar (`sfx_enemy_hit`) y ataques diferenciados para Bardo/Alquimista | `CapyMixer.mixer` inexistente; sin bus `UI` ni anti-spam cooldown; 13 BGM/Amb en RAM (`DecompressOnLoad`) | P1 |
| **Optimización Móvil Android (VRAM / AAB / FPS)** | Técnicamente defectuoso | — | 0/451 PNGs con compresión `ASTC`; `maxTextureSize` excesivo; 1 único `Canvas` reconstruido a 60 FPS en combate | P1 |
| **Equilibrio de Campaña (`1-01 -> 1-02`)** | Funcional, pero necesita mejoras | Salto abrupto documentado en `DIAGNOSTICO_DIFICULTAD_Y_MODOS.md`: `1-01` tiene 24 enemigos (3 oleadas) y `1-02` salta +117% a 52 enemigos (4 oleadas, ola 1 inicia con 10) | Falta suite automatizada de simulación determinista de balance y telemetría Profiler | P1 |
| **Lobby Vivo, Equipo, Colección, Mercado y Recarga** | Correctamente implementado *(referencia estética del estudio)* | Pequeños retoques en chip de identidad, botón Cofre y cinta de título en Ajustes | `02_lobby`, `11_equipo`, `07_coleccion`, `08_tienda`, `29_recarga` validan la dirección artística objetivo | P2 |
| **SSO NOVVIN + Google Play Billing 8.3.0** | Correctamente implementado | — | Verificado en pruebas unitarias/integración y consola Play (8 productos activos, reembolsos y persistencia segura) | Mantener |

---

## 4. Plan de Acción Priorizado (Ciclos 1 a 3)

1. **Ciclo 1 — Corrección P0 de Visibilidad de Texto + Identidad Visual Unificada + Medallones Comerciales + Legibilidad y Canvas Split en Combate:**
   - Reparar definitivamente el recorte de texto en `PortraitMatch.CombatHud.cs` (`Invocar`, `Costo`, `Disponibilidad`) y `PortraitMatch.JourneyProfile.cs` (todas las etiquetas de identidad, nivel, EXP, estadísticas y destino).
   - Unificar `Perfil`, `Galería de Avatares`, `Chip de Identidad en Inicio`, `Bandeja de Combate` y `ArcadeKey` (`Modos -> Huerto`) con la dirección artística **Aguas de Junco × NOVVIN** (índigo real, contornos triples biselados/ilustrados, medallones de retrato con aro dinámico de rareza/NOVVIN y badge de nivel).
   - Añadir **sombras de contacto en el suelo** bajo defensores y enemigos, **barras de vida con marco oscuro** para enemigos, leve oscurecimiento atmosférico del fondo durante combate (`0.91`), impulso/retroceso de ataque, hit-squash de impacto enemigo y rebote de celebración al superar oleadas.
   - Separar `_battleWorld` en un **`Canvas` dinámico hijo con `GraphicRaycaster`** para aislar las reconstrucciones a 60 FPS del Hub y fondos estáticos.
2. **Ciclo 2 — AudioMixer Real, SFX Desconectados y Optimización Móvil Android (ASTC + Streaming Vorbis):**
   - Crear el asset real `Assets/_Project/Resources/CapyAudio/CapyMixer.mixer` (`Master -> Music / SFX / Ambience / UI`) y mejorar `CapyAudioManager` con bus `UI`, cooldown anti-spam por clip, límite de polifonía y mapeos de ataque para Bardo/Alquimista/mascotas.
   - Conectar `sfx_summon`, `sfx_enemy_hit` (con cooldown) y `sfx_btn_back` en cierres.
   - Ejecutar `StudioMobileOptimizer` en Unity Editor para aplicar `ASTC_4x4`/`ASTC_6x6` + `maxTextureSize` inteligente en los 451 PNGs y `Streaming + Vorbis` en las 13 pistas largas `bgm_*`/`amb_*`.
3. **Ciclo 3 — Suavizado de Curva `1-01 -> 1-02`, Benchmark Real de Balance/Profiler, Auditoría GPU AFTER y Build AAB v31:**
   - Suavizar oleada 1–4 de Etapa `1-02` (de 52 enemigos a 44 enemigos, reduciendo el pico +117% a +83% gradual).
   - Ejecutar `StudioBalanceAndPerformancePlaytest` para capturar telemetría real (FPS/frame time p95, memoria Unity Profiler, simulación de etapas `1-01` a `1-04`, verificación de ASTC/AudioMixer/Canvas Split).
   - Re-capturar las 69 pantallas GPU en `playtest/audit-after/`, inspeccionar visualmente ANTES vs DESPUÉS y compilar el Release Candidate firmado `2.0.0-beta.8` (`versionCode: 31`).
