# CAPY-BATTLE — Auditoría de Seguridad, Persistencia, Google Play Billing y Contratos de Producción (`main`)

**Rama oficial consolidada:** `main`  
**Versión actual:** `2.0.0-beta.14` (`versionCode: 37`, paquete `com.novvin.capybattle`, `com.android.billingclient:billing:8.3.0`)

---

## 1. Separación Estricta: Compras Reales (Google Play Billing) vs. Canjes Virtuales

En `2.0.0-beta.14` sobre `main`, la economía separa explícitamente dos capas completamente distintas:

| Capa | Moneda | Pantalla / Controlador | Validación y Entrega |
| :--- | :--- | :--- | :--- |
| **Compras Reales (IAP Google Play)** | Dinero real local (`PEN` / `USD` / moneda Play Store) | **`Tienda Google Play (Dinero Real)`** (`PortraitMatch.Recharge.cs` + `GooglePlayBillingService.cs` + `CapyPlayBillingBridge.java`) | 8 SKUs activos en `shop_and_gacha.json`: `pack_welcome_099`, `pass_noads_299` (no consumibles / `acknowledgePurchase`) y 6 paquetes `gems_*` (consumibles / `consumeAsync`). |
| **Canjes y Boutique Virtual** | Oro y Gemas obtenidos jugando (o gemas recargadas) | **`Mercado → Canjes`** (`PortraitMatch.ProgressionAndEconomy.cs`) y **`Boutique`** (`PortraitMatch.Boutique.cs`) | 3 lotes transparentes con cupo diario UTC + 18 cosméticos 100% visuales (sin cajas de azar pagadas, sin Pay-to-Win). |

### Ciclo Completo de Compras Google Play Verificado en Código y Pruebas (`GooglePlayBillingService.cs` + `CapyPlayBillingBridge.java`)
1. **Consulta de Catálogo (`queryProductDetailsAsync`):** Obtiene precios reales localizados desde Google Play. En Windows/Editor o fuera de Play Store, los botones de pago permanecen deshabilitados (`"No disponible"`).
2. **Inicio de Compra (`launchPurchase`):** Solo se lanza tras confirmación explícita del jugador y registra `AnalyticsAndRetentionTracker.RecordRealIapLifecycle(..., "initiated")`.
3. **Estado `PENDING` (`OnPlayBillingPurchasePending`):** Bloquea estrictamente cualquier entrega hasta que Google Play confirme `PURCHASED`. Verificado por prueba automatizada (`iapPending == 1`, `0` gemas acreditadas).
4. **Cancelación (`USER_CANCELED` → `OnPlayBillingPurchaseCanceled`):** Cierra limpiamente sin entregar recursos ni mostrar error falso (`iapCanceled == 1`).
5. **Validación, Idempotencia y Entrega (`OnPlayBillingPurchaseReceived`):**
   - Atraviesa la interfaz `IBillingReceiptVerifier`.
   - Calcula el digest `SHA-256` del `purchaseToken` y comprueba `deliveredPlayReceipts`: si el token ya fue entregado, **bloquea la doble acreditación (`iapDuplicateBlocked++`)**.
   - Guarda el perfil localmente ANTES de invocar `completePurchase(sku, token, isConsumable)`.
6. **Restauración Explícita (`Restaurar compras` + `queryPurchasesAsync`):** Botón visible dedicado en la pantalla `Tienda Google Play (Dinero Real)` que ejecuta `RestorePurchases()` y devuelve confirmación visual (`OnPlayBillingRestoreCompleted`).

> [!WARNING]
> **Límite Crítico Antes de Cobros Reales Públicos:**  
> Actualmente `GooglePlayBillingService.ReceiptVerifier` utiliza `ProvisionalClientReceiptVerifier` (`RequiresServerValidationForProduction == true`). Aunque el flujo Android BillingClient 8.3.0 es real y utilizable para pruebas internas / License Testers de Google Play, **NO se deben habilitar cobros públicos masivos sin desplegar un backend que verifique cada `purchaseToken` contra Google Play Developer API (`androidpublisher.purchases.products.get`) y procese RTDN (Real-Time Developer Notifications)**.

---

## 2. Contratos de Producción Implementados en `main` (Fase 5)

Se añadieron los siguientes contratos y puentes reales en cliente (sin simular infraestructura inexistente):

1. **Analítica Remota con Consentimiento Opt-in (`AnalyticsAndRetentionTracker.cs` + `LocalContentProgress.cs` + Modal QA):**
   - `ConsentAwareRemoteAnalyticsSink` arranca en **OPT-OUT (`analyticsConsentGranted = false`)** por defecto.
   - El jugador dispone de un control interactivo explícito **`Analítica anónima (Opt-in)`** dentro del modal **Diagnóstico QA · Producción**.
   - Sin consentimiento explícito, la cola remota permanece en `0` eventos; al revocar consentimiento, la cola remota se vacía inmediatamente.
   - Sin URL de colector configurada (`ConfiguredCollectorEndpoint`), `IsExternalBackendConnected` reporta honestamente `false` (`PENDIENTE_ENDPOINT`).
