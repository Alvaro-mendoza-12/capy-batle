# Equilibrio de la campaña de Capy Battle

La prueba reproduce la defensa del cristal y de las dos torres con el juego de Unity 6000.3.29f1. El simulador ejecuta los botones de la partida, los toques sobre las casillas, el Pulso termal y el reloj normal del combate en pasos de 50 ms. Las decisiones se toman una vez por segundo. Cada estrategia comienza con la misma cuenta y la misma semilla. Las semillas son 12, 29 y 61.

## Resultados

| Nivel | Poder del equipo / recomendado | Cuatro en su sitio | Refuerzos | Juego táctico | Solo izquierda | Duración táctica media |
|---|---:|---:|---:|---:|---:|---:|
| 1-01 | 100 / 100 | 3/3 | 3/3 | 3/3 | — | 33,9 s |
| 1-02 | 100 / 135 | 3/3 | 3/3 | 3/3 | — | 58,4 s |
| 1-04 | 244 / 230 | 3/3 | 3/3 | 3/3 | — | 140,0 s |
| 1-08 | 542 / 540 | 0/3 | 2/3 | 3/3 | — | 227,3 s |
| 2-04 | 996 / 960 | 2/3 | 3/3 | 3/3 | 0/3 | 75,1 s |
| 3-04 | 1928 / 1880 | 1/3 | 3/3 | 3/3 | 0/3 | 150,6 s |

Cada fracción indica victorias sobre intentos. La duración media expresa segundos de juego de las tres partidas tácticas. [60 partidas de la candidata](candidata.csv) · [54 partidas antes del ajuste](antes.csv)

En la guía interactiva, las tres semillas acabaron con 10 vidas y avanzaron a 1‑02. Desde el primer Pulso guiado hasta la victoria transcurrieron 35,3 segundos en cada partida.

Antes, las cuatro casillas automáticas ganaban las tres pruebas de las Torres del Glaciar con 10 vidas. La quinta oleada incorpora tres escoltas adicionales, acorta el intervalo de llegada y eleva su resistencia. Ahora esa formación termina con 7, 10 y 0 vidas según la semilla. Cubrir los dos caminos y reforzar el tablero conserva las 10 vidas en los tres intentos. También se comprobó el acceso con un equipo sin entrenar en la semilla 73, que pudo defender las torres al repartir unidades y usar el Pulso.

La invocación 14 antes costaba 190 de maná, aunque la reserva admite 180. El coste ahora se detiene en 180. En 1‑08, una de las partidas tácticas realizó 24 invocaciones. La prueba de economía verifica, compra por compra, que se descuenta el precio íntegro y que una reserva vacía impide volver a invocar. [Economía de la partida](../../unity_project/Assets/_Project/Scripts/Economy/EconomyAndOfflineManager.cs) · [Prueba de reposiciones](../../unity_project/Assets/_Project/Tests/EditMode/MergeAndEconomyTests.cs)

## Cómo se jugaron las partidas

| Estrategia | Acciones |
|---|---|
| Cuatro en su sitio | Invoca hasta cuatro unidades en las casillas que asigna el juego. Puede comprar el nivel 2 de escuadrón. |
| Refuerzos | Sigue invocando cuando hay maná, compra el nivel 2 y fusiona si se llena el tablero. |
| Juego táctico | Cubre primero las columnas exteriores, reinvierte hasta el nivel 4, fusiona con el tablero lleno y dirige el Pulso contra el jefe o el invasor más adelantado. |
| Solo izquierda | En los dos mapas de torres coloca un máximo de cuatro unidades en la columna izquierda, con el mismo límite de escuadrón que la primera estrategia. |

En 1‑01 se usa únicamente el Arquero de Bambú de nivel 1. En 1‑02 se añade el Piromante, también de nivel 1. Desde 1‑04 se emplean las cartas que ya se desbloquean a esa altura y el menor nivel común que alcanza el poder recomendado que muestra el mapa. La primera y la segunda evolución se usan desde las etapas absolutas 8 y 16, respectivamente. El maná inicial, los tiempos, los premios y las bajas salen de la partida. Los resultados miden estas políticas y estas semillas.

## Origen de las mediciones

El test PlayMode `StudioBalanceAndPerformancePlaytest.CampaignStrategyComparison` genera un CSV por etapa al definir `CAPY_BALANCE_CAPTURE_DIR`. Las filas incluyen nivel, evolución, poder real y recomendado, semilla, política, resultado, oleadas completadas, vida del cristal, segundos simulados, invocaciones, nivel de escuadrón, pulsos y precio del siguiente refuerzo. Para dos torres, el juego registra las vidas combinadas y termina cuando cae cualquiera de ellas. [Implementación de la prueba](../../unity_project/Assets/_Project/Tests/PlayMode/StudioBalanceAndPerformancePlaytest.cs)

La guía de la primera defensa se ejecuta aparte con el botón «Jugar primera defensa». La prueba invoca, fusiona, apunta al enemigo y continúa hasta que el resultado y la partida guardada confirman el acceso al nivel 1‑02. [Prueba de la guía](../../unity_project/Assets/_Project/Tests/PlayMode/CampaignPlaytest.cs)
