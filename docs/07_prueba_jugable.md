# Capy Merge Defense 0.2.0

## Abrir la versión de prueba

- **Windows.** Extrae toda la carpeta del ZIP y abre `CapyMergeDefense.exe`. Conserva los archivos y carpetas que acompañan al ejecutable.
- **Android.** Instala el APK en un teléfono Android 7.1 o posterior compatible con ARM64. El APK de prueba también incluye x86-64 para emulador.
- **Unity.** Abre `unity_project` con el Editor 6000.3.29f1 y pulsa **Play** en la escena `ThermalGrove`.

## Recorrido para una primera partida

1. Pulsa **Empezar defensa** e invoca dos arqueros. Puedes conservar ambos, arrastrar uno sobre el otro para fusionarlos o tocar primero la unidad y luego la casilla de destino. Si fusionas tus últimos atacantes, el resultado siempre conserva un atacante.
2. Usa el maná de enemigos y oleadas para invocar y mejorar el nivel de invocación. Coloca atacantes cerca del sendero y tótems junto a las unidades que quieras acelerar.
3. Prueba **Pausa** y **Continuar** cuando haya enemigos visibles. En Windows también puedes usar Esc. Si vuelves al refugio desde la pausa, recibes las recompensas ya ganadas.
4. Vence al caimán de la décima oleada para desbloquear el capítulo siguiente y ganar 100 gemas. Si el caimán llega al cristal, la defensa termina en derrota aunque queden vidas.
5. En **Refugio → Santuario**, usa las gemas para obtener fragmentos. En **Refugio → Equipo**, usa oro y fragmentos para subir de nivel a las unidades. Cierra y vuelve a abrir el juego para comprobar la persistencia.
6. Abre **Tienda** para consultar el catálogo previsto para Google Play. La facturación y la sincronización de perfiles con un servidor quedan pendientes de integrar con los servicios de publicación.

## Pruebas automáticas

Las pruebas de Unity cubren costo de invocación, cofre offline, tiradas y garantía, fusiones válidas e inválidas, mejora permanente, recuperación de un perfil dañado, diez oleadas con cinco semillas, pausa y reintentos. La prueba de carga simula 300 enemigos y 12 atacantes durante diez minutos de juego. Las mediciones de FPS, temperatura y autonomía requieren un teléfono físico.

La compilación de prueba pasó 21 casos en Unity (8 EditMode y 13 PlayMode), incluidas 50 derrotas y reinicios consecutivos y tres partidas que recuperan maná después de la primera fusión. La comprobación del ejecutable de Windows cubrió invocación, fusión con dos pulsaciones y pausa. En el APK instalado en el emulador Android 15 se comprobó el arrastre de dos arqueros, la creación de un atacante de rango 2 y la recuperación de maná. La carpeta `playtest` incluye una captura de esa partida.

Para informar un fallo, anota el dispositivo, la oleada y los pasos para repetirlo. Una captura del tablero o del mensaje ayuda a localizarlo.
