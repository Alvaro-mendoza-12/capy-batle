# CAPY-BATTLE — Diseño y Verificación de Balance y Economía (Fase 12)

**Fecha:** 2026-11-22  
**Versión evaluada:** `2.0.0-beta.8` (`versionCode: 31`, rama `studio/beta-transformation`)  
**Herramienta de verificación:** `Assets/_Project/Tests/PlayMode/StudioBalanceAndPerformancePlaytest.cs` (`playtest/logs/balance_sim.json`)

---

## 1. Curva de Dificultad de Campaña (`1-01` → `1-04`) — Suavizado Aplicado

### Problema detectado en `docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` (commit `8f45734`)
- `1-01` tenía 3 oleadas (`6, 8, 10` = **24 enemigos**, PV base `44,00`).
- `1-02` saltaba bruscamente a 4 oleadas (`10, 12, 14, 16` = **52 enemigos**, PV base `62,15`) → un pico de **+117% de volumen enemigo** justo al salir del tutorial.

### Ajuste implementado en `PortraitMatch.cs` (`BeginWave`)
Se suavizó la etapa `1-02` (`_routeLevel == 2`) a `6 + wave * 2` (`8, 10, 12, 14` = **44 enemigos**), eliminando el escalón abrupto de apertura sin debilitar la progresión posterior:

| Etapa | Oleadas | Enemigos por Oleada (Antes) | Enemigos por Oleada (Después) | Total (Antes → Después) | Incremento Escalonado | PV Base Ola 1 | Límite |
|---|---:|---|---|---:|---:|---:|---:|
| **1-01** | 3 | `6, 8, 10` | `6, 8, 10` | `24 → 24` | Base | `44,00` | `150 s` |
| **1-02** | 4 | `10, 12, 14, 16` | **`8, 10, 12, 14`** | **`52 → 44`** | **`+83%`** *(antes `+117%`)* | `62,15` | `210 s` |
| **1-03** | 5 | `10, 12, 14, 16, 18` | `10, 12, 14, 16, 18` | `70 → 70` | **`+59%`** | `69,30` | `270 s` |
| **1-04** | 7 | `11, 13, 15, 17, 19, 21, 23` | `11, 13, 15, 17, 19, 21, 23` | `119 → 119` | **`+70%`** | `76,45` | `480 s` |

---

## 2. Resultados Reales de Simulación Determinista (`1-01` → `1-04`)

Ejecutado en Unity PlayMode con 2 semillas fijas emparejadas (`42` y `73`), sin mejoras permanentes artificiales y con los desbloqueos naturales de cada etapa (`1-01`: Arquero; `1-02`: +Piromante; `1-03`: +Hielo; `1-04`: +Tótem de Viento), usando la estrategia estándar (`Invocar → Fusionar → Escuadrón → Pulso termal`):

| Etapa | Semilla | Resultado | Oleadas | Vidas Cristal | Duración Simulada | Invocaciones | Maná Final | Oro Ganado | Lectura de Diseño |
|---|---:|---|---:|---:|---:|---:|---:|---:|---|
| **1-01** | 42 | **VICTORIA** | `3/3` | `10/10` (3★) | `38,4 s` | 5 | 48 | 266 | Victoria ágil (<45 s) que entrega el primer desbloqueo (*Piromante*) rápido |
| **1-01** | 73 | **VICTORIA** | `3/3` | `10/10` (3★) | `38,4 s` | 5 | 48 | 266 | Consistencia determinista 100% |
| **1-02** | 42 | **VICTORIA** | `4/4` | `10/10` (3★) | `67,5 s` | 6 | 100 | 224 | Escalado suave (~1,1 min) sin bloqueos al introducir *Piromante* |
| **1-02** | 73 | **VICTORIA** | `4/4` | `10/10` (3★) | `66,6 s` | 6 | 100 | 224 | Consistencia 100% tras suavizar oleada 1 (`10 → 8`) |
| **1-03** | 42 | **VICTORIA** | `5/5` | `7/10` (2★) | `145,0 s` | 8 | 78 | 267 | Entran contraataques enemigos; primera tensión real que motiva curación/mejoras |
| **1-03** | 73 | **VICTORIA** | `5/5` | `7/10` (2★) | `124,0 s` | 8 | 78 | 267 | Superable sin paywall, dejando margen para aspirar a 3★ mejorando equipo |
| **1-04** | 42 | **VICTORIA** | `7/7` | `5/10` (2★) | `226,2 s` | 11 | 50 | 374 | Reto sostenido de mitad de región; exige buena cobertura y gestión de maná |
| **1-04** | 73 | **VICTORIA** | `7/7` | `5/10` (2★) | `200,1 s` | 11 | 50 | 374 | Curva monotónica perfecta de vidas restantes: `10 → 10 → 7 → 5` |

