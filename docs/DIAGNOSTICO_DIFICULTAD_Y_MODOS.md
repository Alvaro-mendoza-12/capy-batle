# Dificultad de campaña y modos locales

## La subida inicial merece una prueba jugable

Recuento estático para una partida de campaña que alcanza todas las oleadas. «PV base» es el de un enemigo normal en oleada 1 antes de multiplicadores por especie, presión y otras reglas de encuentro. Estos datos no predicen la tasa de victoria.

| Etapa | Oleadas | Enemigos planificados por oleada | Total | PV base | Límite |
| --- | ---: | --- | ---: | ---: | ---: |
| 1-01 | 3 | 6, 8, 10 | 24 | 44,00 | 150 s |
| 1-02 | 4 | 10, 12, 14, 16 | 52 | 62,15 | 210 s |
| 1-03 | 5 | 10, 12, 14, 16, 18 | 70 | 69,30 | 270 s |
| 1-04 | 7 | 11, 13, 15, 17, 19, 21, 23 | 119 | 76,45 | 480 s |

- El salto 1-01 → 1-02 es de **+117 % de enemigos** y **+41 % de PV base**. La primera etapa limita la plantilla al arquero y tiene una rebaja de PV del 20 %. La ayuda del tutorial, las nuevas unidades y la economía entre oleadas hacen que comparar solo totales no baste.
- A partir de 1-03 entran los contraataques de campaña y otro multiplicador de presión. Conviene revisar también 1-03 → 1-04: son dos oleadas más, pero con un límite de tiempo más amplio.
- Fuentes: `PortraitMatch.BeginWave/SpawnEnemy`, `JourneyRules.StageWaves/StageTimeLimit/CampaignExtraEnemies/CampaignWavePressure` y `WaveSpawnerAndPath.ComputeEnemyHp`. No se cambió el balance en esta entrega.

## Cómo comprobarlo

Ejecutar Unity 6000.3.29f1 en ThermalGrove, primero con un perfil nuevo y después con las mejoras que ofrece el juego entre estas etapas. Repetir 1-01 a 1-04 con semillas emparejadas, mismo patrón de invocaciones/fusiones y, en una tanda separada, decisiones libres. Registrar: victoria/derrota, oleada de primera fuga, bajas de capis, vida restante, maná al finalizar e instante de primera fusión. Incluir un dispositivo táctil y jugadores sin experiencia con el tutorial.

Si el problema aparece solo al abrir 1-02, probar una variante que reduzca únicamente su primera oleada (10 → 8) y comparar los resultados por semilla. Si aparece a partir de 1-03, separar el impacto de los contraataques del volumen de oleadas antes de ajustar.

## Modos

- **Liga local:** el rival simulado envía un invasor a los 14 s y luego cada 15 s. El nuevo aviso muestra ese temporizador y permanece detenido al pausar. No hay jugadores remotos en este flujo.
- **Cooperativo local:** la tarjeta existente ya aclara que ambas personas usan el mismo dispositivo; se mantuvo.
- Se muestra el objetivo de oleadas en modos finitos. Horda no tiene un total de oleadas; Contrarreloj usa el objetivo de invasores y su reloj.

## Referencias de UX y dirección visual

- [Lucky Defense (111%)](https://play.google.com/store/apps/details?id=com.percent.aos.luckydefense) distingue invocación aleatoria y fusión. En Capy Batle conviene que **Invocar** sea la acción protagonista en la zona del pulgar y que su estado explique si falta maná o espacio. No añadir otra ruleta ni cambiar las probabilidades.
- [The Tower (Tech Tree Games)](https://play.google.com/store/apps/details?id=com.TechTreeGames.TheTower) separa la defensa inmediata por oleadas de las mejoras permanentes. En Capy Batle, el cristal, la oleada y el maná deben tener prioridad durante la partida; el progreso de cuenta pertenece al perfil y al refugio.
- [Kingdom Guard (Tap4fun)](https://play.google.com/store/apps/details?id=com.tap4fun.odin.kingdomguard) conecta la fusión con preparar una formación defensiva. Mantener las reglas propias de Capy Batle y explicar antes de soltar qué casilla permite mover, qué casilla permite fusionar y qué rango saldrá.

**Dirección propia: Junco.** Mantener la silueta del capi y del cristal como focos, enmarcar con agua y juncos y bajar el contraste del fondo detrás de amenazas. Reservar el dorado para acciones o resultados importantes, no para decoración. Probar cambios sobre la misma etapa, semilla y oleada, comparando qué tan rápido se entiende el estado del cristal, la primera invocación y la primera fusión. Repetir con maná insuficiente, tablero lleno, pantalla pequeña y entrada táctil. Estas referencias orientan el diseño; no certifican que las mejoras ya funcionen en el motor.
