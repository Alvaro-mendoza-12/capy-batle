# CAPY-BATTLE — Investigación de Producto, Benchmark Comercial y Auditoría del Ecosistema NOVVIN

**Fecha:** 2026-11-21  
**Producto:** `CAPY-BATTLE` (Beta Funcional `2.0.0-beta.1`)  
**Empresa / Ecosistema:** NOVVIN (`https://novvinapp.com`)  
**Alcance:** Análisis competitivo de juegos Merge/Tower Defense, documentación oficial Unity 6 + RFC 8252, auditoría real del proyecto Unity (`E:\CapyMergeDefense_Project`) y del repositorio oficial de NOVVIN (`D:\red social - live-gifts`).

---

## 1. Auditoría de Repositorios y Selección de Versión Activa

### 1.1. Proyecto Unity (`E:\CapyMergeDefense_Project`)
- **Ubicación verificada:** `E:\CapyMergeDefense_Project\unity_project` (Unity **`6000.3.29f1`**, Built-in Render Pipeline + **uGUI `2.0.0`**, `com.unity.test-framework 1.6.0`).
- **Estado base (`v1.7.5`):** 1 escena principal (`Assets/_Project/Scenes/ThermalGrove.unity`), 59 scripts C# bajo `Assets/_Project/Scripts/`, 82 pruebas automatizadas (14 EditMode + 68 PlayMode), sistema de guardado local `PlayerSavePayload` (versión de esquema `15`, firma SHA-256 anti-corrupción + respaldo `_backup`), 25 defensores/mascotas, evoluciones de 4 etapas, 40 regiones de campaña (320+ niveles), 10+ modos jugables, Maestría (150 niveles), 4 Reliquias, Refugio vivo, Casa de las Termas y Huerto de minijuegos.
- **Brechas críticas detectadas para la Beta CAPY-BATTLE:**
  1. Nombre, logotipo (`GameLogo.png`), portada, `ProjectSettings.asset`, menús y documentación aún reflejaban *Capy Merge Defense*.
  2. Carecía de flujo profesional de arranque en 3 etapas (**Presentación corporativa NOVVIN → Portada CAPY-BATTLE → Acceso Invitado / Iniciar sesión con NOVVIN**) con restauración automática de sesión.
  3. Carecía de identificador permanente e inmutable `playerId`, de autenticación real contra NOVVIN, de conversión segura Invitado → NOVVIN con resolución explícita de conflictos y de cierre/revocación de sesiones.
  4. Carecía de sincronización controlada de foto de perfil de NOVVIN y de galería desbloqueable de avatares de capibaras vinculados al descubrimiento y evolución de mascotas.
  5. Variantes de suelo de campaña en biomas no-pradera (`2-04 Valle Nevado`, `Selva`, `Cañón`) reutilizaban texturas verdes teñidas; los botones de la barra inferior de combate seguían planos frente al hub 9-slice.

### 1.2. Proyecto NOVVIN (Red Social) — Identificación de Versión Actual
Se inspeccionaron `C:\`, `D:\` y `E:\`, localizando 7 worktrees git compartidos del repositorio oficial `https://github.com/Alvaro-mendoza-12/red-social-android.git`:

| Ubicación | Rama / Commit | Estado | Selección |
|---|---|---|---|
| **`D:\red social - live-gifts`** | `feature/live-gifts` (`50b4c2a5`, 2026-11-20 16:08) = `origin/main` = `origin/feature/live-gifts` | **Commit más reciente y sincronizado con `origin/main`** | **Versión activa seleccionada** |
| `D:\red social - copia` | `main` (`50b4c2a5`) | Mismo HEAD en copia de respaldo | Espejo de referencia |
| `D:\novvin-build-1aa044aaddb9` | detached (`014488ec`) | 1 commit atrás | Obsoleto |
| `D:\red social - correciones` / `antigravity` / `audit98-delivery` | `90ad8ea6` / `222e563d` / `0efb4c9a` | Ramas históricas de auditoría | Obsoletos |

