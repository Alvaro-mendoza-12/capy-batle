# Auditoría de entrega de Studio V4

## Base y alcance

`fdf0f21` en `origin/main` es la actualización más completa disponible del repositorio Capy Battle. Contiene los cinco otros extremos de rama remota observados el 25 de noviembre de 2026, incluidos los ciclos de producción y la reconstrucción Studio V4. Las comprobaciones de este ciclo usan Unity `6000.3.29f1` y el identificador `com.novvin.capybattle`.

Los cambios de producción de esta revisión son de presentación. La opacidad del alcance cambia sin alterar su radio. Los indicadores de lista no reciben toques y siguen la posición del `ScrollRect`. El color del título refleja el resultado que ya calculaba el juego. Los archivos de economía, combate base, guardado, autenticación, compras y backend quedan fuera del diff de esta revisión.

## Las 20 capturas originales

Revisión visual de los PNG del commit base. Cada fila registra lo que se puede comprobar en el estado estático que captura la prueba. Las capturas de compra y de resultado se producen con datos de prueba, de modo que un ejemplo visual de acreditación no certifica una transacción real.

| Vista | Hallazgo visual y decisión |
| --- | --- |
| 01 Refugio | Separación clara entre marca, paisaje y acción de Campaña. La imagen no permite validar la velocidad de entrada |
| 02 Defensa | Las tarjetas separan objetivo y acción. El mapa está disponible debajo de las opciones |
| 03 Desafíos | Se distinguen coop local y Liga vs. IA. Horda y Asalto reutilizan un tablero similar |
| 04 Equipo | Los héroes tienen retratos e insignias. Queda una fila parcialmente visible sin un indicador de posición. Se agregó una barra visual |
| 05 Colección | Retrato, rango y evolución tienen áreas propias. La cuadrícula truncada al pie requiere indicación de desplazamiento. Se agregó una barra visual |
| 06 Mejora y evolución | El encabezado, las dos formas y el coste se distinguen. La densidad de estadísticas amerita una revisión específica en pantallas pequeñas |
| 07 Santuario | El saldo y los costes se leen antes de las tiradas. La acción sin saldo suficiente se atenúa |
| 08 Perfil | Avatar, experiencia, ruta y trofeos tienen posiciones separadas. El nombre y la foto de una cuenta real dependen de NOVVIN |
| 09 Tesorería | Los tres tipos de acceso tienen etiquetas propias. El escaparate de gemas tiene acción explícita |
| 10 Boutique | Las acciones y precios son coherentes por tarjeta. Las apariencias se distinguen por silueta |
| 11 Previsualización cosmética | Se ve la apariencia ampliada, precio y salida. El sombrado sostiene el contraste |
| 12 Celebración | El retrato y la recompensa se identifican antes de las acciones. Es una compra en el escenario de prueba |
| 13 Eventos | Cada tarjeta muestra una actividad y su acción. El botón de premio usa el estado de progreso de la prueba |
| 14 Ajustes | Fotogramas, calidad, háptica y movimiento están separados. El estado activo figura en el texto |
| 15 Tablero y alcance | El anillo original de alta opacidad competía con personajes y runas. Se redujo la opacidad y se mantuvo el perímetro |
| 16 Ruinas | Las casillas y carriles se distinguen sobre terreno claro. La captura está en preparación |
| 17 Astral | La geometría de casillas destaca sobre la piedra oscura. El marcador muestra el modo y la oleada |
| 18 Heraldo | Jefe, vida y aviso se pueden identificar. La toma no prueba el ciclo locomotor completo |
| 19 Derrota | El blasón era distinto y el título compartía el color de victoria. El título usa una señal cromática propia |
| 20 Victoria | El blasón, las estrellas y el avance de nivel identifican el resultado. Las cifras corresponden al escenario de prueba |

[Visor de comparaciones y galería](../../playtest/studio_v4_comparison/VISOR_COMPARATIVO_STUDIO_V4.html)

## Inspección de arte y ajuste móvil

- Se compararon los recursos entre `df1931f` y `fdf0f21`. Los 47 PNG nuevos se decodificaron individualmente y tienen hashes distintos. Se verificaron dos arenas, el fondo del Hub, seis emblemas, los recursos de tablero, tienda y resultados y 29 tiras RGBA. La revisión conserva un CSV con dimensiones, alfa, formato importado y hash por archivo.
- Las 29 tiras contienen ocho celdas distintas. Doce celdas en cinco tiras tienen algún píxel con alfa mayor que 16/255 en el borde. Es una alerta para revisar silueta y filtrado. El sintetizador de la base deriva las celdas mediante respiración, inclinación y desplazamiento de un retrato. Esa técnica no acredita poses articuladas de marcha ni animación dibujada independientemente en cada cuadro.
- Los tres fondos 1.080 × 1.920 tienen importación Android ASTC 6×6. Las tiras, insignias y los demás recursos nuevos usan ASTC 4×4. El cálculo teórico, sin mipmaps, es de unos 904 KiB por fondo, 128 KiB por tira y 36 KiB por insignia. No mide residencia, sobrepintado ni ancho de banda de GPU real.
- La versión candidata conserva la malla de bisel de cada botón y el presupuesto de arte de la base. Los nuevos indicadores suman dos imágenes a cada lista y reaccionan al desplazamiento. Para certificar rendimiento móvil quedan pendientes mediciones de GPU, consumo, temperatura y sesión prolongada en teléfonos físicos.

## Catálogo

Los [50.479 casos del CSV](21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md) tienen identificadores únicos y campos completos. Las combinaciones de una plantilla no cuentan como refinamientos independientes. Se conserva el CSV para que se pueda comprobar su contenido.

## Comprobación del visor

Se regeneraron las 20 vistas a 1.080 × 1.920 con Direct3D 11. Las cuatro correcciones visuales tienen comparador con la captura V4 original. En el visor, los controles deslizantes ajustan el recorte y cada imagen de la galería es un botón que funciona con teclado. Se comprobó que las 20 vistas se renderizan y que las rutas de las imágenes existen.
