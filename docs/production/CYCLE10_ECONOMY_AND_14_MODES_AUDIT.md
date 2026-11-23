# CAPY-BATTLE — Auditoría Final de Economía de Largo Plazo y los 14 Modos de Combate (Ciclo 10)

> [!IMPORTANT]
> **Separación Estricta de Datos (`TelemetryDataOrigin`):**  
> Todas las tablas de este documento provienen de **simulaciones deterministas ejecutadas sobre las fórmulas reales del motor en Unity 6 (`DETERMINISTIC_SIMULATION`)** y pruebas automatizadas (`AUTOMATED_TEST_RUN`). **Ningún valor corresponde a jugadores humanos reales.**

---

## 1. Diagnóstico de Causa Raíz de las 3 Anomalías Económicas Detectadas

| Anomalía Detectada Pre-Ciclo 10 | Causa Raíz Real en Código | Solución Real Jugable Implementada (Sin Inflar Precios) | Resultado Post-Ciclo 10 |
| :--- | :--- | :--- | :--- |
| **1. Casual hacía `13` mejoras en `30 min`** | El simulador asumía 6 héroes desbloqueados desde el minuto 0 (en lugar de `1..3`) y sumaba cada 5 frutas sobrantes como `+1` mejora artificial. | Modelado fiel de héroes realmente desbloqueados por etapa (`1..3` en 30 min) y separación explícita entre niveles de héroe, entrenamiento, forja de néctar y reliquias. | **Casual 30 min:** `3` mejoras de héroe (+3 entrenamientos), `3/25` héroes, `2/40` etapas, `434` oro, `22` frutas (`9` gastadas). |
| **2. Casual completaba `20/20` etapas y `25/25` héroes en `30 días`** | La campaña solo tenía 20 etapas artesanales y el desbloqueo terminaba en la semana 3–4, dejando sin contenido de largo plazo. | **Expansión jugable a 40 Etapas (5 Capítulos, 5 Biomas):** Cap. 3 *Selva* (`VenomHydra`), Cap. 4 *Cráter de Basalto* (`AshShaman` + `MagmaEmperor`) y Cap. 5 *Ciudadela del Eclipse* (`VoidStalker` + `EclipseSovereign`) + 5 Eventos UTC rotativos + `Ruta (12)`. | **Casual 30 días:** `24/40` etapas (16 etapas de Volcán y Eclipse por conquistar), `18/25` héroes.<br>**Habitual F2P 30 días:** `33/40` etapas, `21/25` héroes. |
| **3. Casual ganaba `1,218` frutas y solo gastaba `497` (`40.8%`)** | Al estabilizarse el escuadrón principal, no existía ningún sumidero de mid/endgame para las frutas excedentes: las Reliquias eran estáticas y la Evolución terminaba en Etapa IV. | 3 nuevos sistemas con utilidad real en combate:<br>1. **Forja del Huerto (`Néctar Dorado`):** `15 Frutas + 120 Oro → +1 Néctar` (`−20%` oro durante evento *Forja del Volcán*).<br>2. **Reliquias Mejorables (`Nv. 1 → 10`):** las 4 Reliquias del Santuario se forjan con Frutas + Néctar + Oro y escalan maná, velocidad, daño a jefes y vida máxima.<br>3. **Evolución Etapa V (*Guardián Ancestral*):** exige Nv. 14+, Frutas y Néctar Dorado, otorga `2.15×` poder y **Pasiva V (*Destello Astral*)**. | **Casual 30 días:** `952 / 952` frutas absorbidas (`100%`) con `10` Néctares forjados y `14` mejoras de Reliquia.<br>**Habitual F2P 30 días:** `1,364 / 1,366` frutas absorbidas (`99.9%`) con `21` Néctares y `19` mejoras de Reliquia. |

---

## 2. Simulación Determinista Re-Calibrada (`6 Perfiles × 6 Horizontes`, 40 Etapas)

*Fuente verificada:* `D:\CapyBattle_Studio\playtest\logs\economy_simulation_6x6.json` (`dataOrigin: "DETERMINISTIC_SIMULATION"`).

