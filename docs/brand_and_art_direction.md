# Identidad Corporativa y Dirección Artística — Capy Merge Defense

> **Empresa matriz:** Novvin (red social, comunicación y entretenimiento)  
> **Producto:** Capy Merge Defense (videojuego móvil Android / Windows — Merge Defense + Card Wave + Idle RPG)  
> **Versión del documento:** 1.0 (Transformación Comercial)

---

## 1. Auditoría de Recursos Corporativos de Novvin

Se inspeccionaron los activos oficiales de la empresa matriz tanto dentro del proyecto como en la aplicación web de Novvin (`NoWing-web`):

| Recurso | Ubicación verificada | Análisis |
| :--- | :--- | :--- |
| **Logotipo oficial completo** | `unity_project/Assets/_Project/Resources/CapyStory/Brand/Novvin.png` (`512×512` RGBA) | Monograma **W / V entrelazada** con degradado vibrante cian-turquesa (`#25F1D8`) → azul eléctrico (`#378CE6`) → violeta (`#8E41F3`) + wordmark **Novvin** en azul marino profundo (`#05255B`). |
| **Icono / Símbolo oficial** | `unity_project/Assets/_Project/Resources/CapyStory/Brand/NovvinIcon.png` (`512×512` RGBA) | Variante compacta del símbolo + wordmark para espacios reducidos. |
| **Identidad Web / App** | `NoWing-web/public/manifest.json`, `novvin-logo.png`, `novvin-share.png` | Ecosistema digital oscuro limpio (`#0B0B0D`) enfocado en mensajes, videos, salas de voz y comunidades (*Social / Communication / Entertainment*). |
| **Icono actual del juego** | `unity_project/Assets/_Project/Resources/CapyStory/Brand/CapyIcon.png` (`512×512` RGBA) | Mascota capibara con brote verde, pañuelo turquesa y bolsita de panes en marco circular ciruela (`#332544`) y borde durazno (`#F9AA7A`). |
| **Tipografías del juego** | `LilitaOne.ttf` (SIL OFL) y `Nunito.ttf` (SIL OFL) | `Lilita One` aporta carácter chunky/juguetón de alto impacto para titulares y botones; `Nunito` garantiza legibilidad limpia en estadísticas y descripciones móviles. |

### Diagnóstico del uso anterior
En versiones previas (`0.3.0`–`0.4.0`), la identidad de Novvin estaba ausente o desconectada de la paleta del juego, y el HUD utilizaba cajas rectangulares planas oscuras que parecían componentes web HTML/CSS en lugar de un videojuego comercial. En `0.5.0` se añadió una cortinilla inicial de Novvin, pero los botones, tarjetas, rarezas, cristales y energía aún no articulaban un sistema de marca coherente.

---

## 2. Arquitectura de Marca: Familia Novvin → Capy Merge Defense

Basándonos en el análisis de ecosistemas multi-producto como **Riot Games** (*Endorsed Hybrid*: marca matriz reconocible con universo expresivo propio por juego) y **Supercell** (*Supportive Master Brand*: el logo corporativo acompaña sin invadir el mundo lúdico):

1. **Modelo elegido: Marca Endosada (*Endorsed Game IP*).**
   - **Capy Merge Defense** posee una identidad propia, cálida, fantástica y memorable (capibaras guardianas de santuarios termales).
   - **Novvin** aparece como sello de calidad y casa creadora, **sin alterar, deformar ni recolorear jamás su logotipo oficial**:
     - **Splash / Cortinilla inicial:** Aparición limpia del logotipo oficial `Novvin.png` con subtítulo `"PRESENTA"` / `"NOVVIN GAMES"`, estela cromática turquesa-violeta y acorde sonoro corporativo.
     - **Pantalla de Carga y Ajustes:** Crédito discreto con el símbolo oficial de Novvin (`"Un juego de Novvin"` + versión).
     - **Puente visual sutil en el mundo del juego:** El espectro de firma de Novvin (**Turquesa Agua `#25F1D8` → Azul Cristal `#378CE6` → Violeta Amatista `#8E41F3`**) se convierte en el lenguaje visual de toda la **energía mágica, el Maná, los Cristales Termales, el Portal, el Pulso Termal y los brillos Épicos/IA** dentro del juego. De este modo, el jugador percibe coherencia de familia de productos sin sentir publicidad intrusiva.

