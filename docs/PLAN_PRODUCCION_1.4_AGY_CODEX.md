# Plan Maestro de Producción 1.4+ · Acuerdo Antigravity + Codex (Novvin Games)

**Fecha:** 21 de noviembre de 2026  
**Estado:** Sistema de Evolución 4 Etapas, Duelo de Liga PvP, Asedio Solar (estilo PvZ), Pase del Santuario, Skins y Recarga de 6 Niveles implementados en código (`E:\CapyMergeDefense_Project`).  
**Propósito:** Alinear a **Antigravity** (sistemas de progresión, combate, clima, audio y QA geométrico) con **Codex** (arte cuadro por cuadro, escenarios, empaquetado visual y flujo de tienda) para llevar *Capy Merge Defense* a un ecosistema móvil comercial de larga retención listo para producción.

---

## 1. Benchmark Verificado de Retención y Ritmo a Largo Plazo

Con base en investigación real del mercado móvil (*Clash Royale*, *Rush Royale*, *Evo Defense*, *Random Dice*, *Brawl Stars*):

- **Por qué un juego comercial NO debe completarse en un día:**
  - En *Clash Royale* y *Rush Royale*, llevar un mazo competitivo al máximo toma **meses** y completar toda la colección con evoluciones/talentos toma **1 a 3 años** de juego activo diario.
  - La retención D7 / D30 depende de combinar **metas cortas** (misiones diarias, cofres de 8 horas, duelos de 3 min), **metas medias** (Pase de Temporada de 30 días, escalar de Liga Bronce → Plata → Oro → Amatista → Leyenda) y **metas largas** (evolución visual de cartas en 4 etapas mediante *Esencias de Evolución* limitadas por día y fragmentos acumulados).
- **Aplicación directa en Capy Merge Defense v1.4.0:**
  - **Esencias de Evolución (`evolutionEssence`):** Moneda escasa de largo plazo con tope diario de **3/día en Liga** + recompensas del **Pase del Santuario** y **Asedio Solar**, evitando que un jugador termine las evoluciones en una sola tarde.
  - **Curva de Evolución de 4 Etapas por Carta (`PlayerProgression.cs`):**
    - **Etapa I — Básico / Aprendiz:** Nivel 1 (equipamiento inicial, p. ej. *Capi-Hielo con bastoncito básico*).
    - **Etapa II — Capa / Manto (+20% poder):** Requiere **Nivel 3 + 12 fragmentos + 600 oro + 2 esencias**.
    - **Etapa III — Sombrero / Corona (+45% poder + cadencia):** Requiere **Nivel 6 + 30 fragmentos + 1.800 oro + 5 esencias**.
    - **Etapa IV — Supercapibara Ascendido (+75% poder + alcance + cadencia):** Requiere **Nivel 9 + 65 fragmentos + 4.500 oro + 10 esencias**.

---

## 2. Ecosistema de Modalidades Diversas (Más Allá de un Solo Portal)

| Modalidad | Inspiración Comercial | Mecánica Diferencial Implementada |
|---|---|---|
| **Campaña** | Tower Defense clásico | Ruta perimetral, capítulos progresivos y desbloqueo de 25 combatientes. |
| **Oleada de Cartas + IA** | *Clash Royale* / *Rush Royale* | 3 carriles frontales, mano táctica de 4 cartas, barajar y Comandante IA opcional. |
| **Duelo de Liga (`ArenaDuel`)** | *Rush Royale* PvP / Trophy Road | Competencia directa contra rival IA escalado a tu Liga; **fusionar rango 2+ envía presión al rival** y da Trofeos + Esencias. |
| **Asedio Solar (`LaneSiege`)** | *Plants vs. Zombies* | 3 barricadas independientes (3/3 vidas c/u) + **orbes solares tocables en pantalla (+18 maná)** que premian atención activa. |
| **Dos Torres / Coop. Local / Crecida** | *Kingdom Rush* / Co-op | Doble carril, dos torres, apoyo aliado J2 y variantes rápidas. |
| **Asalto de Jefes / Contrarreloj / Horda** | *Brawl Stars* / Arcade | Jefes con rugido interrumpible, meta cronometrada de 90 s (16 invasores) y supervivencia infinita. |
| **Biomas de Evento (Valle Nevado, Selva, Cañón)** | Live-Ops estacional | Reglas, clima visual (`BiomeAtmosphere`) y música/ambiente propios por bioma. |
| **Casa de las Termas + Memoria + Paisajes** | *Clash of Critters* / Metajuego acogedor | Mascota viva, Panda Rojo desbloqueable, decoración, minijuego de memoria y 3 paisajes de inicio. |

