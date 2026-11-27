# Vinculación de Capy Battle con NOVVIN

El 27 de noviembre de 2026 a las 02:31 UTC se desplegó el consentimiento de Capy Battle en la web que mantiene la sesión de NOVVIN. El flujo se abre desde el juego, primero intenta la aplicación NOVVIN compatible y ofrece el navegador como alternativa. [Página de vinculación](https://conectate.tail9b267c.ts.net/app/capy-battle/authorize)

## Recorrido

1. Unity genera un verificador PKCE S256, `state` y `nonce`. La API devuelve un identificador de solicitud y una URL en el origen permanente. El cliente valida el origen, el identificador, la ruta y el esquema móvil antes de abrirlos.
2. La página comprueba el estado, caducidad y permisos de la solicitud. Con la cookie HttpOnly de la sesión habitual de NOVVIN obtiene la identidad activa. El invitado puede abrir el login oficial y regresar. La página muestra el nombre de la cuenta antes de ofrecer **Autorizar** y **Cancelar**.
3. Al confirmar se comprueba que la cuenta siga siendo la misma. El botón de regreso solo admite el callback de Android o el puerto local de Windows con el estado original. Unity intercambia el código de un solo uso por la sesión del juego.

La API usa HTTPS en el puerto 443 de `conectate.tail9b267c.ts.net`. Si falla, la beta comprueba el reloj público en el puerto 8443 de ese mismo nombre antes de usarlo. El navegador de autorización usa 443, donde está desplegado el login. El cliente también verifica la firma P-256 y la caducidad de los anuncios DNS de NOVVIN para orígenes permanentes. Los túneles anónimos reciclables se descartan. La capa de transporte rechaza las redirecciones de solicitudes con datos de sesión.

## Pruebas

| Comprobación | Resultado |
| --- | --- |
| Internet desde Lima y Estados Unidos | El reloj respondió 200 en 443 y 8443. Lima y Los Ángeles recibieron desde redes independientes el HTML nuevo de consentimiento por 443. |
| Chrome con un perfil nuevo y conexión forzada a una IP pública del Funnel | El navegador cargó la página, JavaScript y CSS y mostró la opción de iniciar sesión en NOVVIN. La solicitud PKCE conservó el estado original. La sesión web y las compras exigieron autenticación. |
| PostgreSQL 17 y Express aislados | Una cuenta sintética aprobó el permiso, intercambió el código por una sesión del juego y recibió su nonce. Un verificador incorrecto y un segundo uso del código fueron rechazados. También se probaron cancelación, cambio de cuenta y callback inválido. |
| Cliente de Unity | Seis pruebas en Mono de Unity cubren la firma y caducidad, el 443 normal, el 8443 de reserva, la elección de servidor, el consentimiento y un HTTP 307 real entre dos puertos locales. El puente Android se compiló contra SDK 36. |
| Componentes compartidos | Nginx validó la configuración antes y después de activar la ruta exacta. Portada, login, mensajes y juegos conservaron los mismos bytes. El SHA-256 del módulo de compras siguió siendo `91844c59f377f1e1ed4b5213912178bcbb9233a62a927625622811f49458c181`. |

La comprobación de un regreso al juego desde una cuenta real en Android y la compra con instrumento de licencia de Play siguen pendientes. No se realizó ningún cargo.

## Nombre y retrato en Inicio y Perfil

El 27 de noviembre de 2026 a las 03:40 UTC se desplegó el retrato de NOVVIN para Capy Battle. El almacenamiento de NOVVIN admite fotos, GIF y vídeos. Unity necesita una imagen estática que pueda decodificar. El servicio de Capy solicita al lector de almacenamiento la vista previa publicada y la convierte en un PNG de 256 × 256. [Conversión del retrato](postgresql/capy-battle-avatar.js)

`GET /v1/games/capy-battle/profile` conserva `linked` y `profile` e incluye `user` con los valores actuales. Los permisos `profile:read` y `avatar:read` gobiernan por separado el nombre y la foto. `GET /v1/games/capy-battle/profile/avatar` obtiene el retrato del propietario de la sesión de juego. Una sesión ausente recibe 401, la falta de permiso de foto recibe 403 y una foto retirada recibe 404. El PNG lleva `Cache-Control: private, no-store`. La API sigue aceptando clientes v43, que ya envían su sesión al descargar una ruta relativa del mismo origen.

El cliente v44 consulta el perfil al reanudar. Un cambio de referencia o la retirada de la foto se aplica al recibir el perfil. Si NOVVIN sustituye el contenido de una misma URL, se vuelve a descargar a partir de diez minutos o al sincronizar manualmente. Al cerrar sesión se desvinculan la textura y el nombre de Inicio, Perfil y la galería. El jugador conserva su apodo editable y puede elegir un retrato de personaje.

| Verificación del 27 de noviembre | Resultado |
| --- | --- |
| PostgreSQL 17, Express y Sharp | Diez pruebas aprobadas al ejecutar ambas suites. Incluyen autorización de un propietario sintético, retiro y actualización de la foto, falta de permiso, rechazo de almacenamiento privado y regresión de compras. |
| Imagen de servicio candidata | FFmpeg generó un MP4 sintético y extrajo una vista previa WebP. El conversor de producción la entregó como PNG 256 × 256. |
| HTTPS por las dos IP públicas del Funnel | Ambas IP en 443 y 8443 presentaron certificado válido. El reloj respondió 200. El perfil y el retrato sin credenciales respondieron 401. El consentimiento y el login respondieron 200 en 443. |
| Cliente de Unity en Mono | Ocho pruebas aprobadas. Se comprobaron el límite de dimensiones, los orígenes permitidos, el uso del token solo en la ruta privada, el nombre y las seis regresiones del transporte. |

En Unity Test Runner, `NovvinPortraitAndNameRefreshInBothViewsAndClearAtLogout` recorre Inicio y Perfil, cambia el nombre y retira el retrato en el servidor local de pruebas, reanuda y cierra la sesión. La confirmación en un Android con la identidad de un tester de NOVVIN requiere su consentimiento en navegador. Para validar una compra de extremo a extremo falta instalar la candidata desde la pista de Play con una cuenta de tester de licencia, elegir el instrumento de prueba y comprobar la acreditación al jugador. El catálogo y las pruebas del pedido se documentan en [Verificación de compras](PURCHASE_FULFILLMENT.md).

## Instalación y recuperación

La imagen en servicio es `novvin-api:capy-portrait-20261127-bfe3040a`. Deriva de `novvin-api:capy-consent-20261127-c6744bce`. El SHA-256 del módulo de SSO es `bfe3040a750dbf87ce61f50edf37201f7b0e5bf1b9873ad74f377bf3ba26f4be` y el de `capy-battle-avatar.js` es `3bd9f7f8857ef88095a38e28acf2fd5b6c53193ab16e33b2a6cf36e05ed21585`. La web sirve el consentimiento desde `/app/capy-battle/authorize`. [Servidor](postgresql/capy-battle-sso.js) · [Página de consentimiento](web/)

Para revertir la entrega del retrato, el siguiente script restaura la imagen anterior y comprueba la salud de la API. Verifica las huellas antes de reemplazar los archivos.

```sh
cd /home/alvaro/novvin-capy-releases/20261127T-portrait-bfe3040a
bash release.sh rollback
```

La entrega anterior del consentimiento tiene su propia recuperación. Para revertir ambas entregas, ejecuta primero la recuperación del retrato y después la del consentimiento.

```sh
cd /home/alvaro/novvin-capy-releases/20261127T0230Z-consent-c6744bce
bash api-rollback.sh
bash install-consent.sh rollback
```

Las pruebas de PostgreSQL pueden ejecutarse junto a las de facturación con `npm run test:postgres`. [Configuración de la base local de pruebas](PURCHASE_FULFILLMENT.md)