#### Hallazgos reales verificados en NOVVIN (`D:\red social - live-gifts`)
- **Identidad visual oficial:**
  - Icono/logotipo oficial: `app/src/main/res/drawable-nodpi/ic_novvin.png` (y `ic_launcher_foreground.png` / `play_store_assets/ic_launcher-512.png`): cinta estilizada en degradado **turquesa (`#20E8D4`) → índigo (`#1C3B9E`) → violeta (`#8F32FA`)** sobre tipografía **Novvin** en azul marino (`#0B1E4E`).
  - Paleta corporativa web/móvil (`NoWing-web/src/styles/design-system.css` + marca): acento coral `#F43F5E`, naranja `#F97316`, púrpura `#A855F7`, turquesa marca `#20E8D4`, tipografías `Inter` / `Space Grotesk`.
- **App Android oficial:** `applicationId = "conectate.com"` (`versionName 9.1.43`, `versionCode 183`, variante QA `conectate.com.qa`). Deep links registrados: `conectate://` (incluido `conectate://web-login`) y App Links `https://novvinapp.com/...`.
- **Backend real en producción (verificado en vivo `HTTP 200 /health`):**
  - Origen público: **`https://novvinapp.com`** (respaldado por Ubuntu API `https://conectate.tail9b267c.ts.net`, servicio `conectate-local-fallback`).
  - **Endpoints de autenticación ya activos en producción (`infrastructure/local-fallback/api/src/server.js`):**
    - `POST /v1/auth/login` (email + password + 2FA `totpCode`/`backupCode`; emite JWT `accessToken` + token opaco de 48 bytes `refreshToken` almacenado con hash SHA-256 en `fallback_auth_sessions`).
    - `POST /v1/auth/refresh` (renueva JWT desde `refreshToken` verificando no-revocación y no-suspensión).
    - `POST /v1/auth/logout` (revoca la sesión exacta en `fallback_auth_sessions`, usable incluso tras expirar el JWT).
    - `GET /v1/auth/me` (devuelve perfil hidratado: `id`, `email`, `displayName`, `username`, `publicId`, `avatarUrl`, `supabaseUserId`).
    - `POST /v1/auth/web-login-pairing` (`create`, `status`, `approve`, `reject`, `consume` — emparejamiento QR/deep-link para web con cookie `HttpOnly`).
  - **Brecha SSO detectada (Sección 4.3):** el emparejamiento existente (`web-login-pairing`) exige cabecera/origen web (`requireTrustedWebSessionRequest`) y entrega sesión por cookie web (`refreshToken: null`), por lo que **no existía aún un flujo OAuth 2.0 + PKCE (`S256`) entre aplicaciones nativas ni endpoints de vinculación de perfil de `CAPY-BATTLE` con detección de conflictos**.

---

## 2. Benchmark Comercial de Juegos de Referencia

| Título | Primera experiencia y acceso | Lobby y retención | Colección, mascotas y avatares | Lección aplicada a CAPY-BATTLE |
|---|---|---|---|---|
| **Rush Royale** | Entrada rápida sin muro de registro obligatorio; invitación incentivada a vincular cuenta desde Perfil/Ajustes | Hub visual con héroes, monedas arriba, eventos rotativos y pases | Retratos y marcos desbloqueables ligados a hitos y rarezas (efecto dotación) | Acceso claro (Invitado o NOVVIN sin fricción), conversión posterior desde Perfil/Ajustes sin perder progreso |
| **Kingdom Rush** | Identidad artesanal cálida, mapa de campaña icónico con biomas bien diferenciados y jefes memorables | Escenario vivo y lectura táctica instantánea de rutas y torres | Héroes reconocibles con progresión de habilidades | 5 nuevas arenas de bioma alineadas 1:1 a las rutas reales (`Valle Nevado`, `Selva`, `Cañón`) + barra táctica unificada |
| **Plants vs. Zombies** | Combate por carriles con elección táctica de mano y ritmo ascendente claro | Jardín/refugio acogedor entre partidas que prolonga la vida del juego | Variantes visuales por nivel/evolución | Refugio vivo + Huerto + Oleada de Cartas en 3 carriles con mano personalizable desde la formación |
| **Random Dice** | Fusión táctil inmediata (2 iguales → rango superior) y guía en vivo dentro del tablero | Economía dual (oro + gemas) + recompensas de cofres + duelos de liga | Emblemas y temas del tablero | Guía jugable integrada en Nivel 1-01 + progresión dual + Duelo de Liga |
| **North Tower** | Integración de defensa de torres con evolución continua y metas diarias claras | Menú sin anidación excesiva y acceso directo a mejoras/inventario | Avatares y recompensas cosméticas separadas del poder competitivo | Avatares desbloqueables por mascota descubierta y evolución (Etapas II–IV) sin afectar el equilibrio competitivo |

