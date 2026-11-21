# 03. Requisitos Funcionales (RF) y No Funcionales (RNF)

## Requisitos Funcionales
- **RF-01 (Grilla 3x4 y Fusión):** Soporta 12 casillas en formato vertical 9:16. Permite arrastrar unidades entre casillas. Fusiona dos unidades si `unitId` coincide y `rankA == rankB` y `rankA < maxRank`, generando una unidad de `rank + 1` con `unitId` aleatorio.
- **RF-02 (Combate y Sinergias):** Enemigos avanzan por *waypoints* hasta el cristal. Unidades ofensivas atacan automáticamente según rango, cadencia y rol. `Tótem de Viento` otorga `+20%` velocidad de ataque a casillas adyacentes ortogonales y recalcula en tiempo real al cambiar el tablero.
- **RF-03 (Economía en Partida y Offline):** Inicia con `30 Mana`. Costo de invocación = `10 + 10 * summonCount`. Al terminar partida otorga `Oro` y `Fragmentos`. Cofre Idle acumula `Oro` hasta `8 horas` (`28800` segundos) según capítulo actual.
- **RF-04 (Gacha y Pity):** Probabilidades: Común `65%`, Raro `25%`, Épico `8.5%`, Legendario `1.5%`. Contador de *pity* visible: si tras 29 tiradas sin Legendario llega la tirada 30, garantiza Legendario y reinicia el contador a `0`.
- **RF-05 (Tienda y Anuncios):** Soporta:
  * Paquete de Bienvenida (`$0.99` USD, único): 300 Gemas + Caballero Rayo Épico + 5,000 Oro.
  * Pase Sin Anuncios (`$2.99` USD, único): Quita anuncios opcionales y otorga al instante beneficios de duplicar Oro offline y revivir 1 vez por partida.
  * Bolsas de Gemas (`$1.99`, `$4.99`, `$9.99` USD): Bono `2x` gemas en la primera compra de cada bolsa.
- **RF-06 (Guardado y Sincronización):** Guarda estado local con firma/cifrado y sincroniza con servicio backend/PlayFab de forma idempotente.

## Requisitos No Funcionales
- **RNF-01 (Rendimiento Cliente):** `>= 60 FPS` promedio en dispositivos móviles modernos/gama media y `>= 30 FPS` en gama baja bajo oleadas densas mediante *object pooling*.
- **RNF-02 (Latencia Táctil):** Respuesta visual al toque/arrastre en `<= 16 ms` (`1` frame a 60 FPS).
- **RNF-03 (Seguridad y Anti-Trampa):** Validación de compras/recompensas en servidor y prevención de manipulación trivial de reloj/monedas.
- **RNF-04 (Escalabilidad y Resiliencia):** Manejo limpio de desconexiones, reintentos con *backoff* exponencial y picos de usuarios concurrentes sin pérdida de datos.
