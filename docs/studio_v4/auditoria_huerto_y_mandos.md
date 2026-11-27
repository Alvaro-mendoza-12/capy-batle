# Huerto de juegos · controles, resultados y recompensas

## Qué cambió al jugar

En Saltos del Junco, soltar la flecha antes de que Unity procesara el siguiente paso del personaje podía borrar por completo la orden. Además, cruzar el borde de esa flecha cancelaba el movimiento aunque el dedo siguiera apoyado. El mando ahora conserva el toque breve, sigue al dedo a través de las dos direcciones y permite saltar con otro dedo. Al entrar en pausa, el movimiento se detiene. Las teclas de dirección y WASD siguen disponibles.

En Cruce de corrientes se puede escoger un carril tocando directamente la corriente y cambiar de nuevo en el mismo arrastre. Los botones de carril también responden a un toque. En Sigilo y en Incursión Vikinga, la cruceta comparte la captura continua del dedo y admite diagonales. Los cuatro juegos reservan 56 unidades de diseño sobre el borde inferior del área segura para los controles. El tamaño físico final depende del dispositivo.

En el Taller frutal, la primera receta empieza al tocar cualquiera de los dos extremos de la fila de yuzus. El jugador puede deslizar el dedo de extremo a extremo o seleccionar las frutas una a una. La numeración y los enlaces muestran el orden elegido. El juego recupera las casillas intermedias incluso si el teléfono solo entrega una muestra al comienzo y otra al final del gesto. El arrastre termina al servir una receta para que no seleccione por accidente la siguiente.

Las pantallas de cierre de Saltos, Cruce, Taller, Sigilo, Incursión y Acequias muestran el desenlace, el progreso y la recompensa acreditada. Saltos ofrece avanzar desde el resultado cuando se abre otro recorrido. El Taller muestra el premio de práctica reducido en sus tres monedas, incluida la experiencia. La tómbola presenta su premio en una página completa y lo vuelve a enseñar si el jugador cerró la aplicación durante el giro. Confirmar el resultado cierra el recibo.

![Capturas de Unity de los controles anteriores y actuales](../../playtest/huerto_studio_v4/mandos_antes_despues.png)

## Referencias y decisiones

