# CAPY-BATTLE — Estudio de Diseño de Producto, Progresión, Economía, Maná y Simulaciones (Ciclo 6 — `2.0.0-beta.11` / `v34`)

**Rama de trabajo:** `studio/cycle-6-gameplay-economy` (creada desde `studio/commercial-transformation` `7a0237c`, preservando `main` `77ed038` y todas las ramas históricas intactas).

> [!IMPORTANT]
> **Declaración de Integridad de Datos:** Todas las tablas de progresión temporal (`30 min` a `30 días`) y curvas de maná (`60 s`, `120 s`, `300 s`) contenidas en este documento y en `playtest/logs/economy_simulation_6x6.json` / `playtest/logs/mana_pacing_60_120_300.json` corresponden a **simulaciones matemáticas deterministas ejecutadas sobre las fórmulas reales del motor en Unity 6**, y se identifican explícitamente como simulaciones de estudio (nunca como telemetría de jugadores humanos reales).

---

## 1. Auditoría Profunda de los 15 Puntos de Juego (Fase 1)

| # | Punto Auditado | Diagnóstico Pre-Ciclo 6 | Transformación Implementada en Ciclo 6 (`v34`) |
| :-: | :--- | :--- | :--- |
| **1** | **¿Qué puede hacer un jugador nuevo?** | Inicia en `1-01` con `0` oro, `0` gemas, `12` frutas, `2` semillas y `capi_archer`, sin guía estructurada de objetivos por horizonte. | Se incorporó la **Hoja de Ruta de Progresión (`Ruta (9)` en Misiones)** dividida en **Corto, Medio y Largo Plazo**, mostrando qué desbloquear, cómo lograrlo y qué recompensa otorga cada hito. |
| **2** | **¿Qué puede desbloquear?** | 25 capibaras, 4 etapas de evolución, entrenamiento de 3 atributos, 6 talentos de Maestría, 4 Reliquias, 4 Armas y 18 Cosméticos. | Todos los sistemas quedaron conectados en el **Inspector de Mejora y Vista Previa** (`Equipo` y `Colección`), mostrando requisitos de desbloqueo, nivel, evolución y pasivas. |
| **3** | **¿Cuánto tarda en su primera mejora?** | `1-01` (~55 s) entrega `~255` oro; subir `Nv. 1 → 2` cuesta `50` oro + `2` fragmentos (`0` frutas para que la primera mejora sea inmediatamente accesible). | Se mantuvo `Nv. 1 → 2` accesible (`50` oro + `2` frag + `0` frutas) y desde `Nv. 2 → 3+` se exige **Oro + Fragmentos + Manzanas/Frutas** escalados por nivel y rareza (`Común / Raro / Épico / Legendario`). |
| **4** | **¿Cuántas unidades puede invocar?** | Hasta `9` defensores en la cuadrícula `3×3`, fusionables hasta Rango 6. | Se conectó el **Poder del Escuadrón (`PWR`)** de los 6 titulares con el **Poder Recomendado (`100..1,860 PWR`)** de cada una de las 20 etapas de campaña. |
| **5** | **¿Cuánto tarda en conseguir maná?** | En modos de cartas (`WaveCards / Frost / Jungle / LaneSiege`) el costo de carta era fijo (`10..30`) mientras cada baja daba `10` maná, llenando el tablero en `< 35 s`. | Se corrigió la causa raíz: cada carta desplegada incrementa `summonsInMatch` y escala el costo de las cartas en mano (`+4` maná por despliegue), calibrando el maná por baja en modos de cartas a `0.62×` y el bono de oleada a `8 + 2 * oleada`. |
| **6** | **¿Qué recompensas obtiene?** | `FirstClearGold` era plano (`100` oro desde `1-02` en adelante) y no entregaba fragmentos garantizados por etapa en `1-02..2-02`. | `FirstClearGold` ahora escala progresivamente (`180` en `1-01`, `125..440` según etapa y jefe de región) y cada una de las **20 etapas** entrega **Fragmentos Garantizados de Primera Victoria (`3..8` fragmentos)** del héroe destacado. |
| **7** | **¿Qué recursos necesita para mejorar?** | `TryUpgrade` solo pedía Oro y Fragmentos (ignoraba Frutas y Rareza). | `PlayerProgression.TryUpgrade` ahora exige **Oro + Fragmentos + Manzanas/Frutas** (desde `Nv. 2+`) multiplicados por `RarityResourceScale(rarity)` (`Común 1.0×`, `Raro 1.15×`, `Épico 1.35×`, `Legendario 1.60×`). |
| **8** | **¿Cuánto cuesta evolucionar?** | Costo plano (`600 / 1800 / 4500` oro, `12 / 30 / 65` frag, `2 / 5 / 10` esencias, `0` frutas) sin importar la rareza. | `PlayerProgression.TryEvolve` ahora exige **Nivel mínimo (`3 / 6 / 9`) + Oro + Fragmentos + Manzanas/Frutas (`4 / 12 / 25` base) + Esencias (`2 / 5 / 10` base)** escalados por rareza (`Épico +25%`, `Legendario +50%`). |
| **9** | **¿Qué actividades dan frutas?** | Batallas, Cosecha, Paseo, Saltos, Cruce, Taller Frutal, Sigilo y Luciérnagas. | Se cerraron los grifos infinitos de frutas en Taller, Sigilo, Luciérnagas y repetición de `1-01` mediante **cupos diarios UTC de recompensa completa** seguidos de modo práctica. |
| **10** | **¿Qué modos dan recompensas repetibles?** | Taller Frutal, Sigilo, Incursión Vikinga (`+2` frag. épicos por partida sin límite) y repetición de campaña. | `TryConsumeDailyRepeatableAllowance` limita las partidas diarias de recompensa completa (`1/día` para fragmentos épicos en Vikingos, `2/día` en Taller/Sigilo/Luciérnagas, `3/día` en repeticiones de campaña). |
| **11** | **¿Cuánto tarda en los primeros niveles?** | `1-01`: ~55 s; `1-02`: ~85 s; `1-03`: ~110 s; `1-04`: ~140 s. | Curva inicial fluida que enseña mecánicas en `1-01..1-03` y exige mejoras reales de equipo desde `1-04` (Reina 3 Fases, `230 PWR`) hasta `3-04` (`1,860 PWR`). |
| **12** | **¿Qué sistemas estaban desconectados?** | Frutas desconectadas del nivel principal; nivel desconectado de la vida en combate; nivel de Bardo/Alquimista desconectado de su aura/maná. | Conectados al 100%: el nivel y la evolución ahora aumentan **Daño, Vida máxima en combate (`+6 HP/nv, +18 HP/evo`), Cadencia (`+1,5%/nv`), Aura del Bardo (`+4%/nv, +10%/evo`), Maná del Alquimista (`+5%/nv, +12%/evo`) y Pasivas de Evolución II–IV**. |
| **13** | **¿Qué mejoras no tenían efecto perceptible?** | Subir de nivel a `capi_wind_totem` o `capi_alchemist` no mejoraba su habilidad de apoyo/maná, y las evoluciones solo multiplicaban daño base. | Ahora Etapa II otorga **`+10%` daño a Élites/Jefes**, Etapa III activa **Crítico Elemental cada 4.º golpe (`+25%`)**, y Etapa IV activa **`+0,45` alcance y Ejecución Ascendida (`+15%` a enemigos con `<40%` HP)**. |
| **14** | **¿Qué actividades eran demasiado fáciles?** | Farmear `1-01` o llenar el tablero en 30 s en `WaveCards`. | Ambos corregidos con rendimiento decreciente en repeticiones y escalado dinámico de maná en cartas. |
| **15** | **¿Qué actividades eran repetitivas?** | Mejorar cartas sin ver el impacto ni qué recursos faltaban. | El nuevo **Inspector de Mejora y Vista Previa** muestra comparativa *Antes → Después*, tabla de recursos *Necesarios / Disponibles / Faltantes* y botón contextual **`Ir a conseguir recursos`**. |

