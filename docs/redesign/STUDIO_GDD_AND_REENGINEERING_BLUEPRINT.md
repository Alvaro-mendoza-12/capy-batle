# CAPY-BATTLE — Auditoría Integral de Estudio, GDD y Plan de Reingeniería Comercial (Ciclo 13)

**Estudio:** Equipo multidisciplinario autónomo (Game Direction, Game Design, Systems/Economy, AI Engineering, Art Direction, UI/UX, Technical Art, QA & Architecture)  
**Rama base oficial:** `main` (base `4aaeb00` + cambios Ciclo 12 en curso)  
**Origen de la misión:** Pruebas reales del propietario del producto en dispositivo móvil + auditoría de código fuente y capturas GPU 1080×1920.

---

## 1. Diagnóstico Integral del Estado Inicial (Causas Raíz Verificadas en Código y Píxeles)

Cada hallazgo a continuación fue comprobado directamente en los archivos C# de `unity_project/Assets/_Project/Scripts/` y en las capturas reales de `playtest/audit-commercial-after/`:

| Área | Problema Real Observado por el Jugador | Causa Raíz Exacta en el Código | Impacto en la Experiencia |
| :--- | :--- | :--- | :--- |
| **Aparición automática de unidades** | *"Ni bien aparezco ahí en algunos modos ya aparezco con dos capibaras disparando a los enemigos antes de jugar."* | `PortraitMatch.cs:514` (`GiveFirstCampaignArcher` → `TrySpawnUnitAt(4, "capi_archer", 1)`) y `PortraitMatch.cs:515-516` (`DailyChallenge` regla 2 auto-invoca Arquero), más maná inicial inflado hasta `100` en `TwoTowers` (`PortraitMatch.cs:484`). | Quita agencia al jugador en el segundo 0; el combate parece jugarse solo. |
| **Enemigos mueren dentro del portal sin caminar** | *"Los monstruos ni siquiera caminan, ni siquiera se ven porque ni salen del portal y ya los matan."* | Confirmado visualmente en `10_boss2_obsidian_colossus.png`: `EnemyEntity` nace en `_waypoints[0]` sin inmunidad de salida del portal (`PathProgress == 0`), mientras `units_catalog.json` otorga `attack_range` de `5.4–6.2` (cubre toda la mitad superior del mapa incluyendo el portal). | Los enemigos mueren antes de ser percibidos; nula lectura táctica ni tensión. |
| **Explosión de maná y tablero lleno en < 1 min** | *"Da demasiado maná, da más maná de los enemigos que aparecen. En un minuto ya tengo todo lleno."* | 1) Maná inicial de `30–100`; 2) Bono de fin de oleada desproporcionado `16 + 4*wave` (`PortraitMatch.cs:764`); 3) `4+` maná fijo por baja sin distinguir clase; 4) Coste de invocación lineal blando `10 + 10*N` (`EconomyAndOfflineManager.cs:48`); 5) Sin tope máximo de maná (`MaxMatchMana`). | Desaparece el dilema económico (invocar vs. mejorar escuadrón vs. fusionar vs. curar). |
| **Dificultad trivial e IA pasiva** | *"Es demasiado fácil pasarlo, no tiene coherencia... deben acorralarte y subir la dificultad cada nivel."* | `WaveSpawnerAndPath.ComputeEnemyHp`: base `55 HP * 1.16^w` frente a un Arquero Nv.1 de `27.7 DPS` (mata en `< 2 s`). Contraataque enemigo apagado hasta etapa `1-03` (`PortraitMatch.Tactics.cs:16`), Bandidos/Exploradores inofensivos hasta `1-06`, y oleadas en fila india uniforme (`1.34 s` fijo) sin escuadras tácticas. | El jugador nunca siente peligro ni necesidad real de posicionamiento o sinergias. |
| **Inflación de oro gratuito** | *"El oro no se va a regalar a cada rato; si mejoras de inmediato, ¿qué sentido tiene?"* | Cofre offline `90 + 9*ch/h` (hasta `864+` oro pasivo), cofre diario `120 + 8*ch`, oro por oleada `25 * 1.15^(w-1)` (`~500+` oro por partida incluso sin maestría). En `01_living_lobby_cosmetics.png` un jugador en etapa `2-02` ya acumula `13.329` oro. | Las mejoras pierden valor emocional y la progresión se agota sin esfuerzo. |
| **Experiencia de compra silenciosa** | *"Compré gemas y una skin, pero no sale ningún efecto de gracias o felicidades, nada."* | `PortraitMatch.Boutique.cs:405-417`, `PortraitMatch.Recharge.cs:208-273`, `PortraitMatch.LocalContent.cs` y `PortraitMatch.ProgressionAndEconomy.cs:534` solo actualizan texto o cierran el diálogo sin modal de celebración, partículas, fanfarria ni opción inmediata de equipar. | Cero dopamina ni confirmación visual tras gastar dinero real o gemas; reduce confianza y retención. |
| **UI desordenada en Lobby, Perfil, Tienda y HUD** | *"Tu perfil falta acomodar, falta rediseñar... los botones no los quiero así, quiero otro diseño."* | En `01_living_lobby_cosmetics.png`, el botón **`Entrar`** queda atrapado detrás del capibara de hielo (`"Entra..."` recortado) y compiten 15 botones; en `09_profile_solar_frame.png` existe una barra oscura vacía permanente (`y=-38`) y faltan saldos/logros/inventario integrados; en `02_mercado_boutique_card.png` hay dos accesos duplicados a Skins/Boutique. | Apariencia de prototipo ensamblado por capas en lugar de producto comercial cohesionado. |

