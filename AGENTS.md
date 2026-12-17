# Oscar · Dirección visual de Capy Battle

Esta rama es la base de trabajo de Oscar y su Codex. El juego está en `unity_project`. Lee primero [la guía de juego](README.md), el [estado de integración](docs/ALAS_DEL_CIELO.md), la [dirección de arte](docs/ARTE_Y_ANIMACION.md) y el [plano de colisiones](docs/CASTILLOS.svg). La referencia de ambiente del equipo está en [Bazaar.png](unity_project/Assets/_Project/Resources/Flight/Bazaar.png).

## Primer trabajo en esta rama

1. Ejecuta la escena ThermalGrove con el perfil invitado. Desde Iniciar partida elige Brasa. Mira el modelo desde la espalda, gira alrededor del personaje e inspecciona las dimensiones de SkyWorld y SkyArchitecture. El objetivo del juego es tercera persona horizontal. El cliente y los controles están en integración activa.
2. Empieza por una escena de arte jugable del **puente sur del Río Ámbar**. Prepara en `art_delivery/oscar/01_rio_ambar/` el plano, una hoja de giro del mago Brasa y los archivos fuente. Sitúa el centro del puente en (0, 0, −16 m). Acompáñalo con el vado, árboles, flores, hierba, ruinas, una torre, una pluma y una vista lejana de islas. Diseña alternativas de día y ocaso con perspectiva atmosférica.
3. Crea modelos y animaciones originales, con vista 16:9, ropa, expresión y apoyo de las patas revisados fotograma por fotograma. Entrega el primer recorrido en movimiento, hojas de poses y una vista sin controles. Documenta escala, pivotes, coste, licencias y fotogramas de cada evento. Separa las fuentes de las exportaciones finales. Comprueba el contrato de entrega en la guía. Si falta una herramienta, deja los archivos editables y registra la validación pendiente.
4. Continúa con las demás regiones, arquitectura, naturaleza, vestuario, focos, efectos de magia, gestos, botín, clima y todas las pantallas. Entrega por lotes que puedan probarse por separado. Al terminar cada lote indica qué podría conservarse, qué se reemplaza y qué integración necesita.

## Coordinación

Oscar dirige arte y animación. El equipo de integración mantiene las reglas, colisiones, bots, apuntado, cámara, economía, red y guardado. Si algo visual requiere cambiar las reglas, documenta el punto de conexión y sus medidas. Mantén las propuestas en esta rama. Para las exportaciones listas usa `unity_project/Assets/_Project/Resources/Flight/Oscar/` con sus metadatos. Conserva los nombres y GUID que ya usa el juego. No subas cachés, credenciales ni archivos de los vídeos de referencia.

Antes de trabajar revisa `git status` y la rama actual. Contrasta tu lote con `origin/main`. Si necesitas incorporar cambios de integración, conserva el trabajo de Oscar y combina las novedades en esta rama. Recomienda el lote para integrar mediante un PR de Oscar hacia main, con enlaces a los recursos, las vistas previas y las pruebas efectuadas.

