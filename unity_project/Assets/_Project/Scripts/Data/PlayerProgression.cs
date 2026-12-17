using System;
using System.Collections.Generic;
using CapyMergeDefense.Gacha;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public sealed class UnitProgress
    {
        public string unitId;
        public int level = 1;
        public int fragments;
        public int attackTraining, guardTraining, heartTraining;
        public int evolutionStage; // 0=Básico, 1=Capa/Manto, 2=Sombrero/Corona, 3=Supercapibara Ascendido
    }

    public static class PlayerProgression
    {
        public const int MaxLevel = 100;
        public const int MaxEvolutionStage = 4; // 0=Etapa I, 1=Etapa II, 2=Etapa III, 3=Etapa IV, 4=Etapa V (Guardián Ancestral)
        public const int RelicMaxLevel = 10;
        public const int NectarCraftFruitCost = 15;
        public const int SinglePullGems = 100;
        public const int TenPullGems = 900;

        public static UnitProgress Find(PlayerSavePayload profile, string id) =>
            profile?.units?.Find(unit => unit.unitId == id);

        public static int Level(PlayerSavePayload profile, string id) => Find(profile, id)?.level ?? 1;
        public static int EvolutionStage(PlayerSavePayload profile, string id) =>
            Mathf.Clamp(Find(profile, id)?.evolutionStage ?? 0, 0, MaxEvolutionStage);

        public static float RarityResourceScale(string rarity) => rarity switch
        {
            "Rare" => 1.10f,
            "Epic" => 1.20f,
            "Legendary" => 1.35f,
            "Mythic" => 1.50f,
            _ => 1f
        };

        public static float RarityEvolutionScale(string rarity) => rarity switch
        {
            "Rare" => 1.10f,
            "Epic" => 1.25f,
            "Legendary" => 1.40f,
            "Mythic" => 1.60f,
            _ => 1f
        };

        public static int ShardGold(string rarity) => rarity switch
        {
            "Rare" => 95,
            "Epic" => 120,
            "Legendary" => 150,
            "Mythic" => 180,
            _ => 75
        };

        public static long GoldCost(int level, string rarity = "Common")
        {
            int lv = Mathf.Clamp(level, 1, MaxLevel);
            if (lv == 1) return 50L;
            // Growth slows after the ancestral gate. Integer percentages avoid
            // off-by-one prices when a scaled price is already an integer.
            int extra = Mathf.Max(0, lv - 15);
            double cost = 50.0 * Math.Pow(1.11, Math.Min(lv, 15) - 1) + extra * (23.0 + .65 * extra);
            return (long)Math.Ceiling(cost * Mathf.RoundToInt(100 * RarityResourceScale(rarity)) / 100.0);
        }

        public static int FragmentCost(int level, string rarity = "Common")
        {
            int lv = Mathf.Max(1, level);
            if (lv == 1) return 2;
            float scale = RarityResourceScale(rarity);
            return Mathf.Max(2, Mathf.RoundToInt((2f + (lv - 1) / 6f) * scale));
        }

        /// <summary>
        /// Initial upgrade (Lv 1 -> 2) requires 0 fruits so new players can perform their first level-up
        /// immediately with Gold + Fragments; Lv 2+ requires Fruits/Apples scaled by level and rarity.
        /// </summary>
        public static int FruitCost(int level, string rarity = "Common")
        {
            int lv = Mathf.Max(1, level);
            if (lv <= 1) return 0;
            float scale = RarityResourceScale(rarity);
            return Mathf.Max(2, Mathf.RoundToInt((1.5f + lv * .32f) * scale));
        }

        public static float DamageMultiplier(int level) => 1f + 0.08f * (Mathf.Max(1, level) - 1);

        public static float EvolutionPowerMultiplier(int stage) => stage switch
        {
            1 => 1.16f,
            2 => 1.34f,
            3 => 1.54f,
            >= 4 => 1.76f,
            _ => 1.00f
        };

        public static float EvolutionSpeedBonus(int stage) => .08f * Mathf.Clamp(stage - 1, 0, 3);
        public static float EvolutionReachBonus(int stage) => stage >= 3 ? .45f : 0f;

        public static float TotalPowerMultiplier(int level, int stage) =>
            DamageMultiplier(level) * EvolutionPowerMultiplier(stage);

        /// <summary>
        /// Real combat attack speed bonus granted by character level (+1.5% per level above 1).
        /// </summary>
        public static float LevelAttackSpeedBonus(int level) =>
            Mathf.Min(0.45f, 0.015f * Mathf.Max(0, level - 1));

        /// <summary>
        /// Real combat max HP bonus granted by character level (+6 HP/level) and evolution (+18 HP/stage, +90 HP at Stage V).
        /// </summary>
        public static float DefenderMaxHealthBonus(int level, int stage)
        {
            int s = Mathf.Clamp(stage, 0, MaxEvolutionStage);
            return Mathf.Max(0, level - 1) * 6f + s * 18f + (s >= 4 ? 18f : 0f);
        }

        /// <summary>
        /// Real support aura scaling for Wind Totem / support heroes (diminishing level gains, +8% per stage).
        /// </summary>
        public static float SupportAuraMultiplier(int level, int stage) =>
            1f + 0.60f * Mathf.Max(0, level - 1) / (level + 14f) + .08f * Mathf.Clamp(stage, 0, MaxEvolutionStage);

        /// <summary>
        /// Real mana generation scaling for Alchemist / economy heroes (diminishing level gains, +10% per stage).
        /// </summary>
        public static float ManaGenerationMultiplier(int level, int stage) =>
            1f + 1.20f * Mathf.Max(0, level - 1) / (level + 23f) + .10f * Mathf.Clamp(stage, 0, MaxEvolutionStage);

        public static string EvolutionPassiveDescription(int stage) => Mathf.Clamp(stage, 0, MaxEvolutionStage) switch
        {
            1 => "Pasiva II: +10% daño a Élites/Jefes y +18 vida",
            2 => "Pasiva III: +8% cadencia y Crítico Elemental cada 4.º golpe (+25%)",
            3 => "Pasiva IV: +0,45 alcance, +16% cadencia y Ejecución Ascendida (+15% a <40% HP)",
            >= 4 => "Pasiva V (Ancestral): +24% cadencia y cada 5.º golpe detona Destello Astral (+30% escudos y +1 maná)",
            _ => "Pasiva I: Habilidad elemental base del guardián"
        };

        public static int CalculateUnitPower(UnitCatalogEntry unit, UnitProgress progress)
        {
            int level = progress?.level ?? 1;
            int evo = Mathf.Clamp(progress?.evolutionStage ?? 0, 0, MaxEvolutionStage);
            int training = (progress?.attackTraining ?? 0) + (progress?.guardTraining ?? 0) + (progress?.heartTraining ?? 0);
            int rarityBase = (unit?.rarity ?? "Common") switch
            {
                "Mythic" => 52,
                "Legendary" => 48,
                "Epic" => 38,
                "Rare" => 30,
                _ => 24
            };
            float mult = TotalPowerMultiplier(level, evo) * (1f + training * 0.03f);
            return Mathf.RoundToInt(rarityBase * mult + (level - 1) * 5 + evo * 24 + (evo >= 4 ? 36 : 0));
        }

        public static int CalculateSquadPower(PlayerSavePayload profile, IList<UnitCatalogEntry> lineup)
        {
            if (profile == null || lineup == null || lineup.Count == 0) return 100;
            int sum = 0;
            for (int i = 0; i < lineup.Count; i++)
            {
                var u = lineup[i];
                if (u == null) continue;
                sum += CalculateUnitPower(u, Find(profile, u.unit_id));
            }
            int masterySum = 0;
            if (profile.masteryLevels != null)
                for (int i = 0; i < profile.masteryLevels.Length; i++)
                    masterySum += Mathf.Clamp(profile.masteryLevels[i], 0, 25);
            int relicLv = profile.equippedRelic >= 0 ? RelicLevel(profile, profile.equippedRelic) : 0;
            int relicBonus = profile.equippedRelic >= 0 ? 25 + profile.equippedRelic * 15 + (relicLv - 1) * 14 : 0;
            int weaponBonus = profile.localContent != null && profile.localContent.equippedWeapon >= 0
                ? 20 + profile.localContent.equippedWeapon * 12 : 0;
            return Mathf.Max(100, sum + masterySum * 6 + relicBonus + weaponBonus);
        }

        public static int EvolutionRequiredLevel(int currentStage) => currentStage switch
        {
            0 => 3,
            1 => 6,
            2 => 9,
            3 => 14,
            _ => MaxLevel
        };

        public static long EvolutionGoldCost(int currentStage, string rarity = "Common")
        {
            long baseGold = currentStage switch
            {
                0 => 600L,
                1 => 1350L,
                2 => 2700L,
                3 => 5400L,
                _ => 0L
            };
            return (long)Math.Round(baseGold * RarityEvolutionScale(rarity));
        }

        public static int EvolutionFragmentCost(int currentStage, string rarity = "Common")
        {
            int baseFrags = currentStage switch
            {
                0 => 6,
                1 => 12,
                2 => 20,
                3 => 32,
                _ => 0
            };
            return Mathf.RoundToInt(baseFrags * RarityEvolutionScale(rarity));
        }

        public static int EvolutionEssenceCost(int currentStage, string rarity = "Common")
        {
            int baseEss = currentStage switch
            {
                0 => 2,
                1 => 3,
                2 => 5,
                3 => 8,
                _ => 0
            };
            return Mathf.RoundToInt(baseEss * RarityEvolutionScale(rarity));
        }

        public static int EvolutionFruitCost(int currentStage, string rarity = "Common")
        {
            int baseFruit = currentStage switch
            {
                0 => 4,
                1 => 8,
                2 => 14,
                3 => 22,
                _ => 0
            };
            return Mathf.RoundToInt(baseFruit * RarityEvolutionScale(rarity));
        }

        public static int EvolutionNectarCost(int currentStage, string rarity = "Common")
        {
            if (currentStage != 3) return 0;
            return Mathf.RoundToInt(3 * RarityEvolutionScale(rarity));
        }

        public static int FennecRequiredWins(int stage) => stage switch
        {
            0 => 2,
            1 => 6,
            2 => 12,
            _ => 20
        };

        public static bool CanEvolve(PlayerSavePayload profile, string id, string rarity = "Common")
        {
            if (profile == null || string.IsNullOrEmpty(id)) return false;
            UnitProgress unit = Find(profile, id);
            if (unit == null || unit.evolutionStage >= MaxEvolutionStage) return false;
            int s = unit.evolutionStage;
            if (id == "fenec" && (profile.journey?.fennecWins ?? 0) < FennecRequiredWins(s)) return false;
            int food = profile.journey?.food ?? 0;
            int nectar = profile.commercial?.ascensionNectar ?? 0;
            return unit.level >= EvolutionRequiredLevel(s)
                && profile.gold >= EvolutionGoldCost(s, rarity)
                && unit.fragments >= EvolutionFragmentCost(s, rarity)
                && profile.evolutionEssence >= EvolutionEssenceCost(s, rarity)
                && food >= EvolutionFruitCost(s, rarity)
                && nectar >= EvolutionNectarCost(s, rarity);
        }

        public static bool TryEvolve(PlayerSavePayload profile, string id, string rarity = "Common")
        {
            if (!CanEvolve(profile, id, rarity)) return false;
            UnitProgress unit = Find(profile, id);
            int s = unit.evolutionStage;
            profile.gold -= EvolutionGoldCost(s, rarity);
            unit.fragments -= EvolutionFragmentCost(s, rarity);
            profile.evolutionEssence -= EvolutionEssenceCost(s, rarity);
            if (profile.journey != null)
                profile.journey.food = Mathf.Max(0, profile.journey.food - EvolutionFruitCost(s, rarity));
            int nectarCost = EvolutionNectarCost(s, rarity);
            if (nectarCost > 0 && profile.commercial != null)
                profile.commercial.ascensionNectar = Mathf.Max(0, profile.commercial.ascensionNectar - nectarCost);
            unit.evolutionStage++;
            return true;
        }

        // ============================================================
        // CYCLE 10A: ORCHARD NECTAR FORGE & UPGRADEABLE RELICS (LV 1-10)
        // Meaningful mid/endgame Fruit + Gold progression systems!
        // ============================================================

        public static long NectarCraftGoldCost(bool volcanoForgeEvent = false) =>
            volcanoForgeEvent ? 96L : 120L;

        public static bool CanCraftNectar(PlayerSavePayload profile, bool volcanoForgeEvent = false)
        {
            if (profile?.journey == null) return false;
            return profile.journey.food >= NectarCraftFruitCost && profile.gold >= NectarCraftGoldCost(volcanoForgeEvent);
        }

        public static bool TryCraftNectar(PlayerSavePayload profile, bool volcanoForgeEvent = false)
        {
            if (!CanCraftNectar(profile, volcanoForgeEvent)) return false;
            profile.commercial ??= new CommercialProgress();
            long goldCost = NectarCraftGoldCost(volcanoForgeEvent);
            profile.journey.food -= NectarCraftFruitCost;
            profile.gold -= goldCost;
            profile.commercial.ascensionNectar++;
            profile.commercial.nectarCraftedTotal++;
            profile.commercial.telemetry ??= new GameplayTelemetrySnapshot();
            profile.commercial.telemetry.fruitsSpentTotal += NectarCraftFruitCost;
            profile.commercial.telemetry.goldSpentTotal += goldCost;
            LocalContentRules.Record(profile.localContent, "Forja del Huerto · +1 Néctar Dorado");
            return true;
        }

        public static int RelicLevel(PlayerSavePayload profile, int relicIndex)
        {
            if (profile?.commercial?.relicLevels == null || (uint)relicIndex >= (uint)profile.commercial.relicLevels.Length)
                return 1;
            return Mathf.Clamp(1 + profile.commercial.relicLevels[relicIndex], 1, RelicMaxLevel);
        }

        public static int RelicUpgradeFruitCost(int currentRelicLevel)
        {
            int lv = Mathf.Clamp(currentRelicLevel, 1, RelicMaxLevel);
            return 8 + lv * 5;
        }

        public static int RelicUpgradeNectarCost(int currentRelicLevel)
        {
            int lv = Mathf.Clamp(currentRelicLevel, 1, RelicMaxLevel);
            return lv >= 3 ? 1 + (lv - 3) / 2 : 0;
        }

        public static long RelicUpgradeGoldCost(int currentRelicLevel, bool volcanoForgeEvent = false)
        {
            int lv = Mathf.Clamp(currentRelicLevel, 1, RelicMaxLevel);
            long raw = (long)Math.Ceiling(180.0 * Math.Pow(lv, 1.55));
            return volcanoForgeEvent ? (long)Math.Ceiling(raw * 0.80) : raw;
        }

        public static bool CanUpgradeRelic(PlayerSavePayload profile, int relicIndex, int starsEarned, int requiredStars, bool volcanoForgeEvent = false)
        {
            if (profile?.journey == null || relicIndex < 0 || relicIndex >= 4) return false;
            if (starsEarned < requiredStars) return false;
            int lv = RelicLevel(profile, relicIndex);
            if (lv >= RelicMaxLevel) return false;
            int fruits = RelicUpgradeFruitCost(lv);
            int nectar = RelicUpgradeNectarCost(lv);
            long gold = RelicUpgradeGoldCost(lv, volcanoForgeEvent);
            int availNectar = profile.commercial?.ascensionNectar ?? 0;
            return profile.journey.food >= fruits && availNectar >= nectar && profile.gold >= gold;
        }

        public static bool TryUpgradeRelic(PlayerSavePayload profile, int relicIndex, int starsEarned, int requiredStars, bool volcanoForgeEvent = false)
        {
            if (!CanUpgradeRelic(profile, relicIndex, starsEarned, requiredStars, volcanoForgeEvent)) return false;
            profile.commercial ??= new CommercialProgress();
            if (profile.commercial.relicLevels == null || profile.commercial.relicLevels.Length != 4)
                profile.commercial.relicLevels = new int[4];
            int lv = RelicLevel(profile, relicIndex);
            int fruits = RelicUpgradeFruitCost(lv);
            int nectar = RelicUpgradeNectarCost(lv);
            long gold = RelicUpgradeGoldCost(lv, volcanoForgeEvent);
            profile.journey.food -= fruits;
            profile.commercial.ascensionNectar -= nectar;
            profile.gold -= gold;
            profile.commercial.relicLevels[relicIndex] = Mathf.Min(RelicMaxLevel - 1, profile.commercial.relicLevels[relicIndex] + 1);
            profile.commercial.relicUpgradesTotal++;
            profile.commercial.telemetry ??= new GameplayTelemetrySnapshot();
            profile.commercial.telemetry.fruitsSpentTotal += fruits;
            profile.commercial.telemetry.goldSpentTotal += gold;
            LocalContentRules.Record(profile.localContent, $"Reliquia #{relicIndex + 1} forjada a Nv. {lv + 1}");
            return true;
        }

        public static void AddFragments(PlayerSavePayload profile, string id, int count)
        {
            if (profile == null || string.IsNullOrEmpty(id) || count <= 0) return;
            UnitProgress record = Find(profile, id);
            if (record == null)
            {
                record = new UnitProgress { unitId = id };
                profile.units.Add(record);
            }
            record.fragments = (int)Math.Min(int.MaxValue, (long)record.fragments + count);
        }

        public static bool CanUpgrade(PlayerSavePayload profile, string id, string rarity = "Common")
        {
            if (profile == null || string.IsNullOrEmpty(id)) return false;
            UnitProgress unit = Find(profile, id);
            if (unit == null || unit.level >= MaxLevel) return false;
            long gold = GoldCost(unit.level, rarity);
            int fragments = FragmentCost(unit.level, rarity);
            int fruits = FruitCost(unit.level, rarity);
            int availableFruits = profile.journey?.food ?? 0;
            return profile.gold >= gold && unit.fragments >= fragments && availableFruits >= fruits;
        }

        public static bool TryUpgrade(PlayerSavePayload profile, string id, string rarity = "Common")
        {
            if (!CanUpgrade(profile, id, rarity)) return false;
            UnitProgress unit = Find(profile, id);
            long gold = GoldCost(unit.level, rarity);
            int fragments = FragmentCost(unit.level, rarity);
            int fruits = FruitCost(unit.level, rarity);
            profile.gold -= gold;
            unit.fragments -= fragments;
            if (fruits > 0 && profile.journey != null)
                profile.journey.food = Mathf.Max(0, profile.journey.food - fruits);
            unit.level++;
            return true;
        }

        public static bool TryDraw(PlayerSavePayload profile, GachaSystem gacha,
            IReadOnlyList<UnitCatalogEntry> catalog, int count, List<UnitCatalogEntry> rewards)
        {
            if (count != 1 && count != 10) return false;
            int cost = count == 1 ? SinglePullGems : TenPullGems;
            if (profile.gems < cost) return false;
            var byRarity = new[] { new List<UnitCatalogEntry>(), new List<UnitCatalogEntry>(),
                new List<UnitCatalogEntry>(), new List<UnitCatalogEntry>() };
            foreach (UnitCatalogEntry unit in catalog)
                if (Enum.TryParse(unit.rarity, out UnitRarity rarity) && (uint)rarity < byRarity.Length)
                    byRarity[(int)rarity].Add(unit);
            foreach (var group in byRarity)
                if (group.Count == 0) return false;

            profile.gems -= cost;
            rewards.Clear();
            for (int i = 0; i < count; i++)
            {
                var group = byRarity[(int)gacha.RollSingle()];
                UnitCatalogEntry reward = group[UnityEngine.Random.Range(0, group.Count)];
                rewards.Add(reward);
                AddFragments(profile, reward.unit_id, 3);
            }
            profile.pityCounter = gacha.pullsWithoutLegendary;
            return true;
        }
    }
}
