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

## Instalación y recuperación

La implementación del servidor está en [capy-battle-sso.js](postgresql/capy-battle-sso.js). El módulo desplegado tiene el SHA-256 `c6744bce1681af1d7b53098a50333cd89495c6cc1fa63ac4d5a8f9b1fc6b9064`. Su imagen `novvin-api:capy-consent-20261127-c6744bce` deriva de la revisión anterior de compras. La web sirve los archivos de [web](web/) desde `/capy-sso/`. Una entrada exacta del mapa de Nginx asocia `/app/capy-battle/authorize` a su HTML. Se conservan copias privadas de la configuración y de la imagen previa en el mini PC.

Para revertir solo esta entrega, primero se restaura el módulo Capy en la API y después la página de consentimiento. Los scripts conservan el contenido si detectan cambios de otra entrega.

```sh
cd /home/alvaro/novvin-capy-releases/20261127T0230Z-consent-c6744bce
bash api-rollback.sh
bash install-consent.sh rollback
```

Las pruebas de PostgreSQL pueden ejecutarse junto a las de facturación con `npm run test:postgres`. [Configuración de la base local de pruebas](PURCHASE_FULFILLMENT.md)
