# Río Ámbar · Puente sur

Primera maqueta jugable del encargo visual de Oscar. Brasa parte de la orilla norte y cruza hacia las Ruinas. El árbol del primer plano enmarca el tablero. La torre y las islas suspendidas muestran tres distancias con niebla distinta de día y de ocaso. El vado queda al este del puente.

## Jugar

Abre `fuentes/` con Node.js 24 o posterior y ejecuta estos comandos.

```powershell
npm ci
npm run dev
```

Abre la dirección local que imprime Vite. Usa WASD para caminar, arrastra para orbitar, pulsa Espacio para saltar y haz clic para lanzar magia. **Recorrido** reproduce el cruce de diez segundos. **Ocaso** cambia la iluminación y **Ocultar interfaz** deja la vista limpia. Pulsa **H** para volver a mostrarla. En una pantalla táctil aparecen botones de dirección. Los botones **Salto** y **Magia** también admiten pulsación táctil.

## Material para revisión

- [Recorrido de día y de ocaso](vistas/recorrido.mp4), 26 segundos en 16:9. Cada toma contiene giro, marcha hacia las Ruinas, salto, recogida y lanzamiento.
- [Día](vistas/dia.jpg), [ocaso](vistas/ocaso.jpg) y [vista con controles y minimapa](vistas/controles.jpg).
- [Giro de Brasa](vistas/giro_brasa.jpg), numerado en pasos de 45°, y [ocho poses de marcha](vistas/poses_marcha.jpg) tomadas en intervalos de 0,1 s.
- [Plano de capas](plano.svg) y [manifiesto](manifiesto.json), con huellas, pivotes, costes y fotogramas de los eventos.
- [Fuente editable de geometría y poses](fuentes/escena.js) y [fuente del recorrido y la iluminación](fuentes/main.js).
- [Brasa](exportaciones/brasa.glb) y [escenario](exportaciones/rio_ambar.glb). Son exportaciones de revisión en glTF 2.0. El personaje lleva una jerarquía articulada de mallas rígidas con un clip de marcha en sitio. Salto, parpadeo, capa, gesto de lanzamiento, corriente y pluma se animan en la maqueta web.

## Escala, procedencia e integración

Un metro de la escena equivale a 50 unidades de la simulación. El tablero tiene el pivote en el centro de su cara transitable y Brasa lo tiene en el suelo entre las cuatro patas. En el tramo del cruce, `SkyWorld.Elevation` devuelve cero. `SkyRoyale.Bridges` define el tablero y `SkyRoyale.Rivers` define el agua. El ancho de dos metros del vado corresponde a la franja decorada con cantos. El borde de tormenta es una referencia visual lineal para el recorrido. En el juego, la zona se representa mediante su círculo de seguridad.

La geometría, los materiales y las poses son originales del lote. La paleta toma como referencia visual `Bazaar.png` del repositorio. Los modelos llevan colores de material y cero texturas. Los recursos de referencia del equipo quedan en sus ubicaciones originales. Three.js y Vite son dependencias MIT. Las exportaciones contienen geometría y materiales del lote, sin componentes de esos paquetes.

| Modelo | Triángulos visibles antes de recorte | Materiales | Nodos con malla |
| --- | ---: | ---: | ---: |
| Brasa | 4.836 | 11 | 45 |
| Entorno | 16.904 | 19 | 571 |

La cifra de nodos refleja el nivel de edición del prototipo. La variante móvil pendiente requiere agrupar elementos estáticos por material y capa, instanciar flora y reducir sombras antes de medir el rendimiento en un dispositivo. La revisión de vestuario y expresión usa una silueta articulada de baja complejidad. El esqueleto con pesos y el FBX para revisión de integración siguen pendientes.

Conservar el ancho del cruce, las rutas, la altura y los cruces del minimapa actual. Proponer el reemplazo visual del tablero y la pluma como primer intercambio. Alinear los apoyos y el foco de Brasa con la cámara de juego. Revisar las ruinas, la torre y la vegetación contra `SkyRoyale.Blocks` antes de usarlas como obstáculos. Adaptar la tormenta a la zona circular, conectar la pluma al botín real y comprobar ejes, importación de clips y metadatos en Unity antes de promover archivos a `Resources/Flight/Oscar/`.

## Verificación

En Edge se ejecutó el recorrido completo con ambas luces. Se comprobó el cruce por teclado en ambos sentidos, el vado con ralentización y regreso a terreno seco, la recogida, el salto y los cambios de luz e interfaz. Con la emulación táctil de Edge se comprobó el avance, la detención al soltar y el salto. La marcha emplea apoyos diagonales que retroceden una distancia igual al desplazamiento raíz durante la fase de apoyo en línea recta. Las láminas permiten inspeccionar el contacto, la capa y el rostro; la transición a saltos y giros necesita revisión cuadro a cuadro en el cliente.

Unity 6000.3.29f1 no estaba disponible en el equipo. Quedan pendientes la sesión en `ThermalGrove` como invitado con Brasa, la comparación en tiempo real con la cámara del cliente, el recorrido táctil en un dispositivo y las pruebas de rendimiento. Las imágenes y el vídeo son capturas de la maqueta web.
