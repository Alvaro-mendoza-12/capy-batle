# Ideas y nuevas características · Oscar

## Campaña con rutas variadas y colocación táctica

**Estado de la propuesta:** pendiente de prototipo.

El tablero de partida tiene un recorrido casi cuadrado y 12 espacios para héroes en el interior. La propuesta es variar el trazado por nivel y repartir los puestos dentro y fuera del camino. Así, cada escenario plantea una formación distinta antes de que lleguen los enemigos.

### Recorrido de las oleadas

- **Serpiente.** La ruta avanza hacia la derecha, baja, vuelve hacia la izquierda y baja de nuevo para retomar hacia la derecha. Los puestos entre tramos pueden dar cobertura a dos partes del recorrido si el alcance del héroe lo permite.
- **Espiral.** La oleada entra por el borde y sigue una espiral hacia el cristal principal, situado en el centro. Se pueden repartir defensas entre el anillo exterior y la última curva antes del cristal.
- **Otros trazados.** Cada nivel puede adaptar curvas y rectas al terreno y a las posiciones de defensa. La entrada de los enemigos y el cristal deben distinguirse con claridad.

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

### Puestos según el rol del héroe

| Héroes | Posición permitida |
| --- | --- |
| Tanques y héroes de alcance corto o medio | Obligatoriamente en puestos designados sobre el camino. El jugador elige entre los puestos compatibles que estén libres. |
| Héroes de largo alcance, como arqueros y magos, y héroes de soporte, como los cobradores | En puestos designados fuera del camino, por ejemplo entre arbustos, entre dos tramos o en los espacios interiores del trazado. |

Al seleccionar un héroe se muestran su vida, daño y alcance, junto con los puestos donde puede colocarse. La vida ayuda a elegir quién aguanta en cada tramo y el alcance permite decidir qué curvas puede cubrir cada héroe. Un icono diferenciado para cada tipo de puesto hace visible la regla de colocación.

### Desplazamiento táctil y preparación

El tablero puede extenderse más allá de la pantalla. Al arrastrar con un dedo sobre el terreno, la vista se desplaza para recorrer el camino, localizar el cristal y ordenar las tropas antes de iniciar la oleada. Un toque selecciona un héroe o un puesto. El juego distingue el arrastre del toque para que recorrer el mapa no coloque una unidad por accidente.

### Primer prototipo e integración

Probar un nivel en serpiente y otro en espiral. Oscar prepara la lectura del camino, el cristal y los dos tipos de puesto. Integración define por nivel la ruta de los enemigos, las posiciones compatibles, los límites del desplazamiento y la regla de contacto entre enemigos y héroes colocados sobre el camino. El número de puestos y el reparto por tipo se ajustan durante la prueba.

- Confirmar que los enemigos siguen cada trazado hasta el cristal y que sus interacciones con héroes en el camino funcionan en ambos mapas.
- Confirmar que el juego acepta los puestos compatibles y rechaza los incompatibles para cada rol.
- En móvil, recorrer ambos tableros, colocar héroes en los extremos y empezar una oleada sin colocaciones accidentales al arrastrar.

Antes de implementar, revisar [los cambios de defensa de campaña en `main`](https://github.com/Alvaro-mendoza-12/capy-batle/commit/43d66ee) para conectar la propuesta al tablero que se esté integrando.
