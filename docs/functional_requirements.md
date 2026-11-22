# CAPY-BATTLE — Requisitos Funcionales (`2.0.0-beta.1`)

Cada requisito incluye un identificador único y un criterio de aceptación verificable mediante pruebas automatizadas o inspección directa en compilación real.

---

## 1. Identidad y Secuencia de Inicio

| ID | Requisito | Criterio de aceptación |
|---|---|---|
| **FR-001** | Identidad oficial **CAPY-BATTLE** | Título de aplicación, portada, logotipo ilustrado, lobby, ajustes y metadatos de build muestran `CAPY-BATTLE` y pertenencia al ecosistema `NOVVIN` sin romper guardados previos. |
| **FR-002** | Pantalla 1: Presentación corporativa NOVVIN | Al abrir el juego, se muestra el logotipo oficial de NOVVIN (`ic_novvin.png`) con animación de entrada suave y transición breve (~1,3 s) sin bloquear innecesariamente al jugador. |
| **FR-003** | Pantalla 2: Portada CAPY-BATTLE | Tras la presentación corporativa, se muestra el logotipo oficial de `CAPY-BATTLE`, fondo ilustrado del universo del juego, capibaras animados y efectos ambientales sutiles antes de pasar al acceso o lobby. |
| **FR-004** | Pantalla 3: Acceso al juego | Cuando no exista sesión activa, se muestran exactamente dos opciones principales claras: **Iniciar sesión con NOVVIN** (con el icono oficial de NOVVIN) y **Continuar como invitado**, ambas con estados normal, presionado, deshabilitado, carga y mensaje de error legible. |
| **FR-005** | Restauración automática en arranques posteriores | Si ya existe una sesión válida (invitado o NOVVIN), tras Pantalla 1 y Pantalla 2 el juego entra directamente al lobby sin pedir credenciales nuevamente. |

---

## 2. Modo Invitado y Persistencia

| ID | Requisito | Criterio de aceptación |
|---|---|---|
| **FR-010** | Inicialización completa de invitado | Al elegir **Continuar como invitado**, el sistema genera un `playerId` único e inmutable (`cb_<32-hex>`), crea perfil local, asigna al Arquero de Bambú inicial, inicializa recursos/inventario/progreso, guarda y entra al lobby. |
| **FR-011** | Estabilidad de `playerId` | `playerId` se genera mediante entropía criptográfica (`RandomNumberGenerator`), nunca usa email/nombre como clave principal y no cambia al editar nombre visible ni avatar. |
| **FR-012** | Persistencia completa del invitado | Nivel, oro, gemas, personajes, mascotas, evoluciones, skins, reliquias, inventario, maestría, progreso de campaña y avatar seleccionado se conservan íntegros tras cerrar y reabrir la aplicación. |

---

## 3. Autenticación Real con NOVVIN y Sesiones

| ID | Requisito | Criterio de aceptación |
|---|---|---|
| **FR-020** | Detección de app NOVVIN en Android | Al iniciar sesión con NOVVIN en Android, el cliente consulta oficialmente si `conectate.com` (o `conectate.com.qa`) está instalado usando `PackageManager` y `<queries>` en `AndroidManifest.xml`, sin leer archivos privados de NOVVIN. |
| **FR-021** | Autorización entre aplicaciones OAuth 2.0 + PKCE | El módulo backend de NOVVIN (`capy-battle-sso.js`) y el cliente Unity implementan Authorization Code Flow con PKCE (`S256`), `state`, `nonce`, allowlist de `redirect_uri` (`capybattle://auth/callback` y loopback `127.0.0.1`), código de un solo uso y caducidad de 5 minutos. |
| **FR-022** | Alternativa cuando NOVVIN no está instalado o SSO aún no desplegado | Si NOVVIN no está instalado, abre flujo web oficial PKCE; si el servidor público en vivo todavía no expone `/v1/auth/app-sso/*` (`404`), habilita el inicio de sesión HTTPS directo contra el endpoint real `POST /v1/auth/login` de NOVVIN (incluyendo soporte 2FA TOTP/código de respaldo), indicando el modo real usado. |
| **FR-023** | Recuperación de identidad autorizada | Tras autenticar, el cliente obtiene de NOVVIN (`GET /v1/auth/me` / respuesta de token) `novvinAccountId`, `displayName`, `username` y `avatarUrl`, vinculándolos a `playerId` junto con fecha de vinculación y estado de sesión. |
| **FR-024** | Renovación y expiración de sesiones | Antes de expirar o ante `401 INVALID_TOKEN`, el cliente renueva automáticamente mediante `POST /v1/auth/refresh` usando el `refreshToken` protegido; si la sesión fue revocada o expiró definitivamente, limpia los tokens, conserva el guardado local y pide reautenticación. |
| **FR-025** | Cierre de sesión seguro | Desde Perfil o Ajustes, el usuario puede cerrar sesión: se muestra confirmación advirtiendo que el progreso no se borra, se llama a `POST /v1/auth/logout` para revocar el token en servidor, se limpian credenciales locales y se vuelve a la pantalla de acceso. |
| **FR-026** | Comportamiento offline controlado | Si al abrir no hay conexión a Internet con una sesión vinculada previa, se activa modo `OfflineGrace` permitiendo jugar con el perfil cacheado y refrescando la sesión cuando vuelva la red. |
| **FR-027** | Gestión integral de errores de autenticación | Se distinguen y presentan mensajes claros y recuperables ante: NOVVIN no instalado, sin Internet, servidor no disponible, sesión expirada, autorización cancelada, token inválido, cuenta revocada/suspendida, 2FA requerido y error de vinculación. |

---

## 4. Vinculación de Invitado a NOVVIN y Resolución de Conflictos

