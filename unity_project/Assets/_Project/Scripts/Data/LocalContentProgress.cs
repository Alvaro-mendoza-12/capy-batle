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
    }

    internal static class LocalContentRules
    {
        internal const int MoonArcherPrice = 180;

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