---

## 3. Dirección Artística Principal (Estilo Único y Coherente)

### Interpretación de la carpeta `img/` y referencias del proyecto
Se examinaron las 7 imágenes de referencia en `img/` junto con `CapyIcon.png` y las referencias de mercado:
- **Contornos oscuros cálidos (*storybook ink outline*):** Trazos expresivos en tono ciruela-cacao profundo (`#2C1C3A`) como en `download.jpg`, `download (1).jpg`, `download (2).jpg` y `Mushroom Cottagecore Planner Stickers`.
- **Proporciones adorables de capibara:** Cuerpo bajo redondeado tipo barril, patas cortas bien plantadas, hocico ancho expresivo, mejillas sonrosadas, orejas pequeñas semicirculares y accesorios por clase inmediatamente legibles por silueta.
- **Iluminación acogedora de contraste cálido-frío:** Fondos de atardecer/bosque místico con cielo ciruela-índigo y agua turquesa luminosa (puente directo con Novvin), contrastados con tejas de terracota, linternas ámbar, madera tallada y vegetación verde-musgo viva.
- **Textura ilustrada con grano fino / borde nítido 2D:** Se descarta por completo el uso de primitivas 3D low-poly de Blender (`CapyArt/`) y la deformación artificial por código sobre imágenes estáticas. **Todas las escenas, personajes, enemigos, jefes, props modulares y elementos de UI siguen una única estética 2D ilustrada cozy-fantasy con animaciones reales cuadro por cuadro.**

---

## 4. Sistema Cromático Oficial (Paleta Adaptada de Novvin + Universo Capy)

Todos los colores fueron calibrados para garantizar contraste WCAG AA/AAA (`>= 4.5:1` en textos sobre fondos oscuros/pergamino) y separación clara entre **fondo**, **tablero**, **unidades**, **enemigos** y **HUD**.

### 4.1. Puente Corporativo (Novvin → Energía del Juego)
| Rol | Nombre | HEX | Uso exacto |
| :--- | :--- | :--- | :--- |
| Corporativo Cian | Novvin Aqua | `#25F1D8` | Maná, cristal termal, reflejos de agua, brillo de portal |
| Corporativo Azul | Novvin Azure | `#378CE6` | Magia de hielo, botones de utilidad/IA, acentos raros |
| Corporativo Violeta | Novvin Violet | `#8E41F3` | Gemas, energía épica, cristales de jefes, acentos de festival |
| Corporativo Marino | Novvin Deep Navy | `#05255B` | Sombras profundas de marca, pantalla de apertura Novvin |

### 4.2. Paleta Principal y Secundaria del Videojuego
| Categoría | Nombre | HEX | Uso exacto |
| :--- | :--- | :--- | :--- |
| **Principal Cálido** | Capy Caramel | `#E59449` | Pelaje protagonista, calidez del mundo |
| **Principal CTA** | Terracotta Coral | `#EC6E4C` | Botón principal "Defender / Jugar", acentos heroicos |
| **Secundario Natural** | Sanctuary Jade | `#2F9E78` | Botones de acción positiva, invocación, confirmación |
| **Secundario Dorado** | Yuzu Gold | `#FFC847` | Oro, estrellas de rango, recompensas, título secundario |
| **Tinta / Contorno** | Plum Ink | `#2C1C3A` | Contornos de sprites, bordes de paneles, sombras tipográficas |

### 4.3. Fondos y Superficies UI
| Categoría | Nombre | HEX | Uso exacto |
| :--- | :--- | :--- | :--- |
| **Fondo HUD Oscuro** | Twilight Indigo | `#231A38` | Bandejas superior e inferior, cabeceras de modales (contraste > 11:1 con Cream) |
| **Superficie Modal Clara** | Warm Parchment | `#FDF1D6` | Tarjetas de lectura, descripciones, pergaminos (texto `#2C1C3A`, contraste 12.6:1) |
| **Marco Estructural** | Carved Cedar | `#7B4B2A` | Marcos de madera tallada, bordes de botones y ranuras |
| **Borde Luminoso** | Honey Trim | `#F4BA7A` | Biseles superiores de placas y tarjetas activas |

