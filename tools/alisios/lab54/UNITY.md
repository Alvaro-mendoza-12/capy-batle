# Cambios pendientes de compilación completa

El instalador de laboratorio conserva los binarios de Unity y del puente Android anteriores. Los cambios en AlisiosDeck.cs, CapyAlisiosActivity.java y la economía de campaña solo entrarán en una compilación nueva del proyecto completo.

- Comprobar la restauración de la textura transparente al volver del segundo plano y abrir la galería. En el paso de Android a Godot se verifica una muestra de la superficie antes de retirar la ilustración de embarque. Cancelar y repetir con carga lenta y pérdida de foco.
- En la campaña, la sexta invocación mantiene su coste de 70 y el precio deja de crecer al llegar a los 180 de maná disponibles. La mejora máxima no ofrece otro nivel. El cambio no afecta las compras ni las recompensas fuera de línea.
- Desde la raíz, ejecutar `python3 tools/alisios/lab54/verificar_economia.py` y luego las pruebas de Unity, incluida FullManaAlwaysPaysForTheNextSummonEvenAfterThirteenUnits. La comprobación estática no ejecuta C#.

Verificar una compilación Android interna con ambas escenas antes de considerar una publicación. Quedan pendientes la validación visual, las compras de prueba, el perfil en el servicio de destino y las mediciones en Android.
