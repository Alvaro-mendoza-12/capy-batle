using System;
using System.Collections.Generic;
using CapyMergeDefense.Data;

namespace CapyMergeDefense.Auth
{
    public sealed class CapyAvatarEntry
    {
        public string AvatarId;
        public string UnitId;
        public string DisplayName;
        public string Rarity;
        public int EvolutionStage;
        public bool IsUnlocked;
        public string UnlockCondition;
        public string PortraitResourceKey; // Relative to Resources/CapyStory/
        public bool IsStripSprite;
    }

    /// <summary>
    /// Builds the player's unlockable CAPY-BATTLE avatar gallery from discovered pets/guardians
    /// and their evolved stages (II–IV), cleanly separated from NOVVIN's synced profile photo.
    /// </summary>
    public static class AvatarCatalog
    {
        public static List<CapyAvatarEntry> BuildForProfile(
            PlayerSavePayload profile,
            IReadOnlyList<UnitCatalogEntry> catalog,
            Func<UnitCatalogEntry, bool> isUnitUnlocked)
        {
            var list = new List<CapyAvatarEntry>(48);

            // Always-available starter mascot avatar
            list.Add(new CapyAvatarEntry
            {
                AvatarId = "mascot",
                UnitId = "mascot",
                DisplayName = "Capibara Aventurero",
                Rarity = "common",
                EvolutionStage = 0,
                IsUnlocked = true,
                UnlockCondition = "Incluido desde el inicio",
                PortraitResourceKey = "Heroes/mascot",
                IsStripSprite = false
            });

            if (catalog == null) return list;

            foreach (var unit in catalog)
            {
                if (unit == null || string.IsNullOrWhiteSpace(unit.unit_id)) continue;
                bool discovered = isUnitUnlocked != null && isUnitUnlocked(unit);
                int evoStage = profile != null ? PlayerProgression.EvolutionStage(profile, unit.unit_id) : 0;

                // Base avatar unlocked upon discovering the pet/guardian
                list.Add(new CapyAvatarEntry
                {
                    AvatarId = unit.unit_id,
                    UnitId = unit.unit_id,
                    DisplayName = unit.name,
                    Rarity = string.IsNullOrWhiteSpace(unit.rarity) ? "common" : unit.rarity,
                    EvolutionStage = 0,
                    IsUnlocked = discovered,
                    UnlockCondition = discovered ? "Mascota descubierta" : $"Descubre a {unit.name}",
                    PortraitResourceKey = "Heroes/" + unit.unit_id,
                    IsStripSprite = false
                });

                // Higher-tier visual avatar variants unlocked via pet evolution (Stages II, III, IV)
                for (int stage = 2; stage <= PlayerProgression.MaxEvolutionStage; stage++)
                {
                    string roman = stage == 2 ? "II" : stage == 3 ? "III" : "IV";
                    string tierTag = stage == 2 ? "Evolucionado" : stage == 3 ? "Maestro" : "Ascendido";
                    string evoRarity = stage >= 4 ? "legendary" : stage == 3 ? "epic" : "rare";
                    bool stageUnlocked = discovered && evoStage >= stage;
                    list.Add(new CapyAvatarEntry
                    {
                        AvatarId = $"{unit.unit_id}#e{stage}",
                        UnitId = unit.unit_id,
                        DisplayName = $"{unit.name} · {tierTag} {roman}",
                        Rarity = evoRarity,
                        EvolutionStage = stage,
                        IsUnlocked = stageUnlocked,
                        UnlockCondition = stageUnlocked
                            ? $"Evolución Etapa {roman} alcanzada"
                            : $"Evoluciona a {unit.name} a Etapa {roman}",
                        PortraitResourceKey = $"Evolutions/{unit.unit_id}_evo{stage}",
                        IsStripSprite = true
                    });
                }
            }

            return list;
        }

        public static CapyAvatarEntry FindById(IReadOnlyList<CapyAvatarEntry> entries, string avatarId)
        {
            if (entries == null || entries.Count == 0) return null;
            if (!string.IsNullOrWhiteSpace(avatarId))
            {
                for (int i = 0; i < entries.Count; i++)
                    if (string.Equals(entries[i].AvatarId, avatarId, StringComparison.Ordinal))
                        return entries[i];
            }
            return entries[0];
        }
    }
}
