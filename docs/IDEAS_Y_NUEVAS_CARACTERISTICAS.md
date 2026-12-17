# Ideas y nuevas características · Oscar

## Campaña con rutas variadas y colocación táctica

**Estado de la propuesta:** pendiente de prototipo.

El tablero de partida tiene un recorrido casi cuadrado y 12 espacios para héroes en el interior. La propuesta es variar el trazado por nivel y repartir los puestos dentro y fuera del camino. Así, cada escenario plantea una formación distinta antes de que lleguen los enemigos.

### Recorrido de las oleadas

- **Serpiente.** La ruta avanza hacia la derecha, baja, vuelve hacia la izquierda y baja de nuevo para retomar hacia la derecha. Los puestos entre tramos pueden dar cobertura a dos partes del recorrido si el alcance del héroe lo permite.
- **Espiral.** La oleada entra por el borde y sigue una espiral hacia el cristal principal, situado en el centro. Se pueden repartir defensas entre el anillo exterior y la última curva antes del cristal.
- **Otros trazados.** Cada nivel puede adaptar curvas y rectas al terreno y a las posiciones de defensa. La entrada de los enemigos y el cristal deben distinguirse con claridad.

En la partida comentada en el audio ya apareció un recorrido en serpiente en un nivel posterior y el trazado se valoró positivamente. Conviene identificar ese nivel y usarlo como punto de partida para comparar las demás variantes.

```text
Serpiente                       Espiral

Entrada →─────────┐             Entrada →─────────┐
                  ↓                               ↓
┌────────←────────┘             ┌───────────┐     │
↓                               ↑           ↓     │
└────────→ Cristal              │           ◆     ↓
                                └────────←────────┘
                                ◆ Cristal
```

### Tamaño del tablero según el nivel

| Etapa | Tamaño y disposición |
| --- | --- |
| Niveles iniciales | Tablero pequeño, con un recorrido sencillo y pocos puestos bien separados. La entrada, el cristal y las primeras opciones de colocación se ven desde el encuadre inicial. |
| Niveles intermedios | Extensión moderada, con más curvas y puestos repartidos entre tramos. El jugador puede desplazar la vista para planear la formación. |
| Niveles difíciles | Tablero más amplio, hasta un máximo definido para móvil. Los trazados y la distribución de los puestos ofrecen más decisiones sobre qué tramos cubrir. |

El crecimiento es gradual. Una vez alcanzado el tope, la dificultad puede aumentar mediante el trazado, la distribución de puestos y las oleadas. El tope se fija en el prototipo, comprobando en móvil que los puestos sigan siendo fáciles de tocar y que se pueda recorrer el tablero de un extremo al otro sin esfuerzo.

### Puestos según el rol del héroe

| Héroes | Posición permitida |
| --- | --- |
| Tanques y héroes de alcance corto o medio | Obligatoriamente en puestos designados sobre el camino. El jugador elige entre los puestos compatibles que estén libres. |
| Héroes de largo alcance, como arqueros y magos, y héroes de soporte, como los cobradores | En puestos designados fuera del camino, por ejemplo entre arbustos, entre dos tramos o en los espacios interiores del trazado. |

Al seleccionar un héroe se muestran su vida, daño y alcance, junto con los puestos donde puede colocarse. La vida ayuda a elegir quién aguanta en cada tramo y el alcance permite decidir qué curvas puede cubrir cada héroe. Distribuir los puestos por tramos con espacio suficiente entre ellos para que se distingan el camino, los héroes y los destinos táctiles. Un símbolo discreto identifica cada tipo de puesto y el resaltado queda reservado para los destinos válidos de la selección actual.

### Ataques enemigos y riesgo para los defensores

Probar que los enemigos ataquen a los héroes situados en puestos sobre el camino y que puedan derrotarlos si quedan expuestos durante suficiente tiempo. En la partida comentada, el primer defensor recibió ataques, pero quien jugaba estimó que perdió como máximo alrededor del 10 % de su vida durante toda la partida.

Ajustar el daño o la frecuencia de los ataques enemigos para que la amenaza se note, manteniendo su resistencia como punto de partida. Un defensor debería poder aguantar ataques aislados y correr un riesgo real ante ataques sostenidos. La prueba debe mostrar si la vida y la ubicación del héroe influyen en su supervivencia.

### Desplazamiento táctil y preparación

