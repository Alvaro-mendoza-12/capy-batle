using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    public readonly struct AlbumSetSpec
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string[] UnitIds;
        public readonly int RewardGems;
        public readonly int RewardFruits;
        public readonly int RewardEssences;
        public readonly bool RewardChest;

        public AlbumSetSpec(string id, string title, string[] unitIds, int gems, int fruits, int essences, bool chest = false)
        {
            Id = id;
            Title = title;
            UnitIds = unitIds;
            RewardGems = gems;
            RewardFruits = fruits;
            RewardEssences = essences;
            RewardChest = chest;
        }
    }

    public readonly struct MissionSpec
    {
        public readonly int BitIndex;
        public readonly string Title;
        public readonly string Detail;
        public readonly int Target;
        public readonly int RewardGold;
        public readonly int RewardGems;
        public readonly int RewardFruits;
        public readonly int RewardEssences;
        public readonly int RewardTickets;
        public readonly bool RewardChest;

        public MissionSpec(int bitIndex, string title, string detail, int target,
            int gold, int gems = 0, int fruits = 0, int essences = 0, int tickets = 0, bool chest = false)
        {
            BitIndex = bitIndex;
            Title = title;
            Detail = detail;
            Target = target;
            RewardGold = gold;
            RewardGems = gems;
            RewardFruits = fruits;
            RewardEssences = essences;
            RewardTickets = tickets;
            RewardChest = chest;
        }
    }

    public readonly struct AchievementSpec
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Requirement;
        public readonly int Target;
        public readonly int RewardGems;
        public readonly int RewardEssences;
        public readonly int RewardFruits;

        public AchievementSpec(string id, string title, string requirement, int target, int gems, int essences = 0, int fruits = 0)
        {
            Id = id;
            Title = title;
            Requirement = requirement;
            Target = target;
            RewardGems = gems;
            RewardEssences = essences;
            RewardFruits = fruits;
        }
    }

    public readonly struct SeasonalEventSpec
    {
        public readonly string Title;
        public readonly string Subtitle;
        public readonly string BonusDetail;
        public readonly Color Accent;
        public readonly string BackdropArt;

        public SeasonalEventSpec(string title, string subtitle, string bonusDetail, Color accent, string backdropArt)
        {
            Title = title;
            Subtitle = subtitle;
            BonusDetail = bonusDetail;
            Accent = accent;
            BackdropArt = backdropArt;
        }
    }

    /// <summary>
    /// Connected Retention & Progression Catalog:
    /// - 5 Collectible Hero Album Sets
    /// - 3 Real UTC Daily Missions
    /// - 3 Real UTC Weekly Missions
    /// - 8 Permanent Milestone Achievements
    /// - Real UTC-week rotating Seasonal Special Event
    /// </summary>
    public static class MissionsAndAlbumCatalog
    {
        public static readonly AlbumSetSpec[] AlbumSets =
        {
            new AlbumSetSpec("set_sanctuary_core", "Guardianes del Manantial",
                new[] { "capi_archer", "capi_pyro", "capi_frost", "capi_wind_totem" }, 35, 10, 0),
            new AlbumSetSpec("set_thermal_flame", "Fuego y Brasa",
                new[] { "capi_pyro", "fenec", "iguana", "erizo" }, 30, 0, 1),
            new AlbumSetSpec("set_clear_waters", "Corrientes y Escarcha",
                new[] { "capi_frost", "nutria_marina", "liebre_artica", "buho_nival" }, 35, 0, 1),
            new AlbumSetSpec("set_storm_stone", "Tormenta y Roca",
                new[] { "capi_lightning", "capi_seismic_golem", "armadillo", "tejon" }, 40, 0, 2),
            new AlbumSetSpec("set_legends", "Leyendas del Junco",
                new[] { "capi_solar_valkyrie", "ajolote", "lince", "panda_gigante" }, 60, 0, 3, chest: true)
        };

        public static readonly MissionSpec[] DailyMissions =
        {
            new MissionSpec(0, "Maestro de Fusiones", "Realiza 6 fusiones en combate hoy", 6, gold: 150, fruits: 8),
            new MissionSpec(1, "Cazador del Manantial", "Derrota 25 invasores hoy", 25, gold: 180, gems: 10),
            new MissionSpec(2, "Guardia Activa", "Completa 2 batallas o minijuegos hoy", 2, gold: 200, tickets: 1)
        };

        public static readonly MissionSpec[] WeeklyMissions =
        {
            new MissionSpec(0, "Victorias de la Semana", "Gana 4 batallas esta semana", 4, gold: 450, gems: 20),
            new MissionSpec(1, "Forja del Santuario", "Mejora o evoluciona 3 veces esta semana", 3, gold: 350, essences: 2),
            new MissionSpec(2, "Explorador del Huerto", "Juega 3 minijuegos distintos esta semana", 3, gold: 400, gems: 15, chest: true)
        };

        public static readonly AchievementSpec[] Achievements =
        {
            new AchievementSpec("ach_first_win", "Primer Guardián", "Supera la etapa 1-01 de campaña", 1, gems: 15),
            new AchievementSpec("ach_merge_master", "Fusión Suprema", "Alcanza una fusión de rango 4+", 4, gems: 20),
            new AchievementSpec("ach_boss_slayer", "Azote de Jefes", "Derrota a 3 jefes en cualquier modo", 3, gems: 25, essences: 1),
            new AchievementSpec("ach_collector_8", "Santuario Poblado", "Desbloquea 8 defensores distintos", 8, gems: 25),
            new AchievementSpec("ach_stars_12", "Estrellas del Junco", "Consigue 12 estrellas en campaña", 12, gems: 30, essences: 1),
            new AchievementSpec("ach_minigame_fan", "Alma del Huerto", "Logra 3 victorias en minijuegos", 3, gems: 20, fruits: 10),
            new AchievementSpec("ach_stylist", "Estilista del Refugio", "Adquiere 2 cosméticos en la Boutique", 2, gems: 20),
            new AchievementSpec("ach_horde_8", "Muro Inquebrantable", "Alcanza la oleada 8 en modo Horda", 8, gems: 30, essences: 1)
        };

        public static SeasonalEventSpec ActiveSpecialEvent(int utcDay)
        {
            int weekIndex = Mathf.Abs(JourneyRules.Week(utcDay)) % 3;
            return weekIndex switch
            {
                0 => new SeasonalEventSpec(
                    "Festival del Manantial Solar",
                    "Evento semanal activo · +20% oro en batallas",
                    "Completa misiones y fusiones para acumular gemas y cosméticos.",
                    new Color32(255, 206, 76, 255), "Lodge/Jungle"),
                1 => new SeasonalEventSpec(
                    "Noche de Linternas del Junco",
                    "Evento semanal activo · Frutas y Boutique destacadas",
                    "Juega 3 minijuegos del Huerto para reclamar un Cofre semanal.",
                    new Color32(236, 110, 76, 255), "Refuge"),
                _ => new SeasonalEventSpec(
                    "Marea de Escarcha Estelar",
                    "Evento semanal activo · Combos elementales",
                    "Combina Hielo + Rayo o Fuego para acelerar victorias contra jefes.",
                    new Color32(82, 224, 255, 255), "Lodge/Winter")
            };
        }

        public static void RollCounters(PlayerSavePayload profile, int utcDay)
        {
            if (profile == null) return;
            profile.commercial ??= new CommercialProgress();
            var c = profile.commercial;
            if (c.dailyMissionDay != utcDay)
            {
                c.dailyMissionDay = utcDay;
                c.dailyMerges = 0;
                c.dailyKills = 0;
                c.dailyGames = 0;
                c.dailyMissionsClaimedMask = 0;
            }
            int week = JourneyRules.Week(utcDay);
            if (c.weeklyMissionCycle != week)
            {
                c.weeklyMissionCycle = week;
                c.weeklyWins = 0;
                c.weeklyUpgrades = 0;
                c.weeklyMinigamesMask = 0;
                c.weeklyMissionsClaimedMask = 0;
            }
        }

        public static int DailyProgress(PlayerSavePayload profile, int index)
        {
            var c = profile?.commercial;
            if (c == null) return 0;
            return index switch
            {
                0 => c.dailyMerges,
                1 => c.dailyKills,
                2 => c.dailyGames,
                _ => 0
            };
        }

        public static int WeeklyProgress(PlayerSavePayload profile, int index)
        {
            var c = profile?.commercial;
            if (c == null) return 0;
            return index switch
            {
                0 => c.weeklyWins,
                1 => c.weeklyUpgrades,
                2 => CountBits(c.weeklyMinigamesMask),
                _ => 0
            };
        }

        public static int AchievementProgress(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, string id)
        {
            if (profile == null) return 0;
            var c = profile.commercial ?? new CommercialProgress();
            return id switch
            {
                "ach_first_win" => profile.chapter > 1 ? 1 : 0,
                "ach_merge_master" => profile.bestMergeRank,
                "ach_boss_slayer" => Mathf.Max(c.totalBossKills, profile.bossRushClears),
                "ach_collector_8" => CountOwnedUnits(profile, catalog),
                "ach_stars_12" => JourneyRules.Stars(profile.journey),
                "ach_minigame_fan" => c.totalMinigameWins,
                "ach_stylist" => CosmeticCatalog.OwnedCount(profile),
                "ach_horde_8" => profile.hordeRecord,
                _ => 0
            };
        }

        public static int AlbumSetProgress(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, AlbumSetSpec set)
        {
            if (profile == null || catalog == null) return 0;
            int owned = 0;
            for (int i = 0; i < set.UnitIds.Length; i++)
            {
                string uid = set.UnitIds[i];
                for (int j = 0; j < catalog.Count; j++)
                {
                    if (catalog[j].unit_id == uid && JourneyRules.Owns(profile, catalog[j]))
                    {
                        owned++;
                        break;
                    }
                }
            }
            return owned;
        }

        public static bool TryClaimAlbumSet(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, string setId)
        {
            if (profile == null) return false;
            profile.commercial ??= new CommercialProgress();
            profile.commercial.claimedAlbumSets ??= new List<string>();
            if (profile.commercial.claimedAlbumSets.Contains(setId)) return false;

            for (int i = 0; i < AlbumSets.Length; i++)
            {
                var set = AlbumSets[i];
                if (set.Id != setId) continue;
                if (AlbumSetProgress(profile, catalog, set) < set.UnitIds.Length) return false;
                profile.commercial.claimedAlbumSets.Add(setId);
                profile.gems += set.RewardGems;
                profile.journey.food += set.RewardFruits;
                profile.evolutionEssence += set.RewardEssences;
                if (set.RewardChest) profile.localContent.pantryChests++;
                LocalContentRules.Record(profile.localContent, $"Álbum «{set.Title}» · +{set.RewardGems} gemas");
                return true;
            }
            return false;
        }

        public static bool TryClaimDailyMission(PlayerSavePayload profile, int utcDay, int index)
        {
            if (profile == null || index < 0 || index >= DailyMissions.Length) return false;
            RollCounters(profile, utcDay);
            var c = profile.commercial;
            var spec = DailyMissions[index];
            int bit = 1 << spec.BitIndex;
            if ((c.dailyMissionsClaimedMask & bit) != 0) return false;
            if (DailyProgress(profile, index) < spec.Target) return false;
            c.dailyMissionsClaimedMask |= bit;
            ApplyMissionReward(profile, spec, "Misión diaria");
            return true;
        }

        public static bool TryClaimWeeklyMission(PlayerSavePayload profile, int utcDay, int index)
        {
            if (profile == null || index < 0 || index >= WeeklyMissions.Length) return false;
            RollCounters(profile, utcDay);
            var c = profile.commercial;
            var spec = WeeklyMissions[index];
            int bit = 1 << spec.BitIndex;
            if ((c.weeklyMissionsClaimedMask & bit) != 0) return false;
            if (WeeklyProgress(profile, index) < spec.Target) return false;
            c.weeklyMissionsClaimedMask |= bit;
            ApplyMissionReward(profile, spec, "Misión semanal");
            return true;
        }

        public static bool TryClaimAchievement(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, string id)
        {
            if (profile == null) return false;
            profile.commercial ??= new CommercialProgress();
            profile.commercial.claimedAchievements ??= new List<string>();
            if (profile.commercial.claimedAchievements.Contains(id)) return false;
            for (int i = 0; i < Achievements.Length; i++)
            {
                var ach = Achievements[i];
                if (ach.Id != id) continue;
                if (AchievementProgress(profile, catalog, id) < ach.Target) return false;
                profile.commercial.claimedAchievements.Add(id);
                profile.gems += ach.RewardGems;
                profile.evolutionEssence += ach.RewardEssences;
                profile.journey.food += ach.RewardFruits;
                LocalContentRules.Record(profile.localContent, $"Logro «{ach.Title}» · +{ach.RewardGems} gemas");
                return true;
            }
            return false;
        }

        public static int TotalClaimableCount(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, int utcDay)
        {
            if (profile == null) return 0;
            RollCounters(profile, utcDay);
            var c = profile.commercial;
            int ready = 0;
            for (int i = 0; i < DailyMissions.Length; i++)
                if ((c.dailyMissionsClaimedMask & (1 << i)) == 0 && DailyProgress(profile, i) >= DailyMissions[i].Target) ready++;
            for (int i = 0; i < WeeklyMissions.Length; i++)
                if ((c.weeklyMissionsClaimedMask & (1 << i)) == 0 && WeeklyProgress(profile, i) >= WeeklyMissions[i].Target) ready++;
            for (int i = 0; i < Achievements.Length; i++)
                if (!c.claimedAchievements.Contains(Achievements[i].Id) && AchievementProgress(profile, catalog, Achievements[i].Id) >= Achievements[i].Target) ready++;
            return ready;
        }

        private static void ApplyMissionReward(PlayerSavePayload profile, MissionSpec spec, string tag)
        {
            profile.gold += spec.RewardGold;
            profile.gems += spec.RewardGems;
            profile.journey.food += spec.RewardFruits;
            profile.evolutionEssence += spec.RewardEssences;
            profile.journey.tickets += spec.RewardTickets;
            if (spec.RewardChest) profile.localContent.pantryChests++;
            LocalContentRules.Record(profile.localContent, $"{tag}: {spec.Title}");
        }

        private static int CountOwnedUnits(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog)
        {
            if (catalog == null) return 1;
            int n = 0;
            for (int i = 0; i < catalog.Count; i++)
                if (JourneyRules.Owns(profile, catalog[i])) n++;
            return n;
        }

        private static int CountBits(int mask)
        {
            int n = 0;
            while (mask != 0) { n += mask & 1; mask >>= 1; }
            return n;
        }
    }
}
