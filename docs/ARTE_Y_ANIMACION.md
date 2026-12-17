# Capy Battle · Dirección de arte para Oscar

Oscar y su Codex llevan la dirección visual, la ilustración, los escenarios, los personajes, los efectos, los gestos y la interfaz de **Alas del Cielo**. El equipo de integración conecta los recursos en Unity y mantiene los controles, la cámara, las colisiones, los bots, las reglas, la economía y el guardado. Cuando una propuesta requiera una mecánica nueva, acompáñala con un dibujo de cómo se vería y una nota para integración.

**Empieza con un cruce del Río Ámbar.** Entrega una escena pequeña a escala de juego con un capibara Brasa cruzando el puente hacia las Ruinas. Coloca una pluma en la ruta, una torre al fondo, un árbol en primer plano y el borde de la zona acercándose. Esta escena sirve para calibrar la perspectiva, el tamaño de los personajes y la lectura del agua antes de producir toda la isla.

## Prioridad de la revisión · Tercera persona horizontal

**La partida se diseña en horizontal.** El menú, la selección y la campaña pueden mantenerse verticales. Prepara encuadres 16:9, 19.5:9 y 4:3, con espacio para el recorte de pantalla. Deja libres el horizonte y la trayectoria de la mirada. Reserva la esquina superior izquierda para el minimapa, la superior derecha para tiempo y rivales, la inferior izquierda para desplazamiento y la inferior derecha para magia, salto y talento. La salud debe ocupar una banda baja y compacta. Diseña una versión para ratón y teclado sin mandos virtuales visibles.

La primera comprobación es el [plano real de la arena](CASTILLOS.svg). La meta estética es una fantasía ilustrada de alta fidelidad. Los vídeos enviados por el propietario son referencias visuales privadas. Transforma estas observaciones en escenas propias.

| Referencia revisada | Observación y decisión para el reino |
| --- | --- |
| Paisaje de 33,7 s, 6–18 s | Los juncos cercanos, el agua turquesa, el puerto y las montañas se distinguen por escala y temperatura. Para el Río Ámbar diseña tres distancias de vegetación, reflejos, espuma contra los pilares y un perfil de ruinas visible al otro lado. |
| Personajes de 37,3 s, 0–5 y 18–32 s | El primer plano permite distinguir siluetas, cara, mechones y prendas. Diseña capibaras originales con hocico ancho, incisivos discretos, orejas pequeñas y pelaje en mechones. Anima mirada y expresión, coloca el foco en la pata y añade inercia independiente a capa, broche y sombrero. Mantén la especie reconocible desde atrás. |
| Luz de 17,7 s, 0–4 y 6–13 s | La puesta de sol produce reflejos alargados. Las praderas tienen hierba, flores y sombras grandes. Prepara el mismo recorrido de día y al ocaso. Separa niebla de distancia, cielo, sombras de copas y luz rasante. Comprueba que el borde de tormenta se siga viendo en ambas horas. |

El primer lote se acepta con una vuelta de cámara, diez segundos cruzando, un salto, una recogida y un lanzamiento vistos en tiempo real. Incluye un plano cercano del rostro y la misma prueba con controles táctiles. Cada clip debe conservar la identidad del capibara y la continuidad al cambiar de acción.

## Imágenes de partida para comparar el primer lote

Fotogramas registrados en Unity a 1280 × 720 con el mago de Escarcha. Estas vistas muestran el punto de partida para los diseños. El terreno, los árboles y los cofres usan todavía representaciones simplificadas. Guarda la misma distancia de cámara en las capturas de comparación. La prueba automatizada usa la semilla 0.

| Vista del jugador | Gesto y silueta | Puente y botín |
| --- | --- | --- |
| ![El mago ante la terraza](Castillos-Atalaya.jpg) | ![Giro de Escarcha](Castillos-Escarcha.jpg) | ![Río con cofre](Castillos-Rio.jpg) |