---

## 2. Matriz de Fuentes y Gastos por Recurso (Fases 3.1, 3.2 y 3.3)

| Recurso | Propósito Claro | Fuentes Reales (Entradas) | Sumideros Reales (Salidas) | Control de Equilibrio / Anti-Exploit |
| :--- | :--- | :--- | :--- | :--- |
| **ORO (`Gold`)** | Moneda principal de progresión y fabricación. | • Oleadas de batalla (`25 * 1.15^w`)<br>• 1.ª victoria campaña (`180..440` oro)<br>• Cofre de ausencia (`90..675/h`, máx. 8 h)<br>• Regalo diario (`120..400`)<br>• Misiones Diarias (`530/día`) y Semanales (`1,200/sem`)<br>• Minijuegos (`60..150` en rondas completas, `15..35` en práctica) | • Subir nivel de 25 héroes (`50 * 1.13^(L-1) * rareza`)<br>• Evoluciones Etapas II–IV (`600..6,750` oro)<br>• 6 Talentos de Maestría (`150` niveles totales)<br>• 7 Cosméticos de Oro en Boutique (`450..1,200` oro)<br>• Fragmento diario del Altar (`250` oro)<br>• **Cesta Agrícola del Huerto** (`320` oro, máx. `2/día`) | Repeticiones de campaña tras 3 victorias diarias bajan al `35%` de oro; minijuegos tras 2 victorias diarias bajan a oro de práctica (`15..35`). |
| **FRUTAS Y MANZANAS (`Fruits`)** | Crecimiento biológico, mejoras `Nv. 2+` y evoluciones. | • Cosecha de temporada (`12..16/día`)<br>• Paseo de Huellas (`8/día`)<br>• Saltos del Junco (`6/día`) y Cruce (`6/día`)<br>• Taller Frutal (`9 × 2/día`, luego `+1`)<br>• Sigilo (`6 × 2/día`) y Luciérnagas (`6 × 2/día`)<br>• Victorias de campaña (`+4` en avance, `+3` en 3 repeticiones/día)<br>• Cesta Agrícola (`+8` por `320` oro) | • **Subir de nivel cualquier capibara `Nv. 2 → 100`** (`2..45+` frutas por nivel según rareza)<br>• **Evolucionar Etapas II, III y IV** (`4..40` frutas según etapa y rareza)<br>• Entrenamiento de atributos `Ataque / Defensa / Vida` (`3..25` frutas por rango `0..12`) | Tasa de absorción en simulación `6×6`: **72%–98%** durante los primeros 7 días. |
| **FRAGMENTOS (`Shards`)** | Desbloqueo, ascenso de nivel y evolución de cada héroe. | • 1.ª victoria en las 20 etapas de campaña (`3..8` frag. garantizados)<br>• Cada 3 oleadas superadas (`+2` frag.)<br>• Incursión Vikinga (`+2` frag. Rayo en la 1.ª victoria diaria UTC)<br>• Cofres de despensa, Tómbola, Altar y **Cofre de Fragmentos del Escuadrón** | • Descubrir mascotas (`5` frag.)<br>• Subir nivel (`2..30+` frag. por nivel y rareza)<br>• Evolucionar Etapas II–IV (`12..95` frag. por etapa y rareza) | Bloqueado el granjeo infinito de fragmentos épicos en *Incursión Vikinga* (`1/día UTC`). |
| **ESENCIAS (`Essences`)** | Catalizador de evolución avanzada y maestría superior. | • Completar región de campaña (`+2`)<br>• Liga vs. IA (`1..2/día`)<br>• Misión semanal (`+2/sem`), Logros, Álbum y **Kit de Evolución del Maestro** | • Evoluciones Etapas II, III y IV (`2..15` esencias según etapa y rareza)<br>• Talentos de Maestría `Nv. 10+` | Recurso de medio/largo plazo que impide evolucionar todo el plantel en el Día 1. |
| **GEMAS (`Gems`)** | Cosméticos prémium, conveniencia ética y lotes de valor sin azar. | • 1.ª victoria etapas `1-02..3-04` (`10..55` gemas por etapa, 1 sola vez)<br>• Misiones (`10/día`, `35/sem`), Logros (`185` total), Álbum (`200` total), Ruta (`205` total)<br>• Google Play Billing (`8` productos reales verificados) | • 11 Cosméticos Prémium de Boutique (`80..320` gemas)<br>• Skins y Armas del Vestidor (`120..550` gemas)<br>• **Cofre de Fragmentos (`45` gemas, `3/día`)** y **Kit de Evolución (`95` gemas, `2/día`)** | Cero loot boxes pagadas, cero ventajas competitivas exclusivas; todo lote de gemas muestra su contenido fijo antes de confirmar. |
| **MANÁ (`Mana`)** | Recurso táctico exclusivo dentro de cada partida. | • Maná inicial (`30` clásico, `40` cartas, `70` dos torres)<br>• Bajas de enemigos (`10` clásico, `~6` en cartas)<br>• Fin de oleada (`16+4w` clásico, `8+2w` en cartas)<br>• Alquimista (`+5%/nv, +12%/evo`) y Fusión Suprema (`+6+rango`) | • Invocar defensor (`10 + 10*n` clásico; `base + 4*n` en cartas)<br>• Mejorar Nivel de Escuadrón en partida (`40 / 80 / 140` maná)<br>• Curar defensor herido (`16 + 2*rango` maná)<br>• Barajar mano en Cartas (`5` maná) | Ningún modo permite llenar las 9 casillas en menos de 60 s (`114..138 s` en simulación). |

