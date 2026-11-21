# Capy Merge Defense 1.5.0

## Reglas y requisitos verificados

| Área | Regla de negocio / comportamiento | Criterio de aceptación |
|---|---|---|
| Campaña y perfil | La ruta tiene ocho niveles por región. Cada etapa registra mejor tiempo, oleadas y estrellas. | Repetir una etapa conserva el mejor desempeño y no adelanta el nivel activo. Perfil muestra el nivel de guardián y el avance. |
| Crecimiento del Fénec | Empieza como cachorro. Para evolucionar requiere nivel de mascota, esencias, fragmentos, oro y 2, 6 o 12 victorias acumuladas en partidas donde se desplegó. | La ficha muestra el avance y las tres etapas de evolución tienen dibujos distintos. Al manifestar dos colas alcanza a un segundo enemigo, y en la etapa final lo aturde. |
| Ruta de guardianes | Ganar batallas, terminar el Taller o ganar el Rescate cuenta una sola vez por día UTC. El premio requiere cuatro días distintos de una misma semana. | Las repeticiones del mismo día no añaden marcas. El premio de 24 frutas y 2 esencias se acredita una vez por semana. La campaña se puede jugar cualquier día. |
| Rescate | El jugador salva doce luciérnagas en 35 segundos. La ventana de captura se reduce con el avance. | La luz activa se puede tocar una vez. Al ganar se acreditan 6 frutas y 20 EXP. Cerrar una partida en curso no concede el premio. |
| Efectos y sonido | La derrota de un enemigo aumenta el contador y lanza una chispa dorada con sonido. El agua del refugio usa doce celdas dibujadas en secuencia. | Los efectos emplean pool y atlas con reutilización de objetos. A 30 y 60 FPS la duración se mide en segundos y no por fotogramas renderizados. |
| Guardado | Se mantiene la compatibilidad con el guardado v10 de 1.4.1 y se añaden los campos de ruta y Fénec. | Los niveles y recursos previos sobreviven a la actualización. Un guardado anterior no tiene que repetir su campaña. |

El diseño ofrece recompensas renovables y metas de varias sesiones. El ritmo durante meses se tiene que medir con partidas reales. Sigue vigente la restricción de compras de prueba hasta activar Google Play.

## Investigación aplicada

- Los hitos de la Ruta de Trofeos respaldan que el jugador pueda saber qué le falta y qué recibe. Se aplica en la ruta y en la ficha del Fénec. [Supercell — Ruta de Trofeos](https://supercell.com/brawlstars/en/blog/game-updates/release-notes-june-2025/)
- El crecimiento de Oatchi en Pikmin 4 combina cambios visibles con entrenamiento que abre habilidades prácticas. Las formas del Fénec también afectan sus ataques. [Nintendo — Entrenamiento de Oatchi](https://www.nintendo.com/au/news-and-articles/explore-to-the-fullest-with-these-pikmin-4-tips/)
- La revisión de secuencias y atlas se apoya en ejemplos de animación 2D de documentación y repositorios públicos. El proyecto conserva su reproductor de celdas en Unity. [Godot — animación 2D](https://docs.godotengine.org/en/stable/tutorials/2d/2d_sprite_animation.html) · [Godot en GitHub — SpriteFrames de la demo 2D](https://github.com/godotengine/godot-demo-projects/blob/master/2d/dodge_the_creeps/player.tscn) · [Unity — flujo de creación 2D](https://docs.unity3d.com/6000.1/Documentation/Manual/2d-game-creation-wokflow.html)

## Límites de la prueba

- Prioridad de rendimiento móvil. El destello reutiliza 20 objetos en el tablero y el agua cambia la región de textura. Se evitó crear una imagen nueva con cada baja o fotograma.
- La simulación y la animación se miden por tiempo transcurrido. La fluidez, la temperatura y la autonomía dependen del dispositivo y quedan por medir en teléfonos físicos.
- La duración de varias semanas depende del balance y de cómo jueguen los usuarios. El requisito de cuatro días se aplica a la ruta semanal y la campaña conserva su avance normal.
- La versión junta el trabajo de Antigravity en Evolución, Liga, Asedio y auditoría táctil con las reglas y animaciones nuevas. La revisión de balance compartida queda registrada en COORDINACION_EQUIPO_AGY_CODEX.md.
