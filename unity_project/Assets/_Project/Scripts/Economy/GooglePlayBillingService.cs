using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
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

    /// <summary>
    /// Google Play Billing integration bridge for CAPY-BATTLE.
    /// On Android, delegates directly to com.novvin.capybattle.billing.CapyPlayBillingBridge.
    /// Completes the Play purchase after the local profile saves the delivered items and receipt.
    /// </summary>
    public sealed class GooglePlayBillingService : MonoBehaviour
    {
        private const string BridgeClass = "com.novvin.capybattle.billing.CapyPlayBillingBridge";
        private readonly Dictionary<string, string> _livePrices = new Dictionary<string, string>(StringComparer.Ordinal);
        private bool _initialized;

        public bool IsStoreReady { get; private set; }
        public bool IsProductAvailable(string sku) => IsStoreReady && !string.IsNullOrWhiteSpace(sku) && _livePrices.ContainsKey(sku);
        public string LastStatusMessage { get; private set; } = "Google Play · Conectando...";

        public event Action OnCatalogUpdated;
        internal Func<string, string, bool> DeliverPurchase { private get; set; }   // (sku, receipt digest)
        public event Action<string, string, string> OnPurchaseTokenDelivered;       // (sku, raw purchaseToken, orderId)
        public event Action<string, string> OnPurchaseError;     // (sku, userMessage)

        public void Initialize(IEnumerable<PlayStoreProduct> products)
        {
            if (_initialized) return;
            _initialized = true;

            var skus = new List<string>(10);
            if (products != null)
            {
                foreach (var p in products)
                {
                    if (p != null && !string.IsNullOrWhiteSpace(p.sku))
                        skus.Add(p.sku.Trim());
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
            LastStatusMessage = "La recarga requiere un producto activo en Google Play para Android.";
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

        public void Purchase(string sku)
        {
            if (string.IsNullOrWhiteSpace(sku)) return;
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
                    bridge.CallStatic("launchPurchase", activity, sku.Trim());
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
                using (var bridge = new AndroidJavaClass(BridgeClass))
                    bridge.CallStatic("restorePurchases");
            }
            catch { }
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
                    LastStatusMessage = _livePrices.Count == 0 ? "Google Play no ofrece recargas para esta cuenta en este momento."
                        : $"Google Play conectado · {_livePrices.Count} paquetes disponibles.";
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
            try
            {
                using var sha = SHA256.Create();
                string digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(token))).Replace("-", "");
                if (DeliverPurchase?.Invoke(sku, digest) != true) return;
#if UNITY_ANDROID && !UNITY_EDITOR
                using var bridge = new AndroidJavaClass(BridgeClass);
                bridge.CallStatic("completePurchase", sku, token);
#endif
                LastStatusMessage = "Compra entregada.";
                OnPurchaseTokenDelivered?.Invoke(sku, token, orderId);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CapyPlayBilling] Delivery incomplete: {ex.GetType().Name}");
                OnPurchaseError?.Invoke(sku, "Google Play volverá a comprobar la compra al abrir el mercado.");
            }
        }

        public void OnPlayBillingPurchaseError(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) return;
            string[] parts = payload.Split('|');
            string sku = parts.Length > 0 ? parts[0].Trim() : "";
            string message = parts.Length > 2 ? parts[2].Trim() : "No se pudo completar la compra.";
            LastStatusMessage = message;
            OnPurchaseError?.Invoke(sku, message);
        }

        internal void SimulateVerifiedPurchaseForTest(string sku, string orderId)
        {
            OnPlayBillingPurchaseReceived($"{sku}|test_token_{orderId}|{orderId}");
        }
    }
}
