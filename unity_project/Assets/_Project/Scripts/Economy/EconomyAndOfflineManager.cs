using System;
using UnityEngine;

namespace CapyMergeDefense.Economy
{
    public class EconomyAndOfflineManager : MonoBehaviour
    {
        public const int MaxOfflineSeconds = 8 * 3600; // 8 horas
        private static readonly int[] UpgradeCosts = { 40, 80, 140 };
        private static readonly Vector2[] RankThresholds =
        {
            new Vector2(1, 1), new Vector2(0.75f, 1),
            new Vector2(0.50f, 0.90f), new Vector2(0.30f, 0.75f)
        };

        [Header("Match Economy (Resets Each Match)")]
        public float currentMana = 30f;
        public int summonsInMatch = 0;
        public int matchSummonLevel = 1;

        [Header("Permanent Progression")]
        public long permanentGold = 0;
        public int gems = 0;
        public int currentChapter = 1;

        public int NextUpgradeCost => matchSummonLevel >= 1 && matchSummonLevel <= UpgradeCosts.Length
            ? UpgradeCosts[matchSummonLevel - 1] : 0;

        public bool TryUpgradeSummonLevel()
        {
            int cost = NextUpgradeCost;
            if (cost == 0 || currentMana < cost) return false;
            currentMana -= cost;
            matchSummonLevel++;
            return true;
        }

        public int RollSummonRank()
        {
            Vector2 odds = RankThresholds[Mathf.Clamp(matchSummonLevel - 1, 0, RankThresholds.Length - 1)];
            float roll = UnityEngine.Random.value;
            if (odds.x >= 1 || roll < odds.x) return 1;
            return odds.y >= 1 || roll < odds.y ? 2 : 3;
        }

        public float GetNextSummonManaCost()
        {
            return 10f + (10f * summonsInMatch);
        }

        public void ResetMatchEconomy()
        {
            currentMana = 30f;
            summonsInMatch = 0;
            matchSummonLevel = 1;
        }

        public bool TrySpendManaForSummon()
        {
            float cost = GetNextSummonManaCost();
            if (currentMana < cost) return false;
            currentMana -= cost;
            summonsInMatch++;
            return true;
        }

        public void AddMana(float amount)
        {
            currentMana = Mathf.Max(0f, currentMana + amount);
        }

        public void AddPermanentGold(long amount)
        {
            if (amount > 0) permanentGold += amount;
        }

        public void AddGems(int amount)
        {
            if (amount > 0) gems += amount;
        }

        public int OfflineGoldPerHour => 90 + (Mathf.Clamp(currentChapter, 1, 66) - 1) * 9;
        public int DailyRefugeGold => 120 + (Mathf.Clamp(currentChapter, 1, 36) - 1) * 8;

        public long CalculateOfflineGold(long elapsedSeconds)
        {
            long clampedSeconds = Math.Clamp(elapsedSeconds, 0L, MaxOfflineSeconds);
            double minutes = clampedSeconds / 60.0;
            return (long)Math.Floor(minutes * OfflineGoldPerHour / 60.0);
        }
    }
}
