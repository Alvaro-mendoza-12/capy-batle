using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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

    public sealed class QueuedAnalyticsEvent
    {
        public string EventName;
        public int UtcDay;
        public string PayloadJson;
    }

    /// <summary>
    /// Clean integration boundary for remote anonymized analytics (NOVVIN / BigQuery / Firebase).
    /// Strictly enforces explicit opt-in consent before queuing or transmitting any event.
    /// </summary>
    public interface IAnalyticsSink
    {
        bool IsExternalBackendConnected { get; }
        bool IsRemoteTransmissionConsented { get; }
        int QueuedRemoteBatchCount { get; }
        string ConfiguredCollectorEndpoint { get; set; }
        void SetUserConsent(bool granted);
        void TrackEvent(string eventName, string payloadJson);
        Task<(bool Ok, int SentCount, string Status)> FlushBatchAsync(HttpClient http, string installHash, string dataOrigin, CancellationToken ct = default);
    }

    /// <summary>
    /// Privacy-first opt-in remote analytics sink:
    /// - Defaults to OPT-OUT (zero remote queuing or HTTP transmission without explicit consent).
    /// - Rejects/redacts PII patterns before queuing.
    /// - Batches anonymized events to POST /v1/games/capy-battle/analytics/events with retry safety.
    /// </summary>
    public sealed class ConsentAwareRemoteAnalyticsSink : IAnalyticsSink
    {
        public string ConfiguredCollectorEndpoint { get; set; } = "";
        public bool IsRemoteTransmissionConsented { get; private set; }
        public bool IsExternalBackendConnected => IsRemoteTransmissionConsented && !string.IsNullOrWhiteSpace(ConfiguredCollectorEndpoint);
        public int QueuedRemoteBatchCount => PendingRemoteQueue.Count;
        public int TotalFlushedEvents { get; private set; }
        public string LastFlushStatus { get; private set; } = "Sin envíos remotos";
        public readonly List<string> RecentEvents = new List<string>(64);
        public readonly List<QueuedAnalyticsEvent> PendingRemoteQueue = new List<QueuedAnalyticsEvent>(64);

        public void SetUserConsent(bool granted)
        {
            IsRemoteTransmissionConsented = granted;
            if (!granted) PendingRemoteQueue.Clear();
        }

        public static string ComputeAnonymousInstallHash(string localPlayerId)
        {
            string seed = string.IsNullOrWhiteSpace(localPlayerId) ? "capy_anon_device" : localPlayerId.Trim();
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes("CAPY_ANON_V1|" + seed));
            var sb = new StringBuilder(64);
            foreach (byte b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        public static string SanitizeJsonNoPii(string payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson)) return "{}";
            string lower = payloadJson.ToLowerInvariant();
            if (lower.Contains("\"email\"") || lower.Contains("\"phone\"") || lower.Contains("\"password\"") ||
                lower.Contains("\"purchasetoken\"") || lower.Contains("\"accesstoken\"") || lower.Contains("\"refreshtoken\""))
                return "{\"redacted\":true}";
            return payloadJson;
        }

        public void TrackEvent(string eventName, string payloadJson)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            string safePayload = SanitizeJsonNoPii(payloadJson);
            string line = $"{DateTime.UtcNow:O}|{eventName}|{safePayload}";
            RecentEvents.Add(line);
            if (RecentEvents.Count > 128) RecentEvents.RemoveAt(0);
            if (IsRemoteTransmissionConsented)
            {
                int utcDay = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400L);
                PendingRemoteQueue.Add(new QueuedAnalyticsEvent { EventName = eventName, UtcDay = utcDay, PayloadJson = safePayload });
                if (PendingRemoteQueue.Count > 128) PendingRemoteQueue.RemoveAt(0);
            }
        }

        public async Task<(bool Ok, int SentCount, string Status)> FlushBatchAsync(
            HttpClient http,
            string installHash,
            string dataOrigin,
            CancellationToken ct = default)
        {
            if (!IsRemoteTransmissionConsented)
                return (false, 0, "Opt-in desactivado");
            if (string.IsNullOrWhiteSpace(ConfiguredCollectorEndpoint))
                return (false, 0, "Sin colector configurado");
            if (PendingRemoteQueue.Count == 0)
                return (true, 0, "Cola vacía");

            int take = Math.Min(40, PendingRemoteQueue.Count);
            var batch = PendingRemoteQueue.GetRange(0, take);
            var sb = new StringBuilder(512);
            sb.Append("{\"consentGranted\":true,");
            sb.Append("\"installHash\":\"").Append(installHash).Append("\",");
            sb.Append("\"dataOrigin\":\"").Append(string.IsNullOrWhiteSpace(dataOrigin) ? TelemetryDataOrigin.RealHumanSession : dataOrigin).Append("\",");
            sb.Append("\"events\":[");
            for (int i = 0; i < batch.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var ev = batch[i];
                sb.Append("{\"eventName\":\"").Append(ev.EventName).Append("\",");
                sb.Append("\"utcDay\":").Append(ev.UtcDay).Append(',');
                sb.Append("\"payload\":").Append(string.IsNullOrWhiteSpace(ev.PayloadJson) ? "{}" : ev.PayloadJson).Append('}');
            }
            sb.Append("]}");

            bool ownsClient = http == null;
            HttpClient client = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            try
            {
                using var content = new StringContent(sb.ToString(), Encoding.UTF8, "application/json");
                using var resp = await client.PostAsync(ConfiguredCollectorEndpoint, content, ct);
                if (resp.IsSuccessStatusCode)
                {
                    PendingRemoteQueue.RemoveRange(0, Math.Min(take, PendingRemoteQueue.Count));
                    TotalFlushedEvents += take;
                    LastFlushStatus = $"Enviados {take} eventos anónimos (HTTP {(int)resp.StatusCode})";
                    return (true, take, LastFlushStatus);
                }
                LastFlushStatus = $"Pendiente reintento (HTTP {(int)resp.StatusCode})";
                return (false, 0, LastFlushStatus);
            }
            catch
            {
                LastFlushStatus = "Sin conexión · eventos preservados en cola local";
                return (false, 0, LastFlushStatus);
            }
            finally
            {
                if (ownsClient) client.Dispose();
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
            ActiveSink?.TrackEvent("session_end", $"{{\"durationSec\":{Math.Round(sessionSeconds, 1)}}}");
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

        public static void RecordMatchCompleted(PlayerSavePayload profile, string modeName, float durationSec, bool won)
        {
            Ensure(profile);
            ActiveSink?.TrackEvent("match_completed",
                $"{{\"mode\":\"{modeName}\",\"durationSec\":{Math.Round(Math.Max(0f, durationSec), 1)},\"won\":{(won ? "true" : "false")}}}");
        }

        public static void RecordHeroDeployed(PlayerSavePayload profile, string unitId)
        {
            if (string.IsNullOrWhiteSpace(unitId)) return;
            Ensure(profile);
            ActiveSink?.TrackEvent("hero_deployed", $"{{\"unitId\":\"{unitId.Trim()}\"}}");
        }

        public static void RecordHeroUpgraded(PlayerSavePayload profile, string unitId, int newLevel)
        {
            if (string.IsNullOrWhiteSpace(unitId)) return;
            Ensure(profile);
            ActiveSink?.TrackEvent("hero_upgraded", $"{{\"unitId\":\"{unitId.Trim()}\",\"level\":{newLevel}}}");
        }

        public static void RecordHeroEvolved(PlayerSavePayload profile, string unitId, int newStage)
        {
            if (string.IsNullOrWhiteSpace(unitId)) return;
            Ensure(profile);
            ActiveSink?.TrackEvent("hero_evolved", $"{{\"unitId\":\"{unitId.Trim()}\",\"stage\":{newStage}}}");
        }

        public static void RecordPerformanceSnapshot(PlayerSavePayload profile, float fps, float p95Ms, float heapMb, float tempC, int errorCount)
        {
            Ensure(profile);
            ActiveSink?.TrackEvent("perf_snapshot",
                $"{{\"fps\":{Math.Round(fps, 1)},\"p95Ms\":{Math.Round(p95Ms, 1)},\"heapMb\":{Math.Round(heapMb, 1)},\"tempC\":{Math.Round(tempC, 1)},\"errors\":{errorCount}}}");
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
            int totalWins = 0, totalAbandons = 0;
            if (a.stageMetrics != null)
            {
                foreach (var s in a.stageMetrics)
                {
                    totalWins += s.completed;
                    totalAbandons += s.abandoned;
                }
            }
            return $"[Analítica CAPY-BATTLE · Origen: {a.dataOrigin}] " +
                   $"Tutorial: {(a.tutorialCompleted ? "Completado" : $"Paso {a.tutorialHighestStep}")} | " +
                   $"Retención real: D1={(d1 ? "Sí" : "Pendiente")} · D7={(d7 ? "Sí" : "Pendiente")} · D30={(d30 ? "Sí" : "Pendiente")} | " +
                   $"Sesiones: {a.sessionCount} (media {AverageSessionSeconds(profile):0.0}s) | " +
                   $"Etapas: {totalWins} ganadas / {totalAbandons} abandonadas | " +
                   $"IAP Google Play: {a.iapCompleted} comp. / {a.iapCanceled} canc. / {a.iapRestored} rest. | " +
                   $"Canjes virtuales: {a.virtualBundlePurchases} lotes, {a.boutiqueCosmeticPurchases} cosméticos";
        }
    }
}
