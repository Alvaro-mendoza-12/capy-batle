# CAPY-BATTLE — Informe de Auditoría e Integración de las Cuatro Ramas en `main`

**Fecha:** 2026-11-22  
**Repositorio:** `https://github.com/Alvaro-mendoza-12/capy-batle.git`  
**Proyecto local:** `D:\CapyBattle_Studio`  
**Rama de destino consolidada:** `main` (con respaldo local `backup/main-before-consolidation` apuntando al estado original `8f45734`)

---

## 1. Las Cuatro Ramas Remotas Identificadas (`git ls-remote --heads origin`)

| # | Denominación solicitada | Nombre real en GitHub | Commit Tip (SHA) | Ancestro común con `origin/main` | Estado antes de consolidación |
|---|---|---|---|---|---|
| 1 | `main` | `origin/main` | `8f45734` | `8f45734` | Rama principal base (ya contenía PR #1 `045b6fd` y PR #2 `8f45734`) |
| 2 | `studio/beta-transformation` | `origin/studio/beta-transformation` | `7065f43` | `8f45734` | 3 commits adelante de `origin/main` (transformación estudio C1–C3) |
| 3 | *copy perfil guía tablero* | `origin/capy-perfil-guia-tablero` | `70b06a1` | `70b06a1` | **Ya integrada 100% en `origin/main`** vía PR #1 (`045b6fd`) y PR #2 (`8f45734`) |
| 4 | *copy R2 perfil y modos* | `origin/capy-r2-perfil-y-modos` | `ae59c43` | `045b6fd` | 1 commit (`ae59c43`) sobre `045b6fd` con `docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` (blob `cdd1bba` idéntico byte a byte a `70b06a1` en `main`) |

---

## 2. Auditoría Detallada de Commits y Funcionalidades por Rama

### A. `origin/capy-perfil-guia-tablero` (`70b06a1`, 11 commits desde `59751d9`)
- **Bloque PR #1 (`045b6fd` — *rediseñar perfil y guiar movimientos y fusiones*):**
  - `8c74c03`: Rediseño de `PortraitMatch.JourneyProfile.cs` (pestañas *Mi perfil* / *Visitar*, métricas Ruta/Estrellas/Trofeos, código compartible) y preparación de guía visual de arrastre (`PortraitMatch.Presentation.cs`, `DragDropUnitController.cs`).
  - `de7ac7d` & `3ae29a0`: Pruebas EditMode (`MergeAndEconomyTests.cs`) y PlayMode (`CampaignPlaytest.cs`) cubriendo destinos admitidos por la cuadrícula y guía de arrastre en campaña.
  - `0e668d3`: Validación compartida y clasificación de arrastre (`GridDropKind.Move / Merge / Invalid` en `MergeGridManager.cs`).
- **Bloque PR #2 (`8f45734` — *pulir combate, perfil y presentación de modos*):**
  - `f404ab5` & `32ad001`: Pruebas PlayMode de aviso de ataque/pausa del duelo local y conservación de maná del alquimista al mover.
  - `50ee147` & `2f7aa2c`: Distinción visual de acciones en `PortraitMatch.CombatHud.cs`, cuenta regresiva pausable del rival IA en `PortraitMatch.Competitive.cs`, objetivo de oleadas en `PortraitMatch.Modes.cs` y clarificaciones de modos locales.
  - `99acbc4` & `a964f69`: Conservación del ciclo de maná del alquimista (`GridUnitInstance.ManaGenerationElapsed`) en `UnitCombatController.cs` y `MergeGridManager.cs`.
  - `70b06a1`: `docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` (diagnóstico de curva 1-01 → 1-04 y dirección visual Junco).
- **Verificación de estado:** `git merge-base --is-ancestor origin/capy-perfil-guia-tablero origin/main` = **`True`** (100% presente en `main` sin duplicación).

### B. `origin/capy-r2-perfil-y-modos` (`ae59c43`, 1 commit desde `045b6fd`)
- `ae59c43`: `docs: medir dificultad y orientar el rediseño de combate` — crea `docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` (36 líneas, SHA blob `cdd1bbaae68ccd54678115a2b5a3af14c32a08fc`).
- **Verificación forense:** `git diff origin/capy-perfil-guia-tablero:docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md origin/capy-r2-perfil-y-modos:docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` resultó **vacío** (idéntico byte a byte a `70b06a1`). No existían commits ni archivos adicionales exclusivos en `capy-r2-perfil-y-modos` respecto a `045b6fd`.
- **Integración trazable en `main`:** Se ejecutó `git merge --no-ff origin/capy-r2-perfil-y-modos` → commit **`2775adb`** (`0` conflictos, `git diff 8f45734 2775adb` vacío, conservando 100% de PR #2 y registrando `ae59c43` oficialmente como ancestro de `main`).

### C. `origin/studio/beta-transformation` (`7065f43`, 3 commits desde `8f45734`)
- `1e5c6c0`: Reparación de error de compilación `CS1061` heredado de PR #2 en `PortraitMatch.JourneyProfile.cs:51`, reparación de recorte P0 en botón `Invocar` y 8 etiquetas de `Perfil`, unificación visual `CreateStudioMedallion`, sombras de contacto en defensores/enemigos, barras de vida enemigas con marco oscuro y `Canvas` dinámico aislado en `Recorte de la arena`.
- `618e6c5`: Creación de `CapyMixer.mixer` real (4 buses: `Music`, `SFX`, `Ambience`, `UI`), cableado de SFX no usados (`sfx_summon`, `sfx_enemy_hit`, `sfx_btn_back`), y `StudioMobileOptimizer` sobre `432` PNGs (`ASTC_4x4`/`ASTC_6x6`) y `47` WAVs (`Streaming+Vorbis`/`ADPCM`).
- `7065f43`: Suavizado de oleadas de `1-02` (`10,12,14,16 → 8,10,12,14`), `SentisUnusedShaderStripper`, suite `StudioBalanceAndPerformancePlaytest`, versión `2.0.0-beta.8` (v31) y 10 documentos en `docs/production/`.
- **Integración trazable en `main`:** Se ejecutó `git merge --no-ff origin/studio/beta-transformation` → commit **`4b676bd`** (`0` conflictos, `git diff 7065f43 4b676bd` vacío; EditMode `25/25 PASS` verificado inmediatamente después del merge).

---

## 3. Verificación Post-Consolidación

- **Respaldo de seguridad:** `backup/main-before-consolidation` → `8f45734`.
- **Ramas originales preservadas (sin eliminar, sin force push):** `origin/capy-perfil-guia-tablero`, `origin/capy-r2-perfil-y-modos`, `origin/studio/beta-transformation`.
- **`git branch -r --merged main`:** confirma que **las cuatro ramas** son ancestros verificados de `main`.
- **Sistemas duplicados:** **0** (se verificó que ninguna mejora de PR #1, PR #2, R2 ni Studio C1–C3 fue sobrescrita ni duplicada).
