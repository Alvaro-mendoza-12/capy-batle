# Capy Battle · revisión de la candidata 43

## Procedencia

La referencia de entrada fue `f40b534932fcef5744223baf4b4657895ba13642` en `main` del repositorio oficial. El editor del proyecto es Unity 6000.3.29f1. La escena de arranque es `ThermalGrove`. El juego construye sus pantallas en C# sobre un Canvas y conserva el perfil local entre partidas. [Repositorio de Capy Battle](https://github.com/Alvaro-mendoza-12/capy-batle)

| Extremo remoto inspeccionado | Commit de entrada | Relación con la base |
| --- | --- | --- |
| main | f40b534 | Base verificada |
| feature/live-gifts | f40b534 | Mismo árbol al comenzar |
| capy-perfil-guia-tablero | 70b06a1 | Ancestro |
| capy-r2-perfil-y-modos | ae59c43 | Ancestro |
| studio/beta-transformation | 7065f43 | Ancestro |
| studio/commercial-transformation | 7a0237c | Ancestro |
| studio/cycle-6-gameplay-economy | 367dd5f | Ancestro |

Había trabajo local sobre las runas, la selección de defensores, las sinergias y la respuesta de las fusiones. Se conservó una copia previa de esa diferencia y se separó del trabajo posterior. La comparación visual de partida usa capturas nuevas del árbol de `f40b534`. La beta instalada desde Google Play en el Moto G04 era la 37 y tenía su propio guardado.

## Decisiones de diseño

