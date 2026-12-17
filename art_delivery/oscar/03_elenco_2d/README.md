# Capy Battle · Elenco 2D

Descomprimir el lote y abrir [galeria.html](galeria.html) en un navegador. El selector muestra las cuatro formas juntas. Elegir la acción, el reposo o la marcha y usar la pausa para recorrer las poses. El botón de descarga entrega la tira PNG de la acción visible.

[Comparativa de acciones](vistas/acciones.png) · [Siluetas de las cuatro etapas](vistas/revision.png) · [Monstruos](vistas/enemigos.png)

La comparativa se lee por filas, de izquierda a derecha. Cada bloque de seis cuadros representa la acción de un personaje en su última forma, en el mismo orden del selector.

## Bestiario

[Abrir la galería de enemigos](bestiario.html) · [Hoja de revisión](vistas/bestiario.png) · [Jefes](vistas/jefes.gif) · [Oleadas y variantes](vistas/incursiones.gif)

Las 19 filas siguen el orden de bestiario.json. Cada fila reúne reposo y parpadeo, cuatro poses de desplazamiento y los cuatro últimos cuadros de acción. El equipo se dibuja en fuentes/invasores.cjs y sigue el movimiento de la muñeca, el torso o las alas. Los ataques corporales usan el cuerpo de la criatura como arma. Cada carpeta de enemigo incluye una forma, tres tiras y la hoja completa de 20 cuadros. La presentación del bestiario incluye las tres criaturas propuestas y las tres variantes regionales.

## Contenido

- 30 héroes de cuatro formas, incluidas las animaciones del Arquero de Bambú del lote anterior. Escarcha y la Maga de Hielo comparten ficha. El reparto incluye las propuestas de la Garza, la Salamandra y la Oveja.
- Capi tiene cuatro atuendos y saluda con una carta.
- Los 16 enemigos del bestiario y tres variantes regionales tienen una forma por enemigo, con reposo, acción y marcha.
- Cada carpeta de exportaciones contiene el sprite inicial de cada forma y una hoja de poses. Las columnas 1–6 son de reposo, 7–12 de acción y 13–20 de marcha cuando procede. Las filas siguen el orden I a IV. Las imágenes de vistas son muestras del lote.
- Las 305 tiras suman 1868 cuadros. Cada celda mide 256 × 256 en RGBA con alfa binario. La cuadrícula original de 64 × 64 se amplía cuatro veces sin interpolación. Para importar usar filtro Point, sin mipmaps ni compresión con pérdida. En RGBA32 las tiras ocupan 467 MiB si todas están cargadas a la vez. Cada tira tiene una fila. La referencia de apoyo es (116, 232) desde la esquina superior izquierda, con el vuelo y el paso animados respecto al suelo.

## Sincronización

[manifiesto.json](manifiesto.json) contiene rutas, títulos, duraciones en ms y eventos con índices desde cero. El reposo dura 3,2 segundos y contiene seis cuadros, con un parpadeo de 140 ms en el índice 1. El gesto principal culmina en el índice 4. La animación habitual dura 520 ms y la del arquero 500 ms. El tiempo del disparo externo del arquero corresponde a la suelta a 260 ms. La marcha varía entre 600 y 1400 ms según el personaje. La galería intercala una pausa al repetir la acción.

## Fuentes y estado

Tercera propuesta visual. Cada acción tiene una trayectoria y un efecto propios. El dibujo parte de una estructura común por especie. El vestuario y los instrumentos de cada etapa se definen en fuentes/oficios.cjs. Los detalles del carcaj, broche, hombrera y bordado del arquero se aplican en archerClip. La galería muestra el relato original de cada etapa junto al diseño. Los nombres de las etapas siguen las fichas del elenco y los adornos sintetizan su vestuario. Los efectos representan el gesto de lanzamiento, golpe o apoyo. La simulación determina el proyectil, los objetivos y el daño o curación.

Las poses se definen en fuentes/acciones.cjs, los efectos en fuentes/efectos.cjs, el dibujo en fuentes/dibujo.cjs y las asignaciones en fuentes/reparto.txt. El arquero procede del lote 02 de Oscar, realizado con la imagen del proyecto, generación de imágenes de OpenAI y dibujo procedural. El resto se dibujó por código para este lote. Se conservan las referencias narrativas locales en fuentes. Para regenerar ejecutar `node fuentes/generar.cjs` con Node.js 22 o posterior y FFmpeg en el PATH. Se aplican las condiciones del proyecto a sus recursos de origen.

## Integración de Unity

La escena carga los recursos de [Flight/Oscar](../../../unity_project/Assets/_Project/Resources/Flight/Oscar/). Para reconstruirlos desde este lote, ejecutar `node fuentes/unity.cjs` después de generar los PNG. El exportador conserva los GUID y comprueba que cada bloque de 4 × 4 sea uniforme antes de recuperar la cuadrícula original. Las 305 tiras y 143 retratos ocupan aproximadamente 31,4 MiB en RGBA32 si se cargan todos. El punto de apoyo en la cuadrícula nativa es (29, 58).

Desde **Iniciar partida → Personajes** se pueden recorrer los 50 integrantes y sus formas. La campaña usa 28 defensores. La etapa ancestral reutiliza el cuarto traje con su aura. El atuendo lunar del arquero sigue teniendo preferencia cuando está equipado. En Castillos se conservan los modelos 3D y se usan los sprites en el selector y la galería. Capi guía el tutorial.

Las [reglas de apoyo](../../../docs/ROLES_Y_HABILIDADES.md) y el [bestiario](../../../docs/BESTIARIO.md) describen los valores iniciales. El Pato, el Caracol y la Anguila sustituyen apariciones de oleada sin aumentar el número de enemigos. El Zorro, el Geco y el Armadillo regionales comparten reglas de bandido o explorador.

La revisión de este lote se limitó a código, datos y exportación. La compilación, la reproducción en Unity y el ajuste de dificultad quedan pendientes. Para el PR de Oscar hacia main, revisar la [galería](galeria.html), el [bestiario animado](bestiario.html) y la cobertura actualizada de [PlayMode](../../../unity_project/Assets/_Project/Tests/PlayMode/CampaignPlaytest.cs).
