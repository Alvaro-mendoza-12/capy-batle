using System;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Honest monetization & advertising readiness inspection service.
    /// Never fakes ad playback or store transactions when Unity Ads / Google Play Billing SDKs
    /// are not installed or configured for the target store account.
    /// </summary>
    public static class AdsReadinessService
    {
        public static bool IsUnityAdsSdkInstalled =>
            Type.GetType("UnityEngine.Advertisements.Advertisement, UnityEngine.Advertisements") != null;

        public static bool IsGooglePlayBillingInstalled =>
            Type.GetType("UnityEngine.Purchasing.UnityPurchasing, UnityEngine.Purchasing") != null;

        public static string RewardedAdStatusText => IsUnityAdsSdkInstalled
            ? "Anuncio voluntario listo · Sin interrupciones automáticas"
            : "Anuncio opcional desactivado (requiere configurar SDK de Unity Ads)";

        public static string BillingStatusText => IsGooglePlayBillingInstalled
            ? "Conectado a Google Play Billing"
            : "Catálogo de vista previa · Requiere activar Unity IAP en Google Play Console";

        public static bool TryShowRewardedAd(string placementId, Action onVerifiedReward, out string reason)
        {
            if (!IsUnityAdsSdkInstalled)
            {
                reason = "Anuncios recompensados no configurados aún en este paquete.";
                return false;
            }
            // Only invokes onVerifiedReward after real SDK ShowListener confirms completion.
            reason = "Requiere Game ID de producción en Unity Services.";
            return false;
        }
    }
}
