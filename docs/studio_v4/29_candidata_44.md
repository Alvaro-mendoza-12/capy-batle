# Capy Battle 44 · interfaz, identidad y Android

La versión 2.0.0-beta.21 parte de `4a4f11b` en `main`. La revisión precedente cubre las ramas, veinte pantallas, el arco de campaña, once actividades del huerto, los objetivos por nivel y las mediciones originales en Android. En la 44 se repitieron los recorridos afectados por los cambios de presentación y se ejecutó la suite completa. [Auditoría integral de la 43](28_auditoria_integral_v43.md)

## Refugio y navegación

El refugio dibuja la continuación del paisaje hasta los bordes de las pantallas altas. En la versión anterior faltaba el `CanvasRenderer` de esa capa. El jugador conserva la posición de los controles dentro del área segura. La marca dorada de la barra inferior sigue ahora la pestaña que se ha abierto. [Captura comparada a 720 × 1612](../../playtest/release_v44/refugio-pantalla-alta.jpg)

Unity deja de presentar las secciones cubiertas por una página opaca. Cuando se abre el vestidor, el mercado conserva su selección y el refugio suspende las animaciones que quedan debajo. La X devuelve el control a la pantalla anterior. La confirmación de una compra sí deja ver el artículo por detrás. Atrás descarta primero la confirmación y conserva la ficha. [Vestidor antes y después](../../playtest/release_v44/vestidor-comparado.jpg) · [Regresión de toque y navegación](../../unity_project/Assets/_Project/Tests/PlayMode/HubRenderingPlaytest.cs)

| Recorrido del mismo invitado | Llamadas de dibujo v43 | Llamadas de dibujo v44 |
| --- | ---: | ---: |
| Mercado, pestaña Paquetes | 97 | 38 |
| Vestidor abierto desde Mercado | 116 | 30 |
| Mercado, pestaña Canjes | 93 | 32 |
| Regreso al refugio animado | 70 | 74 |

