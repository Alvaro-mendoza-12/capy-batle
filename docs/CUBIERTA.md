# Validación de Cubierta y Alisios

## Recorrido de referencia

La entrada es la escena ThermalGrove de Unity. La presentación del estudio, el acceso como invitado y el perfil de NOVVIN continúan disponibles. La guía de defensa aparece al entrar por primera vez en campaña. La ilustración de fondo de la cubierta horizontal se preparó a partir de la referencia del proyecto. Los elementos interactivos, el aviador, las mascotas y la vista 3D son capas separadas.

La prueba Play Mode `DeckOpensAlisiosAndShowsAllSevenEquippedModels` recorre la galería, inspecciona las armas, equipa a Lila, abre el mapa de campaña, vuelve a cubierta, cancela un cambio y comprueba la selección al iniciar. Simula la entrega al motor de la isla. Para validar la transición real hace falta instalar el APK.

## Android con Unity Build Automation

El repositorio se descarga desde la raíz de `main`. La carpeta del proyecto de Unity es `unity_project`. Los directorios hermanos `godot_alisios` y `docs/licencias` deben estar presentes. Para la beta 45 se usa Unity 6000.3.29f1, destino Android, IL2CPP, ARM64, salida APK firmada para pruebas y la escena habilitada `ThermalGrove`. Se conservan los ajustes de perfil, economía y campaña. La firma de subida a Google Play se gestiona por separado.

El procesador de Unity comprueba el punto de entrada y los recursos. Durante la compilación empaqueta Alisios. Al terminar verifica que el APK o AAB conserve los dos motores, IL2CPP, las licencias y el contenido íntegro de la isla. Una prueba de instalación debe usar el APK. La app se identifica como `com.novvin.capybattle`.

## Pruebas reproducibles de la isla

Con Python 3.10 o posterior y Godot 4.8 en el PATH, ejecuta desde la raíz del repositorio.

```sh
python tools/alisios/verificar_cubierta.py
```

El verificador lee los modelos de Unity y comprueba la estructura de los vértices, pesos, índices, poses y nombres. Empaqueta los datos de la isla en un directorio temporal y ejecuta pruebas sin pantalla contra ese archivo. Incluye los tres modos, la práctica del ave, el aterrizaje, las colisiones, el HUD táctil, el botín, una partida individual y una de escuadras con bots. Con `--solo-modelos` comprueba solo los recursos de la galería. Los conversores `deck.py` y `armas.py` se usan si cambian los GLB. Los archivos convertidos ya están incluidos.

## Rendimiento

En Android, el primer inicio usa calidad baja con un límite de 30 FPS. Los ajustes se pueden cambiar. Se mantiene la simulación a pasos de 1/24 s y se prepara una sola imagen por fotograma. Se conservan las posiciones, el inventario y la IA de los rivales fuera de vista. Los esqueletos adicionales se crean al aproximarse. En la distancia se simplifica la malla del terreno y el agua. Los mapas de alturas que usan los jugadores y los bordes de las parcelas se mantienen.

La prueba de relieve contrasta las siete caras de cada una de las 2775 rocas del bosque y los bordes de 512 sectores de terreno y agua. Las cifras de triángulos comparan el conjunto completo de ambas superficies, sin contar los personajes, la vegetación o las casas. Los tiempos de una ejecución sin pantalla no miden los FPS del móvil.

La calidad baja escalona la actualización de las poses de locomoción a más de 32 metros. Conserva la frecuencia de la simulación, la posición, la orientación, las acciones y el jugador observado. Si el rendimiento cae durante dos intervalos seguidos de 1,5 segundos, la escala 3D baja un nivel (62 %, 55 %, 49 %). Tras cinco intervalos estables recupera detalle. La interfaz mantiene su resolución.

Para medir en un teléfono con ADB ejecuta `python tools/measure_android_frames.py prueba-isla --serial NUMERO --seconds 30` una vez en tierra. Repite desde cubierta con otro nombre de archivo. Se registra la actividad en primer plano y se descartan mediciones con cambio de superficie para evitar mezclar los dos motores.

## Comprobación pendiente en un Android físico

- Abrir la app en frío, entrar como invitado y comprobar que se ve la cubierta completa con el recorte de cámara del teléfono.
- Equipar a Lila, cerrar la app y volver a abrirla. Comprobar el modelo, el giro y los botones en ambas orientaciones disponibles.
- Saltar, planear y aterrizar junto a una roca. Correr alrededor, apuntar y girar la cámara. Revisar el contador de FPS en vuelo, en el pueblo y durante un poder.
- Volver desde pausa y desde la pantalla de resultados. Comprobar el audio, la selección y que el resultado solo se acredita una vez. Repetir el acceso a la isla en la misma sesión.
