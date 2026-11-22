# CAPY-BATTLE — Reporte de Rendimiento y Optimización Móvil (`2.0.0-beta.10` / `v33`)

**Fecha:** 2026-11-22  
**Versión medida:** `2.0.0-beta.10` (`AndroidBundleVersionCode: 33`, rama `studio/commercial-transformation`)  
**Motor de medición:** Unity `6000.3.29f1` (`StudioBalanceAndPerformancePlaytest.LiveCombatPerformanceAndProfilerBenchmark`) + build Android ARM64 IL2CPP API 36 + Windows x64  
**Evidencia verificada:** `playtest/logs/perf_metrics.json`, `playtest/logs/Cycle4-Optimizer.log`, `playtest/logs/Build-AAB-v33-clean.log`, `playtest/logs/Win64-v33-smoke.log`

---

## 1. Telemetría Real de Combate en Vivo (`180` Fotogramas Continuos — `perf_metrics.json`)

Medido el `2026-11-22T23:09:42Z` con todas las nuevas mecánicas activas (combos elementales, sinergias de tablero, estados continuos, sombras, partículas, Canvas Split y `CapyMixer` 4 buses):

| Métrica Medida (Real en Unity `v33`) | Valor `v33` | Referencia `v32` | Presupuesto Objetivo (60 FPS) | Estado |
|---|---:|---:|---:|---|
| **Tiempo medio por fotograma (`avgFrameMs`)** | **`14,43 ms`** | `14,47 ms` | `< 16,67 ms` | **PASS** |
| **Mediana (`p50FrameMs`)** | **`14,44 ms`** | `14,45 ms` | `< 16,67 ms` | **PASS** |
| **Percentil 95 (`p95FrameMs`)** | **`15,05 ms`** | `15,62 ms` | `< 16,67 ms` | **PASS** |
| **Máximo (`maxFrameMs`)** | **`17,06 ms`** | `64,56 ms` | `< 25,00 ms` | **PASS (0 picos GC)** |
| **FPS promedio real (`avgFps`)** | **`69,3 FPS`** | `69,1 FPS` | `>= 60,0 FPS` | **PASS** |
| **Memoria asignada Unity (`totalAllocatedMb`)** | **`259,57 MB`** *(Editor + TestRunner)* | `250,48 MB` | `< 512,00 MB` | **PASS** |
| **Memoria reservada Unity (`totalReservedMb`)** | **`597,22 MB`** *(Editor)* | `575,22 MB` | Referencia Editor | **PASS** |
| **Canvases activos (Canvas Splitting)** | **`2`** (`Lienzo vertical` + `Recorte de la arena`) | `2` | `>= 2` | **PASS** |
| **AudioMixer nativo cargado (`CapyMixer.mixer`)** | **`true` (4 buses: `Music/SFX/Ambience/UI`)** | `true` (4 buses) | Activo con 4 buses | **PASS** |

---

## 2. Optimización de Activos Móviles (`StudioMobileOptimizer` Verificado)

- **Texturas Android (`444 / 444` PNGs optimizados, `0` sin compresión):** `405` en **`ASTC_4x4`** (incluyendo las 12 nuevas ilustraciones de *Coloso Obsidiana* y la *Boutique*) + `39` arenas/fondos en **`ASTC_6x6`**.
- **Audio Android (`53 / 53` clips WAV optimizados):** `14` pistas de música/ambiente en **`Streaming + Vorbis`** (incluyendo la nueva `bgm_event_festival.wav`) + `39` efectos SFX en **`DecompressOnLoad + ADPCM mono`** (incluyendo los 5 nuevos SFX) con anti-spam cooldown y mezcla por 4 buses.
- **Shaders & Pooling:** `SentisUnusedShaderStripper` activo + pooling reutilizado para enemigos, proyectiles, chispas, anillos VFX y textos flotantes (`CombatLoadTest` 10 min simulados + `FiftyDefeatsAndRestartsReuseTheEnemyPool` PASS).
- **Calidad adaptativa para gama de entrada (Moto G04):** Selector de FPS (`30 / 60 / Pantalla`) y selector de detalle de efectos (`Suave / Equilibrado / Alto`) en Ajustes, más `androidMaxAspectRatio = 2.5` y `optimizedFramePacing = true`.

---

## 3. Evolución de Compilaciones (`v31` → `v32` → `v33`)

| Versión | Plataforma | Tamaño Real | Tiempo Build | Verificación |
|---|---|---:|---:|---|
| `2.0.0-beta.8` (v31) | Android `.aab` | `81,72 MB` | `323,1 s` | `jar verified.`, ARM64, API 36 |
| `2.0.0-beta.9` (v32) | Android `.aab` | `74,98 MB` | `402,5 s` | `jar verified.`, ARM64, API 36 |
| **`2.0.0-beta.10` (v33 — Actual)** | **Android `.aab`** | **`76,42 MB`** (`80.133.758 B`) | **`328,8 s`** (`-job-worker-count 2`) | **`jar verified.`**, `arm64-v8a`, `targetSdk=36`, `minSdk=25`, **`billing_client=8.3.0`** (+12 ilustraciones y +6 audios con solo `+1,44 MB`) |
| **`2.0.0-beta.10` (v33 — Actual)** | **Windows x64** | **`241,42 MB`** carpeta (`667.136 B` exe) | **`64,3 s`** | **Humo 5 s PASS** (`alive=True`, `0` errores) |