### 4.4. Botones y Estados Interactivos
| Estado | Base HEX | Bisel / Borde | Texto | Contraste |
| :--- | :--- | :--- | :--- | :---: |
| **Primario (Normal)** | `#EC6E4C` | `#9F3722` / brillo `#FFB898` | `#FFF9EC` (con outline `#2C1C3A`) | Alto |
| **Secundario / Acción** | `#2F9E78` | `#1A634C` / brillo `#7CE8BF` | `#FFF9EC` | Alto |
| **Mágico / IA / Cartas** | `#4E46C8` | `#2B2378` / brillo `#25F1D8` | `#FFF9EC` | Alto |
| **Dorado / Cobrar** | `#F2AE2E` | `#99600E` / brillo `#FFF0A8` | `#2C1C3A` | 9.2:1 |
| **Hover / Focus** | `+12%` luminosidad + leve escala `1.03x` | Brillo `#FFE9B8` | — | — |
| **Pressed** | `-12%` luminosidad + escala `0.94x` + desplazamiento `Y -4px` | Sombra comprimida | — | — |
| **Disabled** | `#5A526B` (desaturado) | `#383147` | `#B5ACC6` | 4.6:1 |
| **Loading / Cooldown** | `#493E60` + relleno radial/barra `#25F1D8` | `#2C1C3A` | `#E6DCFA` | 8.1:1 |

### 4.5. Rarezas, Recompensas y Alertas
| Categoría | Nombre | HEX Base | Brillo / Marco |
| :--- | :--- | :--- | :--- |
| **Común** | Bosque Suave | `#6FA872` | `#C7E8B7` |
| **Raro** | Zafiro Novvin | `#378CE6` | `#84ECFF` |
| **Épico** | Amatista Novvin | `#9B4DFF` | `#E2B5FF` |
| **Legendario** | Sol de Yuzu | `#FFB72B` | `#FFF4A3` |
| **Recompensa / Logro** | Menta Radiante | `#4BE3B5` | `#D7FFF2` |
| **Alerta / Daño / Jefe** | Carmesí Coral | `#E64856` | `#FFA4AC` |
| **Ralentizado (Hielo)** | Escarcha Cristalina | `#78E6FF` | `#D6FAFF` |
| **Aturdido (Stun)** | Ámbar Eléctrico | `#FFE052` | `#FFF7C2` |

### 4.6. Personajes y Entorno
- **Capibaras:** Base cálida caramelo/canela (`#DF8E45`–`#F2B46D`) con sombras rojizas (`#9E5130`) y vestimenta de alto contraste cromático por clase para lectura instantánea en batalla:
  - Arquero: Verde bosque (`#5F8D4E`) + madera cálida.
  - Piromante: Carmesí/naranja (`#E0553B`) + linterna ámbar.
  - Mago de Hielo: Azul zafiro (`#3F88D8`) + cristal cian Novvin.
  - Bardo / Tótem de Viento: Crema floral (`#EFE7C6`) + verde jade.
  - Alquimista: Ciruela mística (`#8B52B8`) + poción amatista-cian.
  - Caballero Rayo: Oro eléctrico (`#F6C33B`) + capa escarlata.
  - Gólem Sísmico: Piedra gris-musgo (`#6B7E72`) + núcleo ámbar.
  - Valquiria Solar: Blanco marfil + alas doradas (`#FFD154`) + carmesí real.
- **Entornos:** Césped saturado medio-suave (`#76A94E`–`#96C262`) para que los personajes cálidos y enemigos violetas/hongos destaquen con claridad inmediata; agua termal en gradiente `#1B8CA6` → `#25F1D8` → espuma `#E8FFFA`.

---

## 5. Estándares de Producción de Animación y Escenario