| Referente observado | Aplicación en Capy Battle |
| --- | --- |
| La ruta de trofeos deja consultar premios y umbrales antes de jugar. [Supercell](https://support.supercell.com/clash-royale/en/articles/trophy-road-5.html) | Cada ficha de nivel muestra la acción opcional, el premio disponible y si ya se cobró. Un jugador puede volver a un nivel para completar el objetivo. |
| El selector de modos de Clash Royale reúne juegos con reglas y condiciones de victoria distintas. [Actualización de Merge Tactics](https://supercell.com/en/games/clashroyale/blog/release-notes/june-update-2025/) | En Acequias el jugador gira tramos para conectar una entrada de agua con la salida con un número limitado de giros. En Cruce dirige a la mascota con el dedo y trata de conservar sus vidas. |
| En las capturas oficiales de Plants vs. Zombies 2 se distinguen las piezas, los enemigos y el espacio de colocación aun cuando cambia el mundo. [Galería de EA](https://www.ea.com/games/plants-vs-zombies/plants-vs-zombies-2) | El mapa y la arena comparten el ciclo de cinco biomas. El aviso de rotura del escudo y el movimiento previo al rugido permiten leer qué está haciendo el jefe. |
| La demostración de plataformas de Godot mantiene independientes el desplazamiento, el salto y otras acciones simultáneas. [Proyecto de referencia](https://github.com/godotengine/godot-demo-projects/tree/master/2d/platformer) | En Saltos de Junco se prueban el toque breve, el cambio de dirección durante la pulsación y el salto simultáneo. |

Las notas de Bloons TD 6 muestran cómo variar el mapa de un jefe cambia dónde conviene invertir y colocar defensores. En Capy Battle se ensayó esa decisión con el glaciar de dos rutas y con la última oleada de escoltas. El vídeo de la actualización 24 de Rush Royale presenta por separado talentos, aspectos y ajustes cooperativos. Esa distinción guio la separación entre el comparador de combate y la vista previa cosmética de nuestra Boutique. [Notas de Ninja Kiwi](https://store.steampowered.com/news/posts/?appids=960090&enddate=1634162592&feed=steam_community_announcements) · [Presentación de Rush Royale](https://www.youtube.com/watch?v=RgBh7w7W4Yg)

## Recorrido del jugador

**Equipo.** Entrenamiento y evolución ocupan la pantalla completa. La ficha usa el retrato animado de la forma seleccionada, cuatro indicadores, el coste y una acción principal. Los materiales insuficientes indican la cantidad que falta. El botón contiguo abre la actividad que corresponde al primer requisito pendiente. El jugador puede examinar la próxima forma antes de gastar. [Prototipo del taller y del resultado](27_prototipo_entrenamiento_y_resultado.html)

**Campaña.** El resultado conserva las estrellas de esa partida y la ruta conserva la mejor marca histórica. Los fragmentos por primera victoria aparecen en el total ganado. Para cobrar el objetivo de la Hidra hay que bloquear realmente un ciclo de regeneración. Para el Soberano hacen falta tanto la rotura del escudo como la interrupción del rugido. La condición de cobro viaja en el guardado para que un reintento o la fusión de dos perfiles conserven el premio obtenido.

**Jefes.** Cuatro habilidades tienen preparación y recuperación, además de la marcha. Se revisaron el apoyo de los pies, los bordes de las siluetas y el encuadre a ambos lados de cada celda. El movimiento reducido conserva una pose legible durante el aviso. [Comparación y fotogramas](../../playtest/creature_motion/README.md)

**Controles.** Los mandos comparten altura y espacio para los pulgares en las actividades del huerto. Cruce admite un desplazamiento continuo por carriles. Las fichas del Taller frutal permiten iniciar una cadena desde el propio tablero. [Prototipo táctil](prototipo_mandos_del_huerto.html)

**Recargas.** El cliente espera la respuesta autoritativa antes de conceder el contenido. La restauración, los reintentos y la compatibilidad con pedidos anteriores se prueban por separado. Las ocho referencias de Google Play devolvieron estado activo y la opción de compra disponible en Perú. Esa consulta acredita el catálogo. Un pago desde la versión distribuida tiene un recorrido adicional por el cliente de Play. [Contrato y comprobación del servidor](../../backend/novvin-capy-service/PURCHASE_FULFILLMENT.md)

## Criterio de comprobación móvil

La medición usa las marcas de presentación de la superficie Unity, el intervalo mediano y el percentil 95. La memoria procede de `dumpsys meminfo`. La temperatura registrada corresponde a la batería. Las pruebas con USB aportan muestras de comportamiento mientras el teléfono está conectado. La biblioteca de Android documenta por qué importa la regularidad entre cuadros y cómo comprobar la alineación de las bibliotecas nativas para páginas de 16 KiB. [Frame Pacing](https://developer.android.com/games/sdk/frame-pacing), [páginas de 16 KiB](https://developer.android.com/guide/practices/page-sizes)


## Jugabilidad y controles

La primera defensa dura una media simulada de 33,9 segundos con el arquero inicial. En las tres semillas de la guía, el jugador invocó, fusionó y apuntó el Pulso antes de pasar a 1-02 con el cristal intacto. En 1-08 los cuatro defensores estáticos perdieron las tres partidas. Una estrategia que usa los recursos y el Pulso ganó las tres. En 2-04, poner a todos en la orilla izquierda produjo tres derrotas. La quinta y última oleada añade tres escoltas al jefe e introduce la presión después de enseñar las dos rutas. Las 60 partidas recorren seis niveles. La muestra sirve para reproducir diferencias entre estrategias. La retención y la tasa de victoria de jugadores reales requieren datos de la beta. [Partidas, semillas y políticas de juego](../../playtest/campaign_balance/README.md)

**Requisitos funcionales comprobables**

| Acción del jugador | Resultado que debe observar |
| --- | --- |
| Subir un nivel o consultar una evolución | El taller muestra las estadísticas antes y después, materiales, forma y acción disponible. Si falta un material, abre el lugar donde se consigue. |
| Repetir un nivel | El resultado muestra las estrellas de ese intento. Se mantiene la mejor marca de la ruta y cada objetivo táctico paga una sola vez. |
| Pasear entre carriles, saltar o enlazar recetas | Saltos admite mantener dirección y saltar al mismo tiempo. Cruce sigue el dedo mientras se desplaza. El Taller acepta enlaces sucesivos dentro de un mismo gesto. |
| Interrumpir la tómbola | Al abrir de nuevo se recupera la tirada reservada, con el mismo premio y un solo descuento. |
| Examinar o comprar un cosmético | La vista previa ocupa la pantalla y distingue la acción de compra. Una operación confirmada muestra el objeto, saldo y destino del guardado. La X devuelve el control al juego. |
| Intentar una recarga | El cliente enlaza al usuario de NOVVIN, solicita el SKU a Play y espera la validación del servidor. Dos entregas simultáneas del mismo recibo tienen un solo efecto económico. |

El Huerto reúne once actividades. El calendario de Acequias genera un tablero diario con una solución y un presupuesto de giros. Los modos móviles tienen un resultado con la condición de victoria o derrota, los premios y cómo continuar. [Pruebas del Huerto](auditoria_huerto_y_mandos.md)

**Legibilidad en combate.** El cráter de Basalto usa el lienzo de 1080 por 1920 del ilustrador. Unity lo reducía al exportar mediante la lista de fondos del importador. Ahora el portal aparece con su primer fotograma ya encuadrado y el tramo entre el cristal y el portal se integra con el suelo. Los invasores, los jefes y sus barras se dibujan en orden estable aunque compartan posición. [Horda antes y después](../../playtest/creature_motion/escoltas-antes-despues.jpg)

**Rendimiento.** El refugio actualiza sus saldos dos veces por segundo y evita reconstruir el texto de combate y animar el cristal mientras está fuera de pantalla. La vista previa de un aspecto y la celebración de compra respetan el ajuste de movimiento reducido. Comprobamos por separado el ritmo de presentación, la memoria y la carga de entrada. [Optimización de la interfaz de Unity](https://unity.com/how-to/unity-ui-optimization-tips)

## Revisión con Antigravity

Consultamos a Gemini 4 Neon (XHigh) de Antigravity sobre el orden de dibujo, los resultados del glaciar y la entrada de dos dedos. Coincidimos en dar prioridad al aviso del jefe y en que tres semillas por estrategia no permiten predecir una tasa de victorias comercial. Neon sugirió comprobar la suspensión del gesto. Al leer la condición real verificamos que ya cancelaba al pausar y añadimos una regresión que cubre el dedo anterior y el nuevo al regresar. La comprobación del orden de dibujo utiliza un píxel compartido por dos jefes, una escolta, una barra y el aviso. [Pruebas de controles](../../unity_project/Assets/_Project/Tests/PlayMode/OrchardTouchPlaytest.cs) · [Comparación de las criaturas](../../playtest/creature_motion/README.md)

## Evidencia visual

Las veinte vistas comparan capturas de cámara de Unity del mismo flujo en las dos revisiones. Los escenarios de captura preparan perfiles y estados para que se puedan inspeccionar el equipo, los premios y los jefes. Los resultados simulados de partidas completas se publican por separado en la matriz de campaña.

| Vistas | Lámina |
| --- | --- |
| Refugio, Defensa, Desafíos y Equipo | [Comparación 1](../../playtest/release_v43/pantallas-1.jpg) |
| Colección, Entrenamiento, Santuario y Perfil | [Comparación 2](../../playtest/release_v43/pantallas-2.jpg) |
| Mercado, Boutique, vista previa y confirmación de compra | [Comparación 3](../../playtest/release_v43/pantallas-3.jpg) |
| Eventos, Ajustes, combate y Ruinas | [Comparación 4](../../playtest/release_v43/pantallas-4.jpg) |
| Ciudadela, aviso de jefe, derrota y victoria | [Comparación 5](../../playtest/release_v43/pantallas-5.jpg) |

## Revisión de las veinte pantallas

| Pantalla | Observación en la candidata |
| --- | --- |
| Refugio | Los saldos ocupan el borde superior y el nivel jugable está en el botón inferior. El cofre y la cabaña tienen entradas separadas. |
| Modos de defensa | Campaña, cartas, dos torres y asedio muestran una miniatura y un botón Jugar en la misma columna. El mapa sigue accesible bajo la lista. |
| Desafíos | Cada tarjeta identifica su regla. El texto identifica al rival de Liga como IA y el cooperativo se juega en el mismo dispositivo. El emparejamiento entre teléfonos queda fuera de esta versión. |
| Equipo | Las seis plazas de formación quedan por encima de las tarjetas. En el perfil avanzado de la prueba se ven ocupadas las seis. |
| Colección | La selección mantiene a la vista el retrato, los fragmentos y la etapa de evolución mientras se recorre el álbum. |
| Entrenamiento | El búho muestra el daño por golpe y la vida antes y después de entrenarlo. El coste y la acción principal tienen espacio propio. |
| Santuario | El coste de las tiradas y la compra de fragmentos por oro se distinguen de la entrada a recargas. |
| Perfil | La cabecera del guardián, los accesos a sus mascotas y la vinculación de cuenta tienen acciones separadas. La foto personal sigue pendiente de una comprobación con una cuenta real en Android. |
| Mercado | Bienvenida y pase llevan a sus fichas. El acceso a recargas queda visible junto a los canjes. |
| Boutique | Cada tarjeta muestra el aspecto y el precio. La compra requiere entrar primero al artículo. |
| Vista previa de aspecto | La imagen de la prenda ganó espacio al pasar de ventana a página completa. La X y el precio quedan visibles a la vez. |
| Celebración de compra | Se ve qué artículo se adquirió, dónde se guardó y cómo verlo equipado. El botón para seguir comprando queda separado. |
| Temporada de cosecha | Los objetivos con progreso y los eventos jugables muestran acciones distintas. Las pestañas separan temporada, biomas y liga. |
| Ajustes | El panel de pantalla reúne cadencia, detalle de efectos, vibración y reducción de movimiento. El valor se muestra dentro del control. |
| Defensa y alcance | La tarjeta del defensor seleccionado convive con el tablero. Se distinguen el alcance, el coste de curar y el control del escuadrón. |
| Ruinas | El reloj y el objetivo aparecen sobre la arena. El portal muestra una sola celda de animación desde el primer cuadro. |
| Ciudadela astral | Los pedestales y el destino de los enemigos se distinguen sobre el suelo oscuro. El cristal muestra el máximo de vida efectivo. |
| Aviso del jefe | El aviso mantiene su orden de dibujo cuando coinciden jefes, escoltas y barras de vida. La prueba además verificó la oclusión en la GPU. |
| Derrota | El resultado ocupa la pantalla y distingue reintentar, mejorar el equipo y volver al refugio. |
| Victoria | La ficha enseña las estrellas del intento, los recursos recibidos y el siguiente nivel. El mejor resultado histórico queda en el mapa. |

Las láminas comparan los mismos estados preparados en Unity. Se repitió el ensayo de veinte pantallas y se verificó que la primera lámina mostrara 3600 de oro, 850 gemas y el nivel 3-08 en ambas versiones. Este ajuste se hizo en el ensayo de captura después de compilar el jugador. Los datos de un jugador nuevo y los de la colección avanzada se ejercitan por separado. [Capturas antes y después](../../playtest/release_v43/pantallas-1.jpg) · [Prototipo de entrenamiento y resultado](27_prototipo_entrenamiento_y_resultado.html)

## Medición inicial en un teléfono físico

El Moto G04 tenía instalada la beta 37 desde Google Play, con Android 14 y pantalla de 720 por 1612. El inicio frío de la actividad tardó 1243 ms según Android. En el refugio, la memoria PSS fue de 215 002 KiB. Se obtuvieron 126 intervalos de presentación en una muestra de 2,33 segundos, con mediana de 16,68 ms y percentil 95 de 33,32 ms. Son medidas de la beta 37 y de ese menú. La estimación sobre autonomía y estabilidad sostenida de la candidata exige sesiones más largas en hardware comparable.

## Versión de Android y comprobaciones

Se generó la beta `2.0.0-beta.20`, código 43, para `com.novvin.capybattle`. Unity ejecutó en la candidata 152 pruebas en PlayMode con salida gráfica y 52 en EditMode. Los 204 casos pasaron, sin omisiones. El proyecto principal, la copia de pruebas y la copia de compilación coincidieron en el código C# y Java, las escenas, los shaders, el manifiesto de dependencias y los ajustes de importación del cráter incluidos en la comprobación. [Índice de pruebas de Unity](../../playtest/release_v43/pruebas-unity.csv)

| Archivo | Tamaño en bytes | SHA-256 |
| --- | ---: | --- |
| `CapyBattle-Play-2.0.0-beta.20-v43.aab` | 90 415 583 | `539599da6bbfd0791280e06a7d08127a686830c8600172562cdc98081e20ffc5` |
| `CapyBattle-Playtest-2.0.0-beta.20-v43.apk` | 110 361 657 | `2b36e63012be8b7867e02a024cfab1c457e30ac70aeeb0111798e3323dec8067` |

Las copias verificadas están en `D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/`. El AAB tiene la clave de carga verificada contra la versión 40, pasó `bundletool validate` y contiene siete bibliotecas ARM64 con alineación de 16 KiB. El APK de pruebas lleva ARM64 y x86_64. Se comprobaron la firma del APK, la alineación del ZIP y la identidad del paquete. El SDK mínimo es 25 y el objetivo es 36. La revisión publicada de Google Play tiene un ciclo de aprobación independiente. [Informe de los paquetes](../../playtest/release_v43/paquetes-android.txt)

En el emulador de Android 16 comprobamos que la actualización conserva el invitado y sus avances. El jugador entró al Huerto desde el refugio, deslizó la lista, conectó Acequias en 18 giros y recibió una semilla. Con el APK definitivo repitió la victoria y el juego reconoció el premio anterior. En el Taller se observaron el gesto continuo sobre cuatro frutas, el marcador y la derrota por tiempo. La prueba definitiva del emulador usó el APK cuyo SHA-256 figura arriba. [Recorrido y capturas de Android](../../playtest/release_v43/recorrido-android-x86.md) · [Captura del cráter en Unity](../../playtest/release_v43/crater-de-basalto.jpg)

## Cuenta y recargas

El consentimiento de NOVVIN está desplegado. Desde Lima y Los Ángeles se verificó la página pública. Una sesión limpia de Chrome mostró el acceso oficial. Una cuenta sintética completó la vinculación PKCE contra PostgreSQL aislado. La validación del servidor cubrió ocho pruebas en PostgreSQL y ocho en SQLite. Google Play devolvió los ocho productos del catálogo activos en Perú. Hay seis recargas entre 60 y 5500 gemas, un paquete de bienvenida y un pase sin anuncios. La primera compra de cada tamaño duplica las gemas y una misma orden se abona una sola vez. Quedan por observar la vuelta al juego desde una cuenta personal en Android y la entrega de una compra de licencia en la pista de Play. [Vinculación](../../backend/novvin-capy-service/NOVVIN_SSO_WEB.md) · [Catálogo y entrega de compras](../../backend/novvin-capy-service/PURCHASE_FULFILLMENT.md)

## Historial de la entrega

| Commit | Cambio principal |
| --- | --- |
| `24b0304` | Runas y respuesta táctica de combate |
| `7c27461` · `a7f4bb9` | Animación por fotogramas y visibilidad de criaturas, jefes y avisos |
| `5ae9fbf` · `f31babc` · `21d9fb5` | Compras vinculadas a la cuenta, transporte de reserva y consentimiento NOVVIN |
| `8bb4027` | Gestos del Huerto, Acequias y recuperación de tiradas |
| `07d6be1` | Dificultad de rutas y premios por objetivos |
| `dca8f23` | Taller de evolución, Boutique, resultados y arte del cráter |
| `c71f58d` | Instalación de pruebas independiente y cobertura de toques al pausar |

El trabajo se publicó en `main` del repositorio oficial. El informe inicial de procedencia identifica los extremos que ya formaban parte de su historia. [Historial de cambios](https://github.com/Alvaro-mendoza-12/capy-batle/commits/main)

## Prueba de la candidata en el Moto G04

Android 14 ejecutó la candidata ARM64 en el Moto G04 de 720 × 1612 píxeles. Se instaló con el identificador independiente `com.novvin.capybattle.qa`. Android confirmó que la versión 37 de Google Play seguía instalada y que la versión de pruebas era la 43. El SHA-256 del APK leído en el teléfono coincidió con el archivo local, `ab82743c604bda2e8d2fced540caae05915210b73883c540979b681b5c350998`. El inicio en frío de la actividad tardó 1297 ms y se comprobó que Android resuelve el enlace de retorno hacia la actividad de Unity.

Las cinco muestras incluyen 7674 intervalos de presentación en 141,47 segundos. Registramos el estado visible antes y después de cada muestra. Las dos primeras corresponden a combates sostenidos. Las otras incluyen cambios de nivel o de pantalla. [Medidas del teléfono](../../playtest/release_v43/moto-g04-medidas.json) · [Intervalos individuales](../../playtest/release_v43/moto-g04-fotogramas.csv)

| Pantallas observadas | Duración | FPS presentados | Percentil 95 | Intervalos sobre 50 ms |
| --- | ---: | ---: | ---: | ---: |
| Defensa 1-02, oleadas 1 y 2 | 15,38 s | 59,95 | 16,95 ms | 0 |
| Defensa 1-03, oleadas 1 a 3 | 50,30 s | 59,42 | 16,94 ms | 2 |
| Últimas oleadas de 1-04 y comienzo de 1-05 | 30,46 s | 58,11 | 17,09 ms | 1 |
| De la pausa al refugio | 25,29 s | 48,94 | 33,55 ms | 8 |
| Del vestidor a los canjes del Mercado | 20,04 s | 37,67 | 33,59 ms | 0 |

La memoria PSS al final de cada muestra estuvo entre 251 y 265 MiB. La batería marcó entre 35,6 y 36,2 °C y Android reportó estado térmico 0. El teléfono estaba conectado por USB. Esta sesión permite comparar combate y navegación en este modelo. La autonomía y el rendimiento de sesiones largas requieren mediciones independientes. El vestidor y los canjes son las pantallas que más se alejaron de 60 FPS en este recorrido.

Durante la prueba vimos invasores entre los dos extremos del camino, arqueros en varias posiciones, cambios en la salud del cristal y el resultado de cerrar una defensa desde la pausa. La pantalla final presentó el nivel, las oleadas jugadas, los enemigos derrotados y el oro conservado. El registro del paquete de pruebas tenía cero cierres inesperados y cero bloqueos de Android en el intervalo inspeccionado. [Combate en el teléfono](../../playtest/release_v43/moto-g04-combate.jpg) · [Pausa](../../playtest/release_v43/moto-g04-pausa.jpg) · [Resultado](../../playtest/release_v43/moto-g04-resultado.jpg)
