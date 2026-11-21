using System;
using UnityEngine;

namespace CapyMergeDefense.Gacha
{
    public enum UnitRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    public class GachaSystem : MonoBehaviour
    {
        public const int PityLimit = 30;
        public int pullsWithoutLegendary = 0;

        public UnitRarity RollSingle()
        {
            pullsWithoutLegendary++;
            if (pullsWithoutLegendary >= PityLimit)
            {
                pullsWithoutLegendary = 0;
                return UnitRarity.Legendary;
            }

            float r = UnityEngine.Random.value; // [0, 1)
            if (r < 0.65f)
            {
                return UnitRarity.Common;
            }
            if (r < 0.65f + 0.25f)
            {
                return UnitRarity.Rare;
            }
            if (r < 0.65f + 0.25f + 0.085f)
            {
                return UnitRarity.Epic;
            }

            pullsWithoutLegendary = 0;
            return UnitRarity.Legendary;
        }
    }
}