En la primera revisión corrige la repetición de las copas y la pérdida de relieve lejano. Sustituye las formas de prueba del botín por objetos reconocibles desde el movimiento. Para la figura de Escarcha, comprueba a tamaño de pantalla la relación entre hocico, ojos y orejas y marca los pliegues de la capa donde se doblan los hombros. Añade al recorrido una captura con luz de ocaso.

## Lenguaje visual

Toma [el bazar](../unity_project/Assets/_Project/Resources/Flight/Bazaar.png) y [el puerto](../unity_project/Assets/_Project/Resources/Flight/Port.png) como referencia local de luz y materiales. La fantasía es recorrer un reino suspendido entre nubes. Usa piedra marfil con juntas pintadas, cúpulas turquesa, latón envejecido, maderas cálidas, toldos de lona naranja, banderines cosidos y jardines que trepan por los arcos. Reserva el detalle fino para puntos de interés. En los caminos, baja el contraste del suelo para distinguir a los animales y el botín de un vistazo.

Mantén una luz de mañana desde arriba a la izquierda. Separa sombra de contacto, silueta y partículas. La ropa, el polvo y el follaje deben compartir dirección de viento. En la cubierta se ve el horizonte. En Castillos se juega en tercera persona detrás del mago. La vista gira libremente. Conserva el norte fijo en el minimapa. Prueba las fachadas desde el suelo y durante el salto. Compón escenas propias.

## Qué existe hoy

La base jugable de **Castillos del cielo** es una partida 3D local en tercera persona con un jugador y 15 bots. Los gestos extra además del saludo, las poses adicionales, la arquitectura regional y las nuevas pantallas descritas más abajo son encargos. Los nombres, índices y dimensiones de esta sección corresponden a la base de trabajo.

Los [PNG de Flight](../unity_project/Assets/_Project/Resources/Flight/) se cargan como texturas y se recortan por coordenadas UV. Las filas e índices de esta tabla empiezan en cero, de izquierda a derecha y de arriba abajo. Las medidas son las de los archivos fuente.

| Atlas con transparencia | Píxeles | Columnas × filas | Qué conserva cada fila o celda |
| --- | --- | --- | --- |
| `Pilot.png` | 1536 × 1024 | 3 × 2 | Seis poses del capitán. La secuencia de exposición está en `PilotSequence`. |
| `Mages.png` | 1254 × 1254 | 4 × 4 | Filas 0 Brasa, 1 Escarcha, 2 Céfiro, 3 zorro. Cuatro poses por fila. |
| `Rewards.png` | 1254 × 1254 | 4 × 4 | Filas 0 cofre, 1 poción, 2 molino, 3 ave. Cuatro estados por fila. |
| `Keeps.png` | 1254 × 1254 | 2 × 2 | Índices 0 castillo, 1 torre, 2 muro, 3 roca. |
| `Icons.png` | 1254 × 1254 | 4 × 4 | Dieciséis iconos compartidos por navegación, premios y combate. Mantén el orden de `FlightIcon`. |

Otros recursos son imágenes completas. `Land.png` es el terreno compartido con el minimapa. `Sky.png` sirve de panorama. `Meadow.png`, `Ice.png` y `Eclipse.png` son bases de combate. Revisa los recortes en [FlightDeck](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.FlightDeck.cs), [Castillos](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Castillos.cs) y [FlightBattle](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.FlightBattle.cs). El sistema anterior de [tiras de animación](../unity_project/Assets/_Project/Scripts/Animation/FrameStripPlayer.cs) lee `CapyV2/Anims/` y deduce el número de fotogramas dividiendo el ancho por el alto. Una tira horizontal de cuadros cuadrados y un atlas de varias filas necesitan lectores distintos.

## Fase 1 · Puente, río y ruinas

