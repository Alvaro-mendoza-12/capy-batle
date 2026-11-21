# 01. Diseño del Juego, Bucle Principal (Core Loop) y Lógica de Fusión

## Visión General
**Capy Merge Defense** combina *Merge Defense* en tiempo real con progresión *Idle RPG* en orientación vertical (`9:16`), diseñado para jugarse cómodamente con una sola mano. El jugador no mueve directamente a las capibaras durante el combate; dirige la economía táctica, el posicionamiento de sinergias, las fusiones y la progresión permanente.

## Arquitectura de Pantalla (Retrato 9:16)
- **Zona Superior (Campo de Batalla ~42% alto):**
  * Circuito en forma de "U" o rectángulo cerrado/abierto alrededor de la cuadrícula central.
  * Portal de entrada en esquina superior izquierda; recorrido por `waypoints` ordenados; **Cristal de Aguas Termales** al final del camino.
  * Enemigos de temática capibara-mundo (mapaches bandidos, caimanes de pantano, patos alborotadores, tortugas acorazadas, jefes cada 10 oleadas).
  * Si un enemigo alcanza el cristal, resta `1` vida del cristal (jefes restan `3`). Si `lives <= 0`, la partida termina.
- **Zona Central (Cuadrícula de Fusión 3x4 ~33% alto):**
  * 12 casillas (`3` columnas × `4` filas), índices `0..11`.
  * Cada unidad en casilla dispara automáticamente al objetivo válido más cercano dentro de su `range` (o aplica su efecto de apoyo/economía).
  * **Drag & Drop:**
    - Al arrastrar una unidad desde `slotA` a `slotB`:
      * Si `slotB` está vacía: mueve la unidad a `slotB`.
      * Si `slotB` tiene una unidad con el **mismo `unitId`** y el **mismo `rank`** (`rank < maxRank`): fusiona ambas en **una sola unidad en `slotB`** con `rank + 1` y un `unitId` **aleatorio** del catálogo (con pesos configurables).
      * Si no es válida para fusión y `slotB` está ocupada: retorna a `slotA` con animación de rebote.
- **Zona Inferior (Controles de Economía y Progreso ~25% alto):**
  * **Botón Invocar Unidad:** Consume `currentMana` según fórmula `10 + 10 * summonsInMatch`. Si hay casilla libre, invoca una unidad cuyo rango viene determinado por las probabilidades del `summonLevel` actual en partida.
  * **Botón Mejorar Invocación:** Incrementa el `summonLevel` de la partida (aumenta probabilidad de obtener Rango 2, 3, etc. al invocar).
  * **Barra de Oleada y Jefe:** Indica avance en la oleada actual y distancia al **Jefe de Oleada** (cada 10 oleadas: 10, 20, 30...).

## Micro-Loop (Dentro de la Partida — 3 a 5 minutos)
1. Enemigos derrotados entregan `Mana` (y `Alquimista` genera `Mana` periódico).
2. Jugador invoca unidades en casillas vacías.
3. Jugador fusiona pares idénticos del mismo rango para escalar poder y liberar espacio.
4. Jugador reubica piezas clave (especialmente `Tótem de Viento` junto a atacantes rápidos o AoE).
5. Sobrevive oleadas y vence jefes cada 10 oleadas; acumula `Oro` y `Fragmentos` de recompensa.

## Macro-Loop (Fuera de la Partida — Progresión Infinita)
1. Al terminar la partida (victoria o derrota), se consolidan `Oro` y `Fragmentos` obtenidos.
2. En el menú/gestión de unidades, el jugador sube el nivel permanente (`Lv. 1` a `Lv. 100`) usando `Oro` y copias/fragmentos.
3. En el Gacha, gasta `Gemas` para obtener unidades/copias; cada 30 tiradas sin Legendario garantiza un Legendario (*pity* visible).
4. Avanza de capítulo (`Chapter 1..N`), incrementando el multiplicador de `Oro Offline` (acumulación hasta `8 horas`).