---

## 3. Simulación Determinista de Economía — 6 Perfiles × 6 Horizontes (Fase 3.4)

*Fuente verificada:* `D:\CapyBattle_Studio\playtest\logs\economy_simulation_6x6.json` (generada automáticamente por `DeterministicEconomySimulator.RunFull6x6Simulation()` en `CommercialTransformationEditTests`).

| Perfil Simulado | Horizonte | Oro Obtenido | Oro Gastado | Frutas Obtenidas | Frutas Gastadas | Frag. Obtenidos | Mejoras Totales | Héroes Desbloq. | Evoluciones | Etapas Superadas | Poder (`PWR`) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **1. Casual (F2P)** | `30 min` | 965 | 919 | 26 | 26 | 21 | 13 | 3 / 25 | 0 | 3 / 20 | 386 |
| **1. Casual (F2P)** | `2 horas` | 1,865 | 1,862 | 64 | 62 | 37 | 22 | 4 / 25 | 0 | 4 / 20 | 482 |
| **1. Casual (F2P)** | `1 día` | 2,355 | 2,242 | 75 | 71 | 47 | 23 | 4 / 25 | 1 | 5 / 20 | 519 |
| **1. Casual (F2P)** | `3 días` | 4,824 | 4,694 | 162 | 158 | 82 | 42 | 6 / 25 | 2 | 7 / 20 | 738 |
| **1. Casual (F2P)** | `7 días` | 10,412 | 9,876 | 341 | 341 | 156 | 79 | 10 / 25 | 4 | 11 / 20 | 1,148 |
| **1. Casual (F2P)** | `30 días` | 36,302 | 36,264 | 1,218 | 497 | 454 | 90 | 25 / 25 | 9 | 20 / 20 | 2,495 |
| **2. Habitual (F2P)** | `30 min` | 1,370 | 1,204 | 36 | 33 | 25 | 15 | 3 / 25 | 0 | 3 / 20 | 412 |
| **2. Habitual (F2P)** | `2 horas` | 3,141 | 2,674 | 84 | 80 | 57 | 26 | 5 / 25 | 1 | 6 / 20 | 581 |
| **2. Habitual (F2P)** | `1 día` | 3,297 | 2,674 | 89 | 85 | 57 | 27 | 5 / 25 | 1 | 6 / 20 | 581 |
| **2. Habitual (F2P)** | `3 días` | 7,809 | 5,958 | 204 | 202 | 117 | 51 | 8 / 25 | 3 | 10 / 20 | 881 |
| **2. Habitual (F2P)** | `7 días` | 15,843 | 11,298 | 432 | 403 | 198 | 90 | 12 / 25 | 5 | 14 / 20 | 1,301 |
| **2. Habitual (F2P)** | `30 días` | 52,006 | 39,177 | 1,612 | 536 | 514 | 90 | 25 / 25 | 9 | 20 / 20 | 2,699 |
| **3. Intensivo (F2P)** | `30 min` | 1,980 | 1,862 | 54 | 52 | 37 | 20 | 4 / 25 | 0 | 4 / 20 | 482 |
| **3. Intensivo (F2P)** | `2 horas` | 4,514 | 3,448 | 107 | 107 | 76 | 31 | 6 / 25 | 2 | 8 / 20 | 662 |
| **3. Intensivo (F2P)** | `1 día` | 4,774 | 3,448 | 115 | 112 | 76 | 32 | 6 / 25 | 2 | 8 / 20 | 662 |
| **3. Intensivo (F2P)** | `3 días` | 10,929 | 6,939 | 264 | 263 | 144 | 63 | 9 / 25 | 4 | 13 / 20 | 998 |
| **3. Intensivo (F2P)** | `7 días` | 22,902 | 12,942 | 566 | 415 | 249 | 90 | 14 / 25 | 6 | 19 / 20 | 1,472 |
| **3. Intensivo (F2P)** | `30 días` | 66,930 | 39,177 | 1,994 | 536 | 514 | 90 | 25 / 25 | 9 | 20 / 20 | 2,699 |
| **4. Estratégico (F2P)** | `1 día` | 4,217 | 3,448 | 114 | 108 | 69 | 31 | 5 / 25 | 2 | 7 / 20 | 662 |
| **4. Estratégico (F2P)** | `7 días` | 19,205 | 11,834 | 512 | 412 | 223 | 90 | 13 / 25 | 5 | 16 / 20 | 1,355 |
| **5. Sin Compras (F2P)** | `1 día` | 3,297 | 2,674 | 89 | 85 | 57 | 27 | 5 / 25 | 1 | 6 / 20 | 581 |
| **5. Sin Compras (F2P)** | `7 días` | 15,843 | 11,298 | 432 | 403 | 198 | 90 | 12 / 25 | 5 | 14 / 20 | 1,301 |
| **6. Compras Opcionales** | `1 día` | 6,093 | 4,573 | 118 | 115 | 87 | 35 | 8 / 25 | 2 | 9 / 20 | 739 |
| **6. Compras Opcionales** | `7 días` | 23,609 | 16,612 | 534 | 461 | 280 | 90 | 16 / 25 | 7 | 18 / 20 | 1,636 |

