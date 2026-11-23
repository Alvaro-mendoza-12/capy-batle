using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    /// <summary>
    /// Strict provenance label so deterministic simulations, automated QA runs,
    /// and real human player sessions are NEVER conflated or misrepresented.
    /// </summary>
    public static class TelemetryDataOrigin
    {
        public const string DeterministicSimulation = "DETERMINISTIC_SIMULATION";
        public const string AutomatedTestRun = "AUTOMATED_TEST_RUN";
        public const string RealHumanSession = "REAL_HUMAN_SESSION";
    }

    [Serializable]
    public sealed class StageMetricEntry
    {
        public int stage;
        public int started;
        public int completed;
        public int failed;
        public int abandoned;
    }

    [Serializable]
    public sealed class ProductViewMetric
    {
        public string productId;
        public int views;
        public int purchases;
    }

    [Serializable]
    public sealed class RetentionAndAnalyticsData
    {
        public string dataOrigin = TelemetryDataOrigin.RealHumanSession;
        public int firstInstallUtcDay;
        public List<int> activeUtcDays = new List<int>();
        public int sessionCount;
        public float totalSessionSeconds;
        public float longestSessionSeconds;

        // Tutorial funnel
        public bool tutorialStarted;
        public bool tutorialCompleted;
        public int tutorialHighestStep;

        // Per-stage funnel (1..40)
        public List<StageMetricEntry> stageMetrics = new List<StageMetricEntry>();

        // Store & Monetization funnel (strictly separating Google Play Real Money IAP vs Virtual Currency)
        public List<ProductViewMetric> productMetrics = new List<ProductViewMetric>();
        public int iapInitiated;
        public int iapPending;
        public int iapCompleted;
        public int iapCanceled;
        public int iapRestored;
        public int iapDuplicateBlocked;
        public int iapFailed;
        public int virtualBundlePurchases;
        public int boutiqueCosmeticPurchases;

        // Resource accumulation snapshots (updated on save/session end)
        public long lastGoldBalance;
        public int lastGemsBalance;
        public int lastFruitsBalance;
        public int lastNectarBalance;
        public int lastEssenceBalance;
    }

    /// <summary>
    /// Clean integration boundary for external analytics backends (Firebase Analytics / GameAnalytics / BigQuery).
    /// Until an external SDK is configured and privacy consent is collected, events stay strictly local.
    /// </summary>
    public interface IAnalyticsSink
    {
        bool IsExternalBackendConnected { get; }
        bool IsRemoteTransmissionConsented { get; }
        int QueuedRemoteBatchCount { get; }
        void SetUserConsent(bool granted);
        void TrackEvent(string eventName, string payloadJson);
    }

    /// <summary>
    /// Privacy-first opt-in analytics sink:
    /// - Defaults to OPT-OUT (local buffer only; zero network transmission without explicit user consent AND remote endpoint).
    /// - Strips/forbids PII by schema design and queues anonymized event batches ready for Firebase/BigQuery/NOVVIN collector.
    /// </summary>
    public sealed class ConsentAwareRemoteAnalyticsSink : IAnalyticsSink
    {
        public string ConfiguredCollectorEndpoint { get; set; } = "";
        public bool IsRemoteTransmissionConsented { get; private set; }
        public bool IsExternalBackendConnected => IsRemoteTransmissionConsented && !string.IsNullOrWhiteSpace(ConfiguredCollectorEndpoint);
        public int QueuedRemoteBatchCount => PendingRemoteQueue.Count;
        public readonly List<string> RecentEvents = new List<string>(64);
        public readonly List<string> PendingRemoteQueue = new List<string>(64);

        public void SetUserConsent(bool granted)
        {
            IsRemoteTransmissionConsented = granted;
            if (!granted) PendingRemoteQueue.Clear();
        }

        public void TrackEvent(string eventName, string payloadJson)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            string line = $"{DateTime.UtcNow:O}|{eventName}|{payloadJson}";
            RecentEvents.Add(line);
            if (RecentEvents.Count > 128) RecentEvents.RemoveAt(0);
            if (IsRemoteTransmissionConsented)
            {
                PendingRemoteQueue.Add(line);
                if (PendingRemoteQueue.Count > 128) PendingRemoteQueue.RemoveAt(0);
            }
        }
    }

    public static class AnalyticsAndRetentionTracker
    {
        public static IAnalyticsSink ActiveSink { get; set; } = new ConsentAwareRemoteAnalyticsSink();

        public static void ApplyConsentPreference(PlayerSavePayload profile, bool granted)
        {
            if (profile != null)
            {
                profile.commercial ??= new CommercialProgress();
                profile.commercial.analyticsConsentPrompted = true;
                profile.commercial.analyticsConsentGranted = granted;
            }
            ActiveSink?.SetUserConsent(granted);
        }

        private static RetentionAndAnalyticsData Ensure(PlayerSavePayload profile)
        {
            if (profile == null) return null;
            profile.commercial ??= new CommercialProgress();
            profile.commercial.analytics ??= new RetentionAndAnalyticsData();
            return profile.commercial.analytics;
        }

        public static void RecordSessionStart(PlayerSavePayload profile, int utcDay, string origin = TelemetryDataOrigin.RealHumanSession)
        {
            var a = Ensure(profile);
            if (a == null) return;
            a.dataOrigin = origin;
            if (a.firstInstallUtcDay <= 0) a.firstInstallUtcDay = utcDay;
            a.activeUtcDays ??= new List<int>();
            if (!a.activeUtcDays.Contains(utcDay))
            {
                a.activeUtcDays.Add(utcDay);
                if (a.activeUtcDays.Count > 90) a.activeUtcDays.RemoveAt(0);
            }
            a.sessionCount++;
            SnapshotResources(profile);
            ActiveSink?.TrackEvent("session_start", $"{{\"utcDay\":{utcDay},\"sessions\":{a.sessionCount},\"origin\":\"{origin}\"}}");
        }

        public static void RecordSessionDuration(PlayerSavePayload profile, float sessionSeconds)
        {
            var a = Ensure(profile);
            if (a == null || sessionSeconds <= 0f) return;
            a.totalSessionSeconds += sessionSeconds;
            if (sessionSeconds > a.longestSessionSeconds) a.longestSessionSeconds = sessionSeconds;
            SnapshotResources(profile);
        }

        public static void RecordTutorialStep(PlayerSavePayload profile, int step, bool completed)
        {
            var a = Ensure(profile);
            if (a == null) return;
            a.tutorialStarted = true;
            if (step > a.tutorialHighestStep) a.tutorialHighestStep = step;
            if (completed) a.tutorialCompleted = true;
            ActiveSink?.TrackEvent("tutorial_progress", $"{{\"step\":{step},\"completed\":{(completed ? "true" : "false")}}}");
        }

        public static void RecordStageOutcome(PlayerSavePayload profile, int stage, bool startedOnly, bool won, bool abandoned)
        {
            var a = Ensure(profile);
            if (a == null || stage <= 0) return;
            a.stageMetrics ??= new List<StageMetricEntry>();
            var entry = a.stageMetrics.Find(e => e.stage == stage);
            if (entry == null)
            {
                entry = new StageMetricEntry { stage = stage };
                a.stageMetrics.Add(entry);
            }
            if (startedOnly)
            {
                entry.started++;
                ActiveSink?.TrackEvent("stage_start", $"{{\"stage\":{stage}}}");
                return;
            }
            if (abandoned) entry.abandoned++;
            else if (won) entry.completed++;
            else entry.failed++;
            SnapshotResources(profile);
            ActiveSink?.TrackEvent("stage_end", $"{{\"stage\":{stage},\"won\":{(won ? "true" : "false")},\"abandoned\":{(abandoned ? "true" : "false")}}}");
        }

        public static void RecordProductConsulted(PlayerSavePayload profile, string productId)
        {
            var a = Ensure(profile);
            if (a == null || string.IsNullOrEmpty(productId)) return;
            a.productMetrics ??= new List<ProductViewMetric>();
            var item = a.productMetrics.Find(x => x.productId == productId);
            if (item == null)
            {
                item = new ProductViewMetric { productId = productId };
                a.productMetrics.Add(item);
            }
            item.views++;
            ActiveSink?.TrackEvent("product_view", $"{{\"productId\":\"{productId}\"}}");
        }

        public static void RecordVirtualPurchase(PlayerSavePayload profile, string productId, bool isCosmetic)
        {
            var a = Ensure(profile);
            if (a == null || string.IsNullOrEmpty(productId)) return;
            a.productMetrics ??= new List<ProductViewMetric>();
            var item = a.productMetrics.Find(x => x.productId == productId);
            if (item == null)
            {
                item = new ProductViewMetric { productId = productId };
                a.productMetrics.Add(item);
            }
            item.purchases++;
            if (isCosmetic) a.boutiqueCosmeticPurchases++;
            else a.virtualBundlePurchases++;
            SnapshotResources(profile);
            ActiveSink?.TrackEvent("virtual_purchase", $"{{\"productId\":\"{productId}\",\"cosmetic\":{(isCosmetic ? "true" : "false")}}}");
        }

        public static void RecordRealIapLifecycle(PlayerSavePayload profile, string sku, string state)
        {
            var a = Ensure(profile);
            if (a == null) return;
            switch (state)
            {
                case "initiated": a.iapInitiated++; break;
                case "pending": a.iapPending++; break;
                case "completed":
                    a.iapCompleted++;
                    if (!string.IsNullOrEmpty(sku))
                    {
                        a.productMetrics ??= new List<ProductViewMetric>();
                        var item = a.productMetrics.Find(x => x.productId == sku);
                        if (item == null)
                        {
                            item = new ProductViewMetric { productId = sku };
                            a.productMetrics.Add(item);
                        }
                        item.purchases++;
                    }
                    break;
                case "canceled": a.iapCanceled++; break;
                case "restored": a.iapRestored++; break;
                case "duplicate_blocked": a.iapDuplicateBlocked++; break;
                case "failed": a.iapFailed++; break;
            }
            SnapshotResources(profile);
            ActiveSink?.TrackEvent("real_iap_" + state, $"{{\"sku\":\"{sku}\"}}");
        }

        public static void SnapshotResources(PlayerSavePayload profile)
        {
            var a = Ensure(profile);
            if (a == null) return;
            a.lastGoldBalance = profile.gold;
            a.lastGemsBalance = profile.gems;
            a.lastFruitsBalance = profile.journey?.food ?? 0;
            a.lastNectarBalance = profile.commercial?.ascensionNectar ?? 0;
            a.lastEssenceBalance = profile.evolutionEssence;
        }

        public static bool HasRetentionDay(PlayerSavePayload profile, int targetDeltaDays)
        {
            var a = profile?.commercial?.analytics;
            if (a == null || a.firstInstallUtcDay <= 0 || a.activeUtcDays == null) return false;
            int targetDay = a.firstInstallUtcDay + targetDeltaDays;
            for (int i = 0; i < a.activeUtcDays.Count; i++)
                if (a.activeUtcDays[i] >= targetDay) return true;
            return false;
        }

        public static float AverageSessionSeconds(PlayerSavePayload profile)
        {
            var a = profile?.commercial?.analytics;
            if (a == null || a.sessionCount <= 0) return 0f;
            return a.totalSessionSeconds / a.sessionCount;
        }

        public static string BuildRetentionSummaryReport(PlayerSavePayload profile)
        {
            var a = Ensure(profile);
            if (a == null) return "Sin datos de analítica.";
            bool d1 = HasRetentionDay(profile, 1);
            bool d7 = HasRetentionDay(profile, 7);
            bool d30 = HasRetentionDay(profile, 30);
            int totalAbandons = 0, totalCompleted = 0;
            if (a.stageMetrics != null)
            {
                foreach (var s in a.stageMetrics)
                {
                    totalAbandons += s.abandoned;
                    totalCompleted += s.completed;
                }
            }
            return $"[Analítica CAPY-BATTLE · Origen: {a.dataOrigin}] " +
                   $"Tutorial: {(a.tutorialCompleted ? "COMPLETADO" : $"Paso {a.tutorialHighestStep}")} | " +
                   $"Retención real: D1={(d1 ? "Sí" : "Pendiente")} · D7={(d7 ? "Sí" : "Pendiente")} · D30={(d30 ? "Sí" : "Pendiente")} | " +
                   $"Sesiones: {a.sessionCount} (media {AverageSessionSeconds(profile):0.0}s) | " +
                   $"Etapas: {totalCompleted} ganadas / {totalAbandons} abandonadas | " +
                   $"IAP Google Play: {a.iapCompleted} comp. / {a.iapCanceled} canc. / {a.iapRestored} rest. | " +
                   $"Canjes virtuales: {a.virtualBundlePurchases} lotes, {a.boutiqueCosmeticPurchases} cosméticos";
        }
    }
}