| Perfil Simulado | Horizonte | Oro Obtenido | Oro Gastado | Frutas Obt. / Gast. (% Abs.) | Néctar Forjado | Reliquias Forjadas | Mejoras Totales | Héroes Desbloq. | Evoluciones | Etapas (de 40) | Poder (`PWR`) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **1. Casual (F2P)** | `30 min` | 434 | 290 | `22 / 9 (40.9%)` | 0 | 0 | **3** | 3 / 25 | 0 | **2 / 40** | 260 |
| **1. Casual (F2P)** | `2 horas` | 1,598 | 1,342 | `52 / 26 (50.0%)` | 0 | 0 | 10 | 4 / 25 | 0 | 5 / 40 | 472 |
| **1. Casual (F2P)** | `1 día` | 2,140 | 1,956 | `62 / 58 (93.5%)` | 0 | 2 | 12 | 4 / 25 | 1 | 6 / 40 | 542 |
| **1. Casual (F2P)** | `3 días` | 4,725 | 4,604 | `125 / 124 (99.2%)` | 1 | 3 | 20 | 5 / 25 | 3 | 9 / 40 | 834 |
| **1. Casual (F2P)** | `7 días` | 9,890 | 9,702 | `276 / 272 (98.6%)` | 2 | 6 | 37 | 8 / 25 | 5 | 13 / 40 | 1,408 |
| **1. Casual (F2P)** | `30 días` | 34,175 | 34,054 | **`952 / 952 (100%)`** | **10** | **14** | 88 | **18 / 25** | 9 | **24 / 40** | 2,822 |
| **2. Habitual / 5. F2P Puro** | `30 min` | 689 | 522 | `28 / 11 (39.3%)` | 0 | 0 | **4** | 3 / 25 | 0 | 2 / 40 | 292 |
| **2. Habitual / 5. F2P Puro** | `1 día` | 3,655 | 3,377 | `83 / 71 (85.5%)` | 0 | 2 | 16 | 5 / 25 | 2 | 8 / 40 | 724 |
| **2. Habitual / 5. F2P Puro** | `7 días` | 15,325 | 15,181 | `370 / 369 (99.7%)` | 4 | 8 | 49 | 10 / 25 | 5 | 17 / 40 | 1,668 |
| **2. Habitual / 5. F2P Puro** | `30 días` | 53,830 | 53,761 | **`1,366 / 1,364 (99.9%)`** | **21** | **19** | 107 | **21 / 25** | 10 | **33 / 40** | 3,214 |
| **3. Intensivo (F2P)** | `30 min` | 1,089 | 904 | `41 / 18 (43.9%)` | 0 | 0 | 7 | 4 / 25 | 0 | 3 / 40 | 396 |
| **3. Intensivo (F2P)** | `7 días` | 21,030 | 20,961 | `469 / 468 (99.8%)` | 6 | 9 | 56 | 12 / 25 | 6 | 22 / 40 | 1,914 |
| **3. Intensivo (F2P)** | `30 días` | 68,690 | 68,428 | **`1,699 / 1,699 (100%)`** | **27** | **25** | 119 | **24 / 25** | 11 | **40 / 40** | 3,664 |
| **4. Estratégico (F2P)** | `7 días` | 17,845 | 17,558 | `448 / 446 (99.6%)` | 6 | 9 | 52 | 11 / 25 | 6 | 20 / 40 | 1,756 |
| **4. Estratégico (F2P)** | `30 días` | 60,285 | 60,133 | **`1,621 / 1,613 (99.5%)`** | **22** | **23** | 118 | **23 / 25** | 10 | **38 / 40** | 3,644 |
| **6. Compras Opcionales** | `7 días` | 20,470 | 20,331 | `425 / 421 (99.1%)` | 4 | 8 | 51 | 13 / 25 | 7 | 20 / 40 | 1,882 |
| **6. Compras Opcionales** | `30 días` | 63,995 | 63,414 | **`1,508 / 1,505 (99.8%)`** | **20** | **22** | 118 | **25 / 25** | 11 | **37 / 40** | 3,698 |

---

## 3. Auditoría Individual de los 14 Modos de Combate (`all_14_modes_audit.json`)

*Fuente verificada:* `D:\CapyBattle_Studio\playtest\logs\all_14_modes_audit.json` (generada por `DeterministicEconomySimulator.RunAll14ModesAudit()`).

