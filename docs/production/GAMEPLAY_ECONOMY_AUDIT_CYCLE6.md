# CAPY-BATTLE — Auditoría Profunda de Gameplay, Progresión, Economía y Exploits (Ciclo 6)

**Rama de trabajo:** `studio/cycle-6-gameplay-economy` (creada desde `studio/commercial-transformation` `7a0237c`, preservando `main` `77ed038` y todas las ramas históricas).

---

## 1. Diagnóstico Real de los 15 Puntos de Juego (Fase 1)

| # | Pregunta de Auditoría | Estado Pre-Ciclo 6 (Medición Real en Ejecución y Código) | Problema de Diseño Detectado |
| :-: | :--- | :--- | :--- |
| **1** | **¿Qué puede hacer un jugador nuevo?** | Inicia en `1-01` con `0` oro, `0` gemas, `12` frutas (`journey.food`), `2` semillas (`journey.tickets`), y `capi_archer` + `mascot`. Sin embargo, todos los desafíos y minijuegos aparecen sin una hoja de ruta de objetivos de corto, medio y largo plazo. | Falta una guía clara de objetivos escalonados (*Corto / Medio / Largo plazo*) que oriente al jugador sobre qué desbloquear y qué recompensas obtendrá. |
| **2** | **¿Qué puede desbloquear?** | 25 capibaras (8 de campaña + 17 descubribles por hitos/adopción), 4 etapas de evolución (`I..IV`), entrenamiento de 3 atributos (`0..12`), 6 talentos de Maestría (`0..25`), 4 Reliquias por estrellas, 4 Armas y 18 Cosméticos. | Los sistemas de mejora (`Equipo`), evolución (`Colección`) y alimentación (`Perfil → Mascota`) están dispersos en 3 pantallas distintas sin vista previa unificada. |
| **3** | **¿Cuánto tarda en conseguir su primera mejora?** | En `1-01` (~55 s) gana `~255` oro (`75` por 3 oleadas + `180` primera victoria), suficiente para el costo de Nv 1→2 (`50` oro + `2` fragmentos), pero `1-01` solo entregaba fragmentos de `capi_pyro` y `2` fragmentos aleatorios. | Subir de nivel en `Equipo` (`TryUpgrade`) solo pedía Oro + Fragmentos, ignorando las Frutas/Manzanas y la Rareza del personaje. |
| **4** | **¿Cuántas unidades puede invocar?** | Hasta `9` defensores simultáneos en la cuadrícula `3×3`, fusionables hasta Rango 5+. | Sin límite táctico de sinergia visible en la ficha de preparación antes de entrar a niveles avanzados. |
| **5** | **¿Cuánto tarda en conseguir maná?** | Inicia con `30` maná; costo lineal `10 + 10 * invocaciones`; cada baja da `10` maná y cada fin de oleada `16 + 4 * wave`. | En oleadas largas (16–24 enemigos) el ingreso de maná supera ampliamente el costo lineal de invocación. |
| **6** | **¿Qué recompensas obtiene?** | `25 * 1.15^(w-1)` oro/oleada + `+4` frutas por victoria + `2` fragmentos cada 3 oleadas + bono de primera victoria (`180` oro en `1-01`, `100` oro en `1-02+`). | El bono de primera victoria (`FirstClearGold`) era plano (`100` oro desde `1-02` hasta `2-02`) en vez de escalar con la dificultad del capítulo, mientras que repetir niveles ya superados daba el 100% del oro y frutas sin límite. |
| **7** | **¿Qué recursos necesita para mejorar?** | `PlayerProgression.TryUpgrade` solo consumía `Oro + Fragmentos`; `JourneyRules.TryFeed` consumía `Frutas` por separado. | Las Frutas/Manzanas no participaban en la subida de nivel/evolución principal del personaje a partir de niveles intermedios, y los costos no escalaban por Rareza (`Common / Rare / Epic / Legendary`). |
| **8** | **¿Cuánto cuesta evolucionar?** | Etapa II: `Nv 3, 600 oro, 12 frag, 2 esenc.`; Etapa III: `Nv 6, 1800 oro, 30 frag, 5 esenc.`; Etapa IV: `Nv 9, 4500 oro, 65 frag, 10 esenc.`. | Costo idéntico para un capibara Común y uno Legendario, y requería `0` Frutas Especiales/Manzanas en la evolución. |
| **9** | **¿Qué actividades permiten obtener frutas?** | Batallas (`+4`), Cosecha (`12..16`/día), Paseo (`8`/día), Saltos (`6`/día), Cruce (`6`/día), Taller Frutal (`+9` ilimitado), Sigilo (`+4` ilimitado), Luciérnagas (`+6` ilimitado). | 3 minijuegos entregaban frutas ilimitadas sin control diario UTC. |
| **10** | **¿Qué modos ofrecen recompensas repetibles?** | Campaña repetida, Horda, Modos de bioma, Taller Frutal, Sigilo en la Mansión, Incursión Vikinga y Rescate de Luciérnagas. | Varios modos permitían granjeo infinito del 100% de recursos (incluyendo fragmentos épicos de `capi_lightning` en *Incursión Vikinga*). |
| **11** | **¿Cuánto tarda en completar los primeros niveles?** | `1-01`: ~55 s (3 oleadas); `1-02`: ~85 s (4 oleadas); `1-03`: ~110 s (5 oleadas); `1-04`: ~140 s (6 oleadas + Reina 3 fases). | Buen ritmo inicial, pero a partir de `1-05..2-02` faltaba un indicador de **Poder Recomendado del Escuadrón** que conecte la dificultad con el nivel/evolución del equipo. |
| **12** | **¿Qué sistemas están desconectados?** | 1) Nivel de unidad desconectado de Frutas y Rareza. 2) Nivel de unidad desconectado de la Vida en combate (`ApplySquadStats`). 3) Nivel de Bardo/Alquimista desconectado de su aura/maná. 4) Campaña desconectada del Poder del Escuadrón. | El jugador subía de nivel pero varios atributos tácticos clave en combate no reflejaban esa inversión. |
| **13** | **¿Qué mejoras no tienen un efecto perceptible?** | Subir de nivel a `capi_wind_totem` (Bardo) o `capi_alchemist` (Alquimista) solo escalaba `base_damage`, sin aumentar su aura de velocidad vecina ni su generación de maná ni su vida máxima. | Corregir en `UnitCombatController` y `PortraitMatch.Tactics` para que cada nivel y evolución escale Daño, Vida máxima, Cadencia, Aura de apoyo, Maná generado y Pasivas de Maestría por etapa de evolución. |
| **14** | **¿Qué actividades resultan demasiado fáciles?** | Repetir etapas iniciales (`1-01`, `1-02`) con un escuadrón ya evolucionado para farmear frutas y fragmentos al 100%. | Aplicar rendimiento decreciente en repeticiones diarias de etapas ya superadas (`Replay Diminishing Returns`). |
| **15** | **¿Qué actividades resultan demasiado repetitivas?** | Mejorar unidades a ciegas desde tarjetas pequeñas sin ver el desglose *Antes → Después*, recursos faltantes ni fuentes de obtención. | Crear el **Inspector de Mejora y Vista Previa de Progresión** con comparativa exacta de estadísticas, desglose de recursos disponibles/faltantes y guía de objetivos a Corto/Medio/Largo plazo. |

