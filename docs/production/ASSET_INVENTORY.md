# CAPY-BATTLE — Inventario de Assets, Licencias y Optimización Móvil

**Fecha:** 2026-11-22  
**Rama:** `studio/beta-transformation`  
**Herramienta de verificación:** `Assets/_Project/Editor/CapyArtImporter.cs` + `StudioMobileOptimizer.cs`

---

## 1. Resumen Cuantitativo de Recursos (`Assets/_Project/Resources/`)

| Carpeta | Archivos | Peso Fuente en Disco | Contenido Principal | Estado de Optimización Android |
|---|---:|---:|---|---|
| `CapyStory/` | 131 | 107.77 MB | Arenas regionales (`Arena`, `Towers`, `Lodge/*`), 25 retratos de héroes, enemigos, evoluciones, `Brand/*` (íconos adaptativos + NOVVIN), `Motion/*`, `LilitaOne.ttf`, `RefugeMotion.shader` | **100% ASTC** (`ASTC_4x4` en héroes/enemigos/marca; `ASTC_6x6` en fondos/arenas/atlas) |
| `CapyArt/` | 206 | 35.43 MB | Secuencias por fotograma de los 8 capibaras iniciales (`Units/*`), fondos base, `Nunito.ttf`, `NunitoHeavy.ttf` | **100% ASTC_4x4** (`maxTextureSize = 512` en frames de unidad) |
| `CapyV2/` | 104 | 22.71 MB | Kit UI ilustrado 9-slice (`Panel*`, `Btn*`, `CardFrame*`, `HeaderRibbon`, `HubBackdrop`), proyectiles VFX, tiras de animación (`Anims/*`), props vivos (`Props/*`), `ArenaOleada`, `CapyWater2D` y `CapyFoliageWind` | **100% ASTC** (`ASTC_4x4` en UI/VFX/props/tiras; `ASTC_6x6` en arenas/backdrops) |
| `CapyAudio/` | 48 | 6.57 MB | 7 temas BGM, 6 ambientes, 34 SFX de combate/UI/minijuegos + **`CapyMixer.mixer`** (4 buses: `Music`, `SFX`, `Ambience`, `UI`) | **13 Streaming + Vorbis (0.72)** (`bgm_*`, `amb_*`) · **34 DecompressOnLoad + ADPCM mono** (`sfx_*`) |
| `CapyArcade/` | 15 | 0.02 MB | Sprites retro pixel-art `32×32` para *Saltos del Junco* y *Cruce de corrientes* | **Preservados sin pérdida (`Point` filter)** para evitar artefactos de bloque en pixel-art |
| `CapyHarvest/` | 6 | <0.01 MB | Frutas e iconos pixel-art para *Cosecha rotativa* | **Preservados sin pérdida (`Point` filter)** |
| `CapyData/` | 3 | 0.01 MB | Catálogos JSON de 25 unidades, tienda/gacha y configuración de campaña | Texto plano comprimido automáticamente en `.aab` |
| **TOTAL** | **513** | **172.52 MB** | **451 PNGs · 47 WAVs · 1 AudioMixer · 3 TTFs · 4 Shaders · 3 JSONs** | **432 PNGs en ASTC (`393 ASTC_4x4` + `39 ASTC_6x6`) · 19 pixel-art lossless · 47 WAVs optimizados** |

---

## 2. Auditoría de Texturas (Antes vs. Después — Ciclo 2)

| Métrica | Antes (`origin/main` `8f45734`) | Después (`studio/beta-transformation`) |
|---|---:|---:|
| PNGs con override Android ASTC real en `.meta` | `0 / 451` (0%) | **`432 / 432` arte ilustrado (100%)** (`393 ASTC_4x4`, `39 ASTC_6x6`) + `19` pixel-art `<25 KB` preservados `Point` |
| Formato efectivo en build Android | Sin override explícito por categoría (`RGBA32`/default) | **`ASTC_4x4`** (8 bpp, 4× menor VRAM) para UI/héroes/VFX · **`ASTC_6x6`** (3.56 bpp, 9× menor VRAM) para arenas/fondos |
| `mipmapEnabled` en UI/2D | Mixto | `false` (evita +33% VRAM innecesaria y blur 2D) |
| `npotScale` | Mixto | `None` (preserva proporciones exactas de 9-slice y frame strips) |
| Postprocesador automático | Solo textura (no reimportado en `.meta`) | `CapyArtImporter.cs` actualizado (`OnPreprocessTexture` + `OnPreprocessAudio`) + ejecutor por lotes `StudioMobileOptimizer.cs` |