El encargo principal son **modelos tridimensionales con animación**, texturas, materiales y efectos para la cámara de seguimiento. Las láminas cenitales son planos auxiliares para validar posiciones y dibujar el radar. Consulta [SkyWorld](../unity_project/Assets/_Project/Scripts/Core/SkyWorld.cs) y [SkyArchitecture](../unity_project/Assets/_Project/Scripts/Core/SkyArchitecture.cs). Cada unidad lógica equivale a 0,02 m. La conversión a Unity es (0,02 x, altura, 0,02 y). En el mundo 3D +Z apunta al norte e Y es altura. La superficie de la primera arena mide 120 × 120 m. La terraza norte y la sur se elevan con SkyWorld.Elevation(z). Usa la altura calculada en el pivote del objeto. Diseña módulos para poder ampliarla después. El puente sur queda en (0, 0, −16) m y su tablero mide 3,56 × 3,68 m. Comprueba el giro de cámara a ambos lados de cada barandilla.

Entrega modelos fuente editables con jerarquía, pivotes, escala aplicada y materiales nombrados. Para personajes incluye esqueleto, pesos, controles de cara, capa, orejas y patas, anclaje del foco, clips en el sitio y vista previa desde la espalda. Separa las mallas del suelo, obstáculos, decoración y elementos móviles. Las colisiones las define integración. Identifica el coste de cada lote en triángulos, texturas y materiales, con una variante ligera para móvil.

Consulta [SkyRoyale.cs](../unity_project/Assets/_Project/Scripts/Core/SkyRoyale.cs) antes de situar objetos. El mundo mide 6000 × 6000 unidades, con centro en (0, 0), norte hacia +Y y una cuadrícula de 60 × 60 celdas. Sobre una lámina de 6000 píxeles con origen superior izquierdo, un punto del mundo se dibuja en `(3000 + x, 3000 - y)`. El jugador tiene radio de simulación 32. Mide al mago sobre el modelo de [SkyMageModel](../unity_project/Assets/_Project/Scripts/Core/SkyMageModel.cs). El minimapa usa 228 × 228.

- El Río Boreal pasa por Y = 800 y el Río Ámbar por Y = −800. Ambos miden 136 unidades de ancho. Se pueden vadear con pérdida de velocidad.
- Los puentes están centrados en X = −1300, 0 y 1300 en cada río. La superficie de cruce de cada uno mide 178 × 184. Prueba primero el puente central sur en (0, −800). Mantén el paso despejado entre barandillas.
- Superpón las huellas de `Blocks`, `Bridges` y `Rivers` en una lámina aparte. Entrega suelo, orillas, corriente, espuma, puente, sombras, decorado y copas por separado. Marca como propuesta cualquier casa, árbol o derrumbe que deba bloquear el paso.
- Reserva una capa para el círculo de seguridad y el peligro exterior. Su centro y radio cambian durante la partida. Deja también separados los objetos que se recogen.

**Prueba de salida.** Muestra la misma escena sin interfaz, con interfaz y en el minimapa. Recorre el puente en ambos sentidos y cruza el vado a un lado. Revisa que se vea dónde cambia el terreno, que los pies toquen el suelo y que el follaje deje visibles al rival, el aviso de zona y el objeto.

## Fase 2 · Mundo abierto

Entrega un plano general y piezas reutilizables por región. El plano propone cómo distinguir las nueve zonas que devuelve `SkyRoyale.Region`.

| Franja | Oeste | Centro | Este |
| --- | --- | --- | --- |
| Norte | Atalaya con molino y pinos inclinados | Cumbres con terrazas y cascadas | Fortín con patios y gallardetes |
| Media | Murallas con arcos partidos | Palacio con cúpulas y plaza libre | Torreón con casas de teja y mercado |
| Sur | Cantera con estratos y carros | Ruinas con mosaicos y raíces | Baluarte con almenas y faroles |

