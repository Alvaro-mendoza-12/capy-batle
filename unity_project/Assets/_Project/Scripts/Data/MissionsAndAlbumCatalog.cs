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

    public enum RoadmapHorizon
    {
        ShortTerm = 0,
        MidTerm = 1,
        LongTerm = 2
    }

    public readonly struct RoadmapGoalSpec
    {
        public readonly int BitIndex;
        public readonly string Id;
        public readonly RoadmapHorizon Horizon;
        public readonly string Title;
        public readonly string HowToAchieve;
        public readonly string UnlockBenefit;
        public readonly int Target;
        public readonly int RewardGold;
        public readonly int RewardGems;
        public readonly int RewardFruits;
        public readonly int RewardEssences;
        public readonly string RewardShardUnitId;
        public readonly int RewardShards;

        public RoadmapGoalSpec(int bitIndex, string id, RoadmapHorizon horizon, string title,
            string howToAchieve, string unlockBenefit, int target,
            int gold = 0, int gems = 0, int fruits = 0, int essences = 0, string shardUnitId = "", int shards = 0)
        {
            BitIndex = bitIndex;
            Id = id;
            Horizon = horizon;
            Title = title;
            HowToAchieve = howToAchieve;
            UnlockBenefit = unlockBenefit;
            Target = target;
            RewardGold = gold;
            RewardGems = gems;
            RewardFruits = fruits;
            RewardEssences = essences;
            RewardShardUnitId = shardUnitId;
            RewardShards = shards;
        }
    }

    public readonly struct MarketSupplyBundleSpec
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string ValueTag;
        public readonly string ContentsSummary;
        public readonly bool UsesGems;
        public readonly int Price;
        public readonly int DailyLimit;
        public readonly int GrantGold;
        public readonly int GrantFruits;
        public readonly int GrantTickets;
        public readonly int GrantEssences;
        public readonly int GrantShards;
        public readonly string IconKey;

        public MarketSupplyBundleSpec(string id, string title, string valueTag, string contentsSummary,
            bool usesGems, int price, int dailyLimit, int grantGold, int grantFruits,
            int grantTickets, int grantEssences, int grantShards, string iconKey)
        {
            Id = id;
            Title = title;
            ValueTag = valueTag;
            ContentsSummary = contentsSummary;
            UsesGems = usesGems;
            Price = price;
            DailyLimit = dailyLimit;
            GrantGold = grantGold;
            GrantFruits = grantFruits;
            GrantTickets = grantTickets;
            GrantEssences = grantEssences;
            GrantShards = grantShards;
            IconKey = iconKey;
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
    /// Connected Retention, Progression Roadmap & Anti-Exploit Economy Catalog:
    /// - 5 Collectible Hero Album Sets
    /// - 3 Real UTC Daily Missions (with monotonic Time-Travel clock guard)
    /// - 3 Real UTC Weekly Missions
    /// - 8 Permanent Milestone Achievements
    /// - 9 Short/Mid/Long-Term Progression Roadmap Goals
    /// - 3 Transparent Commercial Supply Bundles with daily anti-abuse caps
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
            new AchievementSpec("ach_horde_8", "Muro Inquebrantable", "Alcanza la oleada 8 en modo Horda", 8, gems: 30, essences: 1),
            new AchievementSpec("ach_apple_harvester", "Maestro Agrícola", "Reúne o acumula 50 manzanas/frutas para tus mascotas", 50, gems: 25, essences: 1),
            new AchievementSpec("ach_synergy_boss", "Estratega Elemental", "Derrota a un Jefe con 3+ elementos activos (Armonía)", 1, gems: 25, fruits: 8)
        };

        public static readonly RoadmapGoalSpec[] RoadmapGoals =
        {
            // Corto Plazo
            new RoadmapGoalSpec(0, "rm_short_fruits", RoadmapHorizon.ShortTerm,
                "Cosecha de Manzanas", "Reúne 15 frutas en Cosecha, Huerto o Campaña",
                "Alimenta mascotas y sube de nivel Nv. 2→3+", 15,
                gold: 180, shardUnitId: "capi_archer", shards: 3),
            new RoadmapGoalSpec(1, "rm_short_upgrade", RoadmapHorizon.ShortTerm,
                "Primer Ascenso de Nivel", "Mejora cualquier capibara a Nivel 2 o superior en Equipo",
                "+8% daño, +1,5% cadencia y +6 vida en combate", 2,
                gems: 15, fruits: 6),
            new RoadmapGoalSpec(2, "rm_short_cosmetic", RoadmapHorizon.ShortTerm,
                "Identidad del Refugio", "Desbloquea 1 accesorio o aspecto en la Boutique",
                "Personaliza tu guardián y medallón de perfil", 1,
                gold: 220, fruits: 5),

            // Medio Plazo
            new RoadmapGoalSpec(3, "rm_mid_evolve2", RoadmapHorizon.MidTerm,
                "Despertar Etapa II", "Evoluciona 1 capibara a Etapa II (Nv. 3 + Frutas + Esencias)",
                "Desbloquea Pasiva II (+10% daño a Élites/Jefes)", 1,
                gems: 25, essences: 2),
            new RoadmapGoalSpec(4, "rm_mid_queen", RoadmapHorizon.MidTerm,
                "Vencedor de la Reina", "Supera la etapa 1-04 (Jefe Multifase Reina del Fango)",
                "Abre la mitad superior del Capítulo 1 y Bardo del Viento", 5,
                gold: 350, fruits: 10),
            new RoadmapGoalSpec(5, "rm_mid_lineup6", RoadmapHorizon.MidTerm,
                "Formación Sinérgica", "Desbloquea 6 capibaras distintos para tu escuadrón",
                "Activa Armonía del Junco (+12% daño y +10% cadencia)", 6,
                gems: 30, shardUnitId: "capi_frost", shards: 4),

            // Largo Plazo
            new RoadmapGoalSpec(6, "rm_long_colossus", RoadmapHorizon.LongTerm,
                "Conquistador del Coloso", "Completa las 10 etapas del Capítulo 1 (hasta 2-02)",
                "Domina al Coloso Obsidiana Glacial y Valle Nevado", 11,
                gems: 60, essences: 3),
            new RoadmapGoalSpec(7, "rm_long_master3", RoadmapHorizon.LongTerm,
                "Maestro Coronado (Etapa III / Nv. 6)", "Alcanza Nivel 6+ o Etapa III con un capibara",
                "Desbloquea Crítico Elemental cada 4.º golpe (+25%)", 6,
                gold: 600, fruits: 15, essences: 2),
            new RoadmapGoalSpec(8, "rm_long_collector", RoadmapHorizon.LongTerm,
                "Leyenda de Aguas de Junco", "Desbloquea 12 capibaras en tu colección",
                "Completa sets del Álbum y domina la Liga", 12,
                gems: 75, essences: 3, shardUnitId: "capi_lightning", shards: 5),

            // Endgame (Ciclo 10: Reliquias Forjadas, Evolución Etapa V y Campaña 40 Etapas)
            new RoadmapGoalSpec(9, "rm_end_relic5", RoadmapHorizon.LongTerm,
                "Forjador de Reliquias (Nv. 5)", "Forja cualquier Reliquia del Santuario hasta Nivel 5+",
                "Convierte frutas excedentes en Néctar Dorado y poder permanente", 5,
                gold: 1200, gems: 45, essences: 2),
            new RoadmapGoalSpec(10, "rm_end_evo5", RoadmapHorizon.LongTerm,
                "Guardián Ancestral (Etapa V)", "Despierta una Evolución Etapa V usando Néctar Dorado",
                "Activa Pasiva V (Destello Astral: +30% a escudos y +1 maná)", 4,
                gems: 90, essences: 4, shardUnitId: "capi_solar_valkyrie", shards: 6),
            new RoadmapGoalSpec(11, "rm_end_eclipse", RoadmapHorizon.LongTerm,
                "Soberano del Eclipse (40 Etapas)", "Supera los 5 Capítulos completos hasta 5-08",
                "Conquista el Cráter de Basalto y la Ciudadela del Eclipse", 41,
                gold: 2500, gems: 120, essences: 6)
        };

        public static readonly MarketSupplyBundleSpec[] MarketSupplyBundles =
        {
            new MarketSupplyBundleSpec(
                "supply_orchard_basket",
                "Cesta Agrícola del Huerto",
                "SUMINISTRO DE ORO",
                "+8 Manzanas/Frutas + 1 Semilla de Tómbola\nIdeal para subir de nivel Nv. 2+ y entrenar mascotas.",
                usesGems: false, price: 320, dailyLimit: 2,
                grantGold: 0, grantFruits: 8, grantTickets: 1, grantEssences: 0, grantShards: 0,
                iconKey: "UI/IconHeart"),
            new MarketSupplyBundleSpec(
                "supply_guardian_shards",
                "Cofre de Fragmentos del Escuadrón",
                "+25% VALOR · SIN AZAR",
                "+6 Fragmentos para tu héroe seleccionado + 250 Oro + 4 Frutas\nProgreso directo garantizado sin cajas sorpresa.",
                usesGems: true, price: 45, dailyLimit: 3,
                grantGold: 250, grantFruits: 4, grantTickets: 0, grantEssences: 0, grantShards: 6,
                iconKey: "UI/IconCards"),
            new MarketSupplyBundleSpec(
                "supply_master_evolution",
                "Kit de Evolución del Maestro",
                "+35% VALOR · RECOMENDADO",
                "+3 Esencias + 12 Frutas Especiales + 8 Fragmentos + 600 Oro\nTodo lo necesario para acelerar tu próxima Evolución.",
                usesGems: true, price: 95, dailyLimit: 2,
                grantGold: 600, grantFruits: 12, grantTickets: 0, grantEssences: 3, grantShards: 8,
                iconKey: "UI/IconStar")
        };

        public static SeasonalEventSpec ActiveSpecialEvent(int utcDay)
        {
            int weekIndex = Mathf.Abs(JourneyRules.Week(utcDay)) % 5;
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
                2 => new SeasonalEventSpec(
                    "Marea de Escarcha Estelar",
                    "Evento semanal activo · Combos elementales",
                    "Combina Hielo + Rayo o Fuego para acelerar victorias contra jefes.",
                    new Color32(82, 224, 255, 255), "Lodge/Winter"),
                3 => new SeasonalEventSpec(
                    "Forja del Volcán de Basalto",
                    "Evento semanal activo · −20% oro al forjar Néctar y Reliquias",
                    "Transforma tus manzanas en Néctar Dorado y mejora Reliquias a menor costo.",
                    new Color32(255, 128, 72, 255), "Lodge/Desert"),
                _ => new SeasonalEventSpec(
                    "Eclipse del Santuario Astral",
                    "Evento semanal activo · +1 Néctar Dorado en Asalto de Jefes",
                    "Desafía a los jefes de 3 fases y prepara tu primera Evolución Etapa V.",
                    new Color32(196, 130, 255, 255), "Lodge/FrostArena")
            };
        }

        /// <summary>
        /// Monotonic UTC day/week rollover with anti-time-travel watermark (highWaterUtcDay) and
        /// clock-rollback / suspicious jump telemetry counter (clockAnomalyCount).
        /// Setting the device clock backward can never reset daily/weekly missions or daily caps.
        /// </summary>
        public static void RollCounters(PlayerSavePayload profile, int utcDay)
        {
            if (profile == null) return;
            profile.commercial ??= new CommercialProgress();
            var c = profile.commercial;
            if (c.highWaterUtcDay > 0 && utcDay < c.highWaterUtcDay)
                c.clockAnomalyCount++;
            int effectiveDay = Mathf.Max(utcDay, c.highWaterUtcDay);
            if (utcDay > c.highWaterUtcDay) c.highWaterUtcDay = utcDay;

            if (c.dailyMissionDay == 0 || effectiveDay > c.dailyMissionDay)
            {
                c.dailyMissionDay = effectiveDay;
                c.dailyMerges = 0;
                c.dailyKills = 0;
                c.dailyGames = 0;
                c.dailyMissionsClaimedMask = 0;
            }
            int week = JourneyRules.Week(effectiveDay);
            if (c.weeklyMissionCycle == 0 || week > c.weeklyMissionCycle)
            {
                c.weeklyMissionCycle = week;
                c.weeklyWins = 0;
                c.weeklyUpgrades = 0;
                c.weeklyMinigamesMask = 0;
                c.weeklyMissionsClaimedMask = 0;
            }
            if (c.repeatableRewardDay == 0 || effectiveDay > c.repeatableRewardDay)
            {
                c.repeatableRewardDay = effectiveDay;
                c.dailyOrchardRewardRuns = 0;
                c.dailyStealthRewardRuns = 0;
                c.dailyVikingRewardRuns = 0;
                c.dailyFireflyRewardRuns = 0;
                c.dailyCampaignReplayRuns = 0;
                c.dailyBossRushRewardRuns = 0;
                c.dailyTimeTrialRewardRuns = 0;
                c.dailyLaneSiegeRewardRuns = 0;
                c.dailyArenaDuelRewardRuns = 0;
            }
            if (c.marketSupplyDay == 0 || effectiveDay > c.marketSupplyDay)
            {
                c.marketSupplyDay = effectiveDay;
                c.dailyOrchardBasketBuys = 0;
                c.dailyShardChestBuys = 0;
                c.dailyEvoKitBuys = 0;
            }
        }

        /// <summary>
        /// Anti-exploit repeatable reward guard: returns true if the player still has a full-reward run
        /// available today (UTC) for the given activity, and increments its daily counter.
        /// </summary>
        public static bool TryConsumeDailyRepeatableAllowance(PlayerSavePayload profile, int utcDay, string activityKey, int maxFullRuns)
        {
            if (profile == null) return false;
            RollCounters(profile, utcDay);
            var c = profile.commercial;
            switch (activityKey)
            {
                case "orchard":
                    c.dailyOrchardRewardRuns++;
                    return c.dailyOrchardRewardRuns <= maxFullRuns;
                case "stealth":
                    c.dailyStealthRewardRuns++;
                    return c.dailyStealthRewardRuns <= maxFullRuns;
                case "viking":
                    c.dailyVikingRewardRuns++;
                    return c.dailyVikingRewardRuns <= maxFullRuns;
                case "firefly":
                    c.dailyFireflyRewardRuns++;
                    return c.dailyFireflyRewardRuns <= maxFullRuns;
                case "campaign_replay":
                    c.dailyCampaignReplayRuns++;
                    return c.dailyCampaignReplayRuns <= maxFullRuns;
                case "boss_rush":
                    c.dailyBossRushRewardRuns++;
                    return c.dailyBossRushRewardRuns <= maxFullRuns;
                case "time_trial":
                    c.dailyTimeTrialRewardRuns++;
                    return c.dailyTimeTrialRewardRuns <= maxFullRuns;
                case "lane_siege":
                    c.dailyLaneSiegeRewardRuns++;
                    return c.dailyLaneSiegeRewardRuns <= maxFullRuns;
                case "arena_duel":
                    c.dailyArenaDuelRewardRuns++;
                    return c.dailyArenaDuelRewardRuns <= maxFullRuns;
                default:
                    return true;
            }
        }

        public static int RemainingMarketSupplyStock(PlayerSavePayload profile, int utcDay, string bundleId)
        {
            if (profile == null) return 0;
            RollCounters(profile, utcDay);
            var c = profile.commercial;
            for (int i = 0; i < MarketSupplyBundles.Length; i++)
            {
                var b = MarketSupplyBundles[i];
                if (b.Id != bundleId) continue;
                int bought = bundleId switch
                {
                    "supply_orchard_basket" => c.dailyOrchardBasketBuys,
                    "supply_guardian_shards" => c.dailyShardChestBuys,
                    "supply_master_evolution" => c.dailyEvoKitBuys,
                    _ => 0
                };
                return Mathf.Max(0, b.DailyLimit - bought);
            }
            return 0;
        }

        public static bool TryPurchaseMarketSupplyBundle(PlayerSavePayload profile, int utcDay, string bundleId, string targetUnitId)
        {
            if (profile == null) return false;
            RollCounters(profile, utcDay);
            if (RemainingMarketSupplyStock(profile, utcDay, bundleId) <= 0) return false;

            for (int i = 0; i < MarketSupplyBundles.Length; i++)
            {
                var b = MarketSupplyBundles[i];
                if (b.Id != bundleId) continue;
                if (b.UsesGems)
                {
                    if (profile.gems < b.Price) return false;
                    profile.gems -= b.Price;
                }
                else
                {
                    if (profile.gold < b.Price) return false;
                    profile.gold -= b.Price;
                }

                var c = profile.commercial;
                switch (bundleId)
                {
                    case "supply_orchard_basket": c.dailyOrchardBasketBuys++; break;
                    case "supply_guardian_shards": c.dailyShardChestBuys++; break;
                    case "supply_master_evolution": c.dailyEvoKitBuys++; break;
                }

                profile.gold += b.GrantGold;
                profile.journey.food += b.GrantFruits;
                profile.journey.tickets += b.GrantTickets;
                profile.evolutionEssence += b.GrantEssences;
                string shardUnit = string.IsNullOrEmpty(targetUnitId) ? "capi_archer" : targetUnitId;
                if (b.GrantShards > 0)
                    PlayerProgression.AddFragments(profile, shardUnit, b.GrantShards);

                LocalContentRules.Record(profile.localContent, $"Suministro «{b.Title}» adquirido");
                return true;
            }
            return false;
        }

        public static int RoadmapProgress(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, string goalId)
        {
            if (profile == null) return 0;
            int maxLv = 1;
            int maxEvo = 0;
            if (profile.units != null)
            {
                for (int i = 0; i < profile.units.Count; i++)
                {
                    var u = profile.units[i];
                    if (u == null) continue;
                    if (u.level > maxLv) maxLv = u.level;
                    if (u.evolutionStage > maxEvo) maxEvo = u.evolutionStage;
                }
            }
            int maxRelicLv = 1;
            if (profile.commercial?.relicLevels != null)
                for (int r = 0; r < profile.commercial.relicLevels.Length; r++)
                    maxRelicLv = Mathf.Max(maxRelicLv, 1 + profile.commercial.relicLevels[r]);
            return goalId switch
            {
                "rm_short_fruits" => profile.journey?.food ?? 0,
                "rm_short_upgrade" => maxLv,
                "rm_short_cosmetic" => CosmeticCatalog.OwnedCount(profile) + (profile.localContent?.ownsMoonArcher == true ? 1 : 0),
                "rm_mid_evolve2" => maxEvo,
                "rm_mid_queen" => profile.chapter,
                "rm_mid_lineup6" => CountOwnedUnits(profile, catalog),
                "rm_long_colossus" => profile.chapter,
                "rm_long_master3" => Mathf.Max(maxLv, maxEvo >= 2 ? 6 : 1),
                "rm_long_collector" => CountOwnedUnits(profile, catalog),
                "rm_end_relic5" => maxRelicLv,
                "rm_end_evo5" => maxEvo,
                "rm_end_eclipse" => profile.chapter,
                _ => 0
            };
        }

        public static bool IsRoadmapGoalClaimed(PlayerSavePayload profile, int bitIndex) =>
            profile?.commercial != null && (profile.commercial.roadmapClaimedMask & (1 << bitIndex)) != 0;

        public static bool TryClaimRoadmapGoal(PlayerSavePayload profile, IList<UnitCatalogEntry> catalog, int index)
        {
            if (profile == null || index < 0 || index >= RoadmapGoals.Length) return false;
            profile.commercial ??= new CommercialProgress();
            var goal = RoadmapGoals[index];
            if (IsRoadmapGoalClaimed(profile, goal.BitIndex)) return false;
            if (RoadmapProgress(profile, catalog, goal.Id) < goal.Target) return false;

            profile.commercial.roadmapClaimedMask |= 1 << goal.BitIndex;
            profile.gold += goal.RewardGold;
            profile.gems += goal.RewardGems;
            profile.journey.food += goal.RewardFruits;
            profile.evolutionEssence += goal.RewardEssences;
            if (goal.RewardShards > 0 && !string.IsNullOrEmpty(goal.RewardShardUnitId))
                PlayerProgression.AddFragments(profile, goal.RewardShardUnitId, goal.RewardShards);
            LocalContentRules.Record(profile.localContent, $"Meta alcanzada: {goal.Title}");
            return true;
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
                "ach_apple_harvester" => Mathf.Max(c.totalFruitsCollected, profile.journey?.food ?? 0),
                "ach_synergy_boss" => c.tacticalSynergyBossKills,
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
            for (int i = 0; i < RoadmapGoals.Length; i++)
                if (!IsRoadmapGoalClaimed(profile, RoadmapGoals[i].BitIndex) && RoadmapProgress(profile, catalog, RoadmapGoals[i].Id) >= RoadmapGoals[i].Target) ready++;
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
