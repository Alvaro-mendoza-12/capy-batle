# Arquero de Bambú · Concepto 2D

[Hoja de las cuatro formas](vistas/arquero_de_bambu_evoluciones.png), de izquierda a derecha. La flecha está preparada en la misma pose en las cuatro formas para comparar siluetas.

1. **Arquero de Bambú.** Pañuelo verde, túnica de lino, arco de bambú y carcaj de caña.
2. **Vigía del Junco.** Capucha verde y guante de arquero.
3. **Arquero de las Murallas.** Capa con ribete gris, arco reforzado y penacho rojo en el carcaj.
4. **Maestro del Primer Puente.** Manto partido, broche con forma de puente e inserto de madera en la empuñadura.

Concepto generado con la herramienta integrada de OpenAI. La [ilustración actual del arquero](../../../unity_project/Assets/_Project/Resources/CapyStory/Heroes/capi_archer.png) se usó como referencia de personaje. Los [nombres y elementos de las etapas](../../../docs/ELENCO_Y_EVOLUCIONES.md#arquero-de-bambú--daño-a-un-blanco) siguen el diseño del elenco.

## Sprites y animaciones del tutorial

[Cuatro formas](vistas/formas.png) · [Reposo](vistas/reposo.gif) · [Disparo](vistas/disparo.gif) · [Secuencia](vistas/tutorial.gif) · [Revisión](vistas/revision.png)

Las doce texturas de exportaciones son PNG RGBA con transparencia binaria. Cada celda mide 256 × 256 px y se dibuja a partir de una cuadrícula de 64 × 64 ampliada cuatro veces. Usar filtro Point, sin mipmaps y sin compresión con pérdida. Ancla de apoyo en (116, 232) desde arriba a la izquierda. El tablero usa RawImage con celdas cuadradas centradas. Coste conjunto de las doce texturas en RGBA32 sin mipmaps de 9 MiB.

La hoja de revisión muestra reposo, parpadeo, preparación y disparo sobre dos fondos. Los números 0–8 se repiten como 9–17 sobre el fondo oscuro. El manifiesto usa índices locales desde cero. El reposo de combate alterna 3060 y 140 ms. La guía de bienvenida usa su propio bucle a 5 fps. Los cuatro cuadros de preparación duran 65 ms cada uno a velocidad base. En el cuadro 4 se suelta la cuerda y Unity crea el proyectil aparte. Los cuadros 4 y 5 duran 120 ms cada uno. Los GIF redondean a centésimas y muestran la pose de suelta sin el proyectil externo.

Para regenerar los PNG y GIF ejecutar `node fuentes/animar.cjs` desde esta carpeta con FFmpeg disponible. La fuente transparente procede de la hoja original mediante el generador integrado de OpenAI. La herramienta reinterpretó detalles del original. El script separa las cuatro formas y redibuja por capas brazos, arco, cuerda y flecha del arquero inicial. Se usan recursos del proyecto y arte generado para este lote.

Revisión local de márgenes, alfa y apoyos completada. Pendiente probar en Unity con [AnimateArcher](../../../unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Archer.cs) y [FrameStripLibrary](../../../unity_project/Assets/_Project/Scripts/Animation/FrameStripPlayer.cs). Para la integración, los sufijos idle y attack corresponden a CapyV2/Anims y las evoluciones a CapyStory/Evolutions. La aprobación y activación del lote corresponden al equipo de integración.

## Animaciones de las tres evoluciones

[Reposo](vistas/reposo_evoluciones.gif) · [Disparo](vistas/disparo_evoluciones.gif) · [Comparación animada](vistas/evoluciones.gif) · [Hoja de poses](vistas/evoluciones.png)

En la hoja, las filas corresponden al Vigía del Junco, al Arquero de las Murallas y al Maestro del Primer Puente. Las columnas 1–2 muestran el reposo y las columnas 3–8 el disparo. Las tiras PNG con sufijos evo2, evo3 y evo4 usan la misma cadencia y el mismo anclaje que la forma inicial. Los seis archivos tienen transparencia binaria y margen comprobado en los 24 cuadros. Se han redibujado los brazos y las armas sobre las bases de cada traje. El fotograma de suelta deja el vuelo de la flecha al cliente.

Para activar las animaciones en combate, integración debe seleccionar el par de tiras idle y attack según la etapa del arquero. Los GIF comparativos son vistas de revisión. La temporización de juego por cuadro figura en el manifiesto.

### Prompt de extracción

> Background extraction only. Return the very same four pixel art capybara archers in one wide single row on REAL TRANSPARENT ALPHA background. Preserve all four poses, faces, bows, arrows, costume details, chunky pixel art, original square pixels and coloration as exactly as possible. Remove the cream background and ALL shadows on the floor. Empty spaces between bowstring and bow must also be transparent. Keep characters isolated, no overlap, generous clear separation between each, all tips of arrows visible, dark crisp outlines, no glow, no text, no new content.

## Prompt de generación

> Use case: stylized-concept. Design ONE landscape character lineup art sheet for Capy Battle, consisting of exactly four full-body game character concepts on the same baseline, evenly spaced from left to right, pale solid parchment backdrop with very subtle flat pixel grounding shadows. The attached original portrait is only a reference for the capybara identity, olive medieval palette and archer theme; redesign as authentic cute 2D pixel art for a medieval fantasy game. All four are the SAME small anthropomorphic capybara: broad blunt square muzzle, tiny round ears, warm cinnamon brown fur, tiny dark curious eyes, short legs, same height, same proportions and same right-facing 3/4 idle stance, holding one unmistakable curved bamboo recurve bow at rest and wearing a back quiver. True classic sprite look, coarse visible consistent square pixel grid, stepped silhouettes, crisp flat clusters, limited colors, no antialiasing, no painting, no texture, no 3D. Each figure looks like a carefully handcrafted roughly 58-pixel-tall game sprite enlarged with nearest-neighbor. Distinguish the silhouettes at thumbnail size. Left to right gear: I Arquero de Bambú, unhooded, cream linen shirt, simple olive neckerchief, plain pale green bamboo bow and reed quiver. II Vigía del Junco, prominent moss green pointed hood with little capybara ears still peeking, short mantle and single brown leather archery glove, same reed quiver and bamboo bow. III Arquero de las Murallas, short slate green watch guard cloak with muted blue-gray trim and small squared leather shoulder pad, bamboo bow visibly reinforced with dark wood at the handle, a noticeable short rust-red feather plume attached to the top of the quiver (not on the head). IV Maestro del Primer Puente, experienced archer in long dark forest green split mantle with restrained amber embroidered edges and small bridge-shaped clasp, curved bamboo bow with a clearly distinct weathered warm oak bridge-plank inlay in its grip, simple veteran quiver with rust feather retained. Humble craft and practical medieval kit, no flashy powers or gold-plated armor. Four forms isolated with enough empty space around each, generous margins, no scenery, no decorations, no panels, no typography, no text, no numbers.
