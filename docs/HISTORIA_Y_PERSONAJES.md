# Capy Battle · Historia y personajes

El [elenco completo del rediseño](ELENCO_Y_EVOLUCIONES.md) recoge las rarezas y las cuatro formas de cada personaje.

El [bestiario de campaña](BESTIARIO.md) recoge las historias y habilidades de los invasores, los monstruos y los jefes de las islas.

## Historia del juego

Hace años, Capi repartía cartas entre las islas cuando descubrió que los cristales de las termas mantenían a flote el archipiélago. Con el Arquero de Bambú y la Maga de Hielo fundó la Guardia del Junco para cuidar las rutas y proteger los pueblos.

Ahora las tormentas cortan los cruces y los saqueadores aprovechan para atacar los pueblos. Tú llegas al Refugio del Junco como nuevo miembro de la guardia. Tu primer encargo es defender el molino de Aguas de Junco. A medida que recorres las islas, los guardianes se suman a tu patrulla.

En **Castillos del Cielo**, los magos de la guardia entrenan en las fortalezas. Durante la prueba, una tormenta va cerrando el terreno y obliga a todos a moverse. Gana quien queda en pie.

## Tutorial · Capi, el Cartero del Junco

**Capi es el primer personaje que conoces.** Lleva años repartiendo cartas entre las islas y conoce cada puente por el nombre de quien lo cuida. Tiene prisa por salvar el correo del agua, pero siempre se detiene a ayudar a quien empieza. Para reconocerlo desde atrás, lleva una bandolera de cuero con un sobre asomando y un pañuelo mostaza corto.

| Momento | Texto de Capi | Acción del jugador |
| --- | --- | --- |
| Llegada al molino | «Soy Capi, el cartero del Junco. El cristal corre peligro». | Presentar el encargo. |
| Primera orden | «Toca Invocar dos veces. Necesitamos dos arqueros». | Invocar dos arqueros. |
| Preparación | «Junta los dos arqueros para reforzar la defensa». | Fusionar dos arqueros iguales. |
| Primera oleada | «Toca Pulso termal y apunta al invasor marcado». | Usar el pulso contra el enemigo señalado. |
| Fin del encargo | «El cristal está a salvo. Ya tienes un puesto en la guardia». | Mostrar el mensaje tras ganar la primera defensa. |

El **Arquero de Bambú** es la primera unidad que el jugador utiliza en campaña. **Brasa** es el personaje de la primera prueba de arte en tercera persona, durante el cruce del Río Ámbar. El selector de Castillos conserva sus tres magos.

## Guardianes de campaña

| Personaje | Historia breve | Función | Silueta para el rediseño |
| --- | --- | --- | --- |
| **Arquero de Bambú** | Aprendió a calcular el viento lanzando cuerdas entre los embarcaderos. Pelea con la misma calma con la que espera que una barca llegue a puerto. | Dispara rápido a un solo blanco y hace daño extra a los jefes. | Arco curvo visible sobre el hombro y carcaj alto de caña. |
| **Maga de Hielo** | Lleva años abriendo pasos en el Valle Nevado. Enseña a sus aprendices a dejar una salida antes de congelar el camino. | Ralentiza a los enemigos para dar más tiempo al resto de la patrulla. | Foco de cristal facetado y capa azul de caída recta. |
| **Piromante de Yuzu** | Cuidaba los hornos comunales. Aprendió a encerrar brasas en cáscaras de yuzu durante los inviernos en que escaseaba la leña. | Lanza yuzus ígneos que alcanzan a grupos pequeños. | Delantal corto y bolsa redonda de frutos a la cintura. |
| **Tótem de Viento** | Su guardián afinaba las campanas de los puentes. Escucha en ellas los cambios de viento y marca el compás para que su patrulla ataque al unísono. | Ataca con acordes de viento y acelera a los aliados adyacentes. | Mástil corto con campanas y cintas, por encima de los hombros. |
| **Alquimista de Termas** | Ha pasado años probando qué sales conservan el calor del agua. Registra cada mezcla en etiquetas que cambia cuando descubre una receta mejor. | Genera maná para la patrulla durante la defensa. | Mochila baja con dos frascos grandes y un tubo curvo. |
| **Gólem Sísmico** | Lo construyeron para asentar los pilares de los puentes. Cuando siente pasos pesados acercándose al molino, clava los pies y golpea el suelo. | Cumple el papel de defensor pesado mediante aturdimientos en área. | Torso ancho, brazos de piedra y postura baja y firme. |
| **Caballero Rayo** | Reparaba los pararrayos de las atalayas. Conoce el camino que toma una descarga y lo aprovecha cuando los enemigos se agrupan. | Encadena descargas entre enemigos cercanos. | Hombro asimétrico de latón y foco en forma de horquilla. |
| **Valquiria Solar** | Custodió durante años los relevos al amanecer. Espera a que sus compañeros abran una brecha y actúa en cuanto la ve. | Remata enemigos con poca vida. | Cuello alto con perfil de media corona y capa partida. |

## Magos de Castillos del Cielo

| Personaje | Historia breve | Talento | Silueta desde la cámara de juego |
| --- | --- | --- | --- |
| **Brasa** | Pasó años encendiendo los faros del Río Ámbar para guiar a los viajeros. Es el primero en meterse en una pelea cuando alguien queda cercado. | **Estallido** lanza fuego en todas direcciones. | Capa corta, broche naranja en forma de chispa y foco redondo. |
| **Escarcha** | Se ganó su nombre guiando caravanas por pasos helados. Estudia el terreno antes de combatir y guarda su mejor hechizo para cuando el rival se acerca. | **Nova** daña y ralentiza a los rivales cercanos. | Capa recta, hombros definidos y estrella de hielo azul facetada. |
| **Céfiro** | Llevó avisos entre las atalayas y aprendió a escoger cada salto según el viento. Le gusta tomar una ruta que el rival ya había descartado. | **Impulso** quita la ralentización, da un aumento breve de velocidad y concede escudo. | Capa ligera abierta atrás y foco verde de hojas en espiral. |

## Continuidad e integración

- **Escarcha** es el nombre que usa la **Maga de Hielo** en Castillos. Comparten diseño base. Cada modo conserva su habilidad actual.
- La historia del cartero, los cristales y los primeros guardianes parte de [La tripulación del Junco](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.RoomLife.cs#L132). El encargo del molino y la prueba de Castillos son texto nuevo para dar contexto a los modos.
- El Gólem usa su aturdimiento actual. Un tanque aliado que absorba golpes o atraiga enemigos requeriría una decisión de diseño e integración. El rol `Tank` actual corresponde a un tipo de enemigo de campaña.
- Las fichas son el punto de partida del rediseño. Los textos de juego se pueden integrar en el refugio, el tutorial, la colección y el selector. La primera revisión visual sigue siendo Brasa en Río Ámbar, según la [dirección de arte](ARTE_Y_ANIMACION.md).

**Referencias de juego.** [Catálogo de campaña](../unity_project/Assets/_Project/Resources/CapyData/units_catalog.json), [tutorial de defensa](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.BattleLesson.cs), [selector de Castillos](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Castillos.cs) y [talentos en arena](../unity_project/Assets/_Project/Scripts/Core/SkyRoyale.cs).