---

## 2. Investigación de Referencias Comerciales y Principios Adoptados

1. **Rush Royale (Economía de Maná y Escala de Invocación):**
   - El maná gobierna un dilema binario constante: **ampliar tablero (invocar)** vs. **profundizar poder (subir nivel de escuadrón / curar / fusionar)**.
   - El coste de invocación debe crecer con pendiente acelerada tras las primeras 4 invocaciones para que llenar las 9 casillas sea una conquista de mitad de partida (minutos 2–4), nunca del primer minuto.
2. **Kingdom Rush (Director de Oleadas, Visibilidad y Tensión Táctica):**
   - **Efecto Acordeón:** Mezclar tanques lentos con exploradores veloces y enemigos de disrupción en **escuadras coordinadas** (ráfagas cortas de `0.45–0.65 s` seguidas de pausas tácticas de `2.2–2.8 s`).
   - **Inmunidad de salida del portal:** Ningún enemigo debe morir antes de pisar visiblemente el camino.
   - **Botón "¡Lanzar oleada! (+maná)":** Da control activo del ritmo al jugador seguro y recompensa asumir riesgo controlado.
3. **Brawl Stars / Clash Royale (Experiencia de Compra y Tienda):**
   - Toda compra confirmada (gemas, skin, paquete, cosmético, arma) dispara un **Modal de Celebración a pantalla completa**: atenuación oscura (`92%`), halo solar giratorio, animación elástica (*overshoot* `0 → 1.08 → 1.0`), ráfaga de confeti/chispas, fanfarria de audio, exhibición central del artículo, sello de guardado permanente y CTA contextual (**`Equipar ahora`** / **`¡Genial!`**).

---

## 3. Decisiones de Diseño (GDD) y Especificación Matemática

