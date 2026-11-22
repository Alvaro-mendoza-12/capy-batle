# CAPY-BATTLE — Reporte de Rendimiento y Optimización Móvil (Fase 15)

**Fecha:** 2026-11-22  
**Versión medida:** `2.0.0-beta.8` (`AndroidBundleVersionCode: 31`, rama `studio/beta-transformation`)  
**Hardware / Motor de medición:** Unity `6000.3.29f1` (`StudioBalanceAndPerformancePlaytest.LiveCombatPerformanceAndProfilerBenchmark`) + build Android ARM64 IL2CPP API 36  
**Evidencia verificada:** `playtest/logs/perf_metrics.json`, `playtest/logs/Cycle2-Optimizer.log`, `playtest/logs/Build-AAB-v31-clean.log`

---

## 1. Telemetría Real de Combate en Vivo (`180` Fotogramas Continuos — `perf_metrics.json`)

Escenario de prueba: **Modo Oleada de Cartas con Comandante IA activo**, 3 carriles con enemigos en movimiento, sombras de contacto, proyectiles, números flotantes, partículas climáticas y AudioMixer en vivo (tras 40 fotogramas de calentamiento):

| Métrica Medida (Real en Unity) | Valor Medido | Presupuesto Objetivo (60 FPS) | Estado |
|---|---:|---:|---|
| **Tiempo medio por fotograma (`avgFrameMs`)** | **`14,81 ms`** | `< 16,67 ms` | **PASS** |
| **Mediana (`p50FrameMs`)** | **`14,97 ms`** | `< 16,67 ms` | **PASS** |
| **Percentil 95 (`p95FrameMs`)** | **`15,79 ms`** | `< 16,67 ms` | **PASS** |
| **Máximo (`maxFrameMs`)** | **`18,62 ms`** | `< 25,00 ms` | **PASS** |
| **FPS promedio real (`avgFps`)** | **`67,5 FPS`** | `>= 60,0 FPS` | **PASS** |
| **Memoria asignada Unity Profiler (`GetTotalAllocatedMemoryLong`)** | **`282,14 MB`** *(Editor + TestRunner)* | `< 512,00 MB` | **PASS** |
| **Memoria reservada Unity (`GetTotalReservedMemoryLong`)** | **`649,46 MB`** *(Editor)* | Referencia Editor | Monitoreado |
| **Canvases activos (Canvas Splitting)** | **`2`** (`Lienzo vertical` + `Recorte de la arena`) | `>= 2` (aislamiento estático/dinámico) | **PASS** |
| **AudioMixer nativo cargado (`CapyMixer.mixer`)** | **`true` (4 buses: `Music/SFX/Ambience/UI`)** | Activo con 4 buses | **PASS** |

> **Nota técnica honesta:** La memoria `282,14 MB` y los tiempos de fotograma se midieron en el **Unity Editor (`6000.3.29f1`)** con el arnés de pruebas PlayMode cargado (que incluye activos del Editor/TestRunner y texturas en RAM de PC). La validación final con **Android Studio Profiler / Unity Profiler conectado por ADB** en un teléfono Android físico de gama media queda registrada como siguiente paso de prueba cerrada.

---

## 2. Optimizaciones Técnicas Aplicadas (Antes vs. Después)

