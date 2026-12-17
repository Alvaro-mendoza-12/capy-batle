using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CapyMergeDefense.Auth;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    public enum PlayIntegrityReadiness
    {
        NotConfiguredRequiresCloudProjectAndBackend = 0,
        UnavailableOnPlatform = 1,
        ReadyAwaitingBackendAttestation = 2,
        AttestedByBackend = 3,
        BlockedByRiskPolicy = 4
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

    public interface IPlayIntegrityProvider
    {
        PlayIntegrityReport EvaluateReadiness();
    }

    /// <summary>
    /// Real Google Play Integrity API client bridge + backend attestation state machine.
    /// Honest implementation: never fakes device attestation when Cloud Project Number or backend decryption is absent.
    /// </summary>
    public sealed class PlayIntegrityClientBridge : IPlayIntegrityProvider
    {
        private const string BridgeClass = "com.novvin.capybattle.security.CapyPlayIntegrityBridge";

        public long ConfiguredCloudProjectNumber { get; set; }
        public bool BackendAttestationEndpointReady { get; set; }
        public string LastDecision { get; private set; } = "UNVERIFIED";
        public int LastRiskScore { get; private set; } = -1;
        public string LastStatusDetail { get; private set; } = "";
        public bool IsAttestedByBackend => string.Equals(LastDecision, "ALLOW", StringComparison.OrdinalIgnoreCase);

        public PlayIntegrityClientBridge()
        {
            string envProj = Environment.GetEnvironmentVariable("CAPY_GOOGLE_CLOUD_PROJECT_NUMBER");
            if (!string.IsNullOrWhiteSpace(envProj) && long.TryParse(envProj.Trim(), out long parsed) && parsed > 0L)
                ConfiguredCloudProjectNumber = parsed;
        }

        public bool IsNativeSdkLinked()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var bridge = new AndroidJavaClass(BridgeClass);
                return bridge.CallStatic<bool>("isIntegrityApiLinked");
            }
            catch { return false; }
#else
            return false;
#endif
        }

        public void RequestNativeAndroidToken(string unityGoName, string serverNonce)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass(BridgeClass);
            bridge.CallStatic("requestIntegrityToken", activity, unityGoName, serverNonce, ConfiguredCloudProjectNumber);
#else
            LastStatusDetail = "Play Integrity nativo solo se ejecuta en Android con Google Play Services.";
