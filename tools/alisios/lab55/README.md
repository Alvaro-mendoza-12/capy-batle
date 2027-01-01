# Lab 55 · Descenso y tiempos de cuadro

La instalación de prueba usa el paquete independiente `com.novvin.capybattle.l055`. El archivo de Alisios corresponde al contenido móvil de esta revisión. El ejecutable de Unity y las clases de Android proceden de la Lab 54. Las pruebas del motor de la isla no certifican la instalación, el rendimiento gráfico del teléfono ni la transición desde la cubierta.

## Reproducción

Desde la raíz del repositorio, con Godot 4.8 y datos de usuario temporales, ejecutar las siguientes pruebas. Para verificar el instalador se puede sustituir `--path "$PWD/godot_alisios"` por `--main-pack "$PWD/Alisios.zip"` después de extraer el archivo de assets del APK.

```sh
for nombre in torres informe
do
  datos=$(mktemp -d)
  XDG_DATA_HOME="$datos" godot --headless --path "$PWD/godot_alisios" \
    -s "$PWD/tools/alisios/lab55/$nombre.gd" -- --movil --partida --heroe=3 --modo=0
done
```

- `torres.gd` prueba cuatro trayectorias por cada una de las 63 bases y ocho plazas. Evita empezar dentro de la montaña. En la versión 54 hubo intersecciones en 26 de 284 recorridos. En la 55 hubo cero y todos los aterrizajes fueron válidos. El ensayo comprueba los volúmenes de simulación durante el descenso, no cada píxel del modelo ni la cámara.
- `informe.gd` activa el medidor con un toque, comprueba el descarte de toques cancelados y de intervalos en el mapa, y verifica tiempos por fase con muestras conocidas. Un intervalo de 1.500 ms debe seguir apareciendo como pico de 1.500 aunque la última categoría del histograma marque 1000+.

## Prueba en el teléfono

En la isla de espera, abrir Pausa, activar Medidor de FPS y pulsar Continuar. Tras aterrizar, abrir Ajustes, Imagen y FPS y Rendimiento por etapa. Repetir en Ligero a 30 FPS. El medidor se mantiene activo para que en la siguiente entrada incluya el puerto desde el principio. Solo se conserva la preferencia. La tabla se reinicia al comenzar una nueva ronda o al desactivar el medidor.

Los FPS se calculan con el número de intervalos dividido entre el tiempo observado. El percentil 95 se calcula por etapa en milisegundos redondeados. Los picos corresponden al fotograma más largo de cada etapa. El informe no estima la GPU ni la instalación o la carga de Unity. No se transmite la tabla fuera del teléfono.

Antes de producción quedan pendientes una compilación completa, pruebas de Unity, instalación y actualización con la firma de distribución, mediciones en el equipo objetivo y comprobaciones de cuenta, campaña y tienda.

