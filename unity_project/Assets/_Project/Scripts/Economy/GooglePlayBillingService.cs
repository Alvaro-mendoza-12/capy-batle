using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using CapyMergeDefense.Data;
using UnityEngine;

namespace CapyMergeDefense.Economy
{
    [Serializable]
    internal sealed class PlayBillingProductListDto
    {
        public PlayBillingProductDto[] items;
    }

    [Serializable]
    internal sealed class PlayBillingProductDto
    {
        public string sku;
        public string title;
        public string price;
    }

    public sealed class ServerBillingVerificationOutcome
    {
        public bool Accepted;
        public bool VerifiedByAuthoritativeServer;
        public bool BackendUnconfigured;
        public string Reason = "";
        public NovvinPurchaseVerifyResponseDto ServerPayload;
    }

    /// <summary>
    /// Google Play Billing integration bridge for CAPY-BATTLE.
    /// On Android, delegates directly to com.novvin.capybattle.billing.CapyPlayBillingBridge (BillingClient 8.3.0).
    /// Supports authoritative server-first receipt validation via NOVVIN before delivering rewards or consuming/acknowledging.
    /// </summary>
    public sealed class GooglePlayBillingService : MonoBehaviour
    {
        private const string BridgeClass = "com.novvin.capybattle.billing.CapyPlayBillingBridge";
        private readonly Dictionary<string, string> _livePrices = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _consumableSkus = new HashSet<string>(StringComparer.Ordinal);
        private bool _initialized;

        public Func<string, string, string, Task<ServerBillingVerificationOutcome>> ServerReceiptVerifierAsync { get; set; }
        public bool LastServerVerificationSucceeded { get; private set; }
        public bool IsServerReceiptVerificationActive => ServerReceiptVerifierAsync != null;
        internal Task LastPurchaseTask { get; private set; } = Task.CompletedTask;
        public bool IsStoreReady { get; private set; }
        public bool IsProductAvailable(string sku) => IsStoreReady && !string.IsNullOrWhiteSpace(sku) && _livePrices.ContainsKey(sku);
        public string LastStatusMessage { get; private set; } = "Google Play · Conectando...";
        public int LastRestoredCount { get; private set; }

        public event Action OnCatalogUpdated;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        internal Func<string, string, bool> DeliverTestPurchase { private get; set; }
#endif
        internal Func<string, string, NovvinPurchaseVerifyResponseDto, bool> DeliverServerVerifiedPurchase { private get; set; }
        public event Action<string, string> OnPurchaseError;                        // (sku, userMessage)
        public event Action<string, string> OnPurchasePending;                      // (sku, userMessage)
        public event Action<string> OnPurchaseCanceled;                             // (sku)
        public event Action<int> OnRestoreCompleted;                                // (restoredCount)

        public bool IsConsumableSku(string sku) => !string.IsNullOrWhiteSpace(sku) && _consumableSkus.Contains(sku.Trim());

        public void Initialize(IEnumerable<PlayStoreProduct> products)
        {
            if (_initialized) return;
            _initialized = true;

            _consumableSkus.Clear();
            var skus = new List<string>(10);
            if (products != null)
            {
                foreach (var p in products)
                {
                    if (p != null && !string.IsNullOrWhiteSpace(p.sku))
                    {
                        string clean = p.sku.Trim();
                        skus.Add(clean);
                        if (!p.one_time_purchase) _consumableSkus.Add(clean);
                    }
                }
            }
            string csv = string.Join(",", skus);

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass(BridgeClass))
                {
                    bridge.CallStatic("initialize", activity, gameObject.name, csv);
                    LastStatusMessage = "Google Play · Conectando con la tienda...";
                }
            }
            catch (Exception ex)
            {
                IsStoreReady = false;
                LastStatusMessage = "Google Play no disponible en este dispositivo.";
                Debug.LogWarning($"[CapyPlayBilling] Init error: {ex.Message}");
            }
#else
            IsStoreReady = false;
            LastStatusMessage = "Tienda Google Play (Dinero Real) · Disponible al instalar desde Google Play en Android.";
#endif
        }

        public string GetDisplayPrice(PlayStoreProduct product)
        {
            if (product == null) return "";
            if (!string.IsNullOrEmpty(product.sku) &&
                _livePrices.TryGetValue(product.sku, out string live) &&
                !string.IsNullOrWhiteSpace(live))
            {
                return live;
            }
            return product.FormattedFallbackPrice;
        }

        public void Purchase(string sku, string playerId)
        {
            if (string.IsNullOrWhiteSpace(sku) || !CapyPlayerIdentity.IsPlayerId(playerId)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsProductAvailable(sku))
            {
                OnPurchaseError?.Invoke(sku, LastStatusMessage);
                return;
            }
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass(BridgeClass))
                {
                    string accountId = Digest("capy-battle:" + playerId).ToLowerInvariant();
                    bridge.CallStatic("launchPurchase", activity, sku.Trim(), accountId);
                }
            }
            catch (Exception ex)
            {
                OnPurchaseError?.Invoke(sku, "Error al abrir Google Play: " + ex.Message);
            }
