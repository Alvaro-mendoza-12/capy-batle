# CAPY-BATTLE — Requisitos No Funcionales (`2.0.0-beta.1`)

Cada requisito incluye identificador verificable y criterio objetivo de aceptación.

---

## 1. Seguridad y Privacidad

| ID | Categoría | Requisito | Criterio de aceptación |
|---|---|---|---|
| **NFR-001** | Seguridad | Sin contraseñas ni secretos en cliente | El cliente Unity jamás almacena contraseñas de NOVVIN en disco ni `PlayerPrefs`, ni incluye secretos privados OAuth/JWT en el binario o repositorio. |
| **NFR-002** | Seguridad | Almacenamiento protegido por SO | `accessToken` y `refreshToken` se guardan cifrados mediante DPAPI (`CurrentUser`) en Windows o Android Keystore (`AES/GCM`) en Android, nunca en texto plano. |
| **NFR-003** | Seguridad | Cero fuga de tokens en logs | Ningún `Debug.Log`, archivo de telemetría ni mensaje de error escribe tokens JWT, `refreshToken`, códigos de autorización ni contraseñas. |
| **NFR-004** | Seguridad | Integridad PKCE y anti-CSRF | El flujo SSO verifica `S256(codeVerifier) == codeChallenge` en tiempo constante, exige coincidencia exacta de `state` y `redirect_uri` contra lista blanca y rechaza códigos reutilizados o expirados (> 5 min). |
| **NFR-005** | Seguridad | Aislamiento de cuentas en backend | Los endpoints `/v1/games/capy-battle/*` derivan siempre la identidad desde `req.auth.sub` del JWT validado; un cliente jamás puede leer ni sobrescribir el `playerId` de otro usuario (`403 Forbidden`). |
| **NFR-006** | Privacidad | Principio de mínimo privilegio | CAPY-BATTLE solicita únicamente scopes `profile:read`, `avatar:read` y `game:capy_battle`; nunca accede a mensajes privados, contactos, publicaciones, archivos privados ni cookies de NOVVIN. |

---

## 2. Rendimiento, Memoria y Tiempos de Carga

| ID | Categoría | Requisito | Criterio de aceptación |
|---|---|---|---|
| **NFR-010** | Tiempo de carga | Secuencia de arranque ágil | Presentación corporativa ≤ 1,5 s y portada CAPY-BATTLE ≤ 1,6 s (total < 3,2 s hasta Acceso o Lobby en sesión restaurada), con precarga progresiva de atlases de animación. |
| **NFR-011** | Rendimiento | Fluidez configurable en móvil | Soporte de modos 30 FPS (ahorro), 60 FPS (fluido) y frecuencia nativa de pantalla, con `optimizedFramePacing` activo en Android y cero bloqueos del hilo principal durante llamadas HTTP/descarga de avatares (`async/await`). |
| **NFR-012** | Memoria | Gestión controlada de texturas remotas | Las fotos de perfil descargadas de NOVVIN se limitan en tamaño (máx. 2 MB, redimensionado/caché controlado) y liberan `Texture2D` al reemplazarse o cerrarse la sesión. |

---

## 3. Estabilidad, Persistencia y Recuperación ante Fallos

| ID | Categoría | Requisito | Criterio de aceptación |
|---|---|---|---|
| **NFR-020** | Persistencia | Integridad anti-corrupción y respaldo | Todo guardado local (`formatVersion 16`) mantiene suma SHA-256 verificada y copia `_backup`; guardados previos (`v1..v15`) migran sin pérdida de datos y sin borrar partidas existentes. |
| **NFR-021** | Ciclo de vida móvil | Guardado seguro al suspender | `OnApplicationPause(true)` pausa combate activo si corresponde, persiste perfil y protege la sesión antes de pasar a segundo plano; al reanudar, valida el estado de sesión sin pérdida de escena. |
| **NFR-022** | Tolerancia a fallos | Operación degradada ante sin red o backend caído | Errores de DNS, timeout (≤ 10 s), HTTP 5xx o caída del servidor nunca bloquean la UI ni crashean el juego; siempre devuelven control al jugador con acción de reintento o modo offline permitido. |
| **NFR-023** | Calidad de código | Cero errores ni advertencias de compilación | El proyecto Unity compila con 0 errores CS y 0 excepciones no controladas; todas las pruebas EditMode, PlayMode y backend Node pasan al 100 %. |

---

## 4. Compatibilidad y Accesibilidad

| ID | Categoría | Requisito | Criterio de aceptación |
|---|---|---|---|
| **NFR-030** | Compatibilidad | Plataformas objetivo | Compilaciones verificadas para **Windows x64** (`StandaloneWindows64`) y **Android** (`minSdk 25`, `ARM64` + `x86_64` para emulador/pruebas, `AAB ARM64` validado). |
| **NFR-031** | Responsividad | Adaptación a resoluciones y Safe Area | Canvas `1080×1920` con `ScreenMatchMode.Expand` y `FitSafeArea()`; sin solapamiento ni recorte de botones en pantallas 9:16, 19.5:9, 20:9 ni tablets, verificado por auditoría automatizada de layout (`UiLayoutAuditPlaytest`). |
| **NFR-032** | Accesibilidad táctil | Áreas de toque y contraste | Todos los botones principales de acceso, vinculación y navegación tienen altura ≥ 88 px en referencia 1080×1920 (≥ 48 dp en móvil) y contraste claro sobre fondos oscuros/ilustrados. |