---

## 3. Curva de Largo Plazo (`WaveSpawnerAndPath.cs`, 320+ Niveles)

Fórmula segmentada verificada en `WaveSpawnerAndPath.ComputeEnemyHp(wave, isBoss)`:
- **Base por oleada:** `55 × 1.16^(wave - 1)` (Jefes: `×4.0`).
- **Multiplicador por capítulo (`c`):**
  1. **Onboarding (`c = 1..16`):** lineal `+13%` por capítulo (`1 + 0.13 × (c - 1)`).
  2. **Medio plazo (`c = 17..64`):** `+0.022 × (c - 16)^1.48`.
  3. **Veterano (`c = 65..150`):** `+0.055 × (c - 64)^1.62`.
  4. **Mítico (`c = 151..360`):** `+0.110 × (c - 150)^1.70`, con tope seguro anti-desbordamiento en `2.500.000 PV`.

---

## 4. Economía de Partida y Meta-Progresión (`EconomyAndOfflineManager.cs`)

| Sistema | Parámetros Verificados | Equilibrio |
|---|---|---|
| **Maná inicial (Campaña)** | `30` maná · 1.ª invocación `10`, 2.ª `20`, `n`-ésima `10 + 10·n` | Garantiza 2 invocaciones + 1.ª fusión inmediata en el segundo 0 |
| **Mejora de Escuadrón en partida** | Nv. 1→2: `40` · Nv. 2→3: `80` · Nv. 3→4: `140` maná | Sube daño `+10%` y vida `+8` por nivel + probabilidad de invocar rango 2–3 |
| **Maná por baja / oleada** | `+4` maná/enemigo + `16 + 4·wave` por oleada superada | Flujo positivo continuo sin estancamiento (verificado en `AfterTheFirstFusionThePlayerCanAffordAnotherSummon`) |
| **Cofre Offline** | `90 + (cap - 1) × 9` oro/h · Tope `8 h` (`720` oro en cap. 1) | Recompensa el retorno diario sin devaluar el juego activo |
| **Regalo Diario** | `120 + (cap - 1) × 8` oro + `5` frutas + `1` semilla | Retroalimenta entrenamiento de mascotas y Tómbola |
| **Árbol de Maestría** | 6 talentos × 25 niveles (`150` niveles totales, sumidero `Base × (L+1)^1.85`) | Sumidero de oro profundo de meses sin inflación |
| **Altar del Yuzu (Gacha)** | `100` gemas (×1) / `900` gemas (×10) · Pity Legendario en 30 (`GachaSystem.PityLimit`) · `65% / 25% / 8,5% / 1,5%` | Transparencia total de probabilidades visible en UI; cero pay-to-win obligatorio en campaña |
| **Separación Oro vs. Gemas** | Victorias otorgan oro/fragmentos/frutas (verificado: `saved.gems == 0` en pruebas); recargas opcionales en Google Play Billing `8.3.0` | Economía limpia y respetuosa con el jugador F2P |

---

## 5. Pruebas de Regresión de Balance Verificadas

- `FullDefenseCanBeatTheBossAndPersistRewards` (5 semillas: `12, 29, 61, 7, 101`) — **5/5 PASS**.
- `FirstDefenseCanBeWonWithTwoArchersAndNoPermanentUpgrades` — **PASS** (<95 s).
- `CampaignTwoTowersChangesTheRulesAndPersistsTheCampaignOutcome` (`defend=true` gana, `defend=false` pierde) — **PASS**.
- `CampaignProgressionCurveStages1To4DeterministicSimulation` (8 corridas across `1-01..1-04`) — **8/8 victorias con escalado progresivo `10 → 10 → 7 → 5` vidas**.
- **Nota honesta:** Estas simulaciones confirman la salud matemática y jugable en motor con bot determinista; la validación final de sensaciones con jugadores humanos nuevos en dispositivo físico Android queda marcada como *Pendiente de validación con testers humanos en prueba cerrada*.