---

## 3. Referencias Técnicas Oficiales (Unity 6 y RFC 8252)

1. **Unity 6 Deep Linking en Android:** requiere `Assets/Plugins/Android/AndroidManifest.xml` con `<intent-filter>` (`VIEW`, `DEFAULT`, `BROWSABLE`, `<data android:scheme="capybattle" android:host="auth" />`) y `<queries><package android:name="conectate.com" /></queries>` para comprobar la instalación de NOVVIN en Android 11+; manejo mediante `Application.absoluteURL` (arranque en frío) y `Application.deepLinkActivated` (arranque en caliente).
2. **Unity Mobile Lifecycle:** en Android el sistema puede terminar el proceso en segundo plano sin invocar `OnApplicationQuit()`; por tanto, progreso, sesión y estado de vinculación deben persistirse en `OnApplicationPause(true)` y refrescarse al volver a primer plano (`OnApplicationPause(false)`).
3. **Almacenamiento seguro de tokens:** nunca guardar `accessToken` ni `refreshToken` en texto plano en `PlayerPrefs`. En Windows se protege mediante cifrado OS-level (**Windows DPAPI `ProtectedData.Protect(..., CurrentUser)`** vía carga dinámica o AES-256 con clave de dispositivo/usuario); en Android mediante **Android Keystore (`AES/GCM/NoPadding`)** vía `AndroidJavaObject` dentro del almacenamiento privado de la app.
4. **OAuth 2.0 para Apps Nativas (RFC 8252 + RFC 7636 PKCE):** prohibido embebido de credenciales en WebViews de terceros y prohibido incluir secretos de cliente en binarios Unity; obligatorio usar **Authorization Code Flow con PKCE `S256`**, `state`, `nonce`, validación estricta de `redirect_uri`, códigos de un solo uso con caducidad corta y navegador del sistema / app nativa oficial NOVVIN.
5. **uGUI existente:** el proyecto usa uGUI `2.0.0` con escalado `1080×1920` y `FitSafeArea()`. Migrar a UI Toolkit rompería 59 scripts y 82 pruebas existentes sin beneficio para la beta; se conserva y refuerza uGUI.

---

## 4. Prioridades y Decisiones de Diseño para la Beta (`2.0.0-beta.1`)

1. **Rebranding limpio sin romper compatibilidad:** nombre comercial **`CAPY-BATTLE`**, nuevo logotipo ilustrado, portada y metadatos de build; se preservan los namespaces internos `CapyMergeDefense.*` y la lectura retrocompatible de guardados previos (`v1..v15` → migrados automáticamente a `v16` con `playerId`).
2. **Doble vía real de autenticación NOVVIN (cero simulación):**
   - **Módulo SSO PKCE implementado en el repositorio NOVVIN (`infrastructure/local-fallback/api/src/capy-battle-sso.js`)** + pruebas automatizadas Node + contrato documentado para despliegue en el servidor Ubuntu de NOVVIN.
   - **Cliente real en Unity (`NovvinAuthClient.cs`)** que negocia primero App-to-App SSO PKCE (`POST /v1/auth/app-sso/authorize` → app `conectate.com` o navegador del sistema → `POST /v1/auth/app-sso/token`), y si el servidor público en vivo aún no ha desplegado la ruta `/v1/auth/app-sso/*` (`404`), ofrece de forma transparente el **inicio de sesión directo sobre el endpoint HTTPS ya en producción `https://novvinapp.com/v1/auth/login`** (con soporte 2FA, renovación `/v1/auth/refresh`, perfil/foto `/v1/auth/me` y revocación `/v1/auth/logout`, sin almacenar jamás contraseñas).
3. **Resolución explícita de conflictos en vinculación:** nunca sobrescribir silenciosamente un perfil existente de CAPY-BATTLE asociado a una cuenta NOVVIN; mostrar resumen comparativo y exigir elección explícita del usuario (`Mantener NOVVIN` / `Conservar Invitado` / `Cancelar`).
4. **Galería de Avatares y Foto de NOVVIN desacopladas:** el usuario vinculado elige libremente entre su **Foto sincronizada de NOVVIN** (solo lectura desde `/v1/auth/me`) o cualquier **Avatar de Capibara desbloqueado** (base por descubrimiento + variantes evolucionadas Etapas II–IV), sin modificar jamás la foto en NOVVIN.
