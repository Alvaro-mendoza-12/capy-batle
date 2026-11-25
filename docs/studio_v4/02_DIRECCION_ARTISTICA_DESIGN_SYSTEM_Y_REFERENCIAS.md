# STUDIO V4 — DIRECCIÓN ARTÍSTICA, DESIGN SYSTEM Y ESPECIFICACIONES DE ANIMACIÓN / VFX

**Identidad Visual Maestra:** **«Santuario Imperial de Jade, Cedro y Ámbar»** *(Luminous Painted 2.5D Tactical Diorama)*  
**Regla de Oro de Diseño:** Todo CAPY-BATTLE debe lucir coherente desde el primer fotograma hasta la pantalla de victoria como una obra artesanal de diorama pintado e iluminado: siluetas claras para lectura táctica en móvil vertical, relieve físico 2.5D sin saturar la vista, y jerarquía luminosa que guía el ojo exactamente hacia donde actuar.

---

## 1. Sistema de Paletas y Contraste (Color Tokens)

### 1.1 Paleta Estructural Principal & Secundaria
| Token | Hex | RGB32 | Rol en el Design System |
|---|---|---|---|
| `VoidPlumInk` | `#171429` | `(23, 20, 41, 255)` | Fondo profundo / contornos exteriores de placas e iconos |
| `IndigoSanctuary` | `#1C1939` | `(28, 25, 57, 255)` | Interior principal de paneles y bandejas HUD |
| `IndigoSlate` | `#25224A` | `(37, 34, 74, 255)` | Tarjetas secundarias, ranuras e inspectores |
| `NovvinAqua` | `#25F1D8` | `(37, 241, 216, 255)` | Brillo arcano NOVVIN, maná, estados activos y selección táctica |
| `ImperialGold` | `#F6BA3A` | `(246, 186, 58, 255)` | CTA primario listo (`¡JUGAR!`, `Invocar`, `¡Oleada ya!`), victoria y rangos |
| `WarmParchment` | `#FFF0D0` | `(255, 240, 208, 255)` | Tipografía principal de títulos/cifras sobre oscuro |
| `JadeEmerald` | `#248662` | `(36, 134, 98, 255)` | Acciones de progreso positivo (`Continuar`, `Confirmar`, `Nodo Bioma`) |
| `TerracottaCoral` | `#E4634B` | `(228, 99, 75, 255)` | Peligro, alerta de jefe, ataque enemigo y retirada/derrota |
| `PlumInkText` | `#2C1C3A` | `(44, 28, 58, 255)` | Texto de alto contraste sobre botones dorados y bordes |

### 1.2 Tokens Atmosféricos para 9 Biomas (Incluyendo Nuevos Biomas Expandidos)
1. **Aguas de Junco (Bosque Termal):** Folios sauce `#8CE0B0`, agua `#25F1D8`, luz cálida diagonal `#FFE598`, pedestal musgo cálido.
2. **Valle Nevado:** Nieve glaciar `#C8EEFF`, hielo `#6ED4FF`, pedestal escarcha azulada, partículas copos cristalinos.
3. **Selva del Manantial:** Jade esmeralda `#5AD68A`, néctar luciernaga `#C9FF74`, pedestal piedra musgosa viva.
4. **Desierto Solar:** Ámbar arena `#F4C472`, sol `#FFE08A`, pedestal arenisca labrada con reflejo cálido.
5. **Cráter de Basalto (Volcán):** Obsidiana `#42282B`, lava `#FF6A38`, pedestal magma con grieta incandescente.
6. **Ruinas Ancestrales (`ArenaRuinsV4` — Nuevo):** Piedra antigua `#73858A`, runa jade `#48E8B5`, luz mística vertical entre columnas rotas.
7. **Territorio Mágico:** Amatista bosque `#8E52F5`, polvo feérico `#5FF2E8`, contraste onírico turquesa-violeta.
8. **Entorno Polar Boreal:** Aurora boreal `#3BF0C8` / `#7C7BFF`, reflejo ártico frío limpio.
9. **Ciudadela Astral (`ArenaAstralV4` — Nuevo):** Cielo cósmico `#1B143D`, estrellas doradas `#FFD66E`, pedestal grabado astral.

