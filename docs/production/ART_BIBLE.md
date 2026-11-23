# CAPY-BATTLE — Art Bible Comercial (`Aguas de Junco × NOVVIN`) — Fase 2.5

**Fecha:** 2026-11-22  
**Versión:** `2.0` (Transformación Comercial `studio/commercial-transformation`)

---

## 1. Dirección Artística Global

**Concepto rector:** *Fantasía termal acogedora con profundidad táctica vibrante* (*Cozy Thermal Fantasy × High-Contrast Arcade Strategy*).  
El juego combina el encanto coleccionable de santuarios naturales de capibaras con la legibilidad instantánea de un juego de defensa comercial en pantallas móviles verticales (`1080×1920`, `1080×2400`, Moto G04 `720×1612` y tablets `1536×2048`).

### Reglas Irrenunciables de Producción
- **Cero interfaces de prototipo:** Ningún panel, carta, jefe o artículo de tienda se representa con rectángulos o círculos planos; se usan ilustraciones 9-slice (`CapyV2/UI`), sprites pintados (`CapyV2/Anims`, `CapyV2/Cosmetics`, `CapyStory/Enemies`) y sombreadores reales (`CapyFoliageWind`, `CapyWater2D`).
- **Legibilidad en 0,3 segundos:** Todo elemento jugable (defensor, enemigo, proyectil, jefe, estado elemental, botón principal) contrasta contra el fondo mediante contorno oscuro `PlumInk` (`#20162E`) y sombra de contacto en el suelo.

---

## 2. Paleta Oficial y Tokens Cromáticos

| Token | Hex | Uso Exacto |
|---|---|---|
| **PlumInk** | `#20162E` | Contornos de texto, bordes de medallones, marcos de barras de vida y sombras profundas |
| **DeepIndigo** | `#191738` | Fondos de paneles modales, placas tácticas y muelle de combate |
| **NovvinAqua** | `#2BE0D8` | Energía de maná, identidad NOVVIN, sinergia Agua/Rayo, acentos de selección activa |
| **GoldStar / YuzuGold** | `#F6BA3A` | Títulos principales, botón CTA disponible, estrellas, coronas, combos críticos |
| **CoralCTA** | `#EC6E4C` | Botones de acción combativa, daño fuego, advertencias de jefe y furia |
| **SanctuaryMoss** | `#268662` | Acciones positivas, curación, naturaleza, botones de confirmación |
| **Cream / Parchment** | `#FFF7E6` / `#E9DEC4` | Tipografía principal y descripciones secundarias sobre superficies oscuras |

---

## 3. Identidad Visual de los 25 Personajes y Sistema de Rarezas

| Rareza | Color Marco | Silueta y Tratamiento Visual | Evoluciones (Etapas I–IV) |
|---|---|---|---|
| **Común** | Verde Jade (`#6CE0A8`) | Accesorios cotidianos del manantial (bambú, farol de yuzu, cristal de arroyo) | I Básico → II Capa → III Sombrero/Cresta → IV Forma Ascendida |
| **Rara** | Azul Aqua (`#48D6FF`) | Instrumentos/frascos/aura visible (guitarra de viento, matraces, corales) | Aura Aqua (`Etapa II`) + partículas en combate |
| **Épica** | Amatista (`#C47AFF`) | Armaduras rúnicas, lanzas eléctricas, escudos pétreos de silueta imponente | Aura Amatista (`Etapa III`) + mayor alcance y velocidad |
| **Legendaria** | Oro Solar (`#FFD35A`) | Halo radiante, coronas áureas y crestas animadas | Aura Oro Solar (`Etapa IV`) + estelas de impacto épicas |

### Roles Visuales y Semántica Elemental
- **Fuego (`#FF6B3D`):** Daño en área + **Quemadura (DoT)** — llamas doradas/carmín.
- **Agua/Hielo (`#42E8FF`):** Control + **Escarcha (Ralentiza + Fragilidad +15%)** — cristales cian.
- **Naturaleza (`#5CE08C`):** Precisión anti-jefe + **Brote Vivo (Velocidad / Maná)** — hojas y flechas esmeralda.
- **Rayo (`#FFD84D`):** Cadena multi-objetivo + **Electrocución** sobre enemigos mojados — arcos eléctricos cian-oro.
- **Roca (`#D4A36A`):** Aturdimiento en área + **Grieta (Rompe armadura +20%)** — ondas sísmicas ámbar.

---

## 4. Jefes Multifase del Capítulo 1

1. **Reina del Fango (`Reina del Fango` — Etapa `1-04`):** Silueta ancha con corona de lodo, armadura de barro (Fase 1), *Charco de Barro* que ralentiza una casilla del tablero (Fase 2) y rugido de furia interrumpible con Pulso Termal (Fase 3).
2. **Coloso Obsidiana (`Coloso Obsidiana` — Etapas `1-08` y `2-02`):** Arte propio pintado (`Resources/CapyStory/Enemies/ObsidianColossus.png`), **Escudo de Obsidiana** con barra violeta independiente (Fase 1), invocación de escolta + **Terremoto Sísmico** telegrafiado (Fase 2) y **Furia Volcánica** con ventana de vulnerabilidad crítica `1.5×` (Fase 3).

---

## 5. Lenguaje de Cosméticos Comerciales (6 Categorías en Boutique)

Todas las piezas de la **Boutique del Santuario** (`Resources/CapyV2/Cosmetics/`) siguen el mismo grosor de línea, sombreado cálido y lectura en miniatura:
1. **Skins de Capibara:** siluetas completas diferenciadas (*Arquero de la Luna*, *Samurái del Junco*, *Explorador Astral*, *Capitán Pirata Termal*).
2. **Sombreros y Accesorios:** superpuestos dinámicamente sobre la cabeza de Capi en el Lobby y Vitrina (*Corona de Yuzu Real*, *Sombrero de Hoja de Loto*, *Gafas de Sol Novvin*).
3. **Estelas VFX de Fusión y Crítico:** paletas y anillos de partículas reales en batalla (*Pétalos de Cerezo*, *Aurora Novvin*, *Llamarada Solar*).
4. **Emotes Interactivos:** burbujas expresivas con animación de rebote + audio propio en Lobby y victorias (*¡Yuzu Feliz!*, *¡A la Carga!*, *Siesta Termal*).
5. **Marcos de Perfil:** aros ornamentales pintados alrededor del Medallón en Lobby y Perfil (*Laureles de Bambú*, *Cristal de Escarcha*, *Corona Solar Legendaria*).
6. **Decoraciones del Refugio:** elementos vivos instalados en el paisaje del Lobby (*Fuente de Linternas Flotantes*, *Arco Torii del Manantial*).

---

## 6. Estándar Técnico de Texturas y Rendimiento (Moto G04)

- **Arte ilustrado UI / Cosméticos / Héroes / Jefes:** `ASTC_4x4` en Android (`StudioMobileOptimizer`), máx. `512–1024 px` según tamaño en pantalla, mipmaps desactivados en UI.
- **Arenas y fondos:** `ASTC_6x6`, con shaders GPU ligeros (`CapyFoliageWind`, `CapyWater2D`).
- **Respeto a Safe Area:** Todo texto, HUD y controles respetan `Screen.safeArea` y `androidMaxAspectRatio = 2.5`.
