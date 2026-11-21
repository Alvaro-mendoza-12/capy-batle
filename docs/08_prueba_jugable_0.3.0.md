# Capy Merge Defense 0.3.0

## Primera partida

1. Abre el juego y espera la entrada de **Sello de Junco**, el nombre provisional del estudio. El juego entra al refugio automáticamente.
2. Pulsa **Defender el cristal** e invoca dos capis. Combínalos arrastrando uno sobre el otro o tocando ambas casillas.
3. Pulsa **Pulso termal** y toca un punto del camino. Afecta a los enemigos cercanos y tarda 14 segundos de partida en recargarse. Puedes mover y fusionar capis mientras se recarga.
4. En el refugio, abre **Mapa** y elige **Jugar horda**. Cuenta las oleadas superadas, presenta un caimán élite cada cinco y guarda tu récord en el dispositivo.
5. En **Festival**, recoge 180 de oro después de tres fusiones del día. El objetivo se renueva a medianoche UTC. **Equipo** abre las mejoras y el santuario. **Tienda** muestra el catálogo de prueba con las compras inactivas.

## Verificación

- 8 pruebas de EditMode y 16 de PlayMode. Incluyen cinco campañas completas, 50 reinicios, 300 enemigos durante diez minutos simulados, un fotograma inicial lento, recarga y pausa del pulso, horda y cobro único del festival.
- En el Game View vertical de Unity probé Horda y apunté un pulso que alcanzó a dos enemigos. En Windows comprobé el refugio y el acceso al festival. Instalé la APK final en un emulador Android 15 y verifiqué el arranque, dos invocaciones, una fusión por arrastre y el pulso sobre un enemigo. De allí salen las capturas de la comparación.
- Unity 6.3 LTS, Blender 5.2.2 LTS, Windows x64 y APK de prueba Android para ARM64 y x86_64. El APK usa firma de depuración.
- La campaña y la horda de esta versión transcurren en Aguas de Junco. La presentación usa renders 3D de Blender y fotogramas animados en Unity. Faltan la validación en teléfonos físicos, los demás biomas y modos, y activar Google Play Billing.
- La 0.2.0 conserva sus compilaciones. Las fuentes de Unity y Blender quedaron respaldadas en D:\Unity\CapyQA\ArtPass\Baseline-0.2.0.

[Comparación visual](../playtest/Comparacion-visual.html) · [Dirección artística](./ART_DIRECTION.md) · [Resultados de pruebas](../playtest/qa-0.3.0/)
