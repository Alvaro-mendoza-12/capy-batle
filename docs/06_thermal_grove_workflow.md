# Aguas de Junco

Abre `unity_project` como proyecto existente en Unity `6000.3.29f1`. La escena de la defensa está en `Assets/_Project/Scenes/ThermalGrove.unity`. El menú **Capy Merge Defense → Preparar escena de Aguas de Junco** regenera la escena y actualiza las copias de los catálogos que se incluyen en el juego.

La configuración inicial de Android usa orientación vertical, ARM64 e IL2CPP. El identificador provisional de la aplicación se documenta en `05_google_play_products.md`.

En **Play**, pulsa **Empezar defensa**. Invoca con maná, arrastra dos capibaras idénticas del mismo rango para fusionarlas y mejora el nivel de invocación durante la partida. La décima oleada trae al Caimán de Obsidiana.

## Arte editable

- `blender_pipeline/art/thermal_grove.blend` contiene el escenario, el sendero, el portal y el cristal.
- `blender_pipeline/art/capybara_units.blend` contiene las ocho capibaras de la defensa, el mapache y el caimán.
- Para regenerar el arte, ejecuta `generate_thermal_grove.py` y `generate_capybara_rigs_and_anims.py` con Blender en segundo plano. Abre `capybara_units.blend` y ejecuta `render_frame_by_frame_sheets.py`. Los PNG de Unity se exportan a `Assets/_Project/Resources/CapyArt`.
- El origen del escenario está en el centro del lienzo de 1080 × 1920. Cada unidad de Blender corresponde a 100 píxeles del escenario. Actualiza los puntos de la ruta y las posiciones de casillas en `PortraitMatch.cs` si los mueves en el archivo de Blender.

## Verificación

En **Window → General → Test Runner**, ejecuta **EditMode** y **PlayMode**. Las pruebas del Editor cubren el costo de invocación, el límite del cofre, la garantía del gacha y la fusión. La prueba PlayMode usa 250 enemigos para verificar que la ruta avanza y los enemigos se desactivan al llegar.
