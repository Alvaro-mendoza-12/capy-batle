# CAPY-BATTLE — Política de Privacidad y Seguridad de Datos (ES / EN)

**Aplicación:** CAPY-BATTLE (`com.novvin.capybattle`)  
**Desarrollador / Estudio:** NOVVIN  
**Contacto de soporte y privacidad:** `soporte@novvinapp.com`  
**Versión de documento:** 2.0.0-beta.15 (Ciclo 12–13) · Última actualización: 2026-11-24

---

## 1. Versión en Español

### 1.1 Principio de Privacidad por Diseño
CAPY-BATTLE se puede jugar de forma inmediata en **modo invitado local** sin crear cuenta ni compartir correo electrónico, nombre real ni ubicación. La analítica remota de producto está **desactivada por defecto** y solo se activa mediante consentimiento explícito (**opt-in**) dentro de *Ajustes → Cuenta → QA / Métricas*, pudiendo revocarse en cualquier momento.

### 1.2 Datos recopilados y finalidad
| Categoría | Qué se almacena | Dónde | Finalidad | Obligatorio |
| --- | --- | --- | --- | --- |
| Identificador de jugador | ID aleatorio `cb_<32 hex>` | Dispositivo y (si vinculas) NOVVIN | Guardar tu progreso, inventario y compras | Sí (local) |
| Cuenta NOVVIN (opcional) | ID de cuenta NOVVIN, alias, avatar y tokens `cba_`/`cbr_` | Servidor NOVVIN (`novvinapp.com`) | Inicio de sesión SSO PKCE y sincronización multi-dispositivo (Cloud Save) | No |
| Compras Google Play | SKU, identificador de pedido `GPA.*`, hash SHA-256 de `purchaseToken` | Google Play y NOVVIN | Validar compras reales, evitar duplicados, restaurar compras y procesar reembolsos (RTDN) | Solo si compras |
| Integridad y seguridad | Veredicto de Google Play Integrity API, hash de sesión y eventos de riesgo | Servidor NOVVIN | Prevenir fraude en compras, manipulación de reloj y corrupción de partidas | Automático en compras/sesión |
| Analítica de producto (Opt-in) | Hash anónimo de instalación, progreso de etapas, compras virtuales/IAP y FPS | Local; remoto solo con opt-in | Mejorar el balance, rendimiento y estabilidad del juego | No (opt-in revocable) |

### 1.3 Datos que NO recopilamos
- **NO** recopilamos ubicación GPS precisa ni aproximada.
- **NO** accedemos a contactos, cámara, micrófono, SMS ni almacenamiento externo.
- **NO** vendemos ni compartimos datos personales con redes publicitarias de terceros.
- **NO** enviamos PII (correo, teléfono, contraseña, tokens OAuth ni IP cruda) en la analítica de juego; nuestro colector aplica sanitización estricta tanto en cliente como en servidor.

### 1.4 Permisos Android declarados
CAPY-BATTLE utiliza únicamente el mínimo conjunto indispensable de permisos de Android:
- `android.permission.INTERNET` (SSO NOVVIN, Cloud Save, validación de compras Google Play y Play Integrity).
- `com.android.vending.BILLING` (Google Play Billing 8.3.0 para compras integradas reales).
- Ningún permiso peligroso (`CAMERA`, `RECORD_AUDIO`, `ACCESS_FINE_LOCATION`, `READ_CONTACTS`, `READ_EXTERNAL_STORAGE`).

### 1.5 Derechos del usuario, reembolsos y eliminación de datos
- **Reembolsos:** Gestionados oficialmente a través de Google Play (`https://play.google.com/store/account/orderhistory`) o escribiendo a `soporte@novvinapp.com` con tu ID de pedido `GPA.*`. Cuando Google Play notifica un reembolso vía RTDN, los derechos no consumibles revocados se actualizan automáticamente.
- **Revocación de analítica:** Desactiva el interruptor *Analítica anónima (Opt-in)* en la app; la cola remota pendiente se vacía de inmediato.
- **Eliminación de cuenta y datos:** Escribe a `soporte@novvinapp.com` desde tu cuenta NOVVIN o solicita la desvinculación y borrado de progreso en la nube (`capy_battle_cloud_saves`, `capy_battle_player_links`, `capy_battle_game_sessions`). El progreso local puede borrarse en cualquier momento desinstalando la app o limpiando los datos de la aplicación en Android.

---

## 2. English Version

### 2.1 Privacy by Design
CAPY-BATTLE can be played immediately in **local Guest mode** with no account registration, email, real name, or location access required. Remote gameplay analytics are **disabled by default** and require explicit **opt-in** consent inside *Settings → Account → QA / Metrics*, revocable at any time.

### 2.2 Data Collected & Purpose
- **Anonymous Player ID (`cb_<32 hex>`):** Local progress, unlocked capybaras, cosmetics, and inventory.
- **Optional NOVVIN Account Link (PKCE SSO):** Account ID, display alias, optional avatar, and opaque game session tokens (`cba_`/`cbr_`) used exclusively for cross-device Cloud Save and purchase protection.
- **Google Play Billing Records (only if you purchase):** Product SKU, Google Play Order ID (`GPA.*`), and SHA-256 hash of `purchaseToken` to validate receipts authoritatively on the server, prevent duplicate/forged grants, support restore purchases, and honor Google Play refunds/revocations (RTDN).
- **Anti-Fraud & Integrity:** Google Play Integrity API single-use nonce challenges and security risk verdicts to protect store transactions and save integrity.
- **Opt-In Product Telemetry:** Strictly anonymous install hash and aggregate gameplay/performance metrics; all PII fields are stripped client-side and server-side.

### 2.3 Data Safety Summary (Google Play Console)
- **Data shared with third parties:** None (no ad networks, no data brokers).
- **Data encrypted in transit:** Yes (HTTPS / TLS 1.2+ for all NOVVIN and Google Play communications).
- **Users can request data deletion:** Yes, via `soporte@novvinapp.com` (cloud records) and standard Android app data removal (local guest saves).
