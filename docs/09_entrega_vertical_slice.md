# Capy Merge Defense 0.4.0 · Aguas de Junco

La entrega abarca el refugio y una arena en dos modos. El refugio reúne campaña, mapa, equipo, festival, tienda, cofre y ajustes. La mascota y sus dos compañeros se animan sobre una ilustración original. Los retratos distinguen ocho clases por su silueta, vestimenta y herramienta.

En la arena, el camino de terracota rodea las doce losas. Los avisos presentan ranas rápidas, cangrejos acorazados, polillas que resisten el aturdimiento, hondistas que retrasan los ataques y escarabajos élite que quitan dos vidas. La Reina del Fango tiene retrato de entrada, barra propia y una fase más rápida al llegar a la mitad de su vida. El pulso, las fusiones, el daño al cristal y las recompensas tienen señales visuales y sonoras.

## Probar la entrega

1. Abre la compilación y elige **Defender el cristal**. Invoca dos capis iguales y fusiona tocando las dos casillas o arrastrando entre ellas. Al seleccionar a un atacante, el círculo dorado muestra su alcance.
2. Pulsa **Pulso termal** y toca el camino cuando haya enemigos cerca. En **Mapa → Jugar horda** la reina aparece cada cinco oleadas.
3. En el refugio, revisa **Equipo** para las mejoras, **Festival** para el premio diario y **Ajustes** para el sonido. La tienda muestra el catálogo con las compras inactivas.
4. Para tomar una captura desde Unity, inicia Play Mode y pulsa **F10**. La imagen se guarda en la carpeta playtest/capturas.

## Pruebas

Pasaron 8 pruebas EditMode y 18 PlayMode. Incluyen cinco campañas completas, 50 reinicios, la aparición escalonada de enemigos, el guardado, la recarga del pulso y la defensa con un piromante desde una losa interior. La prueba de carga de combate procesó 300 enemigos durante diez minutos simulados.

El Game View sirvió para verificar el acceso a campaña, la invocación y la fusión por toques. Abrí la aplicación compilada de Windows e instalé la APK de prueba en Android 15 emulado. Allí comprobé el alcance al seleccionar una unidad, la fusión por arrastre, el pulso y el acceso a Horda. Las capturas de la comparación salen de la APK.

La 0.3.0 conserva sus compilaciones y sus capturas. La copia de sus fuentes Unity está en D:\Unity\CapyQA\Story\Baseline-0.3.0.

Las animaciones 2D actuales usan poses, escala y desplazamiento. Quedan pendientes ciclos dibujados cuadro por cuadro, nuevos biomas, integración de compras y pruebas en teléfonos físicos.

[Antes y después](../playtest/Comparacion-0.4.0.html) · [Dirección artística y referencias](./art_direction_and_benchmark.md) · [Indicaciones de producción](../art_pipeline/Prompts.md)
