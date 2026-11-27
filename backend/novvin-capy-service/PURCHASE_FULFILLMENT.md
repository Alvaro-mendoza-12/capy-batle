# Entrega de compras de Capy Battle en NOVVIN

El servicio de Capy Battle entrega al juego el contenido de cada compra después de verificarla con Google Play. El servidor de producción comparte la API Express y PostgreSQL de NOVVIN. El módulo que se instala en esa API está en [postgresql/capy-battle-purchases.js](postgresql/capy-battle-purchases.js). La implementación bajo `src/` se usa para el servicio de referencia con SQLite.

## Contrato con Android

`POST /v1/games/capy-battle/purchases/verify` requiere una sesión de juego vinculada. Por cada recibo aceptado devuelve `status` (`granted` o `already_granted`), `sku`, `orderId`, `grantedGems`, `grantedGold`, `grantedUnitId`, `noAdsUnlocked`, `isFirstRecharge`, `verifiedByServer` y la hora del servidor. Una compra pendiente continúa pendiente en Play. Unity guarda el premio y el identificador del recibo antes de solicitar a Play que lo consuma o confirme.

El puente Android vincula las compras nuevas con el SHA-256 en hexadecimal minúsculo del texto UTF-8 `capy-battle:` seguido del identificador estable del jugador. El servidor lo compara con el identificador de cuenta que devuelve Google. Conserva los pedidos de v42 que ya estaban verificados y pueden carecer de ese campo. Los reintentos del mismo recibo recuperan exactamente el importe y el propietario originales. Las operaciones concurrentes adquieren un bloqueo por recibo y otro por cuenta y producto dentro de una transacción PostgreSQL.

Cada uno de los seis tamaños de recarga duplica sus propias gemas en la primera compra de la cuenta. El estado de los pases y el historial de bonificaciones se consultan en todo el registro. La pantalla de historial devuelve las últimas 200 compras. Para restaurar una bienvenida previamente confirmada por Play en otro dispositivo, el cliente recupera sus beneficios permanentes y la mascota. Los saldos gastables regresan mediante el guardado en la nube. En v42 algunas compras de invitados podían consumirse solo en el dispositivo. Recuperar el saldo de esas partidas requiere su guardado anterior.

## Comprobación del 27 de noviembre de 2026, UTC

| Comprobación | Resultado observado |
| --- | --- |
| Catálogo, HTTP desde el mini PC tras el despliegue | Google Play devolvió los ocho productos con la opción `compra` que solicita el cliente, estado `ACTIVE` y disponibilidad `AVAILABLE` en Perú. |
| Paquetes de gemas | 60, 150, 420, 950, 2100 y 5500 gemas base. El catálogo incluye además la bienvenida y el pase sin anuncios. |
| Cliente → NOVVIN dentro de la red Tailscale | La URL configurada en Unity devolvió 200 en `/ready` y en el reloj de Capy desde el PC. Las rutas privadas de perfil y compras devolvieron 401 al invitado. |
| Acceso desde Internet | Tras un fallo temporal de negociación TLS, el 443 se recuperó. El reloj de Capy respondió 200 desde Perú y Estados Unidos por HTTPS en 443 y 8443. El cliente Android usa el segundo puerto como reserva del mismo servidor. |
| Inicio de sesión | La solicitud de Capy con PKCE S256 devuelve el consentimiento en el origen web de NOVVIN. Chrome mostró el acceso de invitado, y las sondas externas recibieron el HTML nuevo. Una cuenta sintética completó el intercambio de un solo uso en PostgreSQL aislado. La comprobación en Android con una cuenta real sigue pendiente. [Consentimiento y recuperación](NOVVIN_SSO_WEB.md) |
| Evidencia histórica agregada | PostgreSQL registraba un intercambio SSO completado con el callback móvil, anterior a esta entrega. El registro de pedidos de Capy Battle contenía cero transacciones, incluidas las revocadas. Quedan pendientes el retorno a la aplicación Android candidata y la compra de licencia de extremo a extremo en la pista. |
| Códigos de versión en Play | La consulta de APK generados devolvió 200 para el AAB 37 y 404 para 42 y 43. La API de informes estaba deshabilitada para esta cuenta. Confirmar el código más alto cargado, incluidas las cargas pendientes, requiere la vista de App Bundle Explorer en Play Console. |
| Entrega y restauración | SQLite/HTTP pasó las ocho pruebas de integración. PostgreSQL 17/Express pasó los tres escenarios de integración sobre el archivo exacto de producción, con verificador Google simulado y base local desechable. |
| Cliente Android | El puente JNI compiló con Android 36 y BillingClient 8.3.0. `javap` confirmó las firmas que invoca Unity. |

La prueba PostgreSQL cubre dos recargas simultáneas y un reintento, la validación del vínculo, la bienvenida de v42, la restauración de un pase y la conservación de la bonificación tras 205 pedidos y un reembolso. Las comprobaciones de catálogo y del inicio de sesión en producción se realizaron sin cobrar ni consultar pedidos de clientes. La liquidación completa con Play requiere una compra de prueba de licencia en la versión instalada desde la pista de Google Play. [Pruebas oficiales de facturación](https://developer.android.com/google/play/billing/test)

## Instalación y recuperación

El 27 de noviembre se instaló la revisión `91844c59f377f1e1ed4b5213912178bcbb9233a62a927625622811f49458c181` (SHA-256 del archivo). En el mini PC la ruta es `/home/alvaro/conectate-local-fallback/api/src/capy-battle-purchases.js`. En el contenedor es `/usr/src/app/src/capy-battle-purchases.js`. La imagen `novvin-api:capy-purchases-20261127-91844c59` incorpora el archivo sobre la imagen previa. Compose mantiene esta referencia al recrear el servicio `api`. El SHA-256 anterior era `b4ff200e9656291b4116054767c842a6f79d2a234ffadf97eb647c212fcfa28e`. Ambas copias coincidían antes del cambio y coinciden con la revisión nueva después.

La imagen de consentimiento posterior conserva este mismo módulo de compras. Para revertir ambas entregas hay que revertir primero el consentimiento y después la imagen de compras. Cada script comprueba el archivo actual, el selector de Compose y la salud del servicio. [Orden de recuperación](NOVVIN_SSO_WEB.md)

```sh
bash /home/alvaro/novvin-capy-releases/20261127T012257Z-purchases-91844c59/rollback.sh
```

Para reproducir las pruebas, ejecuta `npm test` desde este directorio. Para el módulo de producción configura `CAPY_TEST_PG_URL` con la conexión a una base local llamada `capy_checkout_qa` en `127.0.0.1`, y `CAPY_TEST_NOVVIN_API` con la ruta a la carpeta `api` del servicio NOVVIN con sus dependencias instaladas. Ejecuta `npm run test:postgres`. Las pruebas cargan los módulos auxiliares de NOVVIN, crean esquemas temporales, inician Express en puertos asignados por el sistema y eliminan los esquemas al finalizar.

El contrato de Google y la secuencia de entrega pueden consultarse en la documentación de [ProductPurchaseV2](https://developers.google.com/android-publisher/api-ref/rest/v3/purchases.productsv2), [consulta del catálogo](https://developers.google.com/android-publisher/api-ref/rest/v3/monetization.onetimeproducts/list) y [gestión de compras](https://developer.android.com/google/play/billing/integrate).