---

## 4. Simulación de Maná y Ritmo de Tablero a 60 s, 120 s y 300 s (Fase 4.3)

*Fuente verificada:* `D:\CapyBattle_Studio\playtest\logs\mana_pacing_60_120_300.json` (generada por `DeterministicEconomySimulator.RunManaPacingSimulation60_120_300()`).

| Modo de Combate | Ventana | Invocaciones | Unidades en Tablero (de 9) | Tiempo hasta Llenar Tablero | Maná Consumido | Maná Acumulado | Daño Producido | Oleadas Superadas |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Campaña (Fusión Clásica)** | `60 s` | 5 | **5 / 9** | `138 s` | 150 | 56 | 5,790 | 2 |
| **Campaña (Fusión Clásica)** | `120 s` | 7 | **6 / 9** | `138 s` | 320 | 76 | 18,240 | 4 |
| **Campaña (Fusión Clásica)** | `300 s` | 11 | **8 / 9** | `138 s` | 780 | 196 | 71,700 | 10 |
| **Oleada de Cartas (3 Carriles)** | `60 s` | 5 | **5 / 9** | `132 s` | 110 | 25 | 5,790 | 2 |
| **Oleada de Cartas (3 Carriles)** | `120 s` | 8 | **6 / 9** | `132 s` | 264 | 6 | 19,380 | 4 |
| **Oleada de Cartas (3 Carriles)** | `300 s` | 13 | **9 / 9** | `132 s` | 634 | 13 | 83,100 | 10 |
| **Horda Infinita** | `60 s` | 5 | **5 / 9** | `138 s` | 150 | 56 | 5,790 | 2 |
| **Horda Infinita** | `120 s` | 7 | **6 / 9** | `138 s` | 320 | 76 | 18,240 | 4 |
| **Horda Infinita** | `300 s` | 11 | **8 / 9** | `138 s` | 780 | 196 | 71,700 | 10 |
| **Dos Torres** | `60 s` | 5 | **5 / 9** | `114 s` | 190 | 56 | 7,110 | 2 |
| **Dos Torres** | `120 s` | 7 | **7 / 9** | `114 s` | 360 | 76 | 21,240 | 4 |
| **Dos Torres** | `300 s` | 11 | **9 / 9** | `114 s` | 860 | 156 | 82,200 | 10 |

