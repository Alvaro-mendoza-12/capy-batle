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

Los [50.603 registros del CSV](21_REGISTRO_REFINAMIENTOS_VISUALES_V4.md) (`1,349` atómicos directos + `49,254` matriz estado/viewport/bioma/calidad en 16 categorías) tienen identificadores únicos y campos completos. Las combinaciones de una plantilla no cuentan como refinamientos independientes; ambas cifras se desglosan explícitamente.

## Comprobación del visor

Se regeneraron las 20 vistas a 1.080 × 1.920 con Direct3D 11. Las cuatro correcciones visuales tienen comparador con la captura V4 original. En el visor, los controles deslizantes ajustan el recorte y cada imagen de la galería es un botón que funciona con teclado. Se comprobó que las 20 vistas se renderizan y que las rutas de las imágenes existen.

## Android v42

El APK y el AAB se compilaron con Unity 6000.3.29f1. Ambos identifican la aplicación como `com.novvin.capybattle`, con `versionCode 42`, `versionName 2.0.0-beta.19` y `targetSdk 36`. El APK contiene ARM64 y x86_64. El AAB contiene ARM64.

| Archivo | Bytes | SHA-256 |
| --- | ---: | --- |
| [`CapyBattle-StudioV4-Playtest-2.0.0-beta.19-v42.apk`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/CapyBattle-StudioV4-Playtest-2.0.0-beta.19-v42.apk) (y copia `CapyBattle-Playtest-2.0.0-beta.19-v42.apk`) | 108.981.287 | `dfec83d87d92011fd9067dbca7212fc7e20f7845fdba430958fa5831c20bace9` |
| [`00_CapyBattle-PlayStore-2.0.0-beta.19-v42.aab`](file:///D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/00_CapyBattle-PlayStore-2.0.0-beta.19-v42.aab) | 89.087.080 | `fea6ded5daa02862f0724a48dba8bd45cf85373c4a6114154571c054948ffb1a` |

En la compilación y entrega final, el código 42 quedó confirmado disponible frente a Google Play Console (último bundle subido: v37 / `2.0.0-beta.14`). Además de la sesión previa en Android 15 (`emulator-5574`), el APK definitivo (`108,981,287` bytes, `apksigner verify` `RC=0` esquema v2, `aapt2`: `Min API 25`, `targetSdkVersion 36`, `arm64-v8a` + `x86_64`) se instaló y ejecutó en vivo sobre **Android OS 16 (API 36, `NovvinPlay182Api36`, `1080×2340`, `x86_64`)** recorriendo Portal de Acceso → Defensor Inicial → Lobby Santuario limpio → Mapa Campaña (`Aguas de Junco` `1-01`), manteniéndose vivo en `PID 5001` con `TOTAL PSS: 165,823 KiB`, `0` cierres y `0` errores Unity/`AndroidRuntime` en `logcat` (capturas en `playtest/android_runtime_v4/`). El AAB final (`89,087,080` bytes, solo `arm64-v8a`) pasó `jarsigner -verify` (`jar verified.`) y contiene `androidx.fragment 1.6.2` en `dependencies.pb`.

En hardware ARM64 físico quedan pendientes la instalación directa, las mediciones de temperatura/batería en sesión prolongada y las compras reales con License Testers en Play Console.

En las tomas de Ruinas y Trono de Amatista, el destino se reconoce por el contorno discontinuo. El arte del soporte del cristal y la continuidad visual de la ruta requieren una revisión adicional. Las tiras de marcha de los cinco enemigos incorporados conservan movimiento procedural. Sus poses articuladas siguen pendientes.

La auditoría de memoria, tiempos de presentación, tamaños y shaders figura en el [informe de rendimiento](23_AUDITORIA_DE_RENDIMIENTO_Y_CALIDAD_TECNICA_V4.md).

## Pruebas del candidato y entrega final

| Suite | Aprobadas |
| --- | ---: |
| Backend NOVVIN Node.js (`production-e2e-and-security.test.js`) | 5/5 |
| Unity EditMode con servidor HTTP efímero NOVVIN en vivo y catálogo `50.603` | 43/43 |
| Unity PlayMode GPU (`1080×1920`, `20/20` capturas + shaders `Capy/UiSheen` y `Capy/SpriteFX`) | 121/121 |
| **Total final (`0` fallos, `0` omitidas)** | **169/169** |

Las pruebas de PlayMode incluyen la separación geométrica del aviso y la ficha del defensor. Los archivos `backend.log`, `editmode-candidate.xml` y `playmode-final.xml` y el ZIP con las veinte capturas de la revisión se guardaron en `D:/CapyBattle_Studio/builds/studio_v4_verification`.
