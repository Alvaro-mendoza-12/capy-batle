# Productos para Google Play

El identificador de Capy Battle en Android y Play Console es `com.novvin.capybattle`. El catálogo de Unity está en `unity_project/Assets/_Project/Resources/CapyData/shop_and_gacha.json`. **Recarga** muestra las seis cantidades de gemas. **Mercado** muestra el paquete de bienvenida y el pase.

| ID del producto | Tipo de compra | Contenido | Precio base en Perú |
| --- | --- | --- | ---: |
| `pack_welcome_099` | No consumible | 300 gemas, 5.000 de oro y Capi-Caballero Rayo | S/ 5 |
| `pass_noads_299` | No consumible | Pase Sin Anuncios con beneficios de cofre y reanimación | S/ 12 |
| `gems_handful_099` | Consumible | 60 gemas, 120 en la primera compra | S/ 3 |
| `gems_bag_199` | Consumible | 150 gemas, 300 en la primera compra | S/ 6 |
| `gems_bag_499` | Consumible | 420 gemas, 840 en la primera compra | S/ 10 |
| `gems_bag_999` | Consumible | 950 gemas, 1.900 en la primera compra | S/ 16 |
| `gems_chest_2100` | Consumible | 2.100 gemas, 4.200 en la primera compra | S/ 22 |
| `gems_chest_5500` | Consumible | 5.500 gemas, 11.000 en la primera compra | S/ 30 |

La tabla recoge los importes de referencia del proyecto. El precio que el jugador confirma procede de Google Play. Si ese precio cambia antes de abrir el pago, el jugador debe volver a confirmar. En Windows se pueden consultar las cantidades y las bonificaciones. Los pagos están deshabilitados.

## Activación en Android

El cliente necesita una sesión NOVVIN vinculada y activa. La respuesta autenticada de `GET /v1/games/capy-battle/purchases` debe incluir los derechos de la cuenta y `checkoutReady: true`. Los adaptadores de referencia y PostgreSQL devuelven ese valor si el entorno del servidor tiene `CAPY_PLAY_CHECKOUT_ENABLED=true` y puede obtener un token OAuth de Android Publisher. Un servidor anterior que omita ese campo mantiene desactivadas las compras nuevas. La verificación de recibos ya pagados funciona independientemente de ese interruptor.

La disponibilidad de OAuth por sí sola no verifica los permisos sobre la aplicación ni el estado de publicación de los productos. Prueba el flujo en un canal interno antes de habilitarlo para jugadores. Consulta la [integración de NOVVIN](../backend/novvin-capy-service/PURCHASE_FULFILLMENT.md), las [recomendaciones de Google sobre verificación](https://developer.android.com/google/play/billing/security) y el [identificador de cuenta ofuscado](https://developer.android.com/reference/com/android/billingclient/api/BillingFlowParams.Builder).

## Vinculación y prueba interna

1. Usa un AAB firmado en un canal de pruebas de la aplicación y cuentas de prueba de licencia.
2. El puente nativo de Google Play Billing 8.3 consulta los ocho ID y habilita el botón cuando Play ofrece la opción de compra.
3. Valida el token en el servidor con la API de Google Play. Asocia cada compra con la cuenta del jugador y, en una sola transacción, registra el token y concede el producto. Lleva el bono de primera compra por cuenta y por SKU.
4. En Android, Unity espera una respuesta verificada para el mismo producto y la misma cuenta. Guarda el contenido y la huella del token en el perfil antes de consumir o confirmar. Conserva las credenciales de Play exclusivamente en el servidor.
5. Prueba compras aprobadas, canceladas, pendientes, repetidas y restauradas. Comprueba en dos dispositivos que los consumibles se conceden una vez y que el pase vuelve a aparecer al restaurar.

[Opciones de compra y ofertas](https://developer.android.com/google/play/billing/one-time-product-multi-purchase-options-offers) · [Probar Google Play Billing](https://developer.android.com/google/play/billing/test)

## Firma para una compilación de Google Play

El APK de pruebas se instala directamente y usa la clave de depuración de Unity. El AAB de vista previa permite verificar el contenido ARM64 con bundletool y también está firmado con la clave de depuración. Para Google Play crea un AAB con el perfil `-capyPlayRelease` y la clave de carga correspondiente a la app en Play Console. Verifica primero que el identificador sea definitivo y que el código de versión aún pueda usarse en esa ficha. [Play App Signing](https://support.google.com/googleplay/android-developer/answer/9842756) · [Subir un Android App Bundle](https://developer.android.com/studio/publish/upload-bundle)

En el entorno privado de compilación configura `CAPY_UPLOAD_KEYSTORE` con una ruta absoluta y `CAPY_UPLOAD_ALIAS` con el alias de carga. Inyecta `CAPY_UPLOAD_STORE_PASSWORD` y `CAPY_UPLOAD_KEY_PASSWORD` desde la configuración de secretos. La compilación falla si falta un valor o si se usa la clave de depuración conocida. El archivo de claves debe quedar fuera del proyecto.

```powershell
& 'D:/Unity/Editors/6000.3.29f1/Editor/Unity.exe' -batchmode -nographics -quit `
  -projectPath 'E:/CapyMergeDefense_Project/unity_project' -buildTarget Android `
  -executeMethod CapyMergeDefense.EditorTools.BuildPlaytest.Run `
  -capyPlayRelease -capyBuildOutput 'E:/CapyMergeDefense_Project/playtest/CapyMergeDefense-Play.aab'
```

Prueba ese paquete firmado en Play Console. Las cuentas personales nuevas pueden requerir una prueba cerrada antes de solicitar acceso a producción. Mientras la facturación siga inactiva, Recarga y los paquetes comerciales siguen siendo vistas de catálogo. El Vestidor conserva el canje de skins con el saldo de gemas guardado. [Pruebas para cuentas personales nuevas](https://support.google.com/googleplay/android-developer/answer/14151465) · [Protección de la facturación](https://developer.android.com/google/play/billing/security)
