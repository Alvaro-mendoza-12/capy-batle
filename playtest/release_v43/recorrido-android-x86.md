# Recorrido de invitado en Android

El 26 de noviembre de 2026 se probó la actualización de la versión 42 a la 43 (`2.0.0-beta.20`) y se repitió el recorrido de Acequias con el APK definitivo sobre el mismo invitado. Android 16, API 36, seleccionó la biblioteca nativa `x86_64` para `com.novvin.capybattle`. El emulador tenía una pantalla de 480 × 1040 píxeles y 220 dpi.

El APK definitivo y la copia instalada tuvieron el mismo SHA-256, `2b36e63012be8b7867e02a024cfab1c457e30ac70aeeb0111798e3323dec8067`. Las tres capturas corresponden a ese archivo.

| Paso | Interacción observada | Resultado |
| --- | --- | --- |
| 1 | Abrir el juego como invitado después de actualizar | El refugio mostró a «Guardián de Junco», nivel 1, y sus accesos de navegación. [Captura del refugio](android-x86-01-refugio.png) |
| 2 | Tocar **Modos**, abrir **Huerto**, deslizar la lista hacia arriba y tocar **Acequias del huerto** | Se abrió el tablero con 27 giros. Después de diez toques, el contador marcó 17 y el agua alcanzó la segunda columna. [Captura del cauce](android-x86-02-acequias.png) |
| 3 | Terminar el circuito con 18 giros en total | Aparecieron «¡El huerto florece!» y 9 giros sobrantes. El texto «Semilla de esta semana recogida» confirmó que se conservaba la recompensa concedida en el recorrido anterior. [Captura de victoria](android-x86-03-victoria.png) |

En el primer recorrido (SHA-256 `d31031bd92e01c30b6b684d45d538799b8577cf5da870d376fec5e72c39c9054`), Acequias anunció «+1 semilla de tómbola» tras la victoria. «Volver a jugar» abrió el reto de nuevo y la × devolvió a la lista. En Taller frutal, un deslizamiento continuo sobre cuatro yuzus sumó la primera receta. Cuatro toques sobre arándanos completaron la segunda. Al agotarse el tiempo apareció «Derrota», «2 de 3 recetas servidas» y «Sin premio en este intento».

En ambos recorridos el proceso mantuvo su PID desde el refugio hasta la victoria. Los registros disponibles contenían cero excepciones de ejecución del juego y cero eventos `am_crash` o `am_anr` del paquete durante las pruebas.

El emulador usó SwiftShader y OpenGL ES 3.0. En el arranque bajo carga se mostró un aviso de espera de Android System UI. Las capturas y los resultados corresponden a este emulador.