---

## 3. Auditoría de Audio y Mezclador (`Resources/CapyAudio/`)

| Recurso / Categoría | Conteo | Configuración Android | Bus en `CapyMixer.mixer` | Estado de Cableado en Runtime |
|---|---:|---|---|---|
| Música de fondo (`bgm_*`) | 7 | `Streaming` · `Vorbis 72%` · Estéreo · `loadInBackground` | `Master → Music` | 7/7 cableados (`Refuge`, `Battle`, `Boss`, `Lodge`, `Winter`, `Desert`, `Jungle`) con crossfade suave |
| Ambientes (`amb_*`) | 6 | `Streaming` · `Vorbis 72%` · Estéreo · `loadInBackground` | `Master → Ambience` | 6/6 cableados (`ForestStream`, `Marsh`, `Fireplace`, `WinterWind`, `DesertWind`, `JungleNight`) |
| Efectos de Combate y Eventos (`sfx_*`) | 32 | `DecompressOnLoad` · `ADPCM` · Mono | `Master → SFX` | 32/32 cableados (**incluidos los recién conectados `sfx_summon` y `sfx_enemy_hit` con cooldown anti-spam**, más mapeo completo de ataques para las 25 unidades) |
| Efectos de Interfaz (`sfx_btn_click`, `sfx_btn_back`) | 2 | `DecompressOnLoad` · `ADPCM` · Mono | `Master → UI` | 2/2 cableados (`PlayUi` con pool dedicado de 3 fuentes y cooldown `30 ms`) |
| Mezclador (`CapyMixer.mixer`) | 1 | Asset nativo Unity AudioMixer | `Master` + 4 buses hijos | **Verificado en runtime por `StudioBalanceAndPerformancePlaytest`** (`HasMixer == true`, `LoadedMixerBusCount == 4`) |

---

## 4. Auditoría de Licencias y Seguridad Comercial

| Origen de Assets | Licencia | Uso Comercial Permitido | Estado |
|---|---|---|---|
| Arte original `CapyV2/`, `CapyStory/`, `CapyArt/` y `CapyAudio/` | Propiedad del estudio **NOVVIN / CAPY-BATTLE** | Sí | Limpio · sin marcas de agua ni material con copyright de terceros |
| Tipografías `Nunito.ttf`, `NunitoHeavy.ttf`, `LilitaOne.ttf` | **SIL Open Font License 1.1 (OFL)** | Sí (libre para redistribución embebida en apps/juegos comerciales) | Limpio |
| Sprites retro `PixelFrog` (`CapyArcade/PixelFrog/*`, `CapyHarvest/PixelFrog/*`) | **CC0 1.0 Universal (Dominio Público)** — Pixel Adventure 1 (Pixel Frog) | Sí (sin restricción comercial) | Limpio |
| Google Play Billing Library `8.3.0` (`com.android.billingclient:billing:8.3.0`) | Apache 2.0 / Android SDK License | Sí | Integrado y verificado en `Android/mainTemplate.gradle` |
| Paquetes Unity (`uGUI 2.0.0`, `Test Framework`, `URP` no acoplado a licencias de terceros) | Unity Companion / Standard License | Sí | Limpio |

---

## 5. Brechas Conocidas de Arte para Futuros Sprints (Transparentes)

- **Tiras `v2_idle.png`:** Actualmente solo `capi_archer` posee tira de inactividad dedicada (`capi_archer_idle.png`); las otras 24 unidades usan el primer fotograma de su tira de ataque combinado con respiración procedural + sombra de contacto + pulso de ataque. Recomendado producir tiras `v2_idle` dedicadas en el siguiente sprint de arte para los 7 héroes iniciales restantes (`capi_pyro`, `capi_frost`, `capi_wind_totem`, `capi_alchemist`, `capi_lightning`, `capi_seismic_golem`, `capi_solar_valkyrie`).
- **Sprite Atlases de Runtime:** Actualmente los sprites/texturas se cargan bajo demanda por ruta `Resources.Load<Texture2D>` en `RawImage` (sin `SpriteAtlas` agrupado). El aislamiento del tablero en un `Canvas` hijo dedicado redujo la reconstrucción global, pero empaquetar íconos UI en un `SpriteAtlas` (`UnityEngine.U2D`) permitiría bajar aún más los draw calls en futuros ciclos.