La tabla muestra la mediana de 24 fotogramas en Unity tras ocho de calentamiento. Las dos compilaciones usan la misma ruta y la misma cámara de 720 × 1612. En el vestidor se contaron 213 gráficos visibles en la 43 y 60 en la 44. El refugio volvió a dibujar la ilustración en los márgenes y el indicador de navegación. La animación del refugio introduce variación entre las tomas. El contador mide trabajo de renderizado del editor. La medida física de referencia de la 43 fue de 37,67 FPS en el recorrido combinado de vestidor y canjes. [Contadores de las cuatro vistas](../../playtest/release_v44/render-mercado.csv) · [Mediciones de la 43 en el Moto G04](../../playtest/release_v43/moto-g04-medidas.json) · [Optimización de UI de Unity](https://unity.com/how-to/unity-ui-optimization-tips)

Gemini Neon de Antigravity propuso verificar una confirmación translúcida sobre una ficha y comprobar el foco táctil al volver. El recorrido reveló un fallo en el orden de Atrás. La prueba abre Mercado → Boutique → aspecto → confirmación, cancela con Atrás y toca la X mediante el `GraphicRaycaster` del juego. Verifica también que la página cubierta queda excluida de los impactos.

## Mercado y guardianes

El acceso desde el vestidor también abre las recargas y deja al catálogo de Play indicar la moneda y el precio. Seis tarjetas muestran los tamaños de recarga, desde 60 hasta 5.500 gemas. Cada tamaño indica su primer bono y toma el precio localizado de Google Play. Al abrir Bienvenida o el pase se ven el personaje, las cantidades o los beneficios correspondientes. Los canjes muestran su coste y el cupo que queda. Las pruebas simularon un precio peruano y comprobaron el estado de acceso como invitado. [Prototipo previo](../../playtest/release_v44/prototipo-mercado.png) · [Fichas finales, fuentes y capturas](../../playtest/release_v44/mercado.md)

NOVVIN entrega un retrato PNG de 256 × 256 cuando la cuenta utiliza un avatar de vídeo. El acceso al retrato del juego exige una sesión del propietario y el permiso correspondiente. El cliente actualiza el nombre y el retrato al reanudar, evita mezclar imágenes entre cuentas y conserva el apodo local al salir. El servidor de producción respondió por los dos accesos HTTPS. La verificación de conversión usó un vídeo sintético. [Despliegue y reversión](../../backend/novvin-capy-service/NOVVIN_SSO_WEB.md) · [Verificación de recargas](../../backend/novvin-capy-service/PURCHASE_FULFILLMENT.md)

Basalto incorpora percusión de piedra y brasas. Eclipse emplea campanas y ambiente astral. Cada terreno tiene una respuesta propia al activarlo. Nueve archivos nuevos completan los cinco biomas. Los ocho casos de audio recorren cambios de escenario, oleadas de jefe, pausa, volumen y movimiento reducido. [Escuchar los cinco biomas en veinte segundos](../../playtest/biome_audio/cinco_biomas.wav) · [Auditoría de los archivos originales](../../playtest/biome_audio/README.md)

## Comprobaciones

| Entorno | Resultado |
| --- | --- |
| Unity 6000.3.29f1, PlayMode con GPU | 166 de 166 |
| Unity 6000.3.29f1, EditMode con servidor local de prueba | 54 de 54 |
| Backend SQLite | 8 de 8 |
| PostgreSQL aislado, identidad y facturación | 10 de 10 |
| Transporte e identidad de Unity ejecutados en Mono | 8 de 8 |
| Detección de ADB y selección de la ventana del juego | 6 de 6 |

Los nombres y resultados de las 220 pruebas de Unity se conservan en CSV. La utilidad de Android localiza el SDK de Android Studio y puede reutilizar el servidor que posee el USB. En esta PC el Moto G04 respondió en el puerto 5038 mientras el 5037 daba una lista vacía. La herramienta descarta la pantalla de bloqueo al medir. [Resultados de Unity](../../playtest/release_v44/pruebas-unity.csv) · [Herramienta de medición](../../tools/measure_android_frames.py) · [ADB en Android Studio](https://developer.android.com/tools/adb)

## Android y entrega

La carpeta de entrega es `D:/Respaldo_CapyBattle_Seguro/CapyBattle_SubirPlayStore/`. Los tres paquetes contienen el mismo código y los mismos recursos. Entre las dos compilaciones, Unity añadió 62 espacios al final de campos vacíos en catorce metadatos de importación. Al reproducir ese cambio se obtuvieron las dos huellas de origen esperadas. El AAB para la tienda usa la misma clave de carga que la versión 40. El APK del Moto tiene un identificador independiente y el APK de pruebas generales admite tanto ARM64 como x86_64.

| Archivo de entrega | Tamaño en bytes | SHA-256 |
| --- | ---: | --- |
| `CapyBattle-Play-2.0.0-beta.21-v44.aab` | 90 595 365 | `45ce1b76bb679964d580b23c9f7ce0e32adc1336ddab34e4df179de9f6dbc912` |
| `CapyBattle-Playtest-2.0.0-beta.21-v44.apk` | 110 599 902 | `3e32e85e1f056a4763540fcdb210dccddd6adc1cfd0aa16bf6311b877ed59655` |
| `CapyBattle-QA-paralela-2.0.0-beta.21-v44.apk` | 90 672 910 | `eab231ec9386554c03e4f903b6c3ea04be803490b0d92525f15aa7e63b79cb51` |

El manifiesto del AAB declara `com.novvin.capybattle`, versión 44, SDK objetivo 36, Google Play Billing 8.3.0, Internet y el retorno `capybattle://auth/callback`. Se validaron la firma, los módulos mediante `bundletool` y los segmentos de las siete bibliotecas nativas ARM64 para páginas de 16 KiB. [Verificación de la compilación](../../playtest/release_v44/paquetes-android.txt) · [Requisitos de API objetivo de Google Play](https://support.google.com/googleplay/android-developer/answer/11926878) · [Compatibilidad Android con páginas de 16 KiB](https://developer.android.com/guide/practices/page-sizes)

A partir de ese AAB, `bundletool` generó y seleccionó los APK divididos para dos configuraciones simuladas de ARM64. En Android API 25, inglés y 420 dpi estimó 89.875.536 bytes de descarga. En API 34, español de Perú y 320 dpi estimó 89.891.341 bytes. El paquete base y la biblioteca de la arquitectura estuvieron presentes en ambas selecciones. También se obtuvo la configuración real del Moto G04 por USB. Con API 34 y 280 dpi, el mismo AAB seleccionó ambos paquetes y estimó 89.891.341 bytes de descarga. [Comprobación local de paquetes con Android Studio](https://developer.android.com/tools/bundletool) · [Calendario de versiones de Google Play Billing](https://developer.android.com/google/play/billing/deprecation-faq)

En el Moto G04 con Android 14, el instalador de paquetes confirmó la candidata 44 y la beta 37 de Play como aplicaciones independientes. El SHA-256 de la copia ARM64 leída en el teléfono coincidió con la entrega. El USB respondió primero en el puerto ADB 5038 y después en el 5037. La comprobación reutiliza el transporte que enumera el dispositivo.

## Campaña y canjes en Android 16

El invitado abrió el cofre del refugio en la 43 y recibió 384 de oro. Instalamos la 44 sobre aquella partida y al abrirla seguía en 1-01 con los mismos 384 de oro, cero gemas y doce frutas. Desde Mercado entramos al vestidor, volvimos con Atrás y abrimos las seis recargas desde la ficha del aspecto. El botón llevaba al catálogo sin adelantar un precio en soles. [Partida antes y después de actualizar](../../playtest/release_v44/android-partida-actualizada.jpg) · [Comparación de Mercado](../../playtest/release_v44/android-mercado.jpg) · [Del vestidor a las recargas](../../playtest/release_v44/android-vestidor.jpg)

Probamos la cancelación y después confirmamos la Cesta Agrícola del Huerto por 320 de oro de la partida. El recibo mostró ocho frutas y una semilla. El saldo pasó a 64 de oro y veinte frutas. El límite diario pasó de dos cestas disponibles a una. [Recibo y saldo tras el canje](../../playtest/release_v44/android-canje.jpg)

También instalamos el paquete base y el de ARM64 generados desde el AAB firmado. Para instalarlos localmente se firmaron los dos APK de prueba con la clave de depuración. Comparamos sus huellas con los archivos instalados. Android 16 ejecutó el código ARM64 mediante su capa de traducción. En el nivel 1-01, el invitado invocó arqueros y llegó a la Reina del Fango con el cristal a 1 de 10. Completó las tres oleadas en 1 min 32 s, derrotó a 17 enemigos y consiguió una estrella, 226 de oro, siete fragmentos y cuatro frutas. Se desbloquearon el Piromante de Yuzu y el nivel 1-02. Tras cerrar el proceso y arrancar en frío, el refugio mostraba 290 de oro, nivel de guardián 2 y el botón para jugar 1-02. [Combate y victoria con el AAB](../../playtest/release_v44/android-distribucion.jpg) · [Refugio tras reiniciar el proceso](../../playtest/release_v44/android-guardado-tras-reinicio.png)

Durante los 329 segundos del recorrido con el APK x86_64 y los 385 segundos con los paquetes ARM64, Android registró cero cierres inesperados y cero bloqueos de la aplicación. El registro de los procesos del juego tampoco mostró errores de Unity ni de AndroidRuntime en esos intervalos. Android resolvió el enlace completo `capybattle://auth/callback` hacia la actividad de Unity.

En el vestidor, el emulador con renderizado por software presentó 49 intervalos en 18,10 s en la 43 (2,71 FPS) y 279 en 18,44 s en la 44 (15,13 FPS). El percentil 95 pasó de 573,50 a 120,53 ms. Las pruebas se hicieron en arranques distintos y con carga variable en la PC. El Moto G04 tenía la pantalla bloqueada después de instalar la 44. Su última medición física de fotogramas corresponde a la 43. [Mediciones y registros de Android 16](../../playtest/release_v44/emulador-android16.json) · [Intervalos de presentación](../../playtest/release_v44/emulador-fotogramas.csv)

## Pruebas de cuenta y distribución

La cuenta de servicio del mini PC pudo consultar los ocho productos activos en Perú. El servidor duplica la primera recarga de cada tamaño, registra su orden y reconoce un reintento. Las pruebas de PostgreSQL y SQLite comprobaron la entrega y el historial con pedidos controlados. La prueba de cierre comercial consiste en vincular una cuenta NOVVIN desde Android, comprobar en el juego su nombre y su retrato y completar un pedido con una cuenta de prueba de licencia de Google. Para el paquete de 60 se esperan 120 gemas en la primera compra de ese tamaño. Al reabrir el juego el pedido debe figurar una vez en el historial con el mismo saldo ya abonado. La variante paralela usa un identificador propio. El flujo de facturación de la tienda corresponde a `com.novvin.capybattle`. [Pruebas de Google Play Billing](https://developer.android.com/google/play/billing/test) · [Entrega y restauración en NOVVIN](../../backend/novvin-capy-service/PURCHASE_FULFILLMENT.md)

## Historial de código

| Commit | Cambio |
| --- | --- |
| `f80c8c8` | Música, ambiente y sonidos de terreno en los cinco biomas |
| `d44a4b3` | Retrato y nombre de la cuenta NOVVIN |
| `2af7dcb` | Páginas a pantalla completa, foco táctil y paisaje en pantallas altas |
| `76255f1` | Fichas de bienvenida, pase, recargas y canjes |
| `e70eef0` y `003863b` | Detección del Moto y captura de fotogramas en Android 14 y 16 |
| `ba03a74` | Acceso al precio regional desde el vestidor |
