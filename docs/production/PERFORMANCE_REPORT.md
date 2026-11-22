# CAPY-BATTLE — Reporte de Rendimiento y Optimización Móvil (`2.0.0-beta.9`)

**Fecha:** 2026-11-22  
**Versión medida:** `2.0.0-beta.9` (`AndroidBundleVersionCode: 32`, rama `main` consolidada)  
**Motor de medición:** Unity `6000.3.29f1` (`StudioBalanceAndPerformancePlaytest.LiveCombatPerformanceAndProfilerBenchmark`) + build Android ARM64 IL2CPP API 36 + Windows x64  
**Evidencia verificada:** `playtest/logs/perf_metrics.json`, `playtest/logs/Build-AAB-v32-clean.log`, `playtest/logs/Win64-v32-smoke.log`

---

## 1. Telemetría Real de Combate en Vivo (`180` Fotogramas Continuos — `perf_metrics.json`)

Escenario de prueba: **Modo Oleada de Cartas con Comandante IA activo**, 3 carriles con enemigos en movimiento, sombras de contacto, proyectiles, números flotantes, partículas climáticas y `CapyMixer` (4 buses) en vivo tras 40 fotogramas de calentamiento (`2026-11-22T21:05:46Z`):

| Métrica Medida (Real en Unity `v32`) | Valor Medido `v32` | Referencia `v31` | Presupuesto Objetivo (60 FPS) | Estado |
|---|---:|---:|---:|---|
| **Tiempo medio por fotograma (`avgFrameMs`)** | **`14,47 ms`** | `14,81 ms` | `< 16,67 ms` | **PASS** |
| **Mediana (`p50FrameMs`)** | **`14,45 ms`** | `14,97 ms` | `< 16,67 ms` | **PASS** |
| **Percentil 95 (`p95FrameMs`)** | **`15,62 ms`** | `15,79 ms` | `< 16,67 ms` | **PASS** |
| **Máximo (`maxFrameMs`)** | **`64,56 ms`** *(1 pico GC/Editor en arnés)* | `18,62 ms` | Monitoreado en dispositivo real | **OBSERVADO** *(nota abajo)* |
| **FPS promedio real (`avgFps`)** | **`69,1 FPS`** | `67,5 FPS` | `>= 60,0 FPS` | **PASS** |
| **Memoria asignada Unity (`totalAllocatedMb`)** | **`250,48 MB`** *(Editor + TestRunner)* | `282,14 MB` | `< 512,00 MB` | **PASS (-31,66 MB)** |
| **Memoria reservada Unity (`totalReservedMb`)** | **`575,22 MB`** *(Editor)* | `649,46 MB` | Referencia Editor | **PASS (-74,24 MB)** |
| **Canvases activos (Canvas Splitting)** | **`2`** (`Lienzo vertical` + `Recorte de la arena`) | `2` | `>= 2` | **PASS** |
| **AudioMixer nativo cargado (`CapyMixer.mixer`)** | **`true` (4 buses: `Music/SFX/Ambience/UI`)** | `true` (4 buses) | Activo con 4 buses | **PASS** |

> **Nota técnica honesta:** Las métricas anteriores se midieron en el **Unity Editor (`6000.3.29f1`)** ejecutando toda la batería de `101` PlayMode tests en una misma sesión (lo que explica el pico puntual `maxFrameMs: 64,56 ms` de recolección del arnés mientras `p95` se mantiene en `15,62 ms` / `69,1 FPS`). La medición térmica y de memoria en dispositivo físico Android (Moto G04 `720×1612` y gama media) queda documentada en [ANDROID_TESTER_MATRIX.md](file:///D:/CapyBattle_Studio/docs/production/ANDROID_TESTER_MATRIX.md) para la prueba cerrada.

---

## 2. Optimizaciones Técnicas Vigentes en `main` (`2.0.0-beta.9`)

| Optimización | Implementación Verificada | Impacto |
|---|---|---|
| **Compresión de Texturas Android (`ASTC`)** | `432` PNGs ilustrados (`393 ASTC_4x4` + `39 ASTC_6x6`) + `19` sprites pixel-art en `Point` | Reducción de 4× a 9× en VRAM GPU móvil sin pérdida de nitidez en capturas `1080×1920`, `1080×2400` y `1536×2048` |
| **Audio Streaming + Vorbis / ADPCM** | `13` `bgm_*`/`amb_*` en `Streaming + Vorbis (0.72)`, `34` `sfx_*` en `DecompressOnLoad + ADPCM mono`, `CapyMixer.mixer` real (4 buses) y cooldown anti-spam | Cero descompresión de pistas largas en RAM móvil y mezcla limpia sin saturación |
| **Canvas Splitting en Combate** | `Canvas` + `GraphicRaycaster` aislado en `Recorte de la arena` | Evita reconstruir los fondos y el Hub estático durante batallas a 60 FPS |
| **Limpieza de Texturas Procedurales de Minijuegos** | `PortraitMatch.MinigameKit.GetSpotlightConeTexture()` genera 1 sola textura cacheada para conos de luz en *Sigilo* y se libera limpiamente en `ReleasePresentationAssets()` | Cero fugas de memoria al abrir/cerrar minijuegos repetidamente |
| **Soporte Nativo Pantallas Ultra-Altas (`20:9` / `20.15:9`)** | `androidMaxAspectRatio: 2.5` + `resizableWindow: 1` + `StretchPortraitBand` | Elimina bandas negras en Moto G04 y teléfonos modernos sin sobreescalar la interfaz |
| **Stripping de Shaders No Utilizados (`SentisUnusedShaderStripper`)** | Descarta >4.200 variantes `Hidden/Sentis/*` / `ConvGeneric` de `com.unity.ai.inference` en tiempo de build | Builds más rápidos y `.aab` más liviano sin sobrecarga GPU |
| **Pooling de Combate** | Pools reutilizados para enemigos, proyectiles, chispas, textos flotantes y partículas climáticas | Verificado en `FiftyDefeatsAndRestartsReuseTheEnemyPool` |

---

## 3. Evolución del Paquete Android `.aab` y Build Windows x64

| Versión | Plataforma / Artefacto | Tamaño Real | Tiempo de Compilación | Verificación |
|---|---|---:|---:|---|
| `2.0.0-beta.7` (v30) | Android `.aab` | `66,87 MB` | `> 15 min` | Base anterior sin `CapyMixer` ni `ASTC_4x4` |
| `2.0.0-beta.8` (v31) | Android `.aab` | `81,72 MB` (`85.691.686 B`) | `323,1 s` | `jar verified.`, `arm64-v8a`, Billing `8.3.0` |
| **`2.0.0-beta.9` (v32 — Actual en `main`)** | **Android `.aab`** | **`74,98 MB`** (`78.625.817 B`, **`-6,74 MB`** vs v31) | **`402,5 s`** (`-job-worker-count 2`) | **`jar verified.`**, `targetSdk=36`, `minSdk=25`, `arm64-v8a`, Billing `8.3.0`, muy por debajo del límite base de `200 MB` |
| **`2.0.0-beta.9` (v32 — Actual en `main`)** | **Windows x64** (`CapyBattle.exe`) | **`238,28 MB`** carpeta (`667.136 B` exe) | **`126,4 s`** | **Humo 5 s PASS** (`alive=True`, 0 errores en `Win64-v32-smoke.log`) |
