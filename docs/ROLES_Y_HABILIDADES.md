# Capy Battle · Roles y habilidades

Hoja de combate del [elenco y sus evoluciones](ELENCO_Y_EVOLUCIONES.md). Cada ficha indica qué hace el personaje, desde dónde actúa y cómo se ve su ataque. Las evoluciones pueden transformar el aspecto del arma, el foco y los efectos. La ficha de combate identifica la función que el jugador reconoce en todas sus formas.

- **Alcance de campaña.** Corto corresponde a valores de 5,0–5,2, medio a 5,4–5,8 y largo a 6,0–6,2 del catálogo base. Son bandas relativas dentro del tablero. El apoyo tiene su propio objetivo, como los aliados adyacentes o el cristal.
- **Afinidad.** Identifica el material o elemento de la habilidad para el texto y el arte. Las afinidades de esta hoja sirven para describir los ataques. El daño usa las familias de [elementos de combate](../unity_project/Assets/_Project/Scripts/Combat/BattleElements.cs).
- **Apoyo y curación.** El apoyo incluye acelerar ataques, generar maná, proteger un objetivo y recuperar vida. La Oveja Sanadora está diseñada para recuperar vida de aliados en campaña. La protección de la Salamandra y el escudo personal de Céfiro absorben daño. En Castillos, la poción de botín recupera vida del jugador que la recoge.

## Campaña

Consulta las [cifras por héroe y la curva de dificultad](BALANCE_DE_COMBATE.md) para comparar vida, daño y cadencia.

Los alcances base y efectos de las 28 cartas se tomaron del [catálogo actual](../unity_project/Assets/_Project/Resources/CapyData/units_catalog.json). La columna de ataque también indica cómo se representa cada acción para el rediseño.

| Personaje | Rol | Alcance base | Afinidad | Ataque y habilidad |
| --- | --- | --- | --- | --- |
| **Arquero de Bambú** | Tirador de precisión | Largo · 6,0 | Físico | Dispara flechas rápidas a un objetivo. Inflige daño extra a jefes. |
| **Piromante de Yuzu** | Mago de daño en área | Medio · 5,4 | Fuego | Lanza un yuzu en llamas que estalla en un área pequeña. |
| **Maga de Hielo** | Maga de control | Medio · 5,6 | Hielo | Dispara un proyectil de hielo que ralentiza al objetivo golpeado. |
| **Fénec de Brasas** | Atacante de área rápido | Medio · 5,5 | Fuego | Arroja brasas rápidas que estallan en un radio pequeño. |
| **Liebre Ártica** | Tiradora de control rápido | Medio · 5,7 | Hielo | Dispara agujas de hielo que ralentizan al objetivo. |
| **Coatí Semillero** | Ballestero contra jefes | Largo · 6,1 | Físico | Dispara un virote a un objetivo. Su ballesta inflige daño extra a jefes. |
| **Tótem de Viento** | Apoyo ofensivo | Medio · 5,4. Apoyo adyacente. | Viento | Lanza acordes de viento que dañan al enemigo y acelera los ataques de los aliados adyacentes. |
| **Alquimista de Termas** | Apoyo de recursos | Corto · 5,1. Maná para la defensa. | Alquimia y maná | Arroja una mezcla alquímica a un objetivo. Genera maná periódicamente para invocar refuerzos. |
| **Nutria de Marea** | Control de avance | Medio · 5,6 | Agua | Envía una ola hacia el enemigo para ralentizarlo. |
| **Panda Rojo del Sauce** | Apoyo ofensivo | Medio · 5,5. Apoyo adyacente. | Naturaleza | Lanza hojas cortantes. Su habilidad acelera los ataques de los aliados adyacentes. |
| **Mapache Boticario** | Apoyo de recursos | Corto · 5,2. Maná para la defensa. | Hierbas y maná | Arroja un pequeño preparado de hierbas a un objetivo. Aporta maná en intervalos cortos. |
| **Iguana Coral** | Maga de área amplia | Medio · 5,4 | Fuego | Proyecta una llamarada abierta que alcanza a grupos en un radio amplio. |
| **Tortuga del Río** | Apoyo de recursos | Corto · 5,0. Maná para la defensa. | Agua y maná | Salpica con un chorro corto a un objetivo. Aporta maná en tandas más espaciadas. |
| **Erizo Farolero** | Atacante de área | Medio · 5,5 | Luz | Lanza orbes de farol que estallan en un radio medio. |
| **Oveja Sanadora del Junco** | Curadora de un aliado | Medio · 5,4 para curación y ataque. | Luz curativa | **Toque de Campana** recupera vida de un aliado herido. Entre curaciones lanza una chispa débil de luz a un enemigo. |
| **Caballero Rayo** | Atacante encadenado | Medio · 5,6 | Rayo | Lanza con su horquilla una descarga que rebota entre enemigos cercanos. |
| **Gólem Sísmico** | Defensor pesado | Corto · 5,2 | Tierra | Golpea el suelo. Cada quinto golpe provoca una sacudida que aturde en área. |
| **Armadillo Guardián** | Defensor de control cercano | Corto · 5,1 | Físico | Golpea con su placa frontal. Cada cuarto golpe aturde a enemigos cercanos. |
| **Colibrí Aurora** | Atacante encadenado | Medio · 5,7 | Luz | Lanza un destello prismático que puede saltar a otros dos enemigos. |
| **Tejón del Trueno** | Atacante encadenado | Medio · 5,5 | Trueno | Golpea con el martillo y envía el impacto en cadena entre enemigos próximos. Cada salto pierde fuerza. |
| **Bisonte Centinela** | Defensor de área amplia | Corto · 5,0 | Tierra | Golpea con las pezuñas. Cada quinto golpe provoca un aturdimiento en un área amplia. |
| **Búho Nival** | Control intenso a un blanco | Medio · 5,7 | Hielo | Cubre de escarcha a un objetivo y lo ralentiza con intensidad. |
| **Valquiria Solar** | Rematadora | Largo · 6,1 | Luz solar | Proyecta un tajo de luz desde su lanza. Inflige un golpe crítico fuerte contra enemigos con poca vida. |
| **Ajolote Termal** | Control prolongado | Medio · 5,7 | Agua termal | Lanza una ola templada que ralentiza al objetivo durante tres segundos. |
| **Lince de Tormenta** | Rematador | Largo · 6,2 | Rayo | Dispara una chispa concentrada que inflige daño adicional a enemigos debilitados. |
| **Panda de Piedra** | Defensor de control frecuente | Corto · 5,2 | Tierra y piedra | Golpea con su mazo. Cada tercer golpe crea una onda que aturde a los enemigos. |
| **Garza Cartógrafa del Cielo** | Apoyo táctico | Medio · 5,8. Marca sobre un tramo del camino. | Viento y tinta arcana | Lanza con el compás un trazo de tinta a un enemigo. Su habilidad marca un tramo para que los aliados cercanos prioricen a quienes lo crucen. |
| **Salamandra del Cristal Raíz** | Apoyo protector | Corto · 5,2. Protección sobre el cristal. | Magia cristalina | Proyecta esquirlas de su foco a corta distancia. Su habilidad coloca una protección temporal sobre el cristal de la defensa. |