El tablero puede extenderse más allá de la pantalla. Al arrastrar con un dedo sobre el terreno, la vista se desplaza para recorrer el camino, localizar el cristal y ordenar las tropas antes de iniciar la oleada. Un toque selecciona un héroe o un puesto. El juego distingue el arrastre del toque para que recorrer el mapa no coloque una unidad por accidente.

### Primer prototipo e integración

Probar un nivel inicial compacto, un nivel intermedio en serpiente y un nivel difícil en espiral con el tamaño máximo previsto. Oscar prepara la lectura del camino, el cristal y los dos tipos de puesto. Integración define por nivel la ruta de los enemigos, las posiciones compatibles, los límites del desplazamiento y la regla de contacto entre enemigos y héroes colocados sobre el camino. El número de puestos y el reparto por tipo se ajustan durante la prueba.

- Confirmar que los enemigos siguen cada trazado hasta el cristal y que sus interacciones con héroes en el camino funcionan en los tres mapas.
- Confirmar que el juego acepta los puestos compatibles y rechaza los incompatibles para cada rol.
- Comparar la vida restante de los defensores tras una oleada y comprobar que un héroe expuesto pueda caer sin que perderlo sea habitual ante unos pocos ataques.
- En móvil, comprobar que el nivel inicial se entiende de un vistazo y que el nivel difícil ofrece más espacio sin dificultar la selección de puestos. Recorrer el tablero más amplio, colocar héroes en los extremos y empezar una oleada sin colocaciones accidentales al arrastrar.

Antes de implementar, revisar [los cambios de defensa de campaña en `main`](https://github.com/Alvaro-mendoza-12/capy-batle/commit/43d66ee) para conectar la propuesta al tablero que se esté integrando.

## Fusiones que conservan la identidad del héroe

**Estado de la propuesta:** pendiente de prototipo.

Al fusionar dos copias del mismo héroe en la misma etapa durante una defensa, el resultado debe ser ese héroe en su siguiente forma, con el mismo rol y afinidad elemental. Por ejemplo, dos arqueros de etapa I dan un arquero de etapa II. Si se fusionan dos osos de fuego, el resultado sigue siendo un oso de fuego. En la partida comentada, una fusión de fuego produjo un oso de hielo de otro nivel, lo que hizo difícil entender con qué copia podía volver a fusionarse.

Usar como punto de partida las cuatro formas del elenco, con una forma inicial y tres avances. Probar la equivalencia entre cada rango de fusión de la partida y la forma visual correspondiente. [Elenco y evoluciones](ELENCO_Y_EVOLUCIONES.md)

Para comprobarlo, fusionar dos copias de etapa I y repetir la operación con dos del resultado en etapa II. Verificar que cada fusión avance una etapa y conserve el personaje, el rol y el elemento. Si dos copias están en etapas distintas, indicar qué etapa hace falta para fusionarlas.

## Interfaz más clara y controles intuitivos

**Estado de la propuesta:** pendiente de revisión de pantallas. Empezar por la preparación y el combate de campaña, y aplicar el mismo criterio al resto del juego.

- **Revisar la función de cada elemento.** Inventariar botones, casillas y paneles por pantalla. Retirar duplicados y elementos que carezcan de una función para el jugador. Agrupar las opciones secundarias en un lugar predecible según la tarea, como los ajustes dentro de pausa durante la partida.
- **Dar prioridad a la acción del momento.** En preparación, dejar a mano la selección de héroes y el botón **Iniciar oleada**, con el tablero como foco visual. Durante la oleada, dar prioridad al estado del cristal, el progreso de la oleada y la pausa. Mostrar las estadísticas del héroe y los puestos válidos al seleccionarlo.
- **Unificar la lógica de botones.** Usar nombres que indiquen la acción, conservar la ubicación y el comportamiento de controles como **Volver** y **Pausa** y dar una respuesta visible al tocar. Cuando una acción esté bloqueada por un requisito, mostrar qué falta. Si una opción lleva a otra pantalla, mantener una forma directa de regresar.
- **Simplificar la composición.** Agrupar los controles relacionados, dejar margen entre zonas táctiles y dar más peso visual al botón principal. Aprovechar el espacio liberado para que el mapa y las casillas se lean con claridad.

Para revisar el primer diseño, pedir a un jugador que abra la campaña, seleccione un héroe, lo coloque, inicie una oleada y encuentre la pausa sin indicaciones. Registrar dónde duda, toca un botón por error o necesita retroceder.
