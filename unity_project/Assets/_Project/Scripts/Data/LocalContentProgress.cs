using System;
using System.Collections.Generic;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public sealed class LocalContentProgress
    {
        public int rescueLevel;
        public int dailyChallengeDay;
        public int wheelFreeDay;
        public bool ownsMoonArcher;
        public bool equipsMoonArcher;
        public int pantryChests;
        public List<string> history = new List<string>();
        public int ownedWeaponsMask;
        public int equippedWeapon = -1;
        public int firstRechargeMask;
    }

    [Serializable]
    public sealed class CommercialProgress
    {
        public List<string> ownedCosmetics = new List<string>();
        public string equippedBoutiqueSkinId = "";
        public string equippedHatId = "";
        public string equippedVfxId = "";
        public string equippedEmoteId = "";
        public string equippedFrameId = "";
        public string equippedRefugeDecorId = "";
        public List<string> claimedAlbumSets = new List<string>();
        public List<string> claimedAchievements = new List<string>();
        public int dailyMissionDay;
        public int dailyMerges;
        public int dailyKills;
        public int dailyGames;
        public int dailyMissionsClaimedMask;
        public int weeklyMissionCycle;
        public int weeklyWins;
        public int weeklyUpgrades;
        public int weeklyMinigamesMask;
        public int weeklyMissionsClaimedMask;
        public int totalMerges;
        public int totalBossKills;
        public int totalMinigameWins;
        public int harvestBestScore;
        public int orchardBestScore;
        public int memoryBestMoves;
        public int fireflyBestSeconds;
        public int trailBestStars;
        public int stealthBestFloor;
        public int vikingBestWave;

        // Cycle 6: Anti-Exploit Monotonic Clock Watermark, Daily Diminishing Returns & Progression Roadmap
        public int highWaterUtcDay;
        public int repeatableRewardDay;
        public int dailyOrchardRewardRuns;
        public int dailyStealthRewardRuns;
        public int dailyVikingRewardRuns;
        public int dailyFireflyRewardRuns;
        public int dailyCampaignReplayRuns;
        public int marketSupplyDay;
        public int dailyOrchardBasketBuys;
        public int dailyShardChestBuys;
        public int dailyEvoKitBuys;
        public int dailySeasonBoostBuys;
        public int roadmapClaimedMask;

        // Cycle 8 & 9: Agricultural/Tactical Boss Challenges, Dual Season Pass & Phase 11 Live Telemetry
        public bool premiumSeasonPassOwned;
        public int totalFruitsCollected;
        public int tacticalSynergyBossKills;
        public GameplayTelemetrySnapshot telemetry = new GameplayTelemetrySnapshot();

        // Cycle 10: Long-Term Orchard Forge (Nectar), Upgradeable Relics (Lv 1..10), Per-Mode Caps, Security & Retention Analytics
        public int ascensionNectar;
        public int[] relicLevels = new int[4];
        public int nectarCraftedTotal;
        public int relicUpgradesTotal;
        public int dailyBossRushRewardRuns;
        public int dailyTimeTrialRewardRuns;
        public int dailyLaneSiegeRewardRuns;
        public int dailyArenaDuelRewardRuns;
        public int dailyJungleEventDay;
        public int dailyDesertEventDay;
        public long highWaterUnixUtc;
        public int saveRevision;
        public int clockAnomalyCount;
        public int eclipseTowerBestFloor;
        public bool analyticsConsentPrompted;
        public bool analyticsConsentGranted;
        public RetentionAndAnalyticsData analytics = new RetentionAndAnalyticsData();

        public bool HasAnyData =>
            (ownedCosmetics != null && ownedCosmetics.Count > 0) ||
            !string.IsNullOrEmpty(equippedBoutiqueSkinId) ||
            !string.IsNullOrEmpty(equippedHatId) ||
            !string.IsNullOrEmpty(equippedVfxId) ||
            !string.IsNullOrEmpty(equippedEmoteId) ||
            !string.IsNullOrEmpty(equippedFrameId) ||
            !string.IsNullOrEmpty(equippedRefugeDecorId) ||
            (claimedAlbumSets != null && claimedAlbumSets.Count > 0) ||
            (claimedAchievements != null && claimedAchievements.Count > 0) ||
            dailyMissionsClaimedMask > 0 ||
            weeklyMissionsClaimedMask > 0 ||
            roadmapClaimedMask > 0 ||
            premiumSeasonPassOwned ||
            ascensionNectar > 0 ||
            nectarCraftedTotal > 0 ||
            relicUpgradesTotal > 0 ||
            eclipseTowerBestFloor > 0 ||
            dailyOrchardBasketBuys > 0 ||
            dailyShardChestBuys > 0 ||
            dailyEvoKitBuys > 0 ||
            dailySeasonBoostBuys > 0 ||
            harvestBestScore > 0 || orchardBestScore > 0 || memoryBestMoves > 0 ||
            fireflyBestSeconds > 0 || trailBestStars > 0 || stealthBestFloor > 0 || vikingBestWave > 0;
    }

    public readonly struct SanctuaryWeaponSpec
    {
        public readonly int Index;
        public readonly string Name;
        public readonly string Description;
        public readonly int GemPrice;
        public readonly string IconKey;
        public readonly float DamageBonus;
        public readonly float SpeedBonus;
        public readonly float BossDamageBonus;
        public readonly int StartingManaBonus;

        public SanctuaryWeaponSpec(int index, string name, string desc, int gemPrice, string iconKey,
            float dmgBonus, float spdBonus, float bossBonus, int manaBonus)
        {
            Index = index;
            Name = name;
            Description = desc;
            GemPrice = gemPrice;
            IconKey = iconKey;
            DamageBonus = dmgBonus;
            SpeedBonus = spdBonus;
            BossDamageBonus = bossBonus;
            StartingManaBonus = manaBonus;
        }
    }

    internal static class LocalContentRules
    {
        internal const int MoonArcherPrice = 180;

        internal static readonly int[] SanctuarySkinGemPrices = { 0, 150, 240, 360 };

        internal static readonly SanctuaryWeaponSpec[] Weapons =
        {
            new SanctuaryWeaponSpec(0, "Arco de Bambú Solar", "+10% daño global a tus defensores", 120, "VFX/ProjArrow", 0.10f, 0f, 0f, 0),
            new SanctuaryWeaponSpec(1, "Bastón de Escarcha Real", "+8% velocidad de ataque global", 220, "VFX/ProjFrost", 0f, 0.08f, 0f, 0),
            new SanctuaryWeaponSpec(2, "Lanza del Rayo Novvin", "+15% daño a jefes y +10 maná inicial", 350, "VFX/ProjLightning", 0f, 0f, 0.15f, 10),
            new SanctuaryWeaponSpec(3, "Hoja del Sol Eterno", "+18% daño global y +12% vel. de ataque", 550, "VFX/ProjSolar", 0.18f, 0.12f, 0f, 0)
        };

        internal static bool PurchaseMoonArcher(PlayerSavePayload profile)
        {
            if (profile.localContent.ownsMoonArcher || profile.gems < MoonArcherPrice) return false;
            profile.gems -= MoonArcherPrice;
            profile.localContent.ownsMoonArcher = true;
            Record(profile.localContent, "Compraste Arquero de la luna · −180 gemas");
            return true;
        }

        internal static bool EquipMoonArcher(LocalContentProgress items)
        {
            if (!items.ownsMoonArcher) return false;
            items.equipsMoonArcher = !items.equipsMoonArcher;
            return true;
        }

        internal static bool PurchaseSanctuarySkin(PlayerSavePayload profile, int skinIndex, string skinName)
        {
            if (profile == null || skinIndex <= 0 || skinIndex >= SanctuarySkinGemPrices.Length) return false;
            int bit = 1 << skinIndex;
            if ((profile.unlockedSkinsMask & bit) != 0) return false;
            int price = SanctuarySkinGemPrices[skinIndex];
            if (profile.gems < price) return false;
            profile.gems -= price;
            profile.unlockedSkinsMask |= bit;
            profile.equippedSkin = skinIndex;
            Record(profile.localContent, $"Compraste skin {skinName} · −{price} gemas");
            return true;
        }

        internal static bool OwnsWeapon(LocalContentProgress items, int weaponIndex)
        {
            if (items == null || weaponIndex < 0 || weaponIndex >= Weapons.Length) return false;
            return (items.ownedWeaponsMask & (1 << weaponIndex)) != 0;
        }

        internal static bool PurchaseWeapon(PlayerSavePayload profile, int weaponIndex)
        {
            if (profile?.localContent == null || weaponIndex < 0 || weaponIndex >= Weapons.Length) return false;
            if (OwnsWeapon(profile.localContent, weaponIndex)) return false;
            var spec = Weapons[weaponIndex];
            if (profile.gems < spec.GemPrice) return false;
            profile.gems -= spec.GemPrice;
            profile.localContent.ownedWeaponsMask |= 1 << weaponIndex;
            profile.localContent.equippedWeapon = weaponIndex;
            Record(profile.localContent, $"Compraste arma {spec.Name} · −{spec.GemPrice} gemas");
            return true;
        }

        internal static bool EquipWeapon(LocalContentProgress items, int weaponIndex)
        {
            if (!OwnsWeapon(items, weaponIndex)) return false;
            items.equippedWeapon = items.equippedWeapon == weaponIndex ? -1 : weaponIndex;
            return true;
        }

        internal static void Record(LocalContentProgress items, string action)
        {
            items.history.Insert(0, action);
            if (items.history.Count > 16) items.history.RemoveAt(16);
        }

        internal static bool ClaimDailyChallenge(LocalContentProgress items, int today)
        {
            if (today <= items.dailyChallengeDay) return false;
            items.dailyChallengeDay = today;
            items.pantryChests++;
            Record(items, "Desafío diario · +1 cofre del huerto");
            return true;
        }

        internal static bool OpenPantryChest(PlayerSavePayload profile)
        {
            if (profile.localContent.pantryChests <= 0) return false;
            profile.localContent.pantryChests--;
            profile.journey.food += 12;
            profile.journey.tickets++;
            PlayerProgression.AddFragments(profile, "capi_archer", 2);
            Record(profile.localContent, "Abriste cofre · 12 frutas, 1 semilla, 2 fragmentos");
            return true;
        }
    }
}
