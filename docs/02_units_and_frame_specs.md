# 02. Especificación de Unidades Capibara y Diseño Frame-by-Frame

## Estándar Visual y Frame-by-Frame
- **Resolución de frame:** `512x512 px`, formato `PNG` con canal alfa (`RGBA`), fondo transparente.
- **Pivote:** `(0.5, 0.05)` (base centrada de la capibara, ligeramente por encima del borde inferior para asentar en casillas 3x4).
- **Total de frames por unidad:** `16 frames` divididos en 4 secuencias:
  1. `idle` (Frames `01` a `04` — `6 FPS`): Respiración tranquila, parpadeo sutil y oscilación del accesorio.
     - `idle_01`: Pose base neutra, postura relajada.
     - `idle_02`: Inhalación suave, torso +2px, accesorio +2° de rotación.
     - `idle_03`: Pico de respiración, parpadeo leve (`eyeOpen = 0.25` o cerrado en frame clave).
     - `idle_04`: Exhalación y retorno a postura neutra.
  2. `attack` (Frames `05` a `10` — `12 FPS`): Anticipación, liberación de ataque y recuperación.
     - `attack_01`: Anticipación / retracción de extremidad o arma.
     - `attack_02`: Tensión / carga previa al disparo.
     - `attack_03`: **Frame de disparo / impacto** (spawn de proyectil o rayo/onda).
     - `attack_04`: Extensión máxima del golpe.
     - `attack_05`: Recuperación media.
     - `attack_06`: Retorno hacia reposo.
  3. `special` (Frames `11` a `14` — `10 FPS`): Activación de pasiva o habilidad característica.
     - `special_01`..`special_04`: Carga de aura/habilidad, pulso máximo, expansión y asentamiento.
  4. `hit` (Frames `15` a `16` — `8 FPS`): Squash & stretch rápido al recibir buff o fusión.
     - `hit_01`: Compresión (`scaleX = 1.14, scaleY = 0.86`).
     - `hit_02`: Estiramiento de recuperación (`scaleX = 0.94, scaleY = 1.06`) hacia `(1.0, 1.0)`.

## Detalle de las 8 Unidades Iniciales (MVP)
1. **Capi-Arquero de Bambú (`capi_archer` — Común):** Capibara con carcaj de tallos de bambú y arco corto. Ataque rápido a 1 objetivo; alto DPS sostenido contra jefes. Proyectil: flecha de bambú.
2. **Capi-Piromante de Yuzu (`capi_pyro` — Común):** Capibara con un yuzu amarillo en la cabeza y chaleco cálido. Lanza yuzus ardientes con explosión AoE pequeña. Proyectil: yuzu flamígero.
3. **Capi-Mago de Hielo (`capi_frost` — Común):** Capibara con gorro de escarcha/menta y báculo cristalino. Aplica ralentización del `30%` por `2.0 s`. Proyectil: cristal de hielo.
4. **Tótem de Viento Capibara (`capi_wind_totem` — Raro):** Capibara meditando junto a un tótem tallado con cintas de viento. No ataca; otorga `+20%` de velocidad de ataque a unidades en casillas adyacentes (arriba, abajo, izquierda, derecha).
5. **Capi-Alquimista de Termas (`capi_alchemist` — Raro):** Capibara con antiparras y frasco de agua termal burbujeante. Genera `+6 Mana` cada `4.0 s` durante la partida.
6. **Capi-Caballero Rayo (`capi_lightning` — Épico):** Capibara con casco de cuernos y lanza eléctrica. Cada ataque rebota hasta en `4` enemigos cercanos (`0.8x` daño por salto).
7. **Capi-Gólem Sísmico (`capi_seismic_golem` — Épico):** Capibara corpulenta con armadura de piedra y musgo. Cada `5` ataques genera un impacto sísmico en área que aturde `1.5 s`.
8. **Capi-Valquiria Solar (`capi_solar_valkyrie` — Legendario):** Capibara con alas doradas y lanza solar. Asesta daño crítico masivo (`3.0x`) cuando el enemigo tiene menos del `30%` de HP.