### 3.1. Regla de Tablero Vacío y Fase de Preparación (Todos los Modos)
- **0 unidades auto-desplegadas** al iniciar cualquier partida (`Campaign` 1–40, `DailyChallenge`, `Horde`, `WaveCards`, `Towers`, `BossRush`, `EclipseTower`, `ArenaDuel`, `LaneSiege`, `Flood`, `TimeTrial`, `LocalCoop`, biomas).
- **Ventana de Preparación Inicial (`6.0 s`, o inicio anticipado con el botón `"¡Lanzar oleada! (+5 maná)"`):**
  - El jugador entra al mapa limpio, ve sus casillas disponibles y el portal palpitando, y decide dónde desplegar sus primeros 1–2 capibaras.
  - En cuanto el jugador coloca su primer defensor (o pulsa `"¡Lanzar oleada!"`), la cuenta atrás se acelera de forma natural (máximo `2.2 s` restantes) para que la acción arranque con fluidez pero con control total del jugador.
  - Si el jugador no coloca nada antes de los `6.0 s`, la Oleada 1 comienza igualmente y presiona hacia el cristal, enseñando con consecuencias reales que debe desplegar defensas.

### 3.2. Visibilidad en Portal y Rango Espacial
- **`EnemyEntity.PortalGraceProgress = 0.085f` y `SpawnAge < 0.65f`:** Mientras un enemigo emerge del portal (`!enemy.IsTargetable`), escala suavemente de `0.45 → 1.0`, brilla con un destello del portal y **no puede ser alcanzado ni asesinado dentro del portal**.
- **Alcance Táctico Real:** Los defensores solo atacan enemigos `IsTargetable == true` dentro de su radio real, haciendo que colocar unidades en fila superior, media o inferior produzca resultados estratégicos distintos.

### 3.3. Director de Oleadas (`WaveDirector`) e Inteligencia Artificial Táctica
- **Composición por Escuadras (no goteo uniforme):**
  - Cada oleada se organiza en **grupos tácticos (formaciones)**:
    - *Vanguardia + Flanqueo:* 1 Tanque al frente absorbiendo daño + 2 Exploradores veloces detrás intentando rebasar.
    - *Asedio Disruptor:* Hondistas/Chamanes que priorizan al **defensor aliado de mayor rango** para retrasarlo o debilitarlo, mientras proyectan escudos sobre aliados heridos.
    - *Ráfaga de Enjambre:* Grupos de 3–4 enemigos rápidos cada `0.48 s` separados por pausas de `2.3 s` que obligan a combinar daño en área (Piromante/Gólem) con control (Hielo).
- **Amenaza Activa sobre Defensores:**
  - Los enemigos contraatacan defensores cercanos desde **Etapa 1-02+** y en **todos los modos avanzados** (`Horde`, `BossRush`, `EclipseTower`, `WaveCards`, `Towers`, `ArenaDuel`, `LaneSiege`), con telegrafiado claro y daño proporcional al nivel.
  - Los **Hondistas (`Slinger`)** seleccionan inteligentemente al atacante aliado de **mayor rango / DPS** en su radio (en lugar de golpear al azar), obligando al jugador a usar curación, Gólem tanque o reposicionamiento.
  - Los **Exploradores (`Scout`)** activan su esprint táctico (`+24%` velocidad) al bajar del `75%` de vida si no están congelados.
  - Los **Tanques (`Tank`)** ganan un escudo frontal escalado a partir de oleada 3 / etapa 3+, y protegen a los aliados inmediatos reduciendo daño en área si no se rompe su escudo con Rayo/Roca.
- **Curva de Dificultad Real:**
  - `WaveSpawnerAndPath.ComputeEnemyHp(wave, isBoss)`: sube la base de `55 * 1.16^w` a **`78 * 1.21^w`** (y jefes con multiplicador real de fase + escoltas tácticas). Un enemigo de Oleada 1 requiere ~`3.0–3.5 s` de fuego concentrado de un Arquero Nv.1, garantizando que recorra el mapa visiblemente y que 2–3 enemigos simultáneos obliguen a invocar y fusionar.

