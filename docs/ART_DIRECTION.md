# Aguas de Junco · Dirección artística

El mundo parte de unas termas de agua turquesa rodeadas de sauces, travertino y tejados de terracota. El refugio se ve en tres cuartos para distinguir la casa de baños, la pasarela y el manantial. La vista superior de la arena permite seguir los intrusos y colocar aliados sin perder de vista los doce pedestales.

## Referencias y decisiones

- **Evo Defense.** En la captura de batalla, la tropa se distingue de los controles. En Capy, el camino de arenisca rodea las plataformas de caliza. Invocar, mejorar y disparar el Pulso termal comparten una bandeja al alcance del pulgar. [Ficha oficial en Google Play](https://play.google.com/store/apps/details?id=com.evodefensetd.gp)
- **Clash of Critters.** La captura del campamento muestra un edificio protagonista, recorridos entre decoraciones y criaturas que dan escala a la escena. El refugio de Capy usa esos principios con una casa de baños, un puente de cedro y tres capis que descansan y caminan por turnos. [Ficha oficial en Google Play](https://play.google.com/store/apps/details?id=com.farlightgames.pgame.gp)
- **Capy Merge Defense 0.2.0.** La aplicación abría en la arena. Las casillas rectangulares y los controles compartían colores con el fondo. La 0.3.0 abre en el refugio, separa las acciones de combate del paisaje y usa pedestales redondos con más contraste. [Comparación visual](../playtest/Comparacion-visual.html)

## Recursos

| Recurso | Fuente editable | Uso en Unity |
| --- | --- | --- |
| Refugio | blender_pipeline/art/junco_refuge.blend | Render vertical ortográfico |
| Arena diurna | blender_pipeline/art/thermal_grove_sun.blend | Render vertical alineado con el recorrido |
| Marcha y enemigo blindado | blender_pipeline/art/junco_walks.blend | Ocho fotogramas por ciclo |
| Capis y caimán | blender_pipeline/art/capybara_units.blend | Secuencias de reposo, ataque y reacción |
| Sello de Junco | PortraitMatch.Refuge.cs | Marca provisional animada |
| Nunito | Google Fonts, SIL Open Font License | Tipografía con licencia junto a la fuente |

El arte se modela y renderiza en Blender. Unity compone los planos y anima los personajes en una vista 2.5D. Los fondos conservan la proporción 9:16 y el HUD se ajusta al área segura. [Fuente Nunito y licencia](https://github.com/google/fonts/tree/main/ofl/nunito)

Revisé el Particle Pack gratuito de Unity. Esta versión usa efectos y sonidos propios. [Particle Pack en Unity Asset Store](https://assetstore.unity.com/packages/vfx/particles/particle-pack-starter-assets-127325)
