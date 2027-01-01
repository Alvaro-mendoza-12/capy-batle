# Capy Battle · Lab 52

Esta versión separa el emparejamiento de la ilustración de carga. El contador de tres segundos se puede arrastrar y cancelar. Las partidas siguen siendo locales con bots.

## Compilación de Unity

El proyecto completo usa UnityPlayerActivity y la llamada de siete argumentos a CapyAlisiosActivity.launch. El personaje sigue animado en la cubierta. El script de compilación incluye la portada y la fuente de Flight en los recursos de Android. La pantalla de carga permanece visible hasta que Godot dibuja la isla o se detecta un fotograma en su superficie.

## Compatibilidad con el reproductor de Lab 51

Solo el instalador de prueba que reutiliza el reproductor antiguo necesita CapyDeckActivity como actividad inicial. El reproductor antiguo desactiva el modelo al iniciar e invoca la llamada de seis argumentos. Este adaptador guarda en memoria un fotograma anterior a la pulsación, rechaza el retrato si está vacío y lo descarta al abrir la isla. Si falta la imagen se usa la ilustración del juego. Al cancelar, pausa y reanuda el reproductor anterior para liberar el botón. En una compilación completa de Unity no se necesita el adaptador.

## Pruebas

Para repetir las pruebas de la partida desde la raíz se usa Godot 4.8 y el comando siguiente.

    python3 tools/alisios/verificar_cubierta.py

Las pruebas de la interfaz en tests/DeckTest.java usan JUnit 4.13.2 y Robolectric 4.14.1 con Android 14 y gráficos nativos. Se ejecutan sobre las clases Java de la transición y el adaptador de laboratorio. Se necesita PortWide.png como ../cubierta.png y testassets.zip con las siguientes entradas de unity_project/Assets/_Project/Resources/Flight.

- assets/Embarque.png contiene Cover.png.
- assets/Embarque.ttf contiene BarlowCondensed-ExtraBoldItalic.ttf.
- assets/Barlow-OFL.txt contiene OFL.txt.

La prueba del retrato genera el rectángulo negro observado en 1536 × 686. Se comprueban la cancelación normal, la pulsación en el último instante, el reintento, el envío del héroe y del modo, la práctica y el arranque lento. El ensayo usa un anfitrión simulado. Falta comprobar la captura y la reanudación de Unity en un teléfono real.