### 1.3 Materiales y Marcos por Rareza y Clase
- **Común (Jade Natural):** Borde `#6FA872`, interior `#1A2436`, aura discreta verde hoja.
- **Raro (Zafiro Termal):** Borde `#378CE6`, interior `#162442`, destello zafiro.
- **Épico (Amatista Imperial):** Borde `#9B4DFF`, interior `#2A1844`, pulso violeta rúnico.
- **Legendario (Sol Imperial):** Borde `#FFB72B`, interior `#2B1B36`, barrido especular continuo (`CapyUiSheen.shader`).
- **6 Emblemas de Clase Táctica (`ClassBadge_*`):** `Tirador` (Arco Dorado), `Artillero` (Bomba Ígnea Coral), `Conjurador` (Cristal Rúnico Cian), `Guardián` (Escudo Jade Octogonal), `Bardo` (Lira/Hoja Menta), `Alquimista` (Matraz Termal Aqua).

---

## 2. Tipografía, Escala e Iconografía
- **Display & Números Heroicos:** `LilitaOne.ttf` (`114 px` intro, `62–66 px` cabecera/victoria, `48–54 px` ribbons modales, contorno `PlumInk` 2–3 px + sombra `-6 px`).
- **Lectura Táctica, Estadísticas y Fichas:** `NunitoHeavy.ttf` y `Nunito.ttf` (`30–38 px` botones primarios, `22–28 px` comparativas de daño/DPS/HP, `16–22 px` micro-badges tácticos con `resizeTextMinSize >= 13` para accesibilidad en 720p–QHD).
- **Regla de Contraste WCAG:** Toda etiqueta oscura sobre fondo claro usa `PlumInk`; toda etiqueta clara sobre oscuro usa `Parchment`/`Cream` con `Outline(PlumInk, 2px)`. Cero texto ilegible sin contorno.

---

## 3. Geometría 2.5D de Paneles (`CombatPlateGraphic` 7-Capas) y 7 Estados de Botón

### 3.1 Placa Esculpida `CombatPlateGraphic` V4 (una malla por placa)
1. **Sombra de profundidad exterior:** tinta profunda `#0B0718` en eje inferior/perimetral.
2. **Contorno exterior tintado:** `#120B20` biselado con esquinas achaflanadas a `12 px`.
3. **Bisel metálico perimetral:** aleación cálida dorado-bronce o acero-zafiro según rol del botón.
4. **Cuerpo con gradiente vertical 2 tonos:** parte superior luminosa (+14% luminosidad), parte inferior anclada (-16% luminosidad) para simular volumen iluminado desde arriba.
5. **Labio 3D inferior:** franja oscura de grosor `4–5 px` que da sensación física de tecla presionable.
6. **Corona especular superior:** reflejo translúcido cálido (`rgba(255,246,220,0.22)`).
7. **4 Remaches/Gemas de esquina:** micro-diamantes metálicos en esquinas cuando la placa mide `>= 110×56 px`.

### 3.2 Los 7 Estados de Interacción de Cada Botón
1. **Normal:** Escala `1.00`, bisel cálido, desplazamiento vertical `0 px`.
2. **Hover:** Escala `1.035`, realce suave de brillo.
3. **Presionado (`Pressed`):** Escala `0.94`, desplazamiento visual hacia abajo (`-2 px`), sensación física de botón hundido.
4. **Seleccionado (`Selected`):** Escala `1.02`, aro dorado/aqua activo + indicador inferior encendido.
5. **Deshabilitado (`Disabled`):** Escala `0.985`, tinte pizarra desaturado legible con hint explícito (`Maná insuficiente (+17)`).
6. **Cargando / Enfriamiento (`Charging`):** Overlay vertical/barra de progreso o texto regresivo (`4 s`) + tono contenido hasta completarse.
7. **Confirmado (`Confirmed`):** Micro-destello dorado instantáneo (`TriggerConfirmedFlash()`) al adquirir, guardar, equipar o activar habilidad.

---

## 4. Lenguaje de Animación (14 Estados) y Presupuesto de VFX