---

## 2. Exploits Económicos Reales Detectados y Solución de Raíz

### Exploit E1 — Time-Travel / Retroceso de Reloj en Misiones Diarias y Semanales (`MissionsAndAlbumCatalog.RollCounters`)
- **Causa raíz:** `RollCounters` verificaba `if (c.dailyMissionDay != utcDay)` y `if (c.weeklyMissionCycle != week)`. Si un jugador retrocedía el reloj del dispositivo 1 día y luego lo adelantaba, `!=` evaluaba `true` en ambos sentidos y **reiniciaba infinitamente las misiones diarias y semanales**, permitiendo reclamar Gemas, Oro y Esencias ilimitadas.
- **Solución:**
  1. Cambiar la condición a avance estrictamente monótono (`utcDay > c.dailyMissionDay` y `week > c.weeklyMissionCycle`).
  2. Registrar `highWaterUtcDay` en `CommercialProgress`: nunca permitir reinicios diarios/semanales si `utcDay < c.highWaterUtcDay`.

### Exploit E2 — Granjeo Infinito en Minijuegos sin Control Diario (`Orchard`, `StealthManor`, `VikingRaid`, `FireflyRescue`)
- **Causa raíz:**
  - *Incursión Vikinga* (`PortraitMatch.VikingRaid.cs` L563) otorgaba `+2 fragmentos de Caballero Rayo (Épico)` y `+110 oro` en **cada victoria sin límite diario**.
  - *Taller Frutal* (`PortraitMatch.Orchard.cs` L330) otorgaba `+9 frutas` y `+60 oro` sin límite diario.
  - *Sigilo en la Mansión* (`PortraitMatch.StealthManor.cs` L491) otorgaba `+4 frutas` y `+105 oro` sin límite diario.
