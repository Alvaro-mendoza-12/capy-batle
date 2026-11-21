# Auditoría de mercado y experiencia de Capy Merge Defense

## Referencias y decisiones

| Referencia | Qué hace | Aplicación en Capy |
|---|---|---|
| [Brawl Stars · rediseño de la tienda](https://supercell.com/brawlstars/en/blog/release-notes/release-notes-april-2026/) | Agrupa ofertas en pestañas y permite ampliar cada ficha para ver sus artículos | Paquetes y Canjes separados. La tarjeta muestra contenido e ilustración antes del detalle. |
| [Clash Royale · eventos y recompensas](https://supercell.com/en/games/clashroyale/blog/release-notes/card-evolution-2/) | La sección de eventos da progreso y cofres por jugar | Página de Eventos con arena, reglas y premio visible. Valle nevado y Crecida tienen mecánicas distintas. |
| [Clash Royale · recursos](https://support.supercell.com/clash-royale/en/articles/gems-and-gold-8.html) | Identifica de dónde sale cada recurso y qué puede pagar | Oro lleva a mejoras, cofre y mercado. Gemas lleva a Santuario, eventos y canje. El saldo cero sigue visible. |
| [Clash of Critters · ficha del desarrollador](https://play.google.com/store/apps/details?id=com.farlightgames.pgame.gp) | El campamento y sus criaturas participan en eventos y progresión | Entrar en la casa desbloquea una interacción distinta del combate. El panda rojo se gana por progreso. |

El informe de Sensor Tower de 2026 estima 82 mil millones de USD en compras dentro de juegos móviles en 2025 y describe un mercado donde cuesta más sostener el crecimiento por instalaciones. Esa cifra es del conjunto de juegos móviles. [Informe de Sensor Tower](https://sensortower.com/press/press-release-sensor-tower-state-of-gaming-gaming-drove-52-billion-downloads-82b-iap-revenue-on-mobile-and-12b-premium-revenue-on-steam)

## Hipótesis comercial y cómo comprobarla

- **El refugio trae de vuelta a jugadores.** Medir si los jugadores que visitan la casa regresan al día siguiente y a la semana. Comparar con una variante que conserva el cofre y no destaca la casa.
- **Se entiende la diferencia entre los modos.** Medir apertura de la vista previa, inicio, abandono y victoria por modalidad. Observar si la gente reconoce los tres carriles, el coste de cartas y el Pulso termal.
- **El mercado se entiende antes de pagar.** En una prueba cerrada, pedir a cada persona que explique qué recibe y qué moneda se usa. Medir aperturas de ficha y canjes. La conversión a pago requiere Google Play Billing configurado y transacciones de prueba.
- **La animación y la interfaz sostienen la sesión.** Comparar tiempos de carga, percentil 95 de duración de cuadro y fallos en equipos Android de gama baja y media. Medir 30 y 60 FPS por separado. El ajuste de tasa alta es un límite, no una medida de rendimiento.

Para estimar rentabilidad hacen falta datos de cohortes por país, retención D1 y D7, ingresos netos por instalación y coste por instalación. Comparar el valor neto acumulado por usuario con el coste de adquirirlo y asignar aparte desarrollo, contenido y soporte. Los empaquetados locales no incluyen datos de usuarios ni cobros.



## Cambio de economía en 1.2

La moneda premium conserva el saldo ya guardado y se presenta en una página de recargas por cantidad. Campaña, Festival, Asalto y Valle nevado entregan oro o fragmentos. Los precios finales y la disponibilidad deben venir de Google Play, y el abono de moneda debe depender de una compra verificada. La ficha local muestra el contenido y el estado de los pagos. [Arquitectura de Play Billing](https://developer.android.com/google/play/billing) · [Detalles localizados de productos](https://developer.android.com/google/play/billing/integrate)

La memoria de la casa prueba una segunda actividad de baja presión. Para contrastar su valor, medir cuántos jugadores completan una partida, vuelven al día siguiente y prueban un modo de defensa después. Comparar los resultados por plataforma y dispositivo antes de decidir qué bioma o mascota desarrollar a fondo.