### 3.4. Reingeniería de Economía de Maná (Con Simulaciones de Equilibrio)
- **Tope máximo de maná en partida:** **`MaxMatchMana = 180f`** (impide acumulación infinita y se visualiza en una barra progresiva `Maná X / 180`).
- **Maná inicial controlado:**
  - Modos de 1 ruta (`Campaign` 1 ruta, `Horde`, `Flood`, `TimeTrial`, `ArenaDuel`, `DailyChallenge`): **`25 maná`** (suficiente para 1 invocación inicial de `10` + ahorrar para la 2.ª de `20`, o 2 unidades rápidas tras las primeras bajas).
  - Modos multi-carril / alta presión (`TwoTowers`, `WaveCards`, `Frost`, `Jungle`, `Desert`, `LaneSiege`, `BossRush`, `EclipseTower`, `LocalCoop`): **`35 maná`** (nunca `70–100`).
- **Coste de Invocación Acelerado (`EconomyAndOfflineManager.GetNextSummonManaCost`):**
  - Invocaciones `0..3`: `10, 20, 30, 40`
  - Invocación `4+`: `10 + 10*N + (N - 3)*5` → `55, 70, 85, 100, 115, 130...`
  - Coste acumulado para 9 invocaciones: **`555 maná`** (frente a `450` anterior), combinado con ingresos más estrictos → llenar el tablero exige **2.5 a 4 minutos de juego táctico activo** y gestión real de fusiones.
- **Ingresos de Maná por Clase de Enemigo (proporcionales a la amenaza):**
  - `Bandit` / `Scout`: **`2 maná`**
  - `Flyer` / `Slinger`: **`3 maná`**
  - `Tank`: **`4 maná`**
  - `Elite` / `AshShaman` / `VoidStalker`: **`5 maná`**
  - `Boss`: **`12 maná`**
  - Bono de fin de oleada: **`6 + min(wave, 8)`** (`7..14` maná, frente a `20..56` anterior).
  - `Capi-Alquimista`: `4 * rank` cada `5.0 s` (útil y estratégico, ya no rompe la economía).
  - `Fusión Suprema R3+`: `+4 + rank` maná (recompensa táctica sin inundar la reserva).

### 3.5. Reingeniería de Oro y Valor Real de las Mejoras
- **Ajuste de grifos pasivos (fin del "oro regalado"):**
  - `OfflineGoldPerHour`: **`48 + (chapter - 1) * 5`** (antes `90 + 9*ch`, reducción ~47% de oro pasivo sin jugar).
  - `DailyRefugeGold`: **`75 + (chapter - 1) * 5`** (antes `120 + 8*ch`).
  - Oro por oleada superada: **`14 * 1.11^(wave-1)`** (antes `25 * 1.15^(w-1)`), concentrando el premio en **completar la etapa con 2–3 estrellas** y vencer jefes.
- **Mejoras palpables:** Cada subida de nivel aumenta daño, cadencia (`LevelAttackSpeedBonus`) y vida máxima en combate (`DefenderMaxHealthBonus`), mostrado en el Inspector y celebrado al confirmar.

### 3.6. Experiencia de Compra `¡FELICIDADES!` y Seguridad
- **Modal Universal de Celebración (`PurchaseCelebrationModal`):**
  - Activado al completar cualquier compra de: **Gemas Google Play**, **Paquete Bienvenida**, **Pase Sin Anuncios**, **Skins / Sombreros / VFX / Emotes / Marcos / Refugio (Boutique)**, **Skins / Armas del Vestidor**, y **Lotes del Mercado**.
  - Incluye: atenuación focal, halo solar giratorio, 24 partículas de confeti animadas, entrada elástica (*spring overshoot*), fanfarria de audio, exhibición central del ítem/skin, sello **`✓ Guardado permanentemente en tu cuenta`**, saldo actualizado y botón directo **`Equipar ahora`** (cuando aplica) que aplica el cosmético inmediatamente en Lobby, Perfil y Batalla.
  - **Seguridad:** Las compras con dinero real en cuenta NOVVIN validan el recibo en el servidor NOVVIN ANTES de entregar y mostrar `¡FELICIDADES!`. Nunca se celebra una compra fallida, cancelada o `PENDING`.