- **Solución:**
  - Implementar en `CommercialProgress` el sistema de **Suministros Diarios de Minijuegos (`TryGrantRepeatableMinigameReward`)**:
    - Las primeras partidas diarias otorgan el **100% de recompensa principal** (incluidos los fragmentos épicos de primera victoria diaria en *Incursión Vikinga* y la cosecha completa de frutas).
    - Las partidas adicionales del mismo día UTC siguen registrando récords y misiones, pero aplican **Rendimiento Decreciente de Entrenamiento** (`25%` de oro de práctica, `0` fragmentos épicos repetidos y fruta limitada a `+1` en las primeras 3 rondas extra), eliminando el granjeo infinito.

### Exploit E3 — Granjeo Infinito Repitiendo el Nivel `1-01` de Campaña
- **Causa raíz:** `RecordJourneyBattle` otorgaba siempre `+4 frutas` en cualquier victoria repetida de campaña sin límite diario, permitiendo repetir `1-01` (3 oleadas) indefinidamente para acumular frutas infinitas.
- **Solución:**
  - La **primera victoria** de cada etapa de campaña (`_routeLevel == _economy.currentChapter`) otorga el **100% de recompensas + Bono de Primera Victoria escalado por etapa (`180..420` oro) + `+4` frutas + fragmentos garantizados del capítulo**.
  - Las **repeticiones de etapas ya superadas (`_routeLevel < _economy.currentChapter`)** otorgan frutas completas durante las primeras 3 victorias de entrenamiento del día UTC y luego pasan a recompensa de práctica (`+1` fruta y `50%` de oro de repetición), anunciado claramente en la pantalla de resultados.

### Exploit E4 — Desincronización `_profile.gold` vs `_economy.permanentGold` antes de Mejorar (`UpgradeRoster`)
- **Causa raíz:** `PortraitMatch.Presentation.cs` L643 llamaba a `PlayerProgression.TryUpgrade(_profile, id)` sin sincronizar previamente `_profile.gold = _economy.permanentGold`.
- **Solución:** Sincronizar siempre `_profile.gold = _economy.permanentGold` y `_profile.gems = _economy.gems` antes de cualquier operación de `PlayerProgression.TryUpgrade`, `PlayerProgression.TryEvolve` o compra de suministro, y persistir inmediatamente tras el gasto.

### Exploit E5 — Idempotencia de Compras y Suministros de Tienda
- **Causa raíz:** Los recibos de Google Play ya se verifican en `deliveredPlayReceipts`, pero faltaba extender la protección de límites diarios y validación atómica a los nuevos **Lotes de Suministros y Progresión del Mercado**.
- **Solución:** Persistir contadores diarios UTC firmados con SHA-256 en `CommercialProgress` para cada lote de suministros del Mercado, bloqueando compras duplicadas por encima del cupo diario.
