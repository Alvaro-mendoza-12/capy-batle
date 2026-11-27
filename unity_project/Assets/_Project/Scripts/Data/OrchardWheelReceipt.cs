using System;

namespace CapyMergeDefense.Data
{
    public enum OrchardSpinState { Aiming, Awarded, Seen }

    [Serializable]
    public sealed class OrchardWheelReceipt
    {
        internal static readonly string[] Prizes = { "35 oro", "6 frutas", "2 fragmentos", "1 cofre", "1 esencia", "30 EXP" };
        public string id;
        public long issued;
        public int dailyDay, sector;
        public OrchardSpinState state;

        internal bool Valid => !string.IsNullOrEmpty(id) && issued > 0 && sector >= 0 && sector < Prizes.Length &&
                               state >= OrchardSpinState.Aiming && state <= OrchardSpinState.Seen;
        internal bool Unseen => Valid && state != OrchardSpinState.Seen;

        internal static int DailySector(string player, int day)
        {
            // A linked account has the same daily outcome on either device, including offline.
            uint hash = 2166136261u;
            foreach (char c in player ?? "") hash = unchecked((hash ^ c) * 16777619u);
            hash = unchecked((hash ^ (uint)day) * 16777619u);
            hash ^= hash >> 16;
            return (int)(hash % (uint)Prizes.Length);
        }

        internal static bool Reserve(PlayerSavePayload profile, int day, int sector)
        {
            if (profile.orchardWheel?.Unseen == true || sector < 0 || sector >= Prizes.Length) return false;
            if (day > 0)
            {
                if (profile.localContent.wheelFreeDay >= day) return false;
                profile.localContent.wheelFreeDay = day;
            }
            else
            {
                if (profile.journey.tickets < 1) return false;
                profile.journey.tickets--;
            }
            profile.orchardWheel = new OrchardWheelReceipt
            {
                id = day > 0 ? "daily-" + day : Guid.NewGuid().ToString("N"),
                issued = Math.Max(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), (profile.orchardWheel?.issued ?? 0) + 1),
                dailyDay = day, sector = sector, state = OrchardSpinState.Aiming
            };
            return true;
        }

        internal static bool Award(PlayerSavePayload profile, int sector)
        {
            var spin = profile.orchardWheel;
            if (spin?.Valid != true || spin.state != OrchardSpinState.Aiming || sector < 0 || sector >= Prizes.Length) return false;
            spin.sector = sector;
            spin.state = OrchardSpinState.Awarded;
            profile.journey.orchardPlays++;
            switch (sector)
            {
                case 0: profile.gold += 35; break;
                case 1: profile.journey.food += 6; break;
                case 2: PlayerProgression.AddFragments(profile, "capi_archer", 2); break;
                case 3: profile.localContent.pantryChests++; break;
                case 4: profile.evolutionEssence++; break;
                case 5: profile.journey.experience += 30; break;
            }
            LocalContentRules.Record(profile.localContent, "Tómbola · " + Prizes[sector]);
            return true;
        }

        internal static void Merge(PlayerSavePayload winner, PlayerSavePayload other)
        {
            winner.localContent ??= new LocalContentProgress();
            int usedDaily = winner.localContent.wheelFreeDay;
            winner.localContent.wheelFreeDay = Math.Max(usedDaily, other.localContent?.wheelFreeDay ?? 0);
            var current = winner.orchardWheel;
            var incoming = other.orchardWheel;
            if (incoming?.Valid != true) return;
            bool same = current?.Valid == true && current.id == incoming.id;
            if (same && current.state >= incoming.state) return;
            if (!same && current?.Valid == true && (current.issued > incoming.issued ||
                (current.issued == incoming.issued && string.CompareOrdinal(current.id, incoming.id) >= 0))) return;

            winner.journey ??= new JourneyProgress();
            bool alreadyAwarded = same ? current.state >= OrchardSpinState.Awarded
                                       : incoming.dailyDay > 0 && usedDaily >= incoming.dailyDay;
            if (!same && incoming.dailyDay == 0) winner.journey.tickets = Math.Max(0, winner.journey.tickets - 1);
            winner.orchardWheel = new OrchardWheelReceipt
            {
                id = incoming.id, issued = incoming.issued, dailyDay = incoming.dailyDay,
                sector = incoming.sector, state = OrchardSpinState.Aiming
            };
            if (incoming.state >= OrchardSpinState.Awarded && !alreadyAwarded) Award(winner, incoming.sector);
            winner.orchardWheel.state = incoming.state;
        }
    }
}