---

## 5. Ciclos 7, 8 y 9: Comportamientos Enemigos, Objetivos Secundarios, Vista Previa de 7 Puntos y Telemetría Local (Fases 4.6, 5, 7, 8 y 11)

1. **Comportamientos Enemigos Especializados y Reconocibles (`PortraitMatch.Encounter.cs` y `PortraitMatch.cs`):**
   - **Explorador (`Scout`):** Activa un **Sprint de Evasión (`+18%` velocidad)** al caer al `<= 70%` de vida desde la etapa `1-03+`, salvo que esté ralentizado por Hielo (`capi_frost`).
   - **Cangrejo Acorazado (`Tank`):** Entra con un **Escudo Frontal de Roca (`18%` de su vida máxima + `6%` reducción de daño)** desde la etapa `1-06+` y oleadas avanzadas de Horda, débil ante Rayo (`capi_lightning`, `1.85×`) y Tierra (`capi_seismic_golem`, `1.45×`).
   - **Guardián Chamán (`Elite`):** Emite un **Pulso de Apoyo Élite (`+8%` curación a invasores cercanos cada `4,8 s`)** desde la etapa `1-04+`, premiando el uso de **`Prioridad: Fuerte / Jefe`**.
   - **Polilla (`Flyer`) y Hondista (`Slinger`):** Mantienen `63%` resistencia al aturdimiento y lanzamiento de proyectiles de fango que retrasan la cadencia del defensor si no se mitigan con entrenamiento de Defensa.