---

## 3. Contratos de Arte Cuadro por Cuadro para Codex (Auto-Carga Lista en Código)

El código de `v1.4.0` **ya detecta y reproduce automáticamente** las siguientes hojas de sprites cuadro por cuadro en cuanto Codex las genere y empaquete (sin romper nada si todavía no existen):

### A. Evoluciones Visuales de 4 Etapas (`Resources/CapyStory/Evolutions/`)
- **Convención de nombres:** `<unitId>_evo2.png`, `<unitId>_evo3.png`, `<unitId>_evo4.png` (tira horizontal estricta de **4 fotogramas cuadrados**, fondo transparente, mismo contorno `#2C1C3A` que `CapyV2/Anims`).
- **Prioridad 1 — `capi_frost` (Capi-Hechicero de Hielo):**
  - `capi_frost_evo2.png` (**Etapa II · Capa Azul**): Capibara hechicero con una nueva capa tejida azul-aguamarina con broche de cristal Novvin, lanzando escarcha con su bastón (4 fotogramas: prepara → levanta bastón → libera ráfaga celeste → recupera).
  - `capi_frost_evo3.png` (**Etapa III · Sombrero Glacial**): Mismo hechicero con capa elegante Y gran sombrero puntiagudo de mago azul adornado con cristales de hielo brillantes, bastón tallado más grande (4 fotogramas de conjuro).
  - `capi_frost_evo4.png` (**Etapa IV · Supercapibara Glacial Ascendido**): Supercapibara mágico levitando levemente sobre runas de hielo con manto real estrellado, sombrero/corona de cristal brillante y aura menta-violeta Novvin (4 fotogramas épicos).
- **Prioridad 2 — `capi_archer` (Capi-Arquero de Bambú):**
  - `capi_archer_evo2.png` (**Capa de Explorador**), `capi_archer_evo3.png` (**Capucha con Penacho Real**), `capi_archer_evo4.png` (**Supercapibara Arquero Dorado con arco luminoso**).

### B. Nivel 0 de Recarga de Gemas (`Resources/CapyStory/Lodge/OfferTier0.png`)
- **Ya cableado en `PortraitMatch.Market.cs` (`base_gems < 100`) y `shop_and_gacha.json` (`gems_handful_099`, 60 gemas):**
- **Prompt sugerido para Codex:** *Isolated storybook mobile game shop icon on transparent background: a small neat handful of just 3 sparkling cut turquoise-and-violet crystal gemstones resting together (no bag, no box, no chest), crisp cel-shading with dark plum `#2C1C3A` outline, matching the progressive scale before the 150-gem pouch, 420-gem box, 950-gem open chest, and 2,100/5,500 animated chests.*

### C. Skins Animadas de Capi (`Resources/CapyStory/Skins/`)
- **Ya desbloqueables y equipables en `Eventos → Liga y Skins`:**
  - `Guardia Real Novvin` (150 trofeos o Pase Nv 2)
  - `Abriguito Invernal` (Valle nevado o Pase Nv 4)
  - `Dorado del Manantial` (400 trofeos o Pase Nv 6)
- Actualmente muestran tinte/aura distinta; si Codex añade tiras de 4 fotogramas para cada skin, se enchufan en `ApplyEquippedSkinVisual()`.

---

## 4. Puerta de Calidad de Producción (QA Automatizado)

Se añadió `Tests/PlayMode/UiLayoutAuditPlaytest.cs` que audita matemáticamente **cada pantalla activa** verificando:
1. **Cero solapamientos** entre botones visibles de la misma capa (tolerancia <= 6 px).
2. **Centrado y márgenes seguros** dentro del lienzo `1080×1920`.
3. **Tamaño táctil mínimo móvil** (`>= 54×50 px`) en cada botón interactivo.
