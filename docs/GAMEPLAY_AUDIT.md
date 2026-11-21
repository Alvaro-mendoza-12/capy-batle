# Auditoría de jugabilidad de Capy Merge Defense

Base revisada: rama compartida posterior a 1.5.0. ThermalGrove es la escena habilitada. PortraitMatch instancia en ejecución el tablero, las fichas y los menús. El Arquero y las unidades usan RawImage y atlas, con control del combate en UnitCombatController. La búsqueda de escenas, prefabs, Animator Controller y clips del proyecto no encontró un controlador o clip que gobierne al Arquero.

| Sistema | Estado inicial | Problema y causa | Cambio previsto | Aceptación |
|---|---|---|---|---|
| Arquero | Parcial | Preparación, recuperación y proyectil usan relojes distintos. El daño se aplica al soltar la cuerda. La pose de soltar podía interrumpirse por actualización de la vista y alternaba dos atlas durante cada ciclo. | Usar el mismo reloj de combate y probar los cuatro estados, anclar los cels y aplicar el daño al final del vuelo. | El disparo conserva sprite visible, sale después de tensar, impacta tras el vuelo y se congela al pausar. Un enemigo reutilizado por el pool no hereda flechas. |
| Cabaña | Parcial | Tiene Memoria, Huerto, movimientos y cofre. No tiene acceso directo a fichas. La máscara de las pantallas compartidas permite confusión sobre dónde volver. | Añadir jardín, acceso a fichas y salida al contexto desde el que se abrió el panel. | Abrir desde la cabaña, entrenar, evolucionar, cerrar y volver a la cabaña. |
| Campaña | Parcial | Existe un mapa de 8 niveles por región, pero compite con Jugar y está al fondo de Modos. Las variantes cambian principalmente la vida y las oleadas. | Un acceso al mapa desde Inicio y ficha de etapa con dificultad, recompensa y enemigos. Diversificar cantidad, composición, ritmo y maná. | Se ve el nivel actual sin navegar. La etapa 1 introduce amenazas por orden, la etapa 8 culmina en un jefe. Entrar a un nivel bloqueado no alcanza combate. |
| Rescate de luciérnagas | Parcial | «Wild Luciana» corresponde probablemente a Rescate de luciérnagas. Los blancos se dibujan con el destello de una baja, que tiene fotogramas casi transparentes. La acción existe, pero el objetivo no permanece legible. | Señalar blanco activo con color, icono y ayuda inicial; fragmentar dificultad; verificar una victoria y una derrota. | El blanco es inequívoco durante toda la ventana, la ronda es superable y el premio se acredita una vez. |
| Recargas | Parcial | Dos filas destacadas permanentemente usaban el mismo color que un botón seleccionado. | Botones neutros y estado único al seleccionar detalle. | Ninguna selección al entrar o volver. Un solo botón activo visualmente tras tocar. El saldo no cambia. |
| Entrenamiento y evolución | Parcial | Hay atributos funcionales, fragmentos, maestría y costos. Los requisitos están dispersos y el cambio se compra con un toque. | Confirmación y antes/después en la ficha. Reutilizar las mismas fórmulas de combate. | Costos y aumentos coinciden. Saldo insuficiente y doble toque no duplican compra. |
| Skins e inventario | Parcial | Liga guarda aspectos de Capi. Las recargas de prueba no pueden financiar un vestidor por unidad. | Añadir indumentaria animada al Arquero, compra local con gemas, equipamiento y listado. | La skin obtenida aparece en combate; volver a comprar no descuenta gemas y equipamiento persiste. |
| Huerto y premios | Parcial | La Tómbola tiene seis sectores y depende del momento exacto. No hay historial ni recompensa diaria propia. | Registrar tiradas, ampliar premios y distinguir giro diario de semillas. | El sector, premio y movimiento de inventario coinciden. Reiniciar no repone el giro. |
| Modos de defensa | Implementados | Campaña, Horda, Dos torres, Oleada, Contrarreloj, Asalto, cooperativo local, Asedio y Duelo IA ya existen. Falta ofrecer variaciones de dificultad fuera de campaña. | Mantener los modos y añadir desafío diario con regla rotatoria. | El reto aplica la regla, ofrece objetivo, expira y concede el premio una sola vez. |
| Publicación | Pendiente | Guardado local y catálogo de pruebas. | Mantener puertas cerradas a compras reales. Probar los flujos sin credenciales externas. | APK de prueba instalable, sin transacciones monetarias ni publicación. |