Construye un borde de isla con roca en voladizo, raíces, bruma y caída al cielo. Coloca las islas lejanas en otra capa de profundidad. Para cada región entrega una silueta reconocible en el minimapa, piezas rectas, esquinas, remates, variantes de desgaste y un elemento en movimiento. Prepara árboles por capas de tronco, copa y sombra. Indica dónde atenuar la copa al pasar por detrás. Mantén libre la plaza central donde suele terminar la ronda.

Anima la caída del agua con aceleración, separación de hebras, espuma de impacto y gotas que vuelven al cauce. Cambia los contornos de las nubes, el brillo del sol, la curvatura de los banderines y la inclinación de las hojas. En los molinos conserva fijo el eje, dibuja las aspas en fases sucesivas y comprueba las sombras. Revisa [FlightWeather](../unity_project/Assets/_Project/Scripts/Core/FlightWeather.cs) para evitar duplicar el agua, los rayos o las nubes que ya dibuja Unity.

**Prueba de salida.** Une dos piezas contiguas al 100 % y al 50 % de escala. Busca cortes, sombras dobles y costuras en un recorrido continuo. Comprueba el centro y las cuatro esquinas con lluvia, cielo claro y tormenta. El espacio transitable debe coincidir con las huellas del plano.

## Fase 3 · Personajes, magia y botín

Empieza con el capibara Brasa. Su distintivo es una chispa radial naranja. Escarcha tiene una estrella de hielo facetada azul. Céfiro lleva hojas y una espiral verde. Mantén el hocico, las orejas, la altura de ojos y el volumen de cada animal en una hoja de giro. Incluye al zorro y plantea cómo leer su afinidad por la capa o el broche.

| Clip propuesto | Poses clave | Cadencia inicial | Poses a comprobar |
| --- | ---: | ---: | --- |
| Reposo | 8 | 8 fps | Respiración, párpados y orejas con tiempos distintos |
| Carrera en ocho direcciones | 8 por dirección | 12 fps | Contacto, carga, paso, vuelo y apoyo alterno |
| Lanzamiento mágico | 6 | 18 fps | Preparación, emisión en la mano y recuperación |
| Talento de clase | 12 | 16 fps | Anticipación, silueta de clase, expansión y dispersión |
| Golpe y recuperación | 5 | 15 fps | Reacción breve, tela y retorno al apoyo |
| Saludo, celebración y sorpresa | 12 por gesto | 12 fps | Expresión, pausa legible y transición al reposo |

En 3D evalúa el esqueleto cada fotograma, revisa apoyos y arcos a 24 y 60 fps. La tabla propone poses clave y cadencias para las previsualizaciones 2D. Incluye salto, vuelo, caída y aterrizaje en un arco de 0,8 s. Documenta la lectura visual de los tres focos Cometa, Prisma y Eco durante la recogida y el lanzamiento. Produce dibujos o renders sucesivos con cambios reales de pose. Mantén el ancla entre las patas. Comprueba a cámara lenta que el apoyo no patine y que la capa siga el movimiento con retraso. Separa los efectos de mano, proyectil, estela, impacto y disipación. Indica el fotograma de emisión para que integración pueda sincronizarlo con la simulación. Para los gestos, entrega también icono y una propuesta de selector.

Diseña runa, poción, escudo, cofre y pluma con cinco siluetas inequívocas a 64 unidades. Dibuja la tapa abriéndose sobre la bisagra, el líquido oscilando dentro del frasco y la pluma soltando motas mientras dura su efecto. Presenta los nuevos objetos de magia, como báculos o grimorios, en una hoja de propuestas separada del botín activo.

**Prueba de salida.** Reproduce tres ciclos seguidos y luego avanza cuadro a cuadro sobre fondo claro y oscuro. Comprueba las diagonales, el cambio de dirección, el último cuadro contra el primero y el punto donde nace el hechizo. Valida la lectura de las tres clases juntas a tamaño de juego y en escala de grises.

