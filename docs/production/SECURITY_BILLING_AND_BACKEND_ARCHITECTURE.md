# CAPY-BATTLE — Auditoría de Seguridad, Persistencia, Google Play Billing y Requisitos de Infraestructura (Ciclo 10)

**Rama:** `studio/cycle-6-gameplay-economy`  
**Versión objetivo:** `2.0.0-beta.12` (`versionCode: 35`, paquete `com.novvin.capybattle`, `com.android.billingclient:billing:8.3.0`)

---

## 1. Separación Estricta: Compras Reales (Google Play Billing) vs. Canjes Virtuales

En `2.0.0-beta.12`, la tienda y el código separan explícitamente dos capas completamente distintas:

| Capa | Moneda | Pantalla / Controlador | Validación y Entrega |
| :--- | :--- | :--- | :--- |
| **Compras Reales (IAP Google Play)** | Dinero real local (`PEN` / `USD` / moneda Play Store) | **`Tienda Google Play (Dinero Real)`** (`PortraitMatch.Recharge.cs` + `GooglePlayBillingService.cs` + `CapyPlayBillingBridge.java`) | 8 SKUs activos en `shop_and_gacha.json`: `pack_welcome_099`, `pass_noads_299` (no consumibles / acknowledge) y 6 paquetes `gems_*` (consumibles / `consumeAsync`). |
| **Canjes y Boutique Virtual** | Oro y Gemas obtenidos jugando (o gemas recargadas) | **`Mercado → Canjes`** (`PortraitMatch.ProgressionAndEconomy.cs`) y **`Boutique`** (`PortraitMatch.Boutique.cs`) | 3 lotes transparentes con cupo diario UTC + 18 cosméticos 100% visuales (sin loot boxes pagadas, sin P2W). |

### Ciclo Completo de Compras Google Play Verificado en Código y Pruebas (`GooglePlayBillingService.cs` + `CapyPlayBillingBridge.java`)
1. **Consulta de Catálogo (`queryProductDetailsAsync`):** Obtiene precios reales localizados desde Google Play. En Windows/Editor o fuera de Play Store, los botones de pago permanecen deshabilitados (`"No disponible"`).
2. **Inicio de Compra (`launchPurchase`):** Solo se lanza tras confirmación explícita del jugador y registra `AnalyticsAndRetentionTracker.RecordRealIapLifecycle(..., "initiated")`.
3. **Estado `PENDING` (`OnPlayBillingPurchasePending`):** Bloquea estrictamente cualquier entrega hasta que Google Play confirme `PURCHASED`. Verificado por prueba automatizada (`iapPending == 1`, `0` gemas acreditadas).
4. **Cancelación (`USER_CANCELED` → `OnPlayBillingPurchaseCanceled`):** Cierra limpiamente sin entregar recursos ni mostrar error falso (`iapCanceled == 1`).
5. **Validación, Idempotencia y Entrega (`OnPlayBillingPurchaseReceived`):**
   - Atraviesa la interfaz `IBillingReceiptVerifier`.
   - Calcula el digest `SHA-256` del `purchaseToken` y comprueba `deliveredPlayReceipts`: si el token ya fue entregado, **bloquea la doble acreditación (`iapDuplicateBlocked++`)** sin volver a sumar gemas/oro.
   - Guarda el perfil localmente ANTES de invocar `completePurchase(sku, token, isConsumable)` (`consumeAsync` para consumibles, `acknowledgePurchase` para compras únicas).
6. **Restauración Explícita (`Restaurar compras` + `queryPurchasesAsync`):** Botón visible dedicado en la pantalla `Tienda Google Play (Dinero Real)` que ejecuta `RestorePurchases()` y devuelve confirmación visual (`OnPlayBillingRestoreCompleted`).

> [!WARNING]
> **Límite Crítico Antes de Cobros Reales Públicos:**  
> Actualmente `GooglePlayBillingService.ReceiptVerifier` utiliza `ProvisionalClientReceiptVerifier` (`RequiresServerValidationForProduction == true`). Aunque el flujo Android BillingClient 8.3.0 es real y funcional para pruebas internas / License Testers de Google Play, **NO es seguro activar monetización pública masiva sin conectar un servidor backend que verifique cada `purchaseToken` contra Google Play Developer API (`androidpublisher.purchases.products.get`)**.

