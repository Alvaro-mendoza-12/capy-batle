# Capy Merge Defense 1.3.0

## Probar la versión

- **Modos** tiene siete entradas entre Defensa y Desafíos. Contrarreloj exige vencer a 16 invasores y conservar el cristal hasta el final de los 90 segundos. Campaña tiene un límite de ocho minutos, Horda de seis, Asalto de jefes de cuatro y los demás modos principales de cinco. Los límites cuentan tiempo de juego.
- **Equipo → Colección** muestra 25 combatientes. Los ocho capibaras originales conservan sus roles. Las 17 especies nuevas se habilitan entre los capítulos 2 y 5. Sus ataques o habilidades tienen cuatro fotogramas dibujados por especie y usan las reglas de combate del juego.
- **Inicio → Paisajes** permite elegir Aguas de Junco, Aldea nevada o Playa del Sol. La elección queda guardada en el dispositivo. En la playa Capi juega solo a intervalos y puedes repetir la jugada tocándolo. La pelota usa 12 fotogramas, el oleaje utiliza ocho y la nevada utiliza cuatro.
- **Gemas** abre Recargas directamente. Hay cinco tamaños, de 150 a 5.500, y dos cofres con seis fotogramas cada uno. Comprar muestra el estado del servicio dentro de la misma pantalla.

## Referencias de diseño

Se tomó de Brawl Stars la idea de explicar cada modo por su objetivo de victoria y por el tiempo. En Capy se aplicó al contraste entre cuota contrarreloj, campaña, apoyo local y defensa de dos objetivos. Se conservaron los escenarios, iconos y personajes propios. [Modos de Brawl Stars, Supercell](https://supercell.com/brawlstars/en/)

## Publicación y pagos

Esta entrega es para pruebas. El APK usa firma de pruebas. Para Google Play, la publicación requiere generar un AAB con la clave de subida registrada. [Firma de aplicaciones, Android Developers](https://developer.android.com/studio/publish/app-signing)

La activación de compras queda para la fase de tienda. Se conservan los tres SKU existentes y se añaden gems_chest_2100 y gems_chest_5500 como productos de catálogo. El pago real requiere registrar esos productos, leer precios localizados de Google Play, entregar la compra tras verificar su token en el servidor y probar compras pendientes y reintentos en el canal interno. [Integración de Google Play Billing](https://developer.android.com/google/play/billing/integrate), [Verificación de compras](https://developer.android.com/google/play/billing/security)
