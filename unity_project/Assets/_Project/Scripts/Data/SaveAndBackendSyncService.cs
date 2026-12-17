using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using CapyMergeDefense.Auth;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public class PlayerSavePayload
    {
        public long gold;
        public int gems;
        public int chapter;
        public int pityCounter;
        public long lastLogoutUnixUtc;
        public bool welcomePackPurchased;
        public bool noAdsPassPurchased;
        public int formatVersion;
        public List<UnitProgress> units = new List<UnitProgress>();
        public int hordeRecord;
        public int festivalDay;
        public int festivalMerges;
        public bool festivalClaimed;
        public int floodRewardDay;
        public int waveCardsRecord;
        public int bossRushClears;
        public long pendingOfflineGold;
        public int lodgeChestDay;
        public int frostEventDay;
        public int bestMergeRank;
        public int lodgeRug;
        public int lodgeDecor;
        public int lodgeWindow;
        public int memoryRewardDay;
        public bool tutorialSeen;
        public bool starterPending;
        public int evolutionEssence;
        public int arenaTrophies;
        public int seasonXp;
        public int seasonClaimedTier;
        public int equippedSkin;
        public int unlockedSkinsMask = 1;
        public int leagueDailyEssenceDay;
        public int leagueDailyEssences;
        public JourneyProgress journey = new JourneyProgress();
        public int[] masteryLevels = new int[6];
        public int equippedRelic = -1;
        public LocalContentProgress localContent = new LocalContentProgress();
        public int gardenTrailRewardDay;
        public int harvestRewardDay;
        public int arcadeFruitRewardDay;
        public int arcadeJumpBestLevel;
        public int arcadeCurrentRewardDay;
        public List<string> deliveredPlayReceipts = new List<string>();
        public List<string> battleLineup = new List<string>();
        public string playerId;
        public bool guestEntered;
        public string avatarUnitId;
        public int avatarStage;
        public PlayerIdentityProfile identity;
        public CommercialProgress commercial = new CommercialProgress();
        public int trainingDay, trainingSpent;
        public int defenseRewardDay, defenseRewardRuns;
        public string checksum;
    }

    public class SaveAndBackendSyncService : MonoBehaviour
    {
        private const int GuestSaveVersion = 17;
        private const int LinkedSaveVersion = 18;
        private const int ArcadeSaveVersion = 19;
        private const int ArcadeCoursesSaveVersion = 20;
        private const int PlayReceiptSaveVersion = 21;
        private const int CommercialSaveVersion = 22;
        private const int TrainingSaveVersion = 23;
        private const string SaveKey = "CAPY_MERGE_SAVE_V1";
        private const string Salt = "CAPYBARA_YUZU_SALT_2026";
        internal string StorageKey { get; set; } = SaveKey;

        [Serializable]
        private sealed class LocalContentBeforeBilling
        {
            public int rescueLevel, dailyChallengeDay, wheelFreeDay;
            public bool ownsMoonArcher, equipsMoonArcher;
            public int pantryChests;
            public List<string> history;
        }

        public string ComputeChecksum(PlayerSavePayload p) => ComputeChecksum(p, preBilling: false);

        private static string ComputeChecksum(PlayerSavePayload p, bool preBilling)
        {
            string raw = $"{p.gold}|{p.gems}|{p.chapter}|{p.pityCounter}|{p.lastLogoutUnixUtc}|{p.welcomePackPurchased}|{p.noAdsPassPurchased}|{Salt}";
            if (p.formatVersion >= 2)
            {
                var progress = new StringBuilder(raw).Append('|').Append(p.formatVersion);
                if (p.units != null)
                    foreach (var unit in p.units)
                        if (unit != null)
                            progress.Append('|').Append(unit.unitId).Append(':').Append(unit.level).Append(':').Append(unit.fragments);
                if (p.formatVersion >= 3)
                    progress.Append('|').Append(p.hordeRecord).Append('|').Append(p.festivalDay)
                        .Append('|').Append(p.festivalMerges).Append('|').Append(p.festivalClaimed);
                if (p.formatVersion >= 4) progress.Append('|').Append(p.floodRewardDay);
                if (p.formatVersion >= 5) progress.Append('|').Append(p.waveCardsRecord).Append('|').Append(p.bossRushClears);
                if (p.formatVersion >= 6) progress.Append('|').Append(p.pendingOfflineGold);
                if (p.formatVersion >= 7) progress.Append('|').Append(p.lodgeChestDay).Append('|').Append(p.frostEventDay).Append('|').Append(p.bestMergeRank);
                if (p.formatVersion >= 8) progress.Append('|').Append(p.lodgeRug).Append('|').Append(p.lodgeDecor)
                    .Append('|').Append(p.lodgeWindow).Append('|').Append(p.memoryRewardDay).Append('|').Append(p.tutorialSeen)
                    .Append('|').Append(p.starterPending);
                if (p.formatVersion >= 9)
                {
                    progress.Append('|').Append(p.evolutionEssence).Append('|').Append(p.arenaTrophies)
                        .Append('|').Append(p.seasonXp).Append('|').Append(p.seasonClaimedTier)
                        .Append('|').Append(p.equippedSkin).Append('|').Append(p.unlockedSkinsMask)
                        .Append('|').Append(p.leagueDailyEssenceDay).Append('|').Append(p.leagueDailyEssences);
                    if (p.units != null)
                        foreach (var unit in p.units)
                            if (unit != null && unit.evolutionStage > 0)
                                progress.Append('|').Append(unit.unitId).Append("#e").Append(unit.evolutionStage);
                }
                if (p.formatVersion >= 10)
                {
                    string journeyJson = JsonUtility.ToJson(p.journey);
                    if (p.formatVersion == 10 && p.journey != null)
                    {
                        int extension = journeyJson.LastIndexOf(",\"expeditionCycle\"", StringComparison.Ordinal);
                        if (extension >= 0) journeyJson = journeyJson.Substring(0, extension) + "}";
                    }
                    progress.Append('|').Append(journeyJson);
                    foreach (var unit in p.units ?? new List<UnitProgress>())
                        if (unit != null)
                            progress.Append('|').Append(unit.attackTraining).Append(':')
                                .Append(unit.guardTraining).Append(':').Append(unit.heartTraining);
                }
                if (p.formatVersion >= 11)
                    progress.Append('|').Append(p.journey?.expeditionCycle ?? 0)
                        .Append('|').Append(p.journey?.expeditionMask ?? 0)
                        .Append('|').Append(p.journey?.expeditionPaid ?? false)
                        .Append('|').Append(p.journey?.fennecWins ?? 0);
                if (p.formatVersion >= 12)
                {
                    progress.Append('|').Append(p.equippedRelic);
                    if (p.masteryLevels != null)
                        for (int m = 0; m < p.masteryLevels.Length; m++)
                            progress.Append(':').Append(p.masteryLevels[m]);
                }
                if (p.formatVersion >= 13)
                    progress.Append('|').Append(preBilling ? SerializeLegacyLocalContent(p.localContent) : JsonUtility.ToJson(p.localContent));
                if (p.formatVersion >= 14)
                    progress.Append('|').Append(p.gardenTrailRewardDay);
                if (p.formatVersion >= 15 && p.battleLineup != null)
                    foreach (string id in p.battleLineup)
                        progress.Append('|').Append(id?.Length ?? 0).Append(':').Append(id);
                if (p.formatVersion >= 16)
                    progress.Append('|').Append(p.harvestRewardDay);
                if (p.formatVersion >= 17)
                    progress.Append('|').Append(p.playerId).Append('|').Append(p.guestEntered)
                        .Append('|').Append(p.avatarUnitId).Append('|').Append(p.avatarStage);
                if (p.formatVersion >= LinkedSaveVersion)
                    progress.Append('|').Append(JsonUtility.ToJson(p.identity));
                if (p.formatVersion >= ArcadeSaveVersion)
                    progress.Append('|').Append(p.arcadeFruitRewardDay);
                if (p.formatVersion >= ArcadeCoursesSaveVersion)
                    progress.Append('|').Append(p.arcadeJumpBestLevel).Append('|').Append(p.arcadeCurrentRewardDay);
                if (p.formatVersion >= PlayReceiptSaveVersion && p.deliveredPlayReceipts != null)
                    foreach (var receipt in p.deliveredPlayReceipts)
                        progress.Append('|').Append(receipt);
                if (p.formatVersion >= CommercialSaveVersion && p.commercial != null)
                    progress.Append('|').Append(JsonUtility.ToJson(p.commercial));
                if (p.formatVersion >= TrainingSaveVersion)
                    progress.Append('|').Append(p.trainingDay).Append('|').Append(p.trainingSpent)
                        .Append('|').Append(p.defenseRewardDay).Append('|').Append(p.defenseRewardRuns);
                raw = progress.ToString();
            }
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private static string SerializeLegacyLocalContent(LocalContentProgress content)
        {
            if (content == null) return string.Empty;
            return JsonUtility.ToJson(new LocalContentBeforeBilling
            {
                rescueLevel = content.rescueLevel, dailyChallengeDay = content.dailyChallengeDay,
                wheelFreeDay = content.wheelFreeDay, ownsMoonArcher = content.ownsMoonArcher,
                equipsMoonArcher = content.equipsMoonArcher, pantryChests = content.pantryChests, history = content.history
            });
        }

        public void SaveLocal(PlayerSavePayload payload)
        {
            if (payload != null)
            {
                payload.commercial ??= new CommercialProgress();
                long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (payload.commercial.highWaterUnixUtc > 0 && nowUnix + 300 < payload.commercial.highWaterUnixUtc)
                    payload.commercial.clockAnomalyCount++;
                if (nowUnix > payload.commercial.highWaterUnixUtc)
                    payload.commercial.highWaterUnixUtc = nowUnix;
                int shadowRev = PlayerPrefs.GetInt(StorageKey + "_rev", 0);
                payload.commercial.saveRevision = Math.Max(payload.commercial.saveRevision, shadowRev) + 1;
            }
            string json = ExportSignedJson(payload);
            string previous = PlayerPrefs.GetString(StorageKey, "");
            if (TryRead(previous) != null)
                PlayerPrefs.SetString(StorageKey + "_backup", previous);
            PlayerPrefs.SetString(StorageKey, json);
            if (payload?.commercial != null)
                PlayerPrefs.SetInt(StorageKey + "_rev", payload.commercial.saveRevision);
            PlayerPrefs.Save();
        }

        public string ComputeHmacIntegrityTag(PlayerSavePayload p)
        {
            if (p == null) return string.Empty;
            string canonical = $"{ComputeChecksum(p)}|{p.commercial?.saveRevision ?? 0}|{p.commercial?.highWaterUnixUtc ?? 0}|{p.deliveredPlayReceipts?.Count ?? 0}";
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Salt + "_HMAC_C10")))
            {
                byte[] mac = hmac.ComputeHash(Encoding.UTF8.GetBytes(canonical));
                var sb = new StringBuilder(mac.Length * 2);
                foreach (byte b in mac) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public bool IsSaveRollbackSuspected(PlayerSavePayload payload)
        {
            if (payload?.commercial == null) return false;
            int shadowRev = PlayerPrefs.GetInt(StorageKey + "_rev", 0);
            return shadowRev > 0 && payload.commercial.saveRevision > 0 && payload.commercial.saveRevision < shadowRev;
        }

        public string AuditLocalSaveSecurity(PlayerSavePayload payload)
        {
            if (payload == null) return "SAVE_NULL";
            bool checksumOk = string.Equals(payload.checksum, ComputeChecksum(payload), StringComparison.Ordinal);
            bool rollback = IsSaveRollbackSuspected(payload);
            int anomalies = payload.commercial?.clockAnomalyCount ?? 0;
            return $"[Seguridad Guardado] ChecksumSHA256={(checksumOk ? "OK" : "INVALIDO")} · Rev={payload.commercial?.saveRevision ?? 0} · Rollback={(rollback ? "DETECTADO" : "No")} · AnomalíasReloj={anomalies} · RecibosIdempotentes={payload.deliveredPlayReceipts?.Count ?? 0}";
        }

        public string ExportSignedJson(PlayerSavePayload payload)
        {
            NormalizeJourney(payload);
            CapyPlayerIdentity.Normalize(payload);
            NormalizeAccountIdentity(payload);
            // Preserve signatures of existing profiles until a new rule actually applies.
            payload.formatVersion = payload.formatVersion >= TrainingSaveVersion || payload.trainingDay > 0 ||
                payload.defenseRewardDay > 0 || payload.commercial.dailyCampaignReplayRuns > 0 || payload.units.Exists(u => u.fragments >= JourneyRules.AdoptionFragments)
                ? TrainingSaveVersion : payload.commercial != null && payload.commercial.HasAnyData ? CommercialSaveVersion
                : payload.deliveredPlayReceipts?.Count > 0 ? PlayReceiptSaveVersion
                : payload.arcadeJumpBestLevel > 0 || payload.arcadeCurrentRewardDay > 0
                ? ArcadeCoursesSaveVersion : payload.arcadeFruitRewardDay > 0 ? ArcadeSaveVersion
                : payload.identity.IsNovvinLinked ? LinkedSaveVersion : GuestSaveVersion;
            payload.unlockedSkinsMask |= 1;
            payload.checksum = ComputeChecksum(payload);
            return JsonUtility.ToJson(payload);
        }

        public PlayerSavePayload ImportSignedJson(string json) => TryRead(json);

        public PlayerSavePayload LoadLocal()
        {
            return LoadLocal(StorageKey == SaveKey ? CapyPlayerIdentity.ReadPreviousWindowsValue : null);
        }

        internal PlayerSavePayload LoadLocal(Func<string, string> readPrevious)
        {
            var payload = TryRead(PlayerPrefs.GetString(StorageKey, "")) ??
                TryRead(PlayerPrefs.GetString(StorageKey + "_backup", ""));
            bool imported = false;
            if (payload == null && readPrevious != null &&
                !PlayerPrefs.HasKey(StorageKey) && !PlayerPrefs.HasKey(StorageKey + "_backup"))
            {
                payload = TryRead(readPrevious(StorageKey)) ?? TryRead(readPrevious(StorageKey + "_backup"));
                imported = payload != null;
            }
            if (payload == null)
            {
                payload = new PlayerSavePayload { chapter = 1, formatVersion = GuestSaveVersion };
                CapyPlayerIdentity.Normalize(payload);
                NormalizeAccountIdentity(payload);
                return payload;
            }
            if (payload.formatVersion < GuestSaveVersion)
            {
                payload.playerId = CapyPlayerIdentity.NewPlayerId();
                payload.guestEntered = true;
                payload.avatarUnitId = CapyPlayerIdentity.DefaultAvatar;
                payload.avatarStage = 0;
                SaveLocal(payload);
            }
            else if (imported)
            {
                SaveLocal(payload);
            }
            return payload;
        }

        private static void NormalizeAccountIdentity(PlayerSavePayload payload)
        {
            payload.identity ??= new PlayerIdentityProfile();
            payload.identity.playerId = payload.playerId;
            if (payload.identity.IsNovvinLinked) return;

            payload.identity.accountMode = payload.guestEntered ? "guest" : "none";
            payload.identity.sessionState = payload.guestEntered ? "active" : "signed_out";
            payload.identity.selectedAvatarId = payload.avatarUnitId;
        }

        private static void NormalizeJourney(PlayerSavePayload payload)
        {
            payload.battleLineup ??= new List<string>();
            payload.localContent ??= new LocalContentProgress();
            payload.commercial ??= new CommercialProgress();
            payload.commercial.ownedCosmetics ??= new List<string>();
            payload.commercial.claimedAlbumSets ??= new List<string>();
            payload.commercial.claimedAchievements ??= new List<string>();
            payload.localContent.history ??= new List<string>();
            payload.localContent.rescueLevel = Mathf.Clamp(payload.localContent.rescueLevel, 0, 999);
            payload.localContent.pantryChests = Mathf.Max(0, payload.localContent.pantryChests);
            if (!payload.localContent.ownsMoonArcher) payload.localContent.equipsMoonArcher = false;
            payload.journey ??= new JourneyProgress();
            var journey = payload.journey;
            if (payload.formatVersion < 10) journey.inheritedChapter = Mathf.Max(journey.inheritedChapter, payload.chapter);
            journey.displayName = JourneyRules.CleanName(journey.displayName);
            journey.experience = Mathf.Max(journey.experience, 0);
            journey.food = Mathf.Max(journey.food, 0);
            journey.tickets = Mathf.Max(journey.tickets, 0);
            journey.homeScene = Mathf.Clamp(journey.homeScene, -1, 2);
            journey.adopted ??= new List<string>();
            journey.scores ??= new List<StageScore>();
            journey.scores.RemoveAll(score => score == null || score.number < 1);
            if (payload.masteryLevels == null || payload.masteryLevels.Length != 6)
            {
                var fixedArr = new int[6];
                if (payload.masteryLevels != null)
                    Array.Copy(payload.masteryLevels, fixedArr, Mathf.Min(6, payload.masteryLevels.Length));
                payload.masteryLevels = fixedArr;
            }
            for (int i = 0; i < payload.masteryLevels.Length; i++)
                payload.masteryLevels[i] = Mathf.Clamp(payload.masteryLevels[i], 0, 25);
            payload.equippedRelic = Mathf.Clamp(payload.equippedRelic, -1, 3);
            foreach (var unit in payload.units)
            {
                unit.attackTraining = Mathf.Clamp(unit.attackTraining, 0, JourneyRules.AttributeLimit);
                unit.guardTraining = Mathf.Clamp(unit.guardTraining, 0, JourneyRules.AttributeLimit);
                unit.heartTraining = Mathf.Clamp(unit.heartTraining, 0, JourneyRules.AttributeLimit);
            }
        }

        private PlayerSavePayload TryRead(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var payload = JsonUtility.FromJson<PlayerSavePayload>(json);
                if (payload == null || payload.formatVersion > TrainingSaveVersion) return null;
                bool matches = payload.checksum == ComputeChecksum(payload);
                if (!matches && (payload.formatVersion is < 13 or > LinkedSaveVersion ||
                    json.Contains("\"ownedWeaponsMask\"") || json.Contains("\"equippedWeapon\"") ||
                    json.Contains("\"firstRechargeMask\"") || payload.checksum != ComputeChecksum(payload, preBilling: true)))
                    return null;
                if (payload.formatVersion < 14)
                {
                    payload.gardenTrailRewardDay = 0;
                    payload.journey ??= new JourneyProgress();
                    payload.journey.adopted ??= new List<string>();
                    foreach (string starter in new[] { "capi_pyro", "capi_frost", "capi_wind_totem", "capi_alchemist",
                                 "capi_lightning", "capi_seismic_golem", "capi_solar_valkyrie" })
                        if (payload.chapter > 1 && !payload.journey.adopted.Contains(starter)) payload.journey.adopted.Add(starter);
                }
                payload.harvestRewardDay = payload.formatVersion >= 16 ? Mathf.Max(0, payload.harvestRewardDay) : 0;
                payload.arcadeFruitRewardDay = payload.formatVersion >= ArcadeSaveVersion ? Mathf.Max(0, payload.arcadeFruitRewardDay) : 0;
                payload.arcadeJumpBestLevel = payload.formatVersion >= ArcadeCoursesSaveVersion ? Mathf.Max(0, payload.arcadeJumpBestLevel) : 0;
                payload.arcadeCurrentRewardDay = payload.formatVersion >= ArcadeCoursesSaveVersion ? Mathf.Max(0, payload.arcadeCurrentRewardDay) : 0;
                if (payload.formatVersion < PlayReceiptSaveVersion || payload.deliveredPlayReceipts == null)
                    payload.deliveredPlayReceipts = new List<string>();
                if (payload.formatVersion >= GuestSaveVersion)
                {
                    if (!CapyPlayerIdentity.IsPlayerId(payload.playerId)) return null;
                    CapyPlayerIdentity.Normalize(payload);
                    payload.avatarStage = Mathf.Clamp(payload.avatarStage, 0, 3);
                }
                if (payload.formatVersion >= LinkedSaveVersion)
                {
                    if (payload.identity == null || payload.identity.playerId != payload.playerId ||
                        (payload.formatVersion == LinkedSaveVersion && !payload.identity.IsNovvinLinked))
                        return null;
                }
                else
                {
                    // Fields from a newer format have no checksum coverage in an older save.
                    payload.identity = null;
                }
                if (payload.formatVersion >= GuestSaveVersion) NormalizeAccountIdentity(payload);
                payload.chapter = Mathf.Max(1, payload.chapter);
                payload.gold = Math.Max(0L, payload.gold);
                payload.pendingOfflineGold = Math.Max(0L, payload.pendingOfflineGold);
                payload.gems = Mathf.Max(0, payload.gems);
                payload.pityCounter = Mathf.Clamp(payload.pityCounter, 0, 29);
                payload.hordeRecord = Mathf.Max(0, payload.hordeRecord);
                payload.festivalMerges = Mathf.Clamp(payload.festivalMerges, 0, 3);
                payload.evolutionEssence = Mathf.Max(0, payload.evolutionEssence);
                payload.arenaTrophies = Mathf.Max(0, payload.arenaTrophies);
                payload.seasonXp = Mathf.Max(0, payload.seasonXp);
                payload.seasonClaimedTier = Mathf.Clamp(payload.seasonClaimedTier, 0, 10);
                payload.unlockedSkinsMask |= 1;
                payload.equippedSkin = Mathf.Clamp(payload.equippedSkin, 0, 3);
                payload.units ??= new List<UnitProgress>();
                payload.units.RemoveAll(unit => unit == null || string.IsNullOrEmpty(unit.unitId));
                foreach (var unit in payload.units)
                {
                    unit.level = Mathf.Clamp(unit.level, 1, PlayerProgression.MaxLevel);
                    unit.fragments = Mathf.Max(0, unit.fragments);
                    unit.evolutionStage = Mathf.Clamp(unit.evolutionStage, 0, PlayerProgression.MaxEvolutionStage);
                }
                NormalizeJourney(payload);
                if (payload.formatVersion < TrainingSaveVersion)
                {
                    payload.trainingDay = payload.trainingSpent = payload.defenseRewardDay = payload.defenseRewardRuns = 0;
                    // Older clients granted permanent ownership at five fragments, even before the route milestone.
                    foreach (var unit in payload.units)
                        if (unit.fragments >= JourneyRules.AdoptionFragments && !payload.journey.adopted.Contains(unit.unitId))
                            payload.journey.adopted.Add(unit.unitId);
                }
                return payload;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