### 4.1 Los 14 Estados Visuales de Personaje
1. **Idle:** Tira real de 8 cuadros `*_idle.png` (ahora en **todos los 25 héroes**) + respiración senoidal suave.
2. **Caminar (Lobby / Patrol):** Tira `*_walk.png` o paso elástico con inclinación direccional.
3. **Correr / Rush:** Frecuencia `×1.45` en scouts/enraged con rastro ligero de polvo.
4. **Atacar (3 fases):** *Anticipación* (`0.00–0.22`: retroceso −10% X / compresión escala) → *Acción* (`0.22–0.50`: estocada hacia objetivo + cuadro golpe) → *Recuperación* (`0.50–1.00`: rebote amortiguado a pedestal).
5. **Recibir Daño:** Compresión breve (`scale (1.08, 0.90)`) + flash blanco cálido de shader.
6. **Esquivar:** Desplazamiento lateral fantasmal con post-imagen azulada al mover fuera de meteoro/apuntado.
7. **Morir (Enemigos):** Encogimiento rotacional + dispersión de mota espiritual (`Soul-Wisp Burst`).
8. **Celebrar (Fin de oleada):** Salto elástico (`+14 px` en Y) y chispa dorada.
9. **Entrar en Escena (Invocar):** Haz de luz celeste vertical + impacto al aterrizar sobre pedestal (`scale Y 1.24 → 1.0`).
10. **Activar Habilidad (`Sobrecarga del Líder`):** Expansión de aura radial doble + flash de liderazgo.
11. **Ataque Especial / Crítico:** Destello dorado, escala `×1.18` breve y texto flotante resaltado.
12. **Victoria (Resultados MVP):** Retrato en medallón iluminado sobre cresta solar giratoria y estrellas cascada.
13. **Derrota (Resultados):** Iluminación crepuscular fría con emblema `DefeatCrestV4`.
14. **Desbloquear / Adquirir Skin:** Modal teatral con rayos radiales dorados, confetti multifroma y destello `¡FELICIDADES!`.

### 4.2 Accesibilidad y Presupuesto Técnico Móvil (`Reducir movimiento`)
- Interruptor explícito `Reducir movimiento` en **Ajustes → Pantalla** (`PlayerPrefs "CAPY_REDUCED_MOTION"`).
- Cuando está activo: desactiva `TriggerScreenShake`, congela la rotación de `TacticalRingV4` y crestas de victoria, fija los haces `LightRayBeamV4` y reduce amplitud de bobbing al 15%.
- Presupuesto estricto en dispositivo Android: **0 asignaciones GC por frame**, texturas comprimidas en **Android ASTC_4x4** (UI, héroes, tiras, VFX) y **ASTC_6x6** (arenas `2048px`), `raycastTarget = false` obligatorio en toda capa decorativa.

## Referencias de la revisión de entrega

| Referencia | Qué observar en la ficha publicada | Decisión en Capy Battle |
| --- | --- | --- |
| Rush Royale | Acciones de maná y unidades en zonas distintas del campo | El coste de invocación queda en el HUD y la ficha de la unidad dispone de un espacio de lectura separado. [Ficha de MY.GAMES](https://apps.apple.com/us/app/rush-royale-tower-defense-rpg/id1526121033) |
| Kingdom Rush 5: Alliance | Siluetas y efectos que dejan visible el trazado de la ruta | El indicador de alcance usa menos opacidad y conserva visibles las runas y la unidad seleccionada. [Ironhide Game Studio](https://www.ironhidegames.com/Games/kingdom-rush-alliance) |
| Bloons TD 6 | Mejoras y habilidades ligadas a una unidad concreta | El aviso de combate se desplaza cuando se abre la ficha. El nombre, las estadísticas y las acciones de selección conservan su propia línea de lectura. [Ficha de Ninja Kiwi](https://apps.apple.com/us/app/bloons-td-6/id1118115766) |
| Clash of Critters | Diferencia visual entre decisiones de formación, colección y recompensas | Los indicadores de desplazamiento ayudan a recorrer Equipo y Colección. La derrota recibe una señal cromática propia. [Ficha de FARLIGHT](https://play.google.com/store/apps/details?id=com.farlightgames.pgame.gp) |

Las fichas enlazadas se consultaron como referencias de jerarquía visual. Los recursos, los controles y la composición de los comparadores pertenecen a Capy Battle.