2. **Contrato Google Play Integrity (`ProductionBackendContracts.cs` + `CapyPlayIntegrityBridge.java`):**
   - `IPlayIntegrityProvider` y `PlayIntegrityClientBridge` verifican mediante reflexión si `com.google.android.play.core.integrity.IntegrityManagerFactory` está vinculado.
   - Reporta honestamente `NotConfiguredRequiresCloudProjectAndBackend` (`IsProductionAttested = false`) mientras falten `GOOGLE_CLOUD_PROJECT_NUMBER`, la dependencia Gradle y el servicio backend de descifrado del veredicto.
3. **Guarda de Reloj UTC Autoritativo (`AuthoritativeClockGuard` + `PortraitMatch.Refuge.cs`):**
   - `UtcDay()` utiliza automáticamente la hora UTC autoritativa del servidor en cuanto `SyncServerUtc(serverUnixUtc, realtime)` reciba un sello confiable.
   - Detecta desfases mayores a `300 s` (`IsClockTamperSuspected`) y reporta honestamente `SOLO_LOCAL` mientras no exista sincronización remota.
4. **Coordinador de Guardado en la Nube sin Pérdida de Compras (`CloudSaveSyncCoordinator`):**
   - Genera sobres `CloudSaveEnvelopeDto` (`schemaVersion: "capy-cloud-v1"`) con `saveRevision`, `highWaterUnixUtc`, `hmacIntegrityTag` y `signedSaveJson`.
   - `ResolveConflictPreserveEntitlements(local, cloud)` elige el perfil con mayor progreso pero **preserva por unión estricta** `noAdsPassPurchased`, `welcomePackPurchased`, todos los recibos `deliveredPlayReceipts` y el mayor piso de `Torre del Eclipse`, evitando cualquier pérdida de compras reales en conflictos multi-dispositivo.

---

## 3. Matriz de Seguridad y Persistencia: Cliente vs. Servidor Obligatorio

| Vector de Ataque / Riesgo | Protección Implementada en Cliente (`main` · `2.0.0-beta.14`) | ¿Basta Solo en Cliente? | Requisito Obligatorio de Servidor Antes de Lanzamiento Público |
| :--- | :--- | :---: | :--- |
| **Edición manual de guardado local** | `SHA-256` (`ComputeChecksum`) + `HMAC-SHA256` (`ComputeHmacIntegrityTag`) + copia de respaldo `_backup`. | **NO** | Perfil autoritativo en servidor + validación de deltas de recursos. |
| **Replay / Rollback de copia antigua** | Contador monótono `saveRevision` vs clave sombra `StorageKey + "_rev"` (`IsSaveRollbackSuspected`) + sobre `CloudSaveEnvelopeDto`. | **PARCIAL** | Control de versión / `ETag` en base de datos remota y endpoint de sincronización cloud. |
| **Manipulación del reloj local** | `highWaterUtcDay`, `highWaterUnixUtc`, `clockAnomalyCount` y `AuthoritativeClockGuard` (listo para UTC del servidor). | **PARCIAL** | Conectar respuesta HTTP/API autoritativa a `ClockGuard.SyncServerUtc(...)`. |
| **Granjeo infinito en modos repetibles** | Topes diarios UTC (`TryConsumeDailyRepeatableAllowance`) en todos los modos repetibles y minijuegos, más recompensas únicas por piso en Torre del Eclipse. | **PARCIAL** | Contadores diarios autoritativos en servidor si se abren economías competitivas globales. |
| **Falsificación / duplicación de IAP** | `deliveredPlayReceipts` (SHA-256 idempotente) + `IBillingReceiptVerifier` + unión garantizada en `CloudSaveSyncCoordinator`. | **NO** | **OBLIGATORIO:** Backend de validación con Google Play Developer API + RTDN. |
| **Integridad del binario y dispositivos rooteados** | IL2CPP ARM64 + firma criptográfica AAB + puente `CapyPlayIntegrityBridge.java` + `PlayIntegrityClientBridge`. | **NO** | **OBLIGATORIO:** Configurar Cloud Project Number, dependencia Gradle `play:integrity` y descifrado de token en backend. |
| **Analítica de retención real (D1/D7/D30)** | `AnalyticsAndRetentionTracker` + `ConsentAwareRemoteAnalyticsSink` + modal QA con copia 1-toque y opt-in explícito. | **PARCIAL (solo local)** | Configurar colector remoto (Firebase Analytics / GameAnalytics / BigQuery / backend NOVVIN) y realizar cohorte real en dispositivos físicos Android. |
| **Pruebas en hardware físico Android y QA humano** | Modal QA en vivo + `.aab` firmado ARM64 listo para Internal Testing. | **NO** | **OBLIGATORIO:** Instalar en teléfonos físicos Android (gama baja/media/alta), medir FPS/temperatura/RAM/consumo de batería en 20–30 min continuos y validar IAP con License Testers. |