### 3.7. Rediseño Integral de UI/UX (Evaluado en Prototipos Interactivos Fase 2)
1. **Lobby Principal:** Se elimina el botón `"Entrar"` atrapado detrás del capibara de hielo; se reorganiza en una barra superior limpia (Oro · Gemas · Ajustes), una tira de identidad/refugio (`Cofre` · `Guardián` · `Cabaña` · `Paisajes`), un escenario vivo despejado para los 4 capibaras, barra rápida compacta (`Saludar` · `Misiones` · `Boutique`) y acción principal dominante **`¡JUGAR! · Nivel X-XX`** junto a **`Jardín`**.
2. **Perfil del Guardián:** Se elimina la barra oscura vacía permanente; se integra **tira de recursos y logros** (Oro · Gemas · Frutas · Logros), **4 métricas clave** (`Etapa` · `Estrellas` · `Trofeos` · `Torre Eclipse`), accesos ordenados (`Avatares` · `Inventario/Skins` · `NOVVIN` · `Copiar ID`) y toast de confirmación dinámico que solo aparece cuando hay aviso.
3. **Pantalla de Inicio de Sesión (`GuestAccess`):** Tarjeta renovada con jerarquía visual clara entre acceso inmediato local y cuenta NOVVIN protegida en la nube.
4. **Mercado y Tienda:** Eliminación de botones duplicados de Skins/Boutique; navegación limpia por 4 accesos coherentes (`Paquetes` · `Recargas Google Play` · `Boutique` · `Canjes`) con tarjetas visuales de alto contraste.
5. **HUD de Batalla:** Nueva **barra visual de Maná con tope (`X / 180`)**, banner de **Preparación y Llamada Anticipada de Oleada (`¡Lanzar oleada! +5 maná`)**, botonera táctica inferior limpia y legible, y pantalla de **Victoria / Derrota** con resumen táctico, consejo de mejora y botón directo **`Reintentar`** / **`Mejorar equipo`**.

---

## 4. Plan Priorizado de Implementación y Verificación

1. **Fase 2:** Prototipo interactivo multi-pantalla (`docs/redesign/CAPY_BATTLE_STUDIO_PROTOTYPES.html`) con comparativa **Antes vs. Propuesta A vs. Propuesta B (Ganadora)** y demostración animada del modal `¡FELICIDADES!`.
2. **Fase 3:** Reingeniería completa en Unity: tablero vacío en todos los modos, ventana de preparación + llamada anticipada, inmunidad de salida del portal (`IsTargetable`), Director de Oleadas en escuadras, IA enemiga táctica, economía de maná con tope `180` y oro reequilibrado.
3. **Fase 4:** Implementación real de `PortraitMatch.PurchaseCelebration.cs` cableado a Google Play Billing, Boutique, Vestidor y Lotes del Mercado + verificación de inventario y persistencia.
4. **Fase 5:** Rediseño en Unity de Lobby, Perfil, Inicio de Sesión, Tienda, HUD de Batalla y Victoria/Derrota.
5. **Fase 6–7:** Integración de Ciclo 12 (Play Integrity 1.4.0, Billing verificado en servidor, Cloud Save 14 dominios, Analítica opt-in, puente nativo Android `CapyDeviceDiagnosticsBridge.java` de batería/temperatura/RAM/toques) y auditoría técnica/seguridad.
6. **Fase 8:** Suite completa EditMode + PlayMode + pruebas HTTP en vivo contra el backend NOVVIN + capturas GPU 1080×1920 inspeccionadas visualmente + build Windows x64 + smoke test + **Android `.aab` firmado `2.0.0-beta.15` (`versionCode 38`)** + paquete de certificación de Beta Cerrada + commit & push verificado en `origin/main`.
