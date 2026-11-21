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
        public const int MaxEvolutionStage = 3;
        public const int SinglePullGems = 100;
        public const int TenPullGems = 900;

        public static UnitProgress Find(PlayerSavePayload profile, string id) =>
            profile.units.Find(unit => unit.unitId == id);

        public static int Level(PlayerSavePayload profile, string id) => Find(profile, id)?.level ?? 1;
        public static int EvolutionStage(PlayerSavePayload profile, string id) =>
            Mathf.Clamp(Find(profile, id)?.evolutionStage ?? 0, 0, MaxEvolutionStage);
        public static long GoldCost(int level) => (long)Math.Ceiling(50 * Math.Pow(1.12, level - 1));
        public static int FragmentCost(int level) => 2 + (level - 1) / 4;
        public static float DamageMultiplier(int level) => 1 + 0.08f * (level - 1);
        public static float EvolutionPowerMultiplier(int stage) => stage switch
        {
            1 => 1.20f,
            2 => 1.45f,
            >= 3 => 1.75f,
            _ => 1.00f
        };
        public static float TotalPowerMultiplier(int level, int stage) =>
            DamageMultiplier(level) * EvolutionPowerMultiplier(stage);

        public static int EvolutionRequiredLevel(int currentStage) => currentStage switch
        {
            0 => 3,
            1 => 6,
            2 => 9,
            _ => MaxLevel
        };
        public static long EvolutionGoldCost(int currentStage) => currentStage switch
        {
            0 => 600L,
            1 => 1800L,
            2 => 4500L,
            _ => 0L
        };
        public static int EvolutionFragmentCost(int currentStage) => currentStage switch
        {
            0 => 12,
            1 => 30,
            2 => 65,
            _ => 0
        };
        public static int EvolutionEssenceCost(int currentStage) => currentStage switch
        {
            0 => 2,
            1 => 5,
            2 => 10,
            _ => 0
        };

        public static int FennecRequiredWins(int stage) => stage switch
        {
            0 => 2,
            1 => 6,
            _ => 12
        };

        public static bool CanEvolve(PlayerSavePayload profile, string id)
        {
            if (profile == null || string.IsNullOrEmpty(id)) return false;
            UnitProgress unit = Find(profile, id);
            if (unit == null || unit.evolutionStage >= MaxEvolutionStage) return false;
            int s = unit.evolutionStage;
            if (id == "fenec" && (profile.journey?.fennecWins ?? 0) < FennecRequiredWins(s)) return false;
            return unit.level >= EvolutionRequiredLevel(s)
                && profile.gold >= EvolutionGoldCost(s)
                && unit.fragments >= EvolutionFragmentCost(s)
                && profile.evolutionEssence >= EvolutionEssenceCost(s);
        }

        public static bool TryEvolve(PlayerSavePayload profile, string id)
        {
            if (!CanEvolve(profile, id)) return false;
            UnitProgress unit = Find(profile, id);
            int s = unit.evolutionStage;
            profile.gold -= EvolutionGoldCost(s);
            unit.fragments -= EvolutionFragmentCost(s);
            profile.evolutionEssence -= EvolutionEssenceCost(s);
            unit.evolutionStage++;
            return true;
        }

        public static void AddFragments(PlayerSavePayload profile, string id, int count)
        {
            if (string.IsNullOrEmpty(id) || count <= 0) return;
            UnitProgress record = Find(profile, id);
            if (record == null)
            {
                record = new UnitProgress { unitId = id };
                profile.units.Add(record);
            }
            record.fragments = (int)Math.Min(int.MaxValue, (long)record.fragments + count);
        }

        public static bool TryUpgrade(PlayerSavePayload profile, string id)
        {
            UnitProgress unit = Find(profile, id);
            if (unit == null || unit.level >= MaxLevel) return false;
            long gold = GoldCost(unit.level);
            int fragments = FragmentCost(unit.level);
            if (profile.gold < gold || unit.fragments < fragments) return false;
            profile.gold -= gold;
            unit.fragments -= fragments;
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