#else
            LastStatusMessage = "Google Play Billing requiere instalar el paquete desde Google Play en Android.";
            OnPurchaseError?.Invoke(sku, LastStatusMessage);
#endif
        }

        public void RestorePurchases()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                LastStatusMessage = "Consultando compras previas en Google Play...";
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass(BridgeClass);
                bridge.CallStatic("restorePurchases", activity);
            }
            catch
            {
                LastStatusMessage = "No se pudo consultar el historial de Google Play.";
                OnRestoreCompleted?.Invoke(0);
            }
#else
            LastStatusMessage = "Restauración disponible al iniciar sesión con Google Play en Android.";
            OnRestoreCompleted?.Invoke(0);
#endif
        }

        // --- JNI Callbacks invoked by CapyPlayBillingBridge via UnitySendMessage ---

        public void OnPlayBillingState(string payload)
        {
            if (string.IsNullOrEmpty(payload)) return;
            if (payload.StartsWith("READY", StringComparison.Ordinal))
            {
                IsStoreReady = true;
                LastStatusMessage = "Google Play conectado · Consultando productos disponibles...";
            }
            else if (payload.StartsWith("DISCONNECTED", StringComparison.Ordinal))
            {
                IsStoreReady = false;
                _livePrices.Clear();
                LastStatusMessage = "Google Play se desconectó temporalmente. Reintenta al comprar.";
            }
            else
            {
                IsStoreReady = false;
                _livePrices.Clear();
                LastStatusMessage = "Google Play Billing no disponible en este dispositivo.";
            }
            OnCatalogUpdated?.Invoke();
        }

        public void OnPlayBillingProductsJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            try
            {
                var parsed = JsonUtility.FromJson<PlayBillingProductListDto>(json);
                if (parsed?.items != null)
                {
                    _livePrices.Clear();
                    foreach (var item in parsed.items)
                    {
                        if (item != null && !string.IsNullOrWhiteSpace(item.sku) && !string.IsNullOrWhiteSpace(item.price))
                            _livePrices[item.sku.Trim()] = item.price.Trim();
                    }
                    LastStatusMessage = _livePrices.Count == 0
                        ? "Google Play no ofrece recargas activas para esta cuenta en este momento."
                        : $"Google Play conectado · {_livePrices.Count} productos reales disponibles.";
                    OnCatalogUpdated?.Invoke();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CapyPlayBilling] Product parse warning: {ex.Message}");
            }
        }

        [UnityEngine.Scripting.Preserve]
        public void OnPlayBillingPurchaseReceived(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return;
            string[] parts = payload.Split('|');
            string sku = parts.Length > 0 ? parts[0].Trim() : "";
            string token = parts.Length > 1 ? parts[1].Trim() : "";
            string orderId = parts.Length > 2 ? parts[2].Trim() : "";
            if (string.IsNullOrEmpty(sku) || string.IsNullOrEmpty(token)) return;

            bool acknowledged = parts.Length > 3 && bool.TryParse(parts[3], out var settled) && settled;
            bool unboundRestore = parts.Length > 4 && bool.TryParse(parts[4], out var legacy) && legacy;
            LastPurchaseTask = VerifyAndDeliverAuthoritativelyAsync(sku, token, orderId, acknowledged, unboundRestore);
        }

        public async Task<bool> VerifyAndDeliverAuthoritativelyAsync(string sku, string token, string orderId, bool acknowledged = false, bool unboundRestore = false)
        {
            if (ServerReceiptVerifierAsync == null)
            {
                LastServerVerificationSucceeded = false;
                LastStatusMessage = "Verificador de servidor no configurado.";
                OnPurchaseError?.Invoke(sku, LastStatusMessage);
                return false;
            }
            LastStatusMessage = "Verificando recibo de Google Play en el servidor NOVVIN...";
            ServerBillingVerificationOutcome outcome;
            try
            {
                outcome = await ServerReceiptVerifierAsync(sku, token, orderId);
            }
            catch
            {
                LastServerVerificationSucceeded = false;
                LastStatusMessage = "Sin conexión para verificar la compra. Google Play conservará tu recibo para reintentar.";
                OnPurchaseError?.Invoke(sku, LastStatusMessage);
                return false;
            }

            var grant = outcome?.ServerPayload;
            if (outcome == null || !outcome.Accepted || !outcome.VerifiedByAuthoritativeServer || grant == null || !grant.verifiedByServer ||
                (grant.status != "granted" && grant.status != "already_granted") ||
                !string.Equals(sku, grant.sku, StringComparison.Ordinal) ||
                grant.grantedGems < 0 || grant.grantedGold < 0 ||
                (grant.grantedGems == 0 && grant.grantedGold == 0 && !grant.noAdsUnlocked && string.IsNullOrEmpty(grant.grantedUnitId)))
            {
                LastServerVerificationSucceeded = false;
                LastStatusMessage = outcome?.Accepted != true && !string.IsNullOrWhiteSpace(outcome?.Reason)
                    ? outcome.Reason
                    : "La entrega sigue pendiente. Vuelve a comprobar tus compras en el mercado.";
                OnPurchaseError?.Invoke(sku, LastStatusMessage);
                return false;
            }

            LastServerVerificationSucceeded = true;
            grant.restoringAcknowledgedEntitlement = acknowledged && !IsConsumableSku(sku) &&
                (grant.status == "already_granted" || unboundRestore);
            return DeliverAndAcknowledge(sku, token, grant);
        }

        private static string Digest(string value)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
        }

        private bool DeliverAndAcknowledge(string sku, string token, NovvinPurchaseVerifyResponseDto grant)
        {
            try
            {
                if (DeliverServerVerifiedPurchase?.Invoke(sku, Digest(token), grant) != true) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
                using var bridge = new AndroidJavaClass(BridgeClass);
                bridge.CallStatic("completePurchase", sku, token, IsConsumableSku(sku));
#endif
                LastStatusMessage = "Compra verificada por NOVVIN y entregada.";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CapyPlayBilling] Delivery incomplete: {ex.GetType().Name}");
                OnPurchaseError?.Invoke(sku, "Google Play volverá a comprobar la compra al abrir el mercado.");
                return false;
            }
        }

        public void OnPlayBillingPurchasePending(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return;
            string[] parts = payload.Split('|');
            string sku = parts.Length > 0 ? parts[0].Trim() : "";
            string msg = parts.Length > 1 ? parts[1].Trim() : "Compra pendiente de pago en Google Play. Se entregará al confirmarse.";
            LastStatusMessage = msg;
            OnPurchasePending?.Invoke(sku, msg);
        }

        public void OnPlayBillingPurchaseCanceled(string sku)
        {
            LastStatusMessage = "Compra cancelada por el usuario. No se realizó ningún cargo.";
            OnPurchaseCanceled?.Invoke(sku ?? "");
        }

        public void OnPlayBillingRestoreCompleted(string countStr)
        {
            int.TryParse(countStr, out int count);
            LastRestoredCount = count;
            LastStatusMessage = count > 0
                ? $"Google Play encontró {count} compras para comprobar con NOVVIN."
                : "Compras verificadas: no hay compras pendientes por restaurar.";
            OnRestoreCompleted?.Invoke(count);
        }

        public void OnPlayBillingPurchaseError(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return;
            string[] parts = payload.Split('|');
            string sku = parts.Length > 0 ? parts[0].Trim() : "";
            string codeStr = parts.Length > 1 ? parts[1].Trim() : "";
            string message = parts.Length > 2 ? parts[2].Trim() : "No se pudo completar la compra.";
            if (codeStr == "1") // BillingResponseCode.USER_CANCELED
            {
                OnPlayBillingPurchaseCanceled(sku);
                return;
            }
            if (codeStr == "1001") // PENDING state
            {
                OnPlayBillingPurchasePending($"{sku}|{message}");
                return;
            }
            LastStatusMessage = message;
            OnPurchaseError?.Invoke(sku, message);
        }

#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        // Local visual and economy fixtures. Device purchase callbacks always go to NOVVIN.

        internal void SimulateCatalogLoadedForTest(params (string sku, string price)[] items)
        {
            IsStoreReady = true;
            _livePrices.Clear();
            foreach (var (sku, price) in items)
                if (!string.IsNullOrWhiteSpace(sku)) _livePrices[sku.Trim()] = price;
            LastStatusMessage = $"Google Play (Test Harness) · {_livePrices.Count} productos simulados.";
            OnCatalogUpdated?.Invoke();
        }

        internal void SimulateVerifiedPurchaseForTest(string sku, string orderId) =>
            DeliverTestPurchase?.Invoke(sku, Digest("test_token_" + orderId));

        internal void SimulatePendingPurchaseForTest(string sku) =>
            OnPlayBillingPurchasePending($"{sku}|Compra pendiente de aprobación en Google Play (test).");

        internal void SimulateUserCanceledForTest(string sku) =>
            OnPlayBillingPurchaseCanceled(sku);

        internal void SimulateRestoreForTest(string sku, string orderId)
        {
            DeliverTestPurchase?.Invoke(sku, Digest("restore_token_" + orderId));
            OnPlayBillingRestoreCompleted("1");
        }
#endif
    }
}