## Fase 4 · Interfaz y modos

Trabaja en vertical a 1080 × 1920. Usa el azul tinta `#082035` para los fondos de lectura y el amarillo `#FFCA46` para la acción principal. El proyecto incluye Barlow Condensed ExtraBold Italic para títulos. Conserva los textos editables y separa los rótulos de las ilustraciones.

1. Diseña entrada, cubierta, perfil, ajustes, selección de mago, mandos, minimapa, pausa y resultados. Incluye cada botón en reposo, enfocado, pulsado, deshabilitado y con aviso cuando corresponda. Muestra el reloj, el escudo, la experiencia y la recarga del talento en estados reales de partida.
2. Da a la campaña cinco ambientes identificables. Usa vapor en Aguas de Junco, nieve en Valle Nevado, follaje en Selva del Manantial, brasas en Cráter de Basalto y contraluz en Ciudadela del Eclipse. Deja legibles rutas, portales, fusiones y casilla del molino también en Tempestad.
3. Recorre las 15 modalidades de [PortraitMatch.Modes](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Modes.cs). Dibuja las señales propias de cada regla, como vidas por torre, carriles, cartas o cronómetro. Incluye estados de victoria, derrota y reintento.
4. Completa colección, murales, refugio y termas, cabaña, huerto, tienda, eventos, liga y minijuegos. Entrega variantes de evento próximo, activo, finalizado y con premio reclamado. En tienda distingue objeto equipado, disponible, agotado y saldo insuficiente.

**Prueba de salida.** Revisa a 540 × 960 y 1080 × 2400 con franjas de seguridad. Prueba cadenas largas en español, cantidades grandes y tiempos por debajo de diez segundos. Ningún adorno debe tapar el destino de un toque ni confundirse con una recompensa disponible.

## Paquete de entrega por lote

- En `art_delivery/oscar/<lote>/` guarda fuentes editables, plano de capas, manifiesto, hoja de contacto numerada, procedencia de recursos y una vista previa en movimiento. Explica qué se ha revisado en Unity y qué sigue siendo maqueta.
- En `unity_project/Assets/_Project/Resources/Flight/Oscar/` coloca exportaciones aprobadas para Unity (FBX con clips, texturas PNG, materiales o prefabs de presentación) y sus archivos `.meta` generados por Unity, incluidos los de carpetas nuevas. Conserva los originales y sus GUID. Carga y activación quedan a cargo de integración.
- Para tiras nuevas usa celdas cuadradas, dimensiones divisibles por la cuadrícula, transparencia limpia y margen interior para evitar píxeles de la celda vecina. La siguiente plantilla propone 8 celdas de 256 × 256 en una tira de 2048 × 256.

Guarda una ficha como esta en el manifiesto de arte. Es documentación para el equipo. El juego actual no la importa automáticamente.

```json
{
  "id": "brasa_carrera_este",
  "estado": "propuesta",
  "recurso": "Flight/Oscar/brasa_carrera_este",
  "columnas": 8,
  "filas": 1,
  "celdaPx": [256, 256],
  "origen": "superior_izquierdo",
  "anclaPx": [128, 218],
  "fps": 12,
  "bucle": true,
  "secuencia": [0, 1, 2, 3, 4, 5, 6, 7],
  "eventos": [
    {"cuadro": 0, "nombre": "apoyo_izquierdo"},
    {"cuadro": 4, "nombre": "apoyo_derecho"}
  ]
}
```

Para un elemento del mapa, anota además su centro, huella, capa y vínculo con la simulación. Ejemplo de registro para el primer lote.

| Pieza | Centro del mundo | Huella | Capa | Referencia | Revisión pendiente |
| --- | --- | --- | --- | --- | --- |
| `puente_ambar_central` | (0, −800) | 178 × 184 | Sobre corriente, debajo de personajes | `SkyRoyale.Bridges` | Comprobar la transición entre tablones y vado |