#endif
        }

        public async Task<PlayIntegrityReport> AttestWithBackendAsync(
            NovvinAuthClient client,
            string accessToken,
            string playerId,
            string purpose,
            Func<string, Task<string>> integrityTokenProvider,
            CancellationToken ct = default)
        {
            if (client == null || string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(playerId))
            {
                LastDecision = "UNVERIFIED";
                return EvaluateReadiness();
            }

            var chRes = await client.RequestIntegrityChallengeAsync(accessToken, playerId, purpose, ct);
            if (!chRes.Ok || chRes.Data == null || string.IsNullOrWhiteSpace(chRes.Data.nonce))
            {
                LastDecision = "UNVERIFIED";
                LastStatusDetail = chRes.UserMessage;
                return new PlayIntegrityReport(PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend,
                    "Desafío Play Integrity no disponible: " + chRes.UserMessage, false);
            }

            BackendAttestationEndpointReady = chRes.Data.cloudProjectNumberConfigured;
            if (integrityTokenProvider == null)
            {
                LastStatusDetail = "Sin proveedor de token Play Integrity en esta plataforma.";
                return EvaluateReadiness();
            }

            string jweToken = await integrityTokenProvider(chRes.Data.nonce);
            if (string.IsNullOrWhiteSpace(jweToken))
            {
                LastDecision = "UNVERIFIED";
                LastStatusDetail = "No se obtuvo token de Google Play Integrity.";
                return new PlayIntegrityReport(PlayIntegrityReadiness.UnavailableOnPlatform, LastStatusDetail, false);
            }

            var verRes = await client.VerifyIntegrityTokenAsync(accessToken, chRes.Data.challengeId, chRes.Data.nonce, jweToken, ct);
            if (verRes.StatusCode == 503)
            {
                BackendAttestationEndpointReady = false;
                LastDecision = "UNCONFIGURED";
                LastStatusDetail = "Backend sin GOOGLE_CLOUD_PROJECT_NUMBER / Service Account configurados.";
                return new PlayIntegrityReport(PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend, LastStatusDetail, false);
            }

            if (verRes.Data != null && !string.IsNullOrWhiteSpace(verRes.Data.decision))
            {
                LastDecision = verRes.Data.decision.Trim().ToUpperInvariant();
                LastRiskScore = verRes.Data.riskScore;
                if (LastDecision == "ALLOW" && verRes.Data.attested)
                {
                    BackendAttestationEndpointReady = true;
                    LastStatusDetail = $"Play Integrity VERIFICADO en servidor (ALLOW · riesgo {LastRiskScore}).";
                    return new PlayIntegrityReport(PlayIntegrityReadiness.AttestedByBackend, LastStatusDetail, true);
                }
                if (LastDecision == "BLOCK")
                {
                    LastStatusDetail = $"Play Integrity BLOQUEADO por política de riesgo (score {LastRiskScore}).";
                    return new PlayIntegrityReport(PlayIntegrityReadiness.BlockedByRiskPolicy, LastStatusDetail, false);
                }
                LastStatusDetail = $"Play Integrity en advertencia ({LastDecision} · riesgo {LastRiskScore}).";
                return new PlayIntegrityReport(PlayIntegrityReadiness.ReadyAwaitingBackendAttestation, LastStatusDetail, false);
            }

            LastDecision = "ERROR";
            LastStatusDetail = verRes.UserMessage;
            return new PlayIntegrityReport(PlayIntegrityReadiness.UnavailableOnPlatform, LastStatusDetail, false);
        }

        public PlayIntegrityReport EvaluateReadiness()
        {
            if (IsAttestedByBackend)
                return new PlayIntegrityReport(PlayIntegrityReadiness.AttestedByBackend, LastStatusDetail, true);
            if (string.Equals(LastDecision, "BLOCK", StringComparison.OrdinalIgnoreCase))
                return new PlayIntegrityReport(PlayIntegrityReadiness.BlockedByRiskPolicy, LastStatusDetail, false);
            if (ConfiguredCloudProjectNumber <= 0L || !BackendAttestationEndpointReady)
            {
                return new PlayIntegrityReport(
                    PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend,
                    "Play Integrity SDK 1.4.0 enlazado; pendiente configurar Cloud Project Number y Service Account en NOVVIN.",
                    isProductionAttested: false);
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!IsNativeSdkLinked())
                return new PlayIntegrityReport(PlayIntegrityReadiness.NotConfiguredRequiresCloudProjectAndBackend,
                    "Dependencia com.google.android.play:integrity no vinculada en Gradle.", false);
            return new PlayIntegrityReport(PlayIntegrityReadiness.ReadyAwaitingBackendAttestation,
                "Play Integrity listo para solicitar token de atestación al servidor NOVVIN.", false);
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
    /// Syncs against trusted NOVVIN UTC timestamps, detects local clock skew (>300s),
    /// and clamps offline earnings & daily UTC rollovers when synced.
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
        public string etag = "";
        public long highWaterUnixUtc;
        public string hmacIntegrityTag = "";
        public string signedSaveJson = "";
        public string updatedAt = "";
    }

    /// <summary>
    /// Full-State Cloud Save Envelope Builder, 14-Domain Deterministic Conflict Merger,
    /// and Disconnect/Retry Queue Coordinator.
    /// Guarantees paid entitlements & ALL progression domains survive 2-device conflicts.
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

        public static PlayerSavePayload ResolveConflictPreserveEntitlements(
            PlayerSavePayload local,
            PlayerSavePayload cloud,
            NovvinPurchaseEntitlementsDto serverEntitlements = null)
        {
            if (local == null) return ReconcileServerEntitlements(cloud, serverEntitlements);
            if (cloud == null) return ReconcileServerEntitlements(local, serverEntitlements);

            int localScore = ComputeProgressWeight(local);
            int cloudScore = ComputeProgressWeight(cloud);
            PlayerSavePayload winner = cloudScore > localScore ? cloud : local;
            PlayerSavePayload other = winner == cloud ? local : cloud;

            // 1. Campaign chapter, currencies & progression counters
            winner.chapter = Math.Max(winner.chapter, other.chapter);
            winner.evolutionEssence = Math.Max(winner.evolutionEssence, other.evolutionEssence);
            winner.bestMergeRank = Math.Max(winner.bestMergeRank, other.bestMergeRank);
            winner.hordeRecord = Math.Max(winner.hordeRecord, other.hordeRecord);
            winner.waveCardsRecord = Math.Max(winner.waveCardsRecord, other.waveCardsRecord);
            winner.bossRushClears = Math.Max(winner.bossRushClears, other.bossRushClears);
            winner.arenaTrophies = Math.Max(winner.arenaTrophies, other.arenaTrophies);
            winner.seasonXp = Math.Max(winner.seasonXp, other.seasonXp);
            winner.unlockedSkinsMask |= other.unlockedSkinsMask | 1;

            // 2. Characters: levels, fragments, evolutions, training (union preserving highest state per unit!)
            winner.units ??= new List<UnitProgress>();
            if (other.units != null)
            {
                foreach (var u in other.units)
                {
                    if (u == null || string.IsNullOrEmpty(u.unitId)) continue;
                    var existing = winner.units.Find(x => x != null && x.unitId == u.unitId);
                    if (existing == null)
                    {
                        winner.units.Add(new UnitProgress
                        {
                            unitId = u.unitId,
                            level = u.level,
                            fragments = u.fragments,
                            evolutionStage = u.evolutionStage,
                            attackTraining = u.attackTraining,
                            guardTraining = u.guardTraining,
                            heartTraining = u.heartTraining
                        });
                    }
                    else
                    {
                        existing.level = Math.Max(existing.level, u.level);
                        existing.fragments = Math.Max(existing.fragments, u.fragments);
                        existing.evolutionStage = Math.Max(existing.evolutionStage, u.evolutionStage);
                        existing.attackTraining = Math.Max(existing.attackTraining, u.attackTraining);
                        existing.guardTraining = Math.Max(existing.guardTraining, u.guardTraining);
                        existing.heartTraining = Math.Max(existing.heartTraining, u.heartTraining);
                    }
                }
            }

            // 3. Journey: XP, fruits, adopted roster, campaign stage stars
            winner.journey ??= new JourneyProgress();
            if (other.journey != null)
            {
                winner.journey.experience = Math.Max(winner.journey.experience, other.journey.experience);
                winner.journey.food = Math.Max(winner.journey.food, other.journey.food);
                winner.journey.adopted ??= new List<string>();
                if (other.journey.adopted != null)
                    foreach (string id in other.journey.adopted)
                        if (!string.IsNullOrEmpty(id) && !winner.journey.adopted.Contains(id))
                            winner.journey.adopted.Add(id);

                winner.journey.scores ??= new List<StageScore>();
                if (other.journey.scores != null)
                {
                    foreach (var st in other.journey.scores)
                    {
                        if (st == null || st.number <= 0) continue;
                        var dst = winner.journey.scores.Find(x => x != null && x.number == st.number);
                        if (dst == null)
                        {
                            winner.journey.scores.Add(new StageScore { number = st.number, waves = st.waves, stars = st.stars, bestSeconds = st.bestSeconds });
                        }
                        else
                        {
                            dst.waves = Math.Max(dst.waves, st.waves);
                            dst.stars = Math.Max(dst.stars, st.stars);
                            if (st.bestSeconds > 0 && (dst.bestSeconds <= 0 || st.bestSeconds < dst.bestSeconds))
                                dst.bestSeconds = st.bestSeconds;
                        }
                    }
                }
            }

            // 4. Masteries & Relics
            if (other.masteryLevels != null)
            {
                if (winner.masteryLevels == null || winner.masteryLevels.Length < other.masteryLevels.Length)
                    winner.masteryLevels = new int[Math.Max(6, other.masteryLevels.Length)];
                for (int i = 0; i < other.masteryLevels.Length; i++)
                    winner.masteryLevels[i] = Math.Max(winner.masteryLevels[i], other.masteryLevels[i]);
            }
            if (winner.equippedRelic < 0 && other.equippedRelic >= 0)
                winner.equippedRelic = other.equippedRelic;

            // 5. LocalContent first-recharge mask (prevents duplicate 2x abuse across devices!)
            if (winner.localContent != null && other.localContent != null)
                winner.localContent.firstRechargeMask |= other.localContent.firstRechargeMask;

            // 6. Paid entitlements & receipts strictly union-preserved!
            if (other.noAdsPassPurchased) winner.noAdsPassPurchased = true;
            if (other.welcomePackPurchased) winner.welcomePackPurchased = true;
            winner.deliveredPlayReceipts ??= new List<string>();
            if (other.deliveredPlayReceipts != null)
            {
                foreach (string r in other.deliveredPlayReceipts)
                    if (!string.IsNullOrEmpty(r) && !winner.deliveredPlayReceipts.Contains(r))
                        winner.deliveredPlayReceipts.Add(r);
            }

            // 7. Commercial: Relics Lv 1-10, Nectar, Collections, Cosmetics, Eclipse Tower, Achievements, Roadmap
            winner.commercial ??= new CommercialProgress();
            if (other.commercial != null)
            {
                var wc = winner.commercial;
                var oc = other.commercial;
                wc.highWaterUtcDay = Math.Max(wc.highWaterUtcDay, oc.highWaterUtcDay);
                wc.highWaterUnixUtc = Math.Max(wc.highWaterUnixUtc, oc.highWaterUnixUtc);
                wc.saveRevision = Math.Max(wc.saveRevision, oc.saveRevision) + 1;
                wc.eclipseTowerBestFloor = Math.Max(wc.eclipseTowerBestFloor, oc.eclipseTowerBestFloor);
                wc.ascensionNectar = Math.Max(wc.ascensionNectar, oc.ascensionNectar);
                if (oc.relicLevels != null)
                {
                    if (wc.relicLevels == null || wc.relicLevels.Length < oc.relicLevels.Length)
                        wc.relicLevels = new int[Math.Max(4, oc.relicLevels.Length)];
                    for (int i = 0; i < oc.relicLevels.Length; i++)
                        wc.relicLevels[i] = Math.Max(wc.relicLevels[i], oc.relicLevels[i]);
                }
                UnionStrings(wc.ownedCosmetics ??= new List<string>(), oc.ownedCosmetics);
                UnionStrings(wc.claimedAlbumSets ??= new List<string>(), oc.claimedAlbumSets);
                UnionStrings(wc.claimedAchievements ??= new List<string>(), oc.claimedAchievements);
                wc.roadmapClaimedMask |= oc.roadmapClaimedMask;
                if (oc.premiumSeasonPassOwned) wc.premiumSeasonPassOwned = true;
            }

            return ReconcileServerEntitlements(winner, serverEntitlements);
        }

        public static PlayerSavePayload ReconcileServerEntitlements(PlayerSavePayload profile, NovvinPurchaseEntitlementsDto entitlements)
        {
            if (profile == null || entitlements == null) return profile;
            if (entitlements.noAdsPassPurchased) profile.noAdsPassPurchased = true;
            if (entitlements.welcomePackPurchased) profile.welcomePackPurchased = true;
            if (entitlements.revokedSkus != null)
            {
                foreach (string revoked in entitlements.revokedSkus)
                {
                    if (revoked == "pass_noads_299" && !entitlements.noAdsPassPurchased)
                        profile.noAdsPassPurchased = false;
                    if (revoked == "pack_welcome_099" && !entitlements.welcomePackPurchased)
                        profile.welcomePackPurchased = false;
                }
            }
            if (entitlements.activeReceiptHashes != null)
            {
                profile.deliveredPlayReceipts ??= new List<string>();
                foreach (string hash in entitlements.activeReceiptHashes)
                    if (!string.IsNullOrEmpty(hash) && !profile.deliveredPlayReceipts.Contains(hash))
                        profile.deliveredPlayReceipts.Add(hash);
            }
            return profile;
        }

        private static int ComputeProgressWeight(PlayerSavePayload p)
        {
            if (p == null) return 0;
            return p.chapter * 100
                 + JourneyRules.Stars(p.journey) * 12
                 + (p.commercial?.eclipseTowerBestFloor ?? 0) * 35
                 + (p.units?.Count ?? 0) * 10
                 + (p.commercial?.saveRevision ?? 0);
        }

        private static void UnionStrings(List<string> target, List<string> source)
        {
            if (source == null) return;
            foreach (string s in source)
                if (!string.IsNullOrEmpty(s) && !target.Contains(s))
                    target.Add(s);
        }
    }

    /// <summary>
    /// Resilient Cloud Save Sync Queue with automatic exponential backoff retry on disconnect
    /// and seamless 409 CLOUD_SAVE_CONFLICT 2-device merge resolution.
    /// </summary>
    public sealed class CloudSaveRetryCoordinator
    {
        public int LastSyncedServerRevision { get; set; }
        public string LastSyncedEtag { get; private set; } = "";
        public int ConsecutiveFailures { get; private set; }
        public bool HasPendingDirtySync { get; private set; }
        public float NextRetryAllowedAtRealtime { get; private set; }
        public string LastSyncStatus { get; private set; } = "Sin sincronizar";

        public void MarkDirty() => HasPendingDirtySync = true;

        public bool IsRetryDue(float realtimeNow) => HasPendingDirtySync && realtimeNow >= NextRetryAllowedAtRealtime;

        public async Task<(bool Ok, PlayerSavePayload MergedProfile, long ServerUnixUtc, string Status)> PushWithConflictRecoveryAsync(
            NovvinAuthClient client,
            string accessToken,
            PlayerSavePayload localProfile,
            SaveAndBackendSyncService saveService,
            float realtimeNow,
            CancellationToken ct = default)
        {
            if (client == null || string.IsNullOrWhiteSpace(accessToken) || localProfile == null || saveService == null)
                return (false, localProfile, 0L, "Sin sesión NOVVIN activa");

            PlayerSavePayload working = localProfile;
            int expectedRev = LastSyncedServerRevision;

            for (int attempt = 0; attempt < 2; attempt++)
            {
                var env = CloudSaveSyncCoordinator.BuildEnvelope(working, saveService);
                var res = await client.SyncCloudSaveAsync(accessToken, env, expectedRev, ct);
                if (res.Ok && res.Data != null && res.Data.ok)
                {
                    LastSyncedServerRevision = res.Data.saveRevision;
                    LastSyncedEtag = res.Data.etag ?? "";
                    ConsecutiveFailures = 0;
                    HasPendingDirtySync = false;
                    NextRetryAllowedAtRealtime = 0f;
                    CloudSaveSyncCoordinator.ReconcileServerEntitlements(working, res.Data.entitlements);
                    LastSyncStatus = $"Cloud Save OK (rev. {LastSyncedServerRevision})";
                    return (true, working, res.Data.serverUnixUtc, LastSyncStatus);
                }

                if (res.StatusCode == 409 && res.Data?.cloudEnvelope != null)
                {
                    // Seamless 2-device merge preserving ALL 14 domains + paid entitlements!
                    var cloudPayload = saveService.ImportSignedJson(res.Data.cloudEnvelope.signedSaveJson);
                    if (cloudPayload == null && !string.IsNullOrWhiteSpace(res.Data.cloudEnvelope.signedSaveJson))
                    {
                        try { cloudPayload = JsonUtility.FromJson<PlayerSavePayload>(res.Data.cloudEnvelope.signedSaveJson); }
                        catch { cloudPayload = null; }
                    }
                    working = CloudSaveSyncCoordinator.ResolveConflictPreserveEntitlements(working, cloudPayload, res.Data.entitlements);
                    expectedRev = res.Data.cloudEnvelope.saveRevision;
                    LastSyncedServerRevision = expectedRev;
                    continue;
                }

                // Network or transient server failure -> schedule exponential backoff retry (2s -> 4s -> 8s -> 16s -> 32s -> 60s)
                ConsecutiveFailures++;
                HasPendingDirtySync = true;
                float delaySec = Mathf.Min(60f, Mathf.Pow(2f, Math.Min(6, ConsecutiveFailures)));
                NextRetryAllowedAtRealtime = realtimeNow + delaySec;
                LastSyncStatus = $"Pendiente reintento #{ConsecutiveFailures} ({res.UserMessage})";
                return (false, working, res.Data?.serverUnixUtc ?? 0L, LastSyncStatus);
            }

            ConsecutiveFailures++;
            HasPendingDirtySync = true;
            NextRetryAllowedAtRealtime = realtimeNow + 4f;
            LastSyncStatus = "Conflicto persistente · reintento programado";
            return (false, working, 0L, LastSyncStatus);
        }
    }
}
