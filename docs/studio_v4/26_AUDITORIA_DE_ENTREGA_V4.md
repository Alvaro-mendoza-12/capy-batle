# Auditoría de entrega de Studio V4

## Base y alcance

`fdf0f21` en `origin/main` es la actualización más completa disponible del repositorio Capy Battle. Contiene los cinco otros extremos de rama remota observados el 25 de noviembre de 2026, incluidos los ciclos de producción y la reconstrucción Studio V4. Las comprobaciones de este ciclo usan Unity `6000.3.29f1` y el identificador `com.novvin.capybattle`.

Los cambios de producción de esta revisión son de presentación. La opacidad del alcance cambia sin alterar su radio. Los indicadores de lista no reciben toques y siguen la posición del `ScrollRect`. El color del título refleja el resultado que ya calculaba el juego. Al seleccionar un defensor, el aviso de combate se desplaza por encima de la ficha para permanecer legible. Los archivos de economía, combate base, guardado, autenticación, compras y backend quedan fuera del diff de esta revisión.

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
| 15 Tablero y alcance | El anillo original de alta opacidad competía con personajes y runas. Se redujo la opacidad y se mantuvo el perímetro. La ficha del defensor deja visible el aviso de combate |
| 16 Ruinas | Las casillas y carriles se distinguen sobre terreno claro. La captura está en preparación |
| 17 Astral | La geometría de casillas destaca sobre la piedra oscura. El marcador muestra el modo y la oleada |
| 18 Heraldo | Jefe, vida y aviso se pueden identificar. La toma no prueba el ciclo locomotor completo |
| 19 Derrota | El blasón era distinto y el título compartía el color de victoria. El título usa una señal cromática propia |
| 20 Victoria | El blasón, las estrellas y el avance de nivel identifican el resultado. Las cifras corresponden al escenario de prueba |

[Visor de comparaciones y galería](../../playtest/studio_v4_comparison/VISOR_COMPARATIVO_STUDIO_V4.html)

## Inspección de arte y ajuste móvil

- Se compararon los recursos entre `df1931f` y `fdf0f21`. Los 47 PNG nuevos se decodificaron individualmente y tienen hashes distintos. Se verificaron dos arenas, el fondo del Hub, seis emblemas, los recursos de tablero, tienda y resultados y 29 tiras RGBA. La revisión conserva un CSV con dimensiones, alfa, formato importado y hash por archivo.
- Las rutas directas de las 12 texturas de entorno e interfaz se rastrearon desde sus puntos de carga. Las seis insignias se resuelven por clase. Las tiras se resuelven por ID de héroe y por variante de enemigo o jefe. Las 20 capturas cubren ejemplos de esas rutas y la inspección individual cubre los archivos.
- Las 29 tiras contienen ocho celdas distintas. Doce celdas en cinco tiras tienen algún píxel con alfa mayor que 16/255 en el borde. Es una alerta para revisar silueta y filtrado. El sintetizador de la base deriva las celdas mediante respiración, inclinación y desplazamiento de un retrato. Esa técnica no acredita poses articuladas de marcha ni animación dibujada independientemente en cada cuadro.
- Los tres fondos 1.080 × 1.920 tienen importación Android ASTC 6×6. Las tiras, insignias y los demás recursos nuevos usan ASTC 4×4. El cálculo teórico, sin mipmaps, es de 900 KiB por fondo, 128 KiB por tira y 36 KiB por insignia. No mide residencia, sobrepintado ni ancho de banda de GPU real.
- La versión candidata conserva la malla de bisel de cada botón y el presupuesto de arte de la base. Los nuevos indicadores suman dos imágenes a cada lista y reaccionan al desplazamiento. Para certificar rendimiento móvil quedan pendientes mediciones de GPU, consumo, temperatura y sesión prolongada en teléfonos físicos.

## Catálogo

Los [50.479 casos del CSV](21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md) tienen identificadores únicos y campos completos. Las combinaciones de una plantilla no cuentan como refinamientos independientes. Se conserva el CSV para que se pueda comprobar su contenido.

## Comprobación del visor

Se regeneraron las 20 vistas a 1.080 × 1.920 con Direct3D 11. Las cuatro correcciones visuales tienen comparador con la captura V4 original. En el visor, los controles deslizantes ajustan el recorte y cada imagen de la galería es un botón que funciona con teclado. Se comprobó que las 20 vistas se renderizan y que las rutas de las imágenes existen.

## Android v42

El APK y el AAB se compilaron con Unity 6000.3.29f1. Ambos identifican la aplicación como `com.novvin.capybattle`, con `versionCode 42`, `versionName 2.0.0-beta.19` y `targetSdk 36`. El APK contiene ARM64 y x86_64. El AAB contiene ARM64.

| Archivo | Bytes | SHA-256 |
| --- | ---: | --- |
| CapyBattle-StudioV4-2.0.0-beta.19-v42.apk | 108.845.643 | `c12335d53284dc3a4f39e6863ab6dbaa035608a3e503d09f766e2edc2a18e5e0` |
| CapyBattle-StudioV4-Play-2.0.0-beta.19-v42.aab | 88.956.627 | `a8c90523fea333a8a70ce77e62b1f04d21fbff8c3db0c3c17e0e334436e132c2` |

El APK pasó `apksigner verify` y `zipalign -c -P 16`. Se instaló como actualización en el emulador Android 15 y conservó el acceso al nivel 1-02. Se abrió Equipo, se recorrió el mapa, se seleccionó un arquero en combate y se completaron las tres oleadas de 1-01. La selección deja visible el aviso por encima de la ficha. El registro de la sesión carece de errores Unity o AndroidRuntime.

El AAB pasó `jarsigner -verify` y `bundletool validate`. Su certificado coincide con la clave de carga del AAB v40 archivado. El manifiesto declara API 36, AndroidX Fragment está en 1.6.2 y los siete ELF ARM64 y la configuración del bundle están alineados a 16 KiB.

Quedaron pendientes de confirmar la disponibilidad del código 42 en Play Console, la prueba de instalación en ARM64 físico, la validación de compras con License Testers y el rendimiento sostenido en móviles. El código 42 sigue al mayor código que se pudo verificar en los archivos locales, v41.

En las tomas de Ruinas y Trono de Amatista, el destino se reconoce por el contorno discontinuo. El arte del soporte del cristal y la continuidad visual de la ruta requieren una revisión adicional. Las tiras de marcha de los cinco enemigos incorporados conservan movimiento procedural. Sus poses articuladas siguen pendientes.

La auditoría de memoria, tiempos de presentación, tamaños y shaders figura en el [informe de rendimiento](23_AUDITORIA_DE_RENDIMIENTO_Y_CALIDAD_TECNICA_V4.md).

## Pruebas del candidato

| Suite | Aprobadas |
| --- | ---: |
| Backend con verificadores locales de Google Play e Integrity | 5/5 |
| Unity EditMode con servidor local y catálogo del commit | 43/43 |
| Unity PlayMode | 119/119 |
| Total | 167/167 |

Las pruebas de PlayMode incluyen la separación geométrica del aviso y la ficha del defensor. Los archivos `backend.log`, `editmode-candidate.xml` y `playmode-final.xml` y el ZIP con las veinte capturas de la revisión se guardaron en `D:/CapyBattle_Studio/builds/studio_v4_verification`.