| Optimización | Antes (`origin/main` `8f45734`) | Después (`studio/beta-transformation`) | Impacto Real |
|---|---|---|---|
| **Compresión de Texturas Android (`ASTC`)** | `0 / 451` PNGs con override Android en `.meta` (`RGBA32` / sin override) | **`432 / 432` arte ilustrado en ASTC** (`393 ASTC_4x4` para UI/héroes/VFX + `39 ASTC_6x6` para arenas/fondos) + `19` sprites pixel-art `<25 KB` en `Point` | Reducción teórica de **4× a 9× en VRAM GPU móvil** manteniendo nitidez 100% verificada en 69 capturas GPU |
| **Audio Streaming + Vorbis / ADPCM** | `13/13` temas `bgm_*`/`amb_*` en `DecompressOnLoad` (PCM en RAM); `0` AudioMixer | **`13/13` `bgm_*`/`amb_*` en `Streaming + Vorbis (0.72)`**; **`34/34` `sfx_*` en `DecompressOnLoad + ADPCM mono`**; **`CapyMixer.mixer` real (4 buses)** + anti-spam cooldown | Elimina descompresión de pistas largas en RAM de Android y previene clipping/saturación de voces en oleadas densas |
| **Aislamiento de Canvas UI (`Canvas Splitting`)** | 1 único `Canvas` global (`Lienzo vertical`) reconstruyendo todo el árbol UI a 60 FPS en combate | **`Canvas` + `GraphicRaycaster` dedicado en `Recorte de la arena`** manteniendo `RectMask2D` íntegro | Aísla las reconstrucciones de malla del tablero (unidades, enemigos, barras HP, sombras, VFX, clima) de los fondos y el Hub estático |
| **Stripping de Shaders No Utilizados (`SentisUnusedShaderStripper`)** | `com.unity.ai.inference` compilaba e incluía **>4.200 variantes de shaders gráficos y compute `Hidden/Sentis/*` / `ConvGeneric`** sin 1 sola referencia en runtime | **`IPreprocessShaders` + `IPreprocessComputeShaders`** descarta el 100% de variantes de `Packages/com.unity.ai.inference/` durante builds Android | Elimina compilación innecesaria en build, reduce peso de shaders en `.aab` y acelera arranque en GPU móvil |
| **Pooling de Objetos en Combate** | Pools ya presentes para enemigos (`_pool`), flechas (`_archerArrows`), proyectiles (`_effects`), chispas (`_sparks`), textos flotantes (`_floaters`) y clima (`_weatherMotes`) | Conservado 100% + nuevas referencias directas `EnemyView.Shadow` y `EnemyView.HealthImage` (cero `GetComponent` en `Update`) | Cero instanciaciones durante oleadas activas (verificado en `FiftyDefeatsAndRestartsReuseTheEnemyPool`) |
| **Frame Pacing & Arquitectura Android** | ARM64 + Swappy (`optimizedFramePacing = true`) + selector FPS 30/60/Auto en Ajustes | Conservado y verificado en `BuildPlaytest.cs` | Estabilidad térmica en teléfonos Android gama media/baja |

---

## 3. Tamaño del Paquete Android `.aab` (Antes vs. Después)

| Versión | Tamaño `.aab` | Tiempo Build Limpio | Detalle Técnico Honesto |
|---|---:|---:|---|
| `2.0.0-beta.7` (v30, base previa) | `66,87 MB` | >15 min (compilaba shaders Sentis) | Importador base `ASTC_6x6` general + `0` AudioMixer + `13` BGM/Amb en RAM (`DecompressOnLoad`) |
| **`2.0.0-beta.8` (v31, Release Candidate)** | **`81,72 MB`** (`85.691.686 bytes`) | **`323,1 s`** (`5 min 23 s`) | **Compromiso deliberado de calidad comercial:** 393 texturas de UI/Héroes/Enemigos/VFX subieron a **`ASTC_4x4`** (8 bpp, máxima nitidez de contornos y medallones, +14,85 MB en paquete), 39 arenas/fondos en `ASTC_6x6`, 13 pistas largas en **`Streaming + Vorbis`** (menor RAM en ejecución), `CapyMixer.mixer` incluido, y **`SentisUnusedShaderStripper`** eliminó >4.200 variantes no usadas. Sigue muy por debajo del límite base de **200 MB** de Google Play. |

*Verificación criptográfica y de SDK en el `.aab` final:* `jarsigner -verify -certs` = **`jar verified.`**, `Native ABIs = ['arm64-v8a']`, `base/root/billing.properties` = **`billing_client=8.3.0`**.