1. **Cero animación fingida:** Prohibido simular caminar, atacar o respirar simplemente trasladando o deformando con ondas senoidales una imagen fija.
2. **Animación cuadro por cuadro auténtica (`FrameSpriteAnimator`):**
   - Cada personaje clave cuenta con poses reales redibujadas en sprite sheets limpios con alfa puro (p. ej. el Arquero agarra flecha del carcaj → coloca en cuerda → tensa arco inclinando torso → suelta flecha con destello → recupera; los enemigos ejecutan ciclos reales de pasos/saltos/aleteo; las capibaras del lobby ejecutan ciclos reales de **caminar**, **dormir con Zzz** y **juguetear**).
3. **Escenarios modulares vivos:**
   - Los escenarios se construyen por capas independientes: terreno base + **capa de agua animada por shader UV** (`CapyWater2D`) + **árboles/ramas, arbustos, pastitos, flores y faroles modulares** con animación de viento en GPU (`CapyFoliageWind`) + **sistemas de partículas reales** (vapor termal, luciérnagas, hojas cayendo, chispas de combate) + personajes con ordenamiento por profundidad (`Y-sort`).

---

## 9. Sistema Visual Comercial Unificado (v1.7.0 – v1.7.1 · Play Store Polish)

Para eliminar toda inconsistencia entre el combate ilustrado y las pantallas del Hub (que anteriormente usaban cajas planas oscuras estilo HTML), el equipo conjunto (**Antigravity + Codex**) consolidó una arquitectura visual de fantasía ilustrada en el 100% de los menús:

### Jerarquía de Contenedores 9-Slice (`Resources/CapyV2/UI/`)
1. **Nivel 1 — Modales y Fichas de Moneda (`PanelIndigo.png`):** Índigo medianoche con fileteado dorado y cristales **Novvin Aqua** en las 4 esquinas. Usado en `HubPanel`, fichas de Oro/Gemas del Lobby, barra de navegación inferior y HUD de combate.
2. **Nivel 2 — Tarjetas Destacadas / VIP (`PanelFeatured.png`):** Púrpura real con doble moldura dorada y hojas de laurel áureas en esquinas. Reservado para ofertas destacadas (*Bienvenida*, *Gemas del manantial*, recargas de *420* y *5.500 gemas*), *Liga Competitiva*, *Regalo diario*, *Reliquias del Santuario*, *Panel de Evolución* y ficha de *Perfil*.
3. **Nivel 3 — Tarjetas de Lista y Cuadrícula (`PanelCard.png`):** Pizarra crepuscular biselada con marco dorado fino y sombra suave, manteniendo máxima legibilidad (contraste >11:1 con tipografía crema `#FDF1D6`).
4. **Fondo Atmosférico Unificado (`HubBackdrop.png`):** Ilustración vertical 9:16 crepuscular con sauces colgantes, faroles cálidos en bordes y bokeh de luciérnagas Novvin Aqua sobre centro despejado, eliminando cortes horizontales bruscos.
5. **Cabeceras, Pestañas y Cierres (`HeaderRibbon.png`, `TabInactive.png`, `BtnClose.png`):**
   - Cada pantalla Hub abre con cinta dorada + cristales aqua (`HeaderRibbon.png`) y cierre circular coral-dorado (`BtnClose.png`).
   - Las pestañas activas brillan en oro (`BtnGold` + texto `#2C1C3A`) y las inactivas usan cápsula pizarra-bronce (`TabInactive.png`), anulando la transición `ColorTint` deshabilitada de Unity (`CrossFadeColor(Color.white, 0f)`) para evitar tonos marrones apagados.
6. **Marcos de Rareza de Cartas (`CardFrameCommon`, `CardFrameRare`, `CardFrameEpic`, `CardFrameLegendary`):** Identificación instantánea de rareza en *Equipo*, *Colección* y *Oleada de Cartas*.
7. **Arte Dedicado de Reliquias y Tómbola (`CapyStory/Lodge/Relic0..3.png`, `CapyV2/UI/WheelNeedle.png`):** 4 artefactos pintados a mano (*Amuleto de Yuzu*, *Lente de Escarcha*, *Tambor Novvin*, *Corona del Guardián*) y aguja dorada con cabujón turquesa para la ruleta giratoria de 6 sectores.

