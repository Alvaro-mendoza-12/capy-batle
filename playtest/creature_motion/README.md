# Movimiento de las criaturas de Capy Battle

La columna «Anterior» muestra recursos del commit `f40b534`. En esa versión el Coloso de Obsidiana usaba un solo retrato. Las otras cinco criaturas compartían un tratamiento de ocho cuadros que inclinaba y escalaba el cuerpo entero. La galería muestra las texturas que Unity carga durante una partida. Las capturas de PlayMode permiten comprobar aparte su presentación sobre el tablero.

[Comparación de poses](poses.jpg) · [Ciclos de marcha y habilidades en movimiento](criaturas-en-movimiento.webp) · [Mediciones por tira](fotogramas.csv)

## Dirección de movimiento

| Criatura | Marcha y carga |
|---|---|
| Coloso de Obsidiana | Avanza cargando el peso en cada pierna. La cola contrapesa el hacha, que gira desde el hombro al cargar. |
| Hidra del veneno | Alterna las patas mientras las tres cabezas serpentean con desfases propios. Al preparar el rugido abre los dos cuellos exteriores. |
| Emperador de Magma | El brazo libre y el del bastón se compensan al caminar. Levanta el guantelete al cargar la descarga. |
| Soberano del Eclipse | La guadaña sigue a la mano, la capa sigue al torso y el halo responde al casco. Cambia la inclinación del arma antes del ataque. |
| Chamán de ceniza | El pie opuesto sostiene el peso al adelantar el bastón. La mano libre y el borde de la capa siguen ritmos distintos. |
| Acechador del vacío | Alterna dos pares de patas y flexiona sus articulaciones. La cola se enrosca detrás de la capa. |

La referencia técnica de Unity para *Happy Harvest* describe la asignación de pesos por articulación, el control de las extremidades y la orientación lateral. En Capy Battle se definieron por criatura los puntos de giro, el orden de las extremidades, el recorrido de los pies y las posiciones de carga. El horneado usa los retratos originales del juego y deja todo el cálculo de articulaciones fuera del teléfono. [Animación de personajes 2D en Unity](https://learn.unity.com/article/how-to-animate-2d-characters)

La revisión del resto del elenco de combate incluyó el bandido, el explorador, el guardia, el tanque, el hondista y la polilla, además del gecko de helechos, el armadillo de las dunas y el zorro glaciar. Cada una de sus nueve tiras contiene cuatro poses propias. La rana recoge y extiende las patas al saltar, la polilla abre y cierra las alas y los tres animales regionales cambian el apoyo de las patas al caminar. El guardia y el hondista tienen los pasos más discretos a escala de tablero. La Reina del Fango conserva ocho poses de marcha y cuatro de rugido. En todas estas secuencias la silueta mantiene al menos cuatro píxeles de margen con alfa superior a 16/255.

## Reproducción y verificación

Desde la raíz del repositorio, con Python 3, Pillow y NumPy instalados, el primer comando genera los diez atlas y el segundo comprueba los PNG guardados.

```text
python art_pipeline/bake_creature_motion.py
python art_pipeline/bake_creature_motion.py --check
```

Los diez atlas tienen 16 celdas cuadradas de 128 píxeles. Los 160 cuadros tienen hashes de píxel distintos. Ninguno tiene alfa visible sobre el borde y la silueta conserva entre 3 y 11 píxeles de margen según la tira. Las seis marchas pasan la comprobación de continuidad entre el último cuadro y el primero. Un segundo horneado en un directorio independiente reprodujo los diez archivos byte por byte. Cada atlas comprimido en ASTC 4×4 ocupa 256 KiB de datos de textura antes de contar los objetos de Unity.

En combate se conserva la duración del paso anterior con el doble de poses para estas criaturas. La ralentización afecta la cadencia y un aturdimiento congela el avance. Al reducir movimiento se mantiene una pose de marcha y se distingue la silueta de carga. En los cuatro jefes articulados, los primeros doce cuadros anuncian el rugido y los cuatro últimos corresponden a su liberación y recuperación.

La prueba PlayMode `CampaignPlaytest.HordeBossCyclesItsOwnWalkWindupAndRecovery` recorre las oleadas 10, 15, 20 y 25. Comprueba los 16 cuadros de marcha, el ajuste de movimiento reducido, el gesto de preparación, la recuperación y el retorno a la marcha. Para obtener las ocho capturas del tablero durante la prueba, se asigna un directorio a `CAPY_CREATURE_CAPTURE_DIR` y se ejecuta Unity con salida gráfica. Para el Coloso se añadió `InterruptedColossusSkipsTheReleaseEvenAcrossALongFrame`, que interrumpe el rugido con el Pulso y avanza 700 ms de una vez. La Reina del Fango tiene una secuencia propia que también cubre `OpeningBossWalksWithEscortsAndThePulseInterruptsItsRoar`.

La pasada independiente de PlayMode comprobó cuatro marchas y cargas de jefe y la interrupción con el Pulso. Las escoltas ocultaban la silueta del jefe cuando alcanzaban su posición. Ahora los jefes se dibujan delante de la escolta, las barras de vida quedan visibles sobre las criaturas y el aviso de rugido permanece por encima. Los recortes proceden de ocho capturas del campo a 1080 × 1920. El registro de la prueba guarda el centro del personaje para poder repetir el encuadre. [Comparación de la oclusión antes y después](escoltas-antes-despues.jpg) · [Las ocho poses en su oleada](horda-en-partida.jpg)

En `BossSpritesStayAboveNewEscortsAndBelowHealthAndTheRoarWarning`, la cámara de Unity renderizó dos jefes y sus escoltas en la misma posición. Se leyeron cinco muestras del mismo píxel para distinguir sucesivamente al jefe activo, al jefe anterior, a la escolta, a la barra y al aviso. La prueba gráfica pasó las cinco comprobaciones. El test independiente que encadena 50 derrotas y reinicios también pasó con estas capas.
