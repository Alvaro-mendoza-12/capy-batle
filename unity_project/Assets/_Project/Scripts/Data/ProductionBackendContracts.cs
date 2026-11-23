using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    public enum PlayIntegrityReadiness
    {
        NotConfiguredRequiresCloudProjectAndBackend = 0,
        UnavailableOnPlatform = 1,
        ReadyAwaitingBackendAttestation = 2,
        AttestedByBackend = 3
    }

    public readonly struct PlayIntegrityReport
    {
        public readonly PlayIntegrityReadiness Readiness;
        public readonly string Detail;
        public readonly bool IsProductionAttested;

        public PlayIntegrityReport(PlayIntegrityReadiness readiness, string detail, bool isProductionAttested)
        {
            Readiness = readiness;
            Detail = detail;
            IsProductionAttested = isProductionAttested;
        }
    }

    /// <summary>
    /// Contract for Google Play Integrity API client bridge.
    /// Honest implementation: never fakes device attestation when Cloud Project Number or backend decryption is absent.
    /// </summary>
    public interface IPlayIntegrityProvider
    {
        PlayIntegrityReport EvaluateReadiness();
    }

    public sealed class PlayIntegrityClientBridge : IPlayIntegrityProvider
    {
        private const string BridgeClass = "com.novvin.capybattle.security.CapyPlayIntegrityBridge";
        public long ConfiguredCloudProjectNumber { get; set; } = 0L;
        public bool BackendAttestationEndpointReady { get; set; } = false;

        public PlayIntegrityReport EvaluateReadiness()
        {
            if (ConfiguredCloudProjectNumber <= 0L || !BackendAttestationEndpointReady)
            {
                return new PlayIntegrityReport(
                    PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend,
                    "Play Integrity pendiente: requiere Cloud Project Number y validación de token en servidor.",
                    isProductionAttested: false);
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var bridge = new AndroidJavaClass(BridgeClass))
                {
                    bool available = bridge.CallStatic<bool>("isIntegrityApiLinked");
                    if (!available)
                        return new PlayIntegrityReport(PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend,
                            "Dependencia com.google.android.play:integrity no vinculada en Gradle.", false);
                    return new PlayIntegrityReport(PlayIntegrityReadiness.ReadyAwaitingBackendAttestation,
                        "Play Integrity listo para solicitar token de atestación al servidor.", false);
                }
            }
            catch
            {
                return new PlayIntegrityReport(PlayIntegrityReadiness.UnavailableOnPlatform,
                    "Puente Android Play Integrity no inicializado en este entorno.", false);
            }
#else
            return new PlayIntegrityReport(
                PlayIntegrityReadiness.UnavailableOnPlatform,
                "Play Integrity API solo opera en dispositivos Android con Google Play Services.",
                isProductionAttested: false);
#endif
        }
    }

    /// <summary>
    /// Authoritative Server UTC Clock Guard:
    /// Syncs against trusted backend UTC timestamps (e.g. HTTP Date / API response), detects local clock
    /// forward/backward skew (>300s), and clamps offline earnings & daily UTC rollovers when synced.
    /// Never pretends to have server time when offline!
    /// </summary>
    public sealed class AuthoritativeClockGuard
    {
        public const long MaxToleratedSkewSeconds = 300L;

        public bool HasAuthoritativeServerTime { get; private set; }
        public long LastServerUnixUtc { get; private set; }
        public float LastSyncRealtime { get; private set; }
        public long ObservedSkewSeconds { get; private set; }
        public bool IsClockTamperSuspected => HasAuthoritativeServerTime && Math.Abs(ObservedSkewSeconds) > MaxToleratedSkewSeconds;

        public void SyncServerUtc(long serverUnixUtc, float currentRealtimeSeconds)
        {
            if (serverUnixUtc <= 1_700_000_000L) return;
            long localNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            ObservedSkewSeconds = localNow - serverUnixUtc;
            LastServerUnixUtc = serverUnixUtc;
            LastSyncRealtime = currentRealtimeSeconds;
            HasAuthoritativeServerTime = true;
        }

        public long GetTrustedUnixUtc(float currentRealtimeSeconds)
        {
            if (!HasAuthoritativeServerTime)
                return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long elapsed = Math.Max(0L, (long)Math.Floor(currentRealtimeSeconds - LastSyncRealtime));
            return LastServerUnixUtc + elapsed;
        }

        public int GetTrustedUtcDay(float currentRealtimeSeconds) =>
            (int)(GetTrustedUnixUtc(currentRealtimeSeconds) / 86400L);

        public string BuildClockStatusLine()
        {
            if (!HasAuthoritativeServerTime)
                return "[Reloj UTC] SOLO_LOCAL (pendiente de sincronización con servidor autoritativo)";
            return $"[Reloj UTC] AUTORITATIVO_SINCRONIZADO · Desfase={ObservedSkewSeconds:+#;-#;0}s · Manipulación={(IsClockTamperSuspected ? "SOSPECHA" : "No")}";
        }
    }

    [Serializable]
    public sealed class CloudSaveEnvelopeDto
    {
        public string schemaVersion = "capy-cloud-v1";
        public string playerId = "";
        public int saveRevision;
        public long highWaterUnixUtc;
        public string hmacIntegrityTag = "";
        public string signedSaveJson = "";
    }

    /// <summary>
    /// Deterministic Cloud Save Envelope Builder & Safe Conflict Merger:
    /// Guarantees paid entitlements (deliveredPlayReceipts, noAdsPassPurchased, welcomePackPurchased)
    /// are NEVER lost during a cloud/local conflict resolution.
    /// </summary>
    public static class CloudSaveSyncCoordinator
    {
        public static CloudSaveEnvelopeDto BuildEnvelope(PlayerSavePayload profile, SaveAndBackendSyncService saveService)
        {
            if (profile == null || saveService == null) return null;
            return new CloudSaveEnvelopeDto
            {
                playerId = profile.playerId ?? "",
                saveRevision = profile.commercial?.saveRevision ?? 0,
                highWaterUnixUtc = profile.commercial?.highWaterUnixUtc ?? 0,
                hmacIntegrityTag = saveService.ComputeHmacIntegrityTag(profile),
                signedSaveJson = saveService.ExportSignedJson(profile)
            };
        }

        public static PlayerSavePayload ResolveConflictPreserveEntitlements(PlayerSavePayload local, PlayerSavePayload cloud)
        {
            if (local == null) return cloud;
            if (cloud == null) return local;

            int localScore = local.chapter * 100 + JourneyRules.Stars(local.journey) * 10 + (local.commercial?.saveRevision ?? 0);
            int cloudScore = cloud.chapter * 100 + JourneyRules.Stars(cloud.journey) * 10 + (cloud.commercial?.saveRevision ?? 0);
            PlayerSavePayload winner = cloudScore > localScore ? cloud : local;
            PlayerSavePayload other = winner == cloud ? local : cloud;

            // Paid entitlements & receipts are strictly union-preserved across devices!
            if (other.noAdsPassPurchased) winner.noAdsPassPurchased = true;
            if (other.welcomePackPurchased) winner.welcomePackPurchased = true;
            winner.deliveredPlayReceipts ??= new List<string>();
            if (other.deliveredPlayReceipts != null)
            {
                foreach (string r in other.deliveredPlayReceipts)
                    if (!string.IsNullOrEmpty(r) && !winner.deliveredPlayReceipts.Contains(r))
                        winner.deliveredPlayReceipts.Add(r);
            }
            if (winner.commercial != null && other.commercial != null)
            {
                winner.commercial.highWaterUtcDay = Math.Max(winner.commercial.highWaterUtcDay, other.commercial.highWaterUtcDay);
                winner.commercial.highWaterUnixUtc = Math.Max(winner.commercial.highWaterUnixUtc, other.commercial.highWaterUnixUtc);
                winner.commercial.saveRevision = Math.Max(winner.commercial.saveRevision, other.commercial.saveRevision) + 1;
                winner.commercial.eclipseTowerBestFloor = Math.Max(winner.commercial.eclipseTowerBestFloor, other.commercial.eclipseTowerBestFloor);
            }
            return winner;
        }
    }
}