| ID | Requisito | Criterio de aceptación |
|---|---|---|
| **FR-030** | Conversión Invitado → NOVVIN sin pérdida | Un jugador que jugó como invitado y acumuló progreso (personajes, monedas, gemas, etapas) puede vincular su cuenta desde Perfil o Ajustes conservando su `playerId` y todo su progreso tras reiniciar. |
| **FR-031** | Política explícita ante conflicto de cuentas | Si la cuenta NOVVIN ya posee otro perfil de `CAPY-BATTLE` (en servidor o en registro local multi-cuenta), el sistema detiene la vinculación y muestra un diálogo comparativo exigiendo elegir entre **Mantener progreso de NOVVIN**, **Conservar progreso de Invitado** o **Cancelar**; nunca sobrescribe automáticamente ni destruye partidas. |
| **FR-032** | Idempotencia de vinculación | Re-vincular o repetir la solicitud de vinculación con el mismo `playerId` y misma cuenta NOVVIN no crea perfiles duplicados ni reinicia recursos. |

---

## 5. Fotografía de Perfil y Avatares Desbloqueables de Capibaras

| ID | Requisito | Criterio de aceptación |
|---|---|---|
| **FR-040** | Foto sincronizada de NOVVIN (solo lectura) | Para cuentas vinculadas con `avatarUrl` autorizado, la foto de NOVVIN se descarga, cachea y muestra por defecto; el usuario puede sincronizar cambios desde NOVVIN y el juego jamás modifica la foto de NOVVIN. |
| **FR-041** | Galería de avatares propios de CAPY-BATTLE | Existe una galería accesible desde Perfil que separa explícitamente la **Foto de NOVVIN** de los **Avatares de CAPY-BATTLE**, mostrando imagen, nombre, rareza, estado (desbloqueado/bloqueado), condición de desbloqueo y vista previa. |
| **FR-042** | Desbloqueo por descubrimiento de mascota | Al descubrir/desbloquear cualquier defensor o mascota (p. ej. Arquero, Piromante, Hielo, Bardo, Alquimista, Rayo, Gólem, Valquiria, Fénec, Panda Rojo), se desbloquea automáticamente su avatar base correspondiente. |
| **FR-043** | Desbloqueo por evolución de mascota | Al evolucionar una mascota a Etapas II, III o IV, se desbloquea una variante visual superior de avatar (con marco/insignia de etapa) seleccionable y persistente entre reinicios. |
| **FR-044** | Persistencia e independencia del avatar | Cambiar a un avatar de capibara o volver a la foto de NOVVIN persiste tras reiniciar y refleja el cambio en el lobby y el perfil sin alterar la foto en la red social NOVVIN. |

---

## 6. Lobby, Jugabilidad y Progresión

| ID | Requisito | Criterio de aceptación |
|---|---|---|
| **FR-050** | Lobby vivo e informativo de CAPY-BATTLE | El lobby muestra entorno animado, capibara protagonista con animaciones reales, barra de identidad del jugador (avatar activo, nombre, nivel, distintivo NOVVIN/Invitado), oro, gemas y accesos funcionales a Modos, Equipo, Eventos, Mercado, Perfil, Huerto, Cabaña y Ajustes. |
| **FR-051** | Integridad funcional (cero botones decorativos) | Todos los modos (Campaña 40 regiones, Oleada de Cartas 3 carriles, Dos Torres, Asedio Solar, Horda, Jefes, Contrarreloj, Duelo de Liga, Desafío Diario, Huerto/Tómbola/Cabaña), mejoras, evoluciones, inventario y recompensas ejecutan lógica real, modifican estadísticas y guardan progreso. |
| **FR-052** | Biomas dedicados y estética unificada | Los biomas de Campaña (`Valle Nevado`, `Selva del Manantial`, `Cañón Solar`) usan arenas propias alineadas a la cuadrícula real tanto en perímetro como en Dos Torres, y la barra inferior de combate usa botones 9-slice coherentes con el hub. |
| **FR-053** | Ruta de una sola dirección | En los cuatro mapas de perímetro, la ruta sale del portal hacia la derecha, recorre el borde largo y termina al alcanzar el cristal. Entre el portal y el cristal se ve terreno del bioma. |
| **FR-054** | Defensores que reciben daño y se pueden curar | La ficha de combate muestra nombre, rango, vida, ataque o apoyo y elemento. Curar consume maná. La mejora de escuadrón llega a nivel 4 y muestra cuánto ataque y vida ganó cada defensor presente. |
| **FR-055** | Saltos del Junco | La rana arranca con el primer movimiento o salto. Tiene tres niveles, plataformas sólidas y patrullas desde el segundo nivel. Exploración exige seis frutas en 48, 51 o 56 segundos. Contrarreloj exige ocho con el 65 % de ese tiempo. Llegar al farol desbloquea el siguiente nivel y otorga tres frutas, o seis en Contrarreloj, una vez al día. |
| **FR-056** | Huerto en pantallas completas | Los juegos aparecen por objetivo en Modos → Huerto. Cada juego ocupa la pantalla y se cierra con X o con Retroceder. Cruce de corrientes permite cambiar la balsa entre tres carriles, esquivar cajas y completar tres tramos. El premio diario de este juego tiene un máximo de seis frutas. |

### Cooperativo en línea propuesto

Dos jugadores preparan una mano de tres defensores por jugador y comparten un tablero de tres filas y cinco columnas. Ambos pueden colocar sus cartas durante la preparación de cada oleada. Cada oleada añade presión y el cristal compartido determina el resultado. El servidor valida el uso de maná y adjudica las casillas cuando coinciden dos acciones. Una reconexión debe recuperar la mano, el estado del tablero y la oleada en curso. La prueba debe cubrir partida completa, desconexión y reconexión, y resolución de dos acciones sobre una casilla.