**Regla de Toque de Campana.** Puede curar a otro guardián en pie y dentro del alcance. Prioriza al que tenga el menor porcentaje de vida y, en caso de empate, al más cercano. La curación se limita a la vida que le falta al objetivo. Si no hay un aliado herido en alcance, guarda la habilidad y usa su ataque básico. Cada 4 s puede recuperar el doble de su poder de ataque, con un límite del 23 % de la vida máxima del aliado en la etapa I. El límite sube dos puntos porcentuales por etapa.

**Ruta de tinta.** La Garza marca durante 3 s un círculo de radio 1,5 en el enemigo más avanzado a su alcance. Los aliados a 3 unidades o menos del lugar de lanzamiento atacan al invasor más avanzado dentro del círculo y de su propio alcance. La prioridad habitual se recupera en cuanto faltan objetivos válidos. La recarga empieza en 7 s y disminuye 0,25 s por evolución.

**Protección del cristal.** Al alcanzar un invasor el 65 % de la ruta, la Salamandra crea una barrera de 4 s que absorbe un punto del próximo impacto a la defensa. Un jefe que cause tres puntos todavía resta dos. La recarga empieza en 12 s y disminuye 0,5 s por evolución. La patrulla comparte una barrera y una marca activas como máximo. [Código de apoyos](../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Support.cs)

## Castillos del Cielo

Los tres magos atacan con proyectiles a distancia. El alcance del talento se indica aparte. [Ataques y talentos de la arena](../unity_project/Assets/_Project/Scripts/Core/SkyRoyale.cs)

| Personaje | Rol | Alcance | Afinidad | Ataque y talento |
| --- | --- | --- | --- | --- |
| **Brasa** | Mago ofensivo | A distancia. Talento radial. | Fuego | Dispara un proyectil de fuego. **Estallido** lanza proyectiles en todas direcciones desde su posición. |
| **Escarcha** | Maga de control | A distancia. Talento de área cercana. | Hielo | Lanza un proyectil que ralentiza al impactar. **Nova** daña y ralentiza a los rivales cercanos. Es la Maga de Hielo de campaña. |
| **Céfiro** | Mago móvil | A distancia. Talento personal. | Viento | Lanza proyectiles rápidos de viento. **Impulso** elimina la ralentización que lo afecta, aumenta su velocidad brevemente y le concede un escudo personal. |

## Tutorial

| Personaje | Rol | Alcance | Afinidad | Acción |
| --- | --- | --- | --- | --- |
| **Capi, el Cartero del Junco** | Mentor | Sin alcance de combate | Sin afinidad de ataque | Guía al jugador al invocar, fusionar y usar el Pulso termal. El pulso es una acción del jugador. |

Para la descripción corta de colección se puede usar una sola línea, por ejemplo **Arquero de Bambú · Largo alcance · Físico**. Debajo, un verbo y el efecto principal dan la lectura de juego: «Dispara flechas rápidas y hace más daño a jefes».