2. **Objetivos Secundarios en las 20 Etapas (`CampaignStageCatalog.cs` y `PortraitMatch.Journey.cs`):**
   - Cada una de las 20 etapas define su propio `SecondaryObjective` táctico y otorga **`+2` frutas adicionales (`" · Obj. 2.º ✓ (+2 frutas)"`)** al superar la etapa conservando `>= 6` vidas del cristal o activando al menos una reacción elemental.
3. **Vista Previa Comercial de 7 Puntos (`PortraitMatch.ProgressionAndEconomy.cs`):**
   - Todo lote de suministros de `Mercado → Canjes` muestra antes de confirmar: **1. Producto y categoría**, **2. Contenido exacto**, **3. Utilidad real en la cuenta activa**, **4. Precio y saldo actual**, **5. Cupo diario UTC**, **6. Alternativa gratuita dentro del juego** y **7. Confirmación explícita**.
4. **10 Logros Permanentes y Pase de Temporada Conectado (`MissionsAndAlbumCatalog.cs` y `PortraitMatch.Competitive.cs`):**
   - Se amplió la pestaña `Logros (10)` con **`Cosecha Maestra` (`50` manzanas/frutas recolectadas)** y **`Maestro Elemental` (derrotar a un Jefe con `3+` elementos activos)**, y cada nivel del Pase de Temporada entrega **`+6` Frutas + `+1` Esencia + Oro**.
5. **Telemetría Local y Diagnóstico de Equilibrio (`GameplayTelemetrySnapshot` + `GenerateTelemetryBalanceDiagnosticReport`):**
   - Registra localmente (sin PII ni rastreo externo) partidas iniciadas/ganadas/perdidas, duración media, etapa con más derrotas, invocaciones, maná generado, oro/frutas ganados y gastados, mejoras, evoluciones y conversión de vistas previas de tienda.