## Referencias

- Rush Royale documenta talentos vinculados al mazo y reglas diferentes entre PvP, cooperativo y solo. Sirve para separar progresión persistente y reglas de cada modo. [MY.GAMES](https://rushroyale.my.games/en/news/22/welcome-to-update-210)
- Random Dice diferencia Solo, cooperativo, combate y desafíos con condiciones propias. El desafío de Capy establece su regla antes de entrar. [111 PERCENT](https://apps.apple.com/us/app/random-dice-defense/id1462877149)
- North Tower combina fusión y recursos pasivos. En Capy los recursos pasivos tienen un tope y el jardín ofrece acciones directas. [Epoch-Games](https://play.google.com/store/apps/details?id=com.strategy.north.tower)
- Hero Defense permite reposicionar héroes y desarrollarlos con armas y habilidades. El mapa y las fichas de Capy muestran de antemano los cambios de táctica. [Happy Tuesday](https://happy-tuesday.com/Presskit/sheet.php?p=hero_defense)
- Plants vs. Zombies cambia el tablero de una región a otra y separa minijuegos, supervivencia y jardín. [EA, manual](https://akamai.cdn.ea.com/eadownloads/u/f/manuals/GAME-PVZ/en_US_readme.html)
- La demo de Godot presenta cuadros y duraciones explícitas, mientras Unity documenta la animación 2D frame-by-frame. [Demo en GitHub](https://github.com/godotengine/godot-demo-projects/blob/master/2d/dodge_the_creeps/player.tscn) · [Manual 2D de Unity](https://docs.unity3d.com/6000.1/Documentation/Manual/2d-game-creation-wokflow.html)

## Cambios en 1.6

| Estado | Funcionalidad y límite |
|---|---|
| Implementado | Arquero: cels de ataque y reposo anclados, preparación/recuperación y flecha con impacto diferido. La apariencia lunar usa ocho cels propios. Sonido al soltar la cuerda y destello al impactar o derrotar. |
| Implementado | Campaña: acceso desde Inicio, tramo inicial menos exigente y composición de amenazas que cambia por etapa. Conserva el progreso por estrellas, maestría y la curva segmentada de más de 300 etapas de 1.5.1. |
| Implementado | Luciérnagas: blanco persistente, recompensa por victoria y niveles de 8 a 16 capturas con ventana decreciente. |
| Implementado | Inventario de monedas, materiales, cofres y aspecto. Historial acotado a 16 movimientos. Cabaña y perfil abren el jardín con colección paginada y accesos a las fichas. Mascotas desbloqueadas reproducen sus cels y reaccionan al tocarlas. La cascada reproduce doce fotogramas. |
| Implementado | Confirmaciones de alimentación y evolución en la ficha, con costos y requisitos, y cambios que se aplican al combate. Mercado permite comprar y equipar el Arquero de la luna con saldo existente. |
| Implementado | Recargas de seis paquetes con selección exclusiva. Tómbola con giro diario gratuito y giro de habilidad con semilla, seis premios y registro de cada giro. Desafío del puente suma una defensa de cuatro oleadas con regla rotatoria y cofre diario. |
| Parcial | La mayoría de las mascotas reutilizan cels de su unidad en el jardín y algunas evoluciones usan los efectos y fallback existentes. Hay un nuevo aspecto animado por unidad en esta entrega. Inventario cubre los elementos utilizables actuales, sin un catálogo de accesorios. |
| Parcial | Los eventos y premios diarios funcionan con la hora UTC del dispositivo. Duelo sigue siendo contra IA y la visita de perfil usa un código de intercambio local. |
| Pendiente | Compras reales, anuncios y sincronización online requieren sus respectivos servicios configurados y validados. La duración de retención, el balance de toda la campaña y los objetivos de arranque, batería y memoria necesitan pruebas prolongadas en teléfonos. |

### Reglas de economía

La skin cuesta 180 gemas existentes. Desequiparla es gratis y los atributos son los mismos para ambos aspectos. El giro diario elige entre 35 oro, 6 frutas, 2 fragmentos del Arquero, un cofre, una esencia o 30 EXP, con probabilidad de 1/6 por sector. El giro con semilla premia el sector de la aguja. El inventario abre cada cofre una vez y concede 12 frutas, una semilla y dos fragmentos del Arquero. Los reinicios diarios locales se producen a las 00:00 UTC.

### Criterio para una publicación

Esta versión se entrega como candidata de prueba, con cambios funcionales y evidencia reproducible. La aceptación comercial sigue dependiendo de la validación de compras, sesiones largas en dispositivos de diferentes gamas, balance de la progresión, accesibilidad y seguimiento de errores.

### Pruebas ejecutadas

- Unity 6000.3.29f1 aprobó 12 pruebas EditMode y 54 PlayMode. Se cubrieron las victorias de campaña con cinco semillas, 50 derrotas y reinicios con reutilización del pool, el vuelo y la reutilización de enemigos del Arquero, la diferencia de atlas de la skin equipada, la exclusividad en Recargas y el ciclo de premios en Tómbola, Desafío del puente e Inventario.
- Cuarenta y ocho capturas renderizadas a 1080 × 1920 respaldan el estado de las vistas. Las pruebas pasan por las escenas y el código de juego. La prueba geométrica cubre las pantallas principales, incluida Recarga.
- Windows abrió Inicio, el mapa y una partida. El ejecutable inicial usando Direct3D 12 tuvo un fallo nativo al cerrarse en este equipo. El mismo ejecutable con Direct3D 11 cerró con normalidad. La configuración final de Windows fija Direct3D 11. [Configuración de DirectX en Unity](https://docs.unity3d.com/Manual/UsingDX11GL3Features.html)
- Evidencia local: resultados en `playtest/qa-1.6.0`, imágenes en `playtest/visual-1.6.0`.

### Coordinación

Se compararon los archivos modificados en el área de pruebas con su versión base y los del proyecto compartido antes de copiarlos. La integración conservó la progresión segmentada, Maestría, reliquias y audio del equipo. Las decisiones y pruebas quedan registradas en `COORDINACION_EQUIPO_AGY_CODEX.md`.

### Paquetes verificados

- `playtest/CapyMergeDefense-Windows-1.6.0.zip`. Ejecutable x64, contenido del ZIP verificado. El paquete final arrancó y cerró con Direct3D 11 sin parámetros de selección de API.
- `playtest/CapyMergeDefense-Android-1.6.0.apk`. Código 17, SDK mínimo 25, arquitecturas arm64-v8a y x86_64. Firma de prueba APK v2 verificada. Se instaló sobre la versión anterior en el emulador y se abrió el mapa desde el refugio. Evidencia en `playtest/visual-1.6.0/android-home.png` y `android-map.png`. Sigue pendiente probar ARM64 en teléfonos físicos.

## Huerto, combate y campaña en 1.7

| Sistema | Cambio aplicado | Aceptación |
|---|---|---|
| Arquero | El importador del Editor ya declaraba conservar la proporción. Veinte atlas de la copia compartida conservaban además un ajuste serializado de redimensionamiento, incluido el ataque de seis cuadros. Se actualizó esa configuración sin cambiar los GUID. | Tras importar, ataque mide 1536 × 256 y el motor cuenta seis cuadros. El Arquero permanece en su casilla durante el vuelo de su flecha. |
| Huerto | Inicio entra al jardín desde el que se ven las mascotas y se abren sus fichas. El Paseo de huellas tiene tres recorridos de 14 pasos como máximo. | La primera victoria UTC exige recoger tres frutas y volver a la salida. Otorga ocho frutas y una semilla. La repetición no duplica el premio. |
| Taller frutal | La primera receta muestra el ingrediente objetivo, ilumina cada siguiente toque y deja practicar sin reloj. El reloj de 45 s empieza para las dos recetas restantes. | El jugador identifica qué tocar y puede limpiar un enlace para intentarlo de nuevo. |
| Tómbola | Seis sectores separados, rueda animada con aceleración y frenado, puntero fijo y pantalla de premio con destello cuadro a cuadro. | La aguja, la ilustración, el premio persistido y el historial coinciden. Una semilla se consume al resolver el giro con semilla. Un giro diario no cobra semilla. |
| Cofre | El cofre de ausencia empieza en 90 oro/h, suma 9 por etapa y se limita a 675 oro/h durante 8 h. El regalo diario parte de 120 y sube 8 por etapa hasta 400. El oro ya acumulado con la regla anterior se conserva. | Recoger actualiza el saldo una vez, muestra la tasa real y reproduce seis cels de apertura. |
| Combate | Bandeja y acciones con bordes escalonados, botones principales separados, acceso a pausa con X que reanuda la partida. Botones Jugar de los modos comparten color. | El pulso permanece dentro de su bandeja tanto en combate clásico como en Oleada. Pausa detiene la simulación y su X la reanuda. Horda mantiene jefe cada cinco oleadas y récord. |
| Campaña | Se pueden consultar 40 regiones en el mapa desde el inicio. Los cuatro biomas existentes rotan y cambian la composición de enemigos. La cuenta nueva tiene un Arquero y desbloquea Piromante en 1-02. | Abrir una región bloqueada permite verla sin entrar al combate. Los perfiles migrados del formato anterior conservan el equipo desbloqueado. |
| Evolución | El Alquimista recibe tres tiras de cuatro poses nuevas. | Etapas II, III y IV cambian el traje, la silueta y el frasco, y reproducen sus cuadros en Colección. |

### Referencias aplicadas

- Mindustry separa la información visible de cada sector y sus reglas de acceso. Sus tablas de oleadas incluyen tipos de enemigos, inicio, frecuencia y escalado propios. En Capy se pueden previsualizar las regiones bloqueadas y la composición cambia según el bioma. [Sectores de Mindustry](https://github.com/Anuken/Mindustry/blob/master/core/src/mindustry/type/Sector.java) · [Código de oleadas](https://github.com/Anuken/Mindustry/blob/master/core/src/mindustry/game/Waves.java)
- Kingdom Rush Frontiers presenta desiertos y junglas con amenazas y habilidades propias. Ese contraste motivó que el valle introduzca voladores, la selva hondistas y el cañón élites en la campaña de Capy. [Ironhide Game Studio](https://www.kingdomrush.com/kingdom-rush-frontiers-presskit)
- Defending Todot muestra un ejemplo abierto de torres y rutas de enemigos. La documentación de Godot representa la animación de sprites como una sucesión explícita de texturas. Se revisaron para preservar el anclaje visual de las unidades mientras cambia el cuadro. [Repositorio Defending Todot](https://github.com/crystal-bit/defending-todot) · [AnimatedSprite2D de Godot](https://docs.godotengine.org/en/stable/classes/class_animatedsprite2d.html)
- Unity documenta el redimensionamiento de texturas NPOT. Con un atlas horizontal, cambiar el ancho sin mantener la proporción altera dónde empieza cada cuadro. [TextureImporter.npotScale de Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/TextureImporter-npotScale.html)

### Arte original

ImageGen incorporado preparó las tiras a partir del arte propio del proyecto. Para el Alquimista, las instrucciones fueron dibujar cuatro poses separadas con apoyo fijo, destapar, servir y recuperar. Las etapas usan capa violeta de boticario, birrete floral con poción turquesa y manto áureo con elixir. Atmósfera y paleta derivan de la ilustración de Capy. Para el cofre, las instrucciones fueron dibujar seis poses con el cuerpo fijo, desde cerrado hasta la caída de las chispas. Unity consume ambos como atlas de celdas cuadradas.

### Validación 1.7.0

Pasaron 14 pruebas EditMode y 58 PlayMode. Se revisaron el atlas real de seis cuadros del Arquero, su posición, la pausa, el inicio con un solo personaje, el acceso a regiones bloqueadas, el Taller guiado, los premios de la Tómbola, el Paseo y la migración de guardado. Las etapas II–IV del Alquimista se capturaron en el juego. El ZIP de Windows contiene el ejecutable y sus datos. El APK firmado se instaló en emulador Android x86_64, donde se abrió el jardín y se jugó el arranque de 1-01 con el Arquero completo en su casilla. La compilación incluye ARM64 para prueba posterior en teléfono.

- Paquetes en `playtest/CapyMergeDefense-Windows-1.7.0.zip` y `playtest/CapyMergeDefense-Android-1.7.0.apk`.
- Capturas y cuadros de referencia en `playtest/visual-1.7.0`. Informes en `playtest/qa-1.7.0`.

## Primera defensa y publicación Android en 1.7.2

El nivel 1-01 ofrece una primera partida guiada. Capi presenta un Arquero en el tablero y espera mientras el jugador invoca al segundo y fusiona el par. Al aparecer el primer enemigo, la guía marca el Pulso termal y pide acertar en el camino. Después continúa la defensa normal. La ayuda puede saltarse desde la bienvenida o el combate y abrirse de nuevo desde Ajustes. Volver de segundo plano muestra la pausa hasta que el jugador reanuda.

Kingdom Rush presenta el primer escenario como entrada a las bases del juego y reserva variantes para rejugar. La guía de accesibilidad de Xbox propone aprender objetivos y acciones dentro de una práctica interactiva recuperable. Mindustry vincula desbloqueos de investigación con objetivos y sectores completados. Aplicamos la práctica interactiva al nivel inicial y conservamos el desbloqueo de unidades, región y desafíos por progreso. [Guía de Kingdom Rush](https://play.kingdomrush.com/kingdom-rush-strategy-guide) · [Claridad de objetivos, Xbox](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/109) · [Árbol de investigación de Mindustry](https://github.com/Anuken/Mindustry/blob/master/core/src/mindustry/content/TechTree.java)

El APK de pruebas usa firma de depuración y admite x86_64 para emulador y ARM64 para teléfonos. El nuevo perfil de AAB conserva ARM64 y usa firma de depuración para validar el paquete en local. Ambos habilitan el ajuste de cadencia de cuadros de Unity en Android. Google Play exige actualmente API objetivo 36 para una app móvil nueva. [Documentación de bundletool](https://developer.android.com/tools/bundletool) · [Nivel de API para Google Play](https://support.google.com/googleplay/android-developer/answer/11926878?hl=es) · [Cadencia de cuadros en Unity](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/playersettings/android/optimizedframepacing)

Las pruebas del emulador cubren navegación, guardado y controles táctiles. Para aprobar rendimiento de lanzamiento todavía falta una sesión prolongada en teléfonos ARM64 de varias gamas con medición de cuadros lentos, memoria y temperatura. Para publicar faltan la firma de carga, el canal de prueba de Play, la configuración de los ocho productos y la entrega de compras verificada en servidor. Las cuentas compartidas y el multijugador en línea requieren servicios de producción propios. [Sesiones lentas de Android](https://developer.android.com/games/optimize/vitals/slow-session?hl=en) · [Validación de compras de Google Play](https://developer.android.com/google/play/billing/security)

Conjunto verificado en E: con 14 de 14 pruebas EditMode, 60 de 60 PlayMode y una segunda ejecución de las capturas tras el ajuste de contraste. El ZIP de Windows se abrió con Direct3D 11. El APK 1.7.2 con código 20 y API 36 se verificó, se instaló sobre el perfil de prueba y completó la guía con toques reales. Se observó la corrección del disparo del Arquero y la pausa al volver a la aplicación. El APK y el APK ARM64 generado por bundletool pasaron zipalign de 16 KB. Los segmentos de carga de las diez bibliotecas nativas del APK también tienen alineación de 16 KB. La ejecución en un dispositivo con páginas de 16 KB sigue por verificar. Capturas en `playtest/visual-1.7.2`, informes y huellas SHA-256 en `playtest/qa-1.7.2`. [Compatibilidad con páginas de 16 KB](https://developer.android.com/guide/practices/page-sizes)

## Ritmo y variantes de campaña en 1.7.3

El nivel 1-01 tiene tres oleadas y conserva la Reina del Fango. En cinco repeticiones de la misma estrategia automatizada, la primera victoria pasó de 236,5 s a 41,5 s de simulación. Los niveles 1-02 y 1-03 tienen cuatro y cinco oleadas. Los límites de los tres niveles son respectivamente 2:30, 3:30 y 4:30. La primera victoria desbloquea al Piromante de Yuzu y añade 180 de oro al botín de la defensa.

Desde 2-04, la cuarta etapa de cada región separa el combate en dos rutas con cinco vidas por torre. La etapa termina en derrota si cae cualquiera de las dos. El mapa muestra el objetivo antes de jugar, registra el mejor resultado y conserva las estrellas conseguidas en partidas anteriores a este cambio. Los tiempos de las versiones largas quedan fuera de la comparación de récords hasta conseguir una victoria con la duración nueva.

La versión 1.7.3 tiene 14 pruebas EditMode y 63 PlayMode aprobadas. Incluye casos de victoria, derrota y guardado en la etapa de dos torres. El APK de código 21 se instaló y arrancó sobre el perfil del emulador. [Mapa de referencia de Kingdom Rush](https://play.kingdomrush.com/kingdom-rush-strategy-guide) · [Lógica de objetivos y oleadas de Mindustry](https://github.com/Anuken/Mindustry/blob/master/core/src/mindustry/core/Logic.java)

## Formación, inicio y Mercado en 1.7.4

La pestaña Equipo muestra seis cupos. El perfil nuevo recibe al Arquero y la formación automática incorpora los primeros defensores disponibles hasta llenar los cupos. Cuando el jugador edita el equipo, se guarda su elección. La formación exige al menos un atacante. Desde 1-02, las invocaciones de campaña, las cartas iniciales de Oleada y sus reemplazos salen de ese equipo. 1-01 conserva al Arquero para que todos puedan seguir la guía. La versión 15 del guardado añade la formación y conserva los perfiles anteriores.

La guía de 1-01 marca al invasor al apuntar con el Pulso. Una prueba completa con un perfil nuevo, dos Arqueros en el tablero y el Pulso derrota a la reina sin mejoras permanentes. En 2-04, primera etapa con dos torres, hay cinco oleadas y más separación entre enemigos para permitir cubrir ambos carriles antes de la presión de las etapas posteriores. El mapa conserva un estilo apagado para nodos y acciones bloqueados.

Colección permite tocar I–IV para ver la forma de un defensor. Las formas con atlas propio reproducen sus fotogramas. Las demás muestran la animación base y el aura de la etapa. En Mercado, Bienvenida tiene tres fichas de beneficio y lleva a la carta del Caballero Rayo. El Pase describe sus beneficios previstos y muestra su estado inactivo. La edición del equipo toma como referencia la diferencia entre colección y mazo de batalla. [Cartas y mazos de Supercell](https://support.clashroyale.com/hc/en-us/articles/49484924205595-Cards-Decks)

Pruebas de Unity aprobadas en el código integrado. 14 de 14 en EditMode y 66 de 66 en PlayMode, incluidas victoria con perfil nuevo, victoria y derrota con dos torres, equipo persistido y aplicado a la partida, fichas de Mercado y auditoría de tamaño y solapamiento de botones.

El ejecutable Windows 1.7.4 arrancó con Direct3D 11. El APK Android 1.7.4, código 22 y API 36, pasó verificación de firma y alineación de 16 KB. Se instaló en el emulador sobre el guardado que había superado 1-01 en 1.7.3 y mostró al Piromante desbloqueado. Se quitó de la formación desde la pantalla táctil y el indicador cambió de 2/6 a 1/6. El AAB de prueba contiene ARM64 y pasó validación con bundletool. El informe puntual de Mercado confirma que abrir la etapa IV como vista previa no modifica la evolución guardada.

## Reina, Pulso e invasores en 1.7.5

- La Reina del Fango entra antes de los últimos dos invasores de una oleada de jefe en campaña. Marcha mientras está libre, se detiene para preparar el rugido y retoma la marcha al terminar o al ser interrumpida. Tiene ocho cuadros nuevos de marcha y cuatro de rugido.
- El Pulso muestra el radio antes de confirmar el lanzamiento y permite cancelar el apuntado. Después de lanzarlo se activa la recarga de la habilidad. Daña y frena a los invasores dentro del área. Alcanzar a la Reina durante el aviso también cancela su rugido.
- Valle Nevado, Selva del Manantial y Cañón Solar usan rivales comunes propios con cuatro cuadros de marcha por especie. Aguas de Junco mantiene a sus invasores de fango y los enemigos especializados conservan sus roles.
- Un perfil nuevo recibe la tarjeta del Arquero y arranca con la formación en 1/6. La primera victoria desbloquea al Piromante de Yuzu. Se conservan los personajes de partidas previas, los cosméticos y las adopciones registradas. La migración de una partida que aún está en 1-01 deja de marcar como adoptada la colección inicial completa.
- Unity aprobó 68 de 68 pruebas PlayMode y 14 de 14 EditMode. Se comprobó que la escolta esté presente con la Reina, que cambien los cuadros reales de su marcha, que aparezca el atlas de rugido y que un Pulso oculte su aviso e interrumpa la acción. Las capturas recorren los tres biomas nuevos. La estrategia de prueba de 1-01 ganó con cinco semillas de simulación con una duración de 40,8 s. [Enemigos regionales de Kingdom Rush Frontiers](https://www.kingdomrush.com/kingdom-rush-frontiers-presskit)

El ejecutable de Windows arrancó con Direct3D 11. El APK Android se instaló encima de la versión de prueba anterior y abrió el refugio, el mapa y el combate 1-02 con toques en el emulador x86_64. El APK y el APK ARM64 extraído del AAB pasaron la comprobación de alineación ZIP de 16 KB. El AAB ARM64 de vista previa pasó bundletool. Código 23, API objetivo 36 y SDK mínimo 25. Falta ejecutar el paquete en teléfonos ARM64 reales. El perfil de firma de producción se negó a construir cuando no recibió una clave de carga. Las compras reales siguen pendientes de la conexión con Play y la validación segura de compras.

El mapa muestra 40 regiones de ocho etapas al comienzo y reutiliza los cuatro biomas en los capítulos posteriores. Los cambios visuales de 1.7.5 cubren los invasores comunes regionales. Capturas, pruebas y firmas de comprobación en `playtest/visual-1.7.5` y `playtest/qa-1.7.5`.

## Cosecha rotativa y entrenamiento

En `ThermalGrove`, la pestaña Eventos abre la cosecha del día. Tres variantes alternan la fruta, la velocidad y el premio. Cada ronda tiene doce caídas y pide atrapar ocho moviendo a Capi entre tres carriles. La primera victoria del día UTC entrega de 12 a 16 frutas. Se puede practicar otra vez. El premio, el saldo y el historial se guardan juntos. La ficha de una mascota desbloqueada enlaza con la cosecha y muestra las mejoras de ataque, defensa y vida que se pueden entrenar con comida. Perfil indica el avance de EXP al nivel siguiente.

De Clash of Critters tomamos la idea de que un evento separado de campaña alimente la progresión de mascotas. La cosecha usa controles directos, objetivo fijo y premio diario. En Frontiers, los desafíos cambian las reglas entre partidas. Rush Royale usa turnos y premios definidos para actividades temporales. [Clash of Critters](https://apps.apple.com/us/app/clash-of-critters/id6741567125) · [Kingdom Rush Frontiers](https://www.kingdomrush.com/kingdom-rush-frontiers-presskit) · [Rhandum League, MY.GAMES](https://documentation.my.games/hotbox/devdocs/pdfcopy/en/1440.pdf)

La cosecha utiliza cinco PNG de Pixel Adventure 1. Las tiras de manzana, kiwi y piña tienen 17 cuadros cada una. Los dos iconos se usan para empezar y repetir. El ZIP se obtuvo de la publicación de Pixel Frog en OpenGameArt, bajo CC BY 4.0. La atribución aparece dentro del juego y en `Resources/CapyHarvest/PixelFrog/CREDITS.txt`. Se evaluaron Dragon Warrior, Hisa Shark, Knight Sprite Sheet, Logo Templates, Grass Flowers y RPG Inventory Icons. La cosecha conserva la mascota del juego y los iconos que necesita. [Publicación original y licencia](https://opengameart.org/content/pixel-adventure-1)

Recarga ofrece acceso directo al Vestidor y al Santuario. Al elegir un paquete se ve el contenido y el estado de Google Play. Antes de activar anuncios de producción falta decidir el proveedor, gestionar el consentimiento y validar anuncios de prueba en Android. La facturación requiere productos publicados en el canal de pruebas de Play y verificación de compra. El acceso NOVVIN limitado al juego se coordina por separado. [Anuncios de prueba](https://developers.google.com/admob/unity/test-ads) · [Consentimiento](https://developers.google.com/admob/unity/privacy) · [Productos de compra única](https://developer.android.com/google/play/billing/one-time-products)