| # | Modo (`DefenseMode`) | Maná Inicial | Maná/Baja | Curva Costo | Tiempo Llenar 9 Casillas | Tope Diario / Anti-Exploit | Hallazgo y Corrección Real Aplicada en Ciclo 10 |
| :-: | :--- | :---: | :---: | :--- | :---: | :--- | :--- |
| **1** | **Campaign (40 Etapas)** | `30` (`100` en 2 Torres) | `10` | `10 + 10*n` | `138 s` | Repeticiones: `3/día` completas (luego `35%`) | Ampliada de 20 a **40 etapas / 5 biomas / 5 jefes** + 2 enemigos nuevos. |
| **2** | **WaveCards (Cartas)** | `40` | `6.2` | `base + 4*n` | `132 s` | Oro oleada + récord | Escalado `+4` y `0.62×` maná impiden llenar tablero `< 60 s`. |
| **3** | **Horde (Infinita)** | `30` | `10` | `10 + 10*n` | `138 s` | Oro oleada + récord | Ahora rota los **5 jefes** cada 5 oleadas (`5→Reina, 10→Coloso, 15→Hidra, 20→Magma, 25+→Eclipse`). |
| **4** | **Towers (Dos Torres)** | **`60`** *(antes 30)* | `10` | `10 + 10*n` | `114 s` | Oro oleadas | **Corregido:** `+30` maná inicial permite cubrir ambos carriles sin fugas injustas en oleada 1. |
| **5** | **LocalCoop (2 Jug.)** | **`60`** *(antes 30)* | `10` | `10 + 10*n` | `114 s` | Apoyo J2 con CD `19 s` | **Corregido:** `60` maná inicial para apertura simétrica en 2 rutas. |
| **6** | **Flood (Crecida)** | `50` | `10` | `10 + 10*n` | `122 s` | `+220` oro `1/día UTC` | Equilibrado; bono diario protegido por `floodRewardDay` monótono. |
| **7** | **BossRush (Asalto)** | `60` | `10` | `10 + 10*n` | `116 s` | **`2/día` completas** (luego `25%`) | **EXPLOIT CERRADO:** antes daba `BossRushGold` ilimitado; Jefe 3 ahora es *Soberano del Eclipse* (+1 Néctar en evento Eclipse). |
| **8** | **Frost (Valle Nevado)** | `40` | `6.2` | `base + 2 + 4*n` | `142 s` | Bono diario `1/día UTC` + Skin | Hereda escalado `WaveCards` + penalización `+2` maná/carta. |
| **9** | **Jungle (Selva)** | `40` | `6.2` | `base + 4*n` | `130 s` | **`1/día UTC`: `+150` oro + `6` frutas** | **Mejorado:** incentivo diario no explotable (`dailyJungleEventDay`). |
| **10** | **Desert (Cañón)** | **`60`** *(antes 30)* | `10` | `10 + 10*n` | `114 s` | **`1/día UTC`: `+180` oro + `4` frutas** | **Mejorado:** `60` maná inicial para 2 rutas + incentivo diario (`dailyDesertEventDay`). |
| **11** | **TimeTrial (Reloj)** | `60` | `10` | `10 + 10*n` | `112 s` | **`2/día` completas** (luego `+30`) | **EXPLOIT CERRADO:** antes otorgaba `+120` oro ilimitados cada 90 s. |
| **12** | **ArenaDuel (Liga IA)** | `30` | `10` | `10 + 10*n` | `136 s` | Esencias `3/día`; **Oro `4/día`** | **EXPLOIT CERRADO:** tope diario de oro + daño de fusión ajustado de `12/22%` a `10/18%` para evitar victorias en `<45 s`. |
| **13** | **LaneSiege (Asedio)** | `40` | `6.2` | `base + 4*n` + Orbe `+18/12.5s` | `108 s` | **`2/día` completas (`+160g + 1 Esenc.`)** | **EXPLOIT CRÍTICO CERRADO:** antes daba `+1` Esencia infinita por victoria y Orbes cada `6.5 s` (subido a `12.5 s`). |
| **14** | **DailyChallenge** | `30` (`18` regla 2) | `10` | `10 + 10*n` | `138 s` | `1` Cofre del Huerto / día UTC | Equilibrado con 3 reglas diarias rotativas. |