| Fuente primaria | Observación aplicada |
| --- | --- |
| Nintendo, [Super Mario Run](https://supermariorun.com/en/) | El momento del toque sirve para decidir un salto. En Junco el salto se lee al presionar y la dirección se puede mantener durante el salto. |
| Apple, [Game controls](https://developer.apple.com/design/human-interface-guidelines/game-controls) | La acción principal y las direcciones ocupan zonas distintas que dejan visible la zona de juego. El margen inferior parte del área segura del teléfono. |
| Xbox, [Input accessibility](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/107) | Cruce admite tanto arrastre como pulsación. El Taller permite mantener el dedo o levantarlo entre cada fruta. |
| Unity, [Supported Events](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/SupportedEvents.html) | El movimiento usa la identidad del dedo y los eventos de presión, arrastre y liberación. La pausa cancela la orden activa. |
| Simon Tatham, [Net](https://www.chiark.greenend.org.uk/~sgtatham/puzzles/doc/net.html) | La rotación de tramos y el color de la conexión ayudan a leer un circuito. En Acequias el reto es llevar el agua de una fuente a una planta, con un presupuesto de giros y un trazado nuevo cada día. |

La distribución de espacio, los gestos y el recibo se ensayaron en un [prototipo interactivo](prototipo_mandos_del_huerto.html). Las capturas comparativas proceden del juego renderizado en Unity.

![Tablero de Acequias y los dos desenlaces del Cruce capturados en Unity](../../playtest/huerto_studio_v4/acequias_y_resultados.png)

![Enlace de frutas, sectores de la tómbola y recibo de seis frutas en la candidata](../../playtest/huerto_studio_v4/taller_y_tombola.png)

## Reglas de los once juegos del huerto

| Juego | Qué decide el jugador | Qué termina la partida y qué se guarda |
| --- | --- | --- |
| Saltos del Junco | Dirigirse, saltar, recoger fruta y encender el farol | Tres recorridos. Se pierde al agotar el tiempo o la salud. La primera victoria del día entrega 3 frutas en Exploración o 6 en Contrarreloj. Guarda el nivel alcanzado. |
| Cruce de corrientes | Elegir un carril para evitar cajas y recoger fruta | Tres tramos de cinco filas. Se pierde con tres impactos. La primera victoria diaria entrega la fruta recogida hasta un máximo de 6. |
| Taller frutal | Conectar cuatro frutas objetivo vecinas para servir una receta | La primera receta enseña el gesto sin reloj. Después hay 45 segundos para completar tres recetas en total. Las primeras dos victorias diarias dan 9 frutas, 60 de oro y 25 EXP cada una. Las siguientes dan 1 fruta, 15 de oro y 10 EXP. |
| Tómbola del huerto | Usar el giro diario o gastar una semilla y elegir cuándo frenar | Se revela uno de seis premios de inventario. El giro diario pertenece al día y al jugador. Reservar un giro con semilla consume una sola semilla. El recibo conserva el resultado y la lectura aunque se reinicie la aplicación. |
| Rescate de luciérnagas | Tocar el farol encendido antes de que la luz cambie | Hay 35 segundos. La meta y la velocidad varían con el nivel. Las dos primeras victorias diarias dan 6 frutas y 20 EXP, y las posteriores, 1 fruta y 8 EXP. Guarda nivel y mejor tiempo. |
| Memoria del refugio | Descubrir y recordar parejas | Encontrar las cuatro termina la partida. El número de intentos determina una, dos o tres estrellas. La primera victoria diaria entrega 60 de oro. |
| Sigilo en la Mansión | Elegir ruta, evitar los conos de visión y decidir cuándo usar el manto | Cada uno de los tres pisos exige tres reliquias. Las primeras dos victorias del día dan 135 de oro, 6 frutas y 40 EXP cada una. La práctica y la derrota tienen recompensas menores que se detallan en el resultado. |
| Incursión Vikinga | Esquivar invasores, reunir runas y activar el grito | Sobrevivir 45 segundos o vencer al jefe da la victoria. La primera del día entrega 150 de oro, 2 fragmentos de Rayo y 45 EXP. Las derrotas consideran las bajas conseguidas. |
| Cosecha de temporada | Mover la cesta al carril de caída | Se necesitan ocho aciertos en doce oportunidades. Las variantes diarias de manzana, kiwi y piña cambian ritmo y premio, de 12, 14 o 16 frutas. |
| Paseo de huellas | Planificar movimientos ortogonales para recoger tres frutas y volver a casa | Hay 14 pasos. En la primera victoria diaria se abonan ocho frutas y una semilla. |
| Acequias del huerto | Girar tramos de un tablero de 4 × 4 para llevar agua hasta el brote | Hay un trazado por día y un límite de giros. La primera victoria semanal entrega una semilla de tómbola. Volver a resolver permite contribuir a misiones. |

## Verificación reproducible

`OrchardTouchPlaytest` usa una cámara y una textura de destino para que Unity dibuje las superficies antes de obtener los raycasts de uGUI. Sus casos cubren el toque que empieza y termina entre dos pasos de simulación, el cambio de dirección con el dedo apoyado, dos contactos simultáneos, la pausa, el arrastre rápido del Taller, los dos desenlaces del río y los límites de sus premios. La prueba de Acequias entra por la última tarjeta de la lista, pausa, resuelve el tablero, repite, pierde y regresa al menú.

Los siete casos de esta clase pasaron en Unity 6000.3.29f1 el 26 de noviembre de 2026. Las láminas se compusieron con los PNG de esa misma ejecución PlayMode. La textura del resultado cubre el campo anterior hasta los bordes y las dos capturas de cierre muestran una única X.

Un solucionador independiente leyó las conexiones de 3.650 tableros diarios del modelo C#. Todos empezaron desconectados, tuvieron una solución dentro del número de giros, permitieron ensayar una derrota y presentaron configuraciones iniciales distintas en ese intervalo. Los presupuestos observados fueron de 9 a 29 giros. La solución encontrada requirió 13,9 giros de media. Una prueba PlayMode recorre un año completo con el mismo método.

Las regresiones de la tómbola cubren cerrar durante el giro diario, reiniciar después de gastar una semilla, volver a ver el mismo recibo, aceptar y fusionar una copia anterior con otra ya acreditada. El formato de guardado 23 firma el recibo. Los formatos anteriores usan su cálculo de integridad original. El recibo separa la reserva, la acreditación y la confirmación de lectura.

En la prueba aislada del modelo de recibo, los seis sectores otorgaron sus cantidades con una sola acreditación tras repetir la entrega, fusionar la reserva y confirmar la lectura. En 3.650 días de una cuenta de prueba, cada día permitió un giro gratis. Se observaron respectivamente 592, 641, 613, 601, 621 y 582 resultados en los seis sectores.
