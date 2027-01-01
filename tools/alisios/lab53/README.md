# Bosque de Ámbar · Lab 53

En Galería elige a Kiro para ver Loto del alba y pulsa Iniciar partida. Durante los 15 segundos de espera en Puerto Brisa, toca **Explorar Ámbar** debajo de **Embarcar ahora**. La práctica libre usa el héroe seleccionado. Embarcar o dejar pasar el tiempo mantiene la ruta de Battle Royale y sus bots locales.

El tramo está en Alisios, en torno a (786, −504). El sendero, las raíces, la vegetación y las rocas usan la posición de los obstáculos del mapa. El detalle disminuye hacia el borde del sector. Los tres ajustes gráficos cambian la densidad de vegetación. En calidad baja, Kiro usa una versión ligera del efecto.

## Recursos y pruebas

El archivo Ambar.bin contiene cuatro canales de 384 × 384 para el sombreado y la distribución de las plantas. Está incluido en el proyecto. Para regenerarlo desde la raíz con NumPy y SciPy instalados se puede ejecutar

    python3 tools/alisios/lab53/campo.py

La prueba con Godot 4.8 comprueba el botón táctil, la cancelación, el personaje, 261 puntos del camino, la vegetación en los tres niveles de calidad y el efecto de Kiro.

    godot --headless --path godot_alisios -s PruebaAmbar.gd -- --movil --partida --heroe=4 --modo=1

## Android

La compilación completa de Unity incluye los recursos en Alisios.zip. El instalador de laboratorio reutiliza el reproductor y la transición de Lab 52 y sustituye el paquete de Alisios. Se instala por separado con el identificador com.novvin.capybattle.l053. Las pruebas sin pantalla no miden el rendimiento de la GPU del teléfono.