---

## 2. Matriz de Seguridad y Persistencia: Qué Protege el Cliente vs. Qué Exige Servidor

| Vector de Ataque / Riesgo | Protección Implementada en Cliente (Ciclo 10) | ¿Es Suficiente Solo en Cliente? | Validación de Servidor Obligatoria Antes de Lanzamiento Público |
| :--- | :--- | :---: | :--- |
| **Edición manual de archivo guardado (Oro, Gemas, Frutas, Niveles)** | `SaveAndBackendSyncService` sella el JSON con `SHA-256` sobre todos los campos (`ComputeChecksum`), más etiqueta `HMAC-SHA256` (`ComputeHmacIntegrityTag`) y respaldo automático `_backup`. | **NO** *(un atacante con root / Frida / descompilación IL2CPP puede extraer la sal y re-firmar).* | **SÍ:** Perfil autoritativo en servidor (cloud save firmado + validación de deltas de recursos en backend). |
| **Replay / Rollback de copia antigua del guardado** | Contador monótono `commercial.saveRevision` verificado contra clave sombra `StorageKey + "_rev"` (`IsSaveRollbackSuspected`). | **PARCIAL** *(resiste copias simples en `PlayerPrefs`, pero no borrado total de preferencias con backup externo).* | **SÍ:** Control de versión / `ETag` en base de datos remota del jugador. |
| **Manipulación del reloj hacia atrás (Time-Travel)** | `highWaterUtcDay` y `highWaterUnixUtc` monótonos en `MissionsAndAlbumCatalog.RollCounters` y `SaveAndBackendSyncService.SaveLocal`; detecta retrocesos en `clockAnomalyCount`. | **PARCIAL** *(impide reiniciar misiones/topes retrocediendo el reloj, pero saltar el reloj hacia adelante sigue dependiendo del reloj local).* | **SÍ:** Fuente de hora UTC autoritativa del servidor (o NTP verificado en backend) para misiones diarias, eventos UTC y cofre offline. |
| **Granjeo infinito en modos repetibles y minijuegos** | Topes diarios UTC (`TryConsumeDailyRepeatableAllowance`) en Taller Frutal, Sigilo, Incursión Vikinga, Luciérnagas, Repetición de Campaña, **Asalto de Jefes (`2/día`)**, **Contrarreloj (`2/día`)**, **Asedio Solar (`2/día`)** y **Duelo de Liga (`4/día`)**. | **PARCIAL** *(cierra el exploit para jugadores normales; vulnerable si manipulan memoria/reloj).* | **SÍ:** Contadores diarios autoritativos en servidor para economías competitivas o con recompensas de gemas. |
| **Falsificación o duplicación de compras Google Play** | `deliveredPlayReceipts` (digest SHA-256) bloquea entregas duplicadas locales; `IBillingReceiptVerifier` deja preparada la capa de verificación. | **NO** *(herramientas como Lucky Patcher / hooking pueden falsificar callbacks locales si no hay validación remota).* | **OBLIGATORIO:** Backend que valide `purchaseToken` contra Google Play Developer API + Real-Time Developer Notifications (RTDN) para revocaciones/reembolsos. |
| **Integridad del binario APK/AAB y dispositivos rooteados** | Compilación IL2CPP ARM64 y firma criptográfica de subida (`.aab`). | **NO** | **OBLIGATORIO:** Integrar **Google Play Integrity API** verificada en backend antes de habilitar ligas globales o compras masivas. |
| **Clasificaciones y Ligas Competitivas** | Actualmente la Liga es explícitamente **local contra IA** (`Liga local · Contra la IA`), sin tabla global vulnerable. | **SÍ (mientras sea 100% local)** | **OBLIGATORIO si se abre PvP/Rankings globales:** Verificación de puntuaciones y replays en servidor. |
