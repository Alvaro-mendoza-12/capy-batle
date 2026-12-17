using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public sealed class JourneyProgress
    {
        public string displayName = "";
        public int experience;
        public int cupWins, cupGames, cupRecord, cupRewardDay, cupRewards;
        public int food = 12;
        public int tickets = 2;
        public int homeScene = -1;
        public bool openCabin;
        public int inheritedChapter;
        public int puzzleWins;
        public int orchardPlays;
        public int weeklyCycle;
        public int weeklyPoints;
        public bool weeklyClaimed;
        public List<string> adopted = new List<string>();
        public List<StageScore> scores = new List<StageScore>();
        public int expeditionCycle, expeditionMask;
        public bool expeditionPaid;
        public int fennecWins;
    }

    [Serializable]
    public sealed class StageScore
    {
        public int number;
        public int waves;
        public int stars;
        public int bestSeconds;
    }

    [Serializable]
    internal sealed class VisitorCard
    {
        public int version = 1;
        public string name;
        public string pet;
        public int level;
        public int stage;
        public int stars;
        public int trophies;
        public int setting;
    }

    internal static class JourneyRules
    {
        internal const int StagesPerRegion = 8;
        internal const int AdoptionFragments = 5;
        internal const int WeeklyTarget = 5;
        internal const int AttributeLimit = 16;

        internal static int GuardianLevel(int experience) => 1 + Mathf.FloorToInt(Mathf.Sqrt(Mathf.Max(0, experience) / 40f));
        internal static int Region(int number) => (Mathf.Max(1, number) - 1) / StagesPerRegion + 1;
        internal static int LocalStage(int number) => (Mathf.Max(1, number) - 1) % StagesPerRegion + 1;
        internal static string StageName(int number) => $"{Region(number)}-{LocalStage(number):00}";
        internal static int CampaignExtraEnemies(int number) => Mathf.Clamp((Mathf.Max(1, number) - 2) / 2, 0, 14);
        internal static float CampaignWavePressure(int number, int wave, bool boss)
        {
            int stage = Mathf.Max(1, number);
            if (stage <= 1) return 1f;
            float progressPressure = Mathf.Min(0.68f, (stage - 1) * (boss ? .022f : .014f));
            float lateWavePressure = Mathf.Min(.18f, Mathf.Max(0, wave - 2) * .020f);
            return 1f + progressPressure + lateWavePressure;
        }
        internal static int StageWaves(int number)
        {
            // Introduce one more wave at a time in the first region. Later regions
            // give a short introduction to the biome before building to its boss.
            int local = LocalStage(number);
            if (number <= StagesPerRegion) return 2 + local;
            if (number == 12) return 5; // First lesson on defending both towers.
            return local == StagesPerRegion ? 10 : 5 + local / 2;
        }

        internal static int StageTimeLimit(int number) => number switch
        {
            1 => 150,
            2 => 210,
            3 => 270,
            _ => 480
        };

        internal enum Bonus { Guard, Courier, Wind, Combo, Merge }
        internal static Bonus Objective(int stage)
        {
            if (UsesTwoTowers(stage)) return Bonus.Guard;
            return LocalStage(stage) switch
            {
                2 when stage > 2 => Bonus.Courier,
                3 or 7 => Bonus.Wind,
                4 => Bonus.Courier,
                5 => Bonus.Combo,
                6 => Bonus.Merge,
                _ => Bonus.Guard
            };
        }
        internal static int ObjectiveTarget(int stage) => Objective(stage) switch
        {
            Bonus.Guard => LocalStage(stage) == 8 ? 8 : 6,
            Bonus.Wind when LocalStage(stage) == 7 => 2,
            Bonus.Combo or Bonus.Merge => Mathf.Min(3, Region(stage)),
            _ => 1
        };
        internal static string ObjectiveTitle(int stage)
        {
            int count = ObjectiveTarget(stage);
            return Objective(stage) switch
            {
                Bonus.Guard => $"Conserva al menos {count} vidas",
                Bonus.Courier => "Atrapa el correo entre sellos",
                Bonus.Wind => count == 1 ? "Activa el molino" : $"Activa el molino {count} veces",
                Bonus.Combo => $"Combos elementales ×{count}",
                _ => $"Fusiones de rango 3+ ×{count}"
            };
        }

        internal const int FullReplays = 3;
        internal const int FullDefenses = 4;
        internal const int RegionBonus = 350;

        // Long survival runs still pay per wave, with no exponential payout after wave ten.
        internal static int WaveGold(int wave) =>
            Mathf.FloorToInt(14f * Mathf.Pow(1.11f, Mathf.Clamp(wave - 1, 0, 9))) + Mathf.Clamp(wave - 10, 0, 20);

        internal static int WavePurse(int waves)
        {
            int gold = 0;
            for (int i = 1; i <= waves; ++i) gold += WaveGold(i);
            return gold;
        }

        internal static long PracticeGold(long gold) => (long)Math.Ceiling(gold * .35);
        internal static bool Finale(int stage) => LocalStage(stage) == StagesPerRegion;
        internal static int VictoryFruit(bool first, bool full, bool finale) =>
            first ? (finale ? 22 : 4) : full ? 3 : 1;

        internal static long VictoryGold(long gold, int day, float mastery)
        {
            if (Mathf.Abs(Week(day)) % 5 == 0) gold = (long)Math.Ceiling(gold * 1.20);
            return mastery > 1f ? (long)Math.Ceiling(gold * mastery) : gold;
        }

        internal static long CampaignGold(int stage, bool first, bool full, bool storm, int day, float mastery)
        {
            long value = WavePurse(StageWaves(stage));
            if (first) value += FirstClearGold(stage) + (Finale(stage) ? RegionBonus : 0);
            else if (!full) value = PracticeGold(value);
            if (storm) value += Mathf.CeilToInt(value * .30f);
            return VictoryGold(value, day, mastery);
        }

        internal static int RemainingDefenses(PlayerSavePayload p, int today) =>
            Mathf.Max(0, FullDefenses - (today > p.defenseRewardDay ? 0 : Mathf.Max(0, p.defenseRewardRuns)));

        internal static bool TakeDefenseReward(PlayerSavePayload p, int today)
        {
            if (today <= 0 || RemainingDefenses(p, today) == 0) return false;
            if (today > p.defenseRewardDay) { p.defenseRewardDay = today; p.defenseRewardRuns = 0; }
            p.defenseRewardRuns++;
            return true;
        }

        internal static int FirstClearGold(int number) =>
            number <= 1 ? 180 : Mathf.Max(175, 100 + Mathf.Min(number - 1, 25) * 25) + (Finale(number) ? 90 : 0);

        internal static bool UsesTwoTowers(int number) => Region(number) > 1 && LocalStage(number) == 4;

        internal static string RegionName(int number) => ((Region(number) - 1) % 5) switch
        {
            1 => "Valle nevado",
            2 => "Selva del manantial",
            3 => "Cráter de Basalto",
            4 => "Ciudadela del Eclipse",
            _ => "Aguas de Junco"
        };
        internal static int Stars(JourneyProgress journey)
        {
            int count = 0;
            foreach (StageScore score in journey.scores) count += score.stars;
            return count;
        }

        internal static StageScore Score(JourneyProgress journey, int number) =>
            journey.scores.Find(score => score.number == number);

        internal static int RecordStage(JourneyProgress journey, int number, int cleared, int lives, int seconds, bool won)
        {
            var score = Score(journey, number);
            if (score == null)
            {
                score = new StageScore { number = number };
                journey.scores.Add(score);
            }
            bool legacyLength = score.waves > StageWaves(number);
            if (!legacyLength || won) score.waves = legacyLength ? cleared : Mathf.Max(score.waves, cleared);
            if (!won) return 0;
            int stars = lives >= 9 ? 3 : lives >= 5 ? 2 : 1;
            score.stars = Mathf.Max(score.stars, stars);
            if (legacyLength || score.bestSeconds == 0 || seconds < score.bestSeconds)
                score.bestSeconds = Mathf.Max(1, seconds);
            return stars;
        }

        internal static int StarterRosterStage(string id) => id switch
        {
            "capi_pyro" => 2,
            "capi_frost" => 3,
            "capi_wind_totem" => 4,
            "capi_alchemist" => 6,
            "capi_lightning" => 9,
            "capi_seismic_golem" => 13,
            "capi_solar_valkyrie" => 17,
            _ => 1
        };

        // A route milestone introduces the species. Its own challenge, shards or gems can then recruit it.
        internal static int DiscoveryStage(string id) => id switch
        {
            "nutria_marina" => 1, "fenec" => 2, "panda_rojo" => 3, "mapache" => 4,
            "colibri" => 5, "armadillo" => 6, "tejon" => 7, "coati" => 8,
            "tortuga" => 9, "liebre_artica" => 10, "iguana" => 11, "buho_nival" => 12,
            "bisonte" => 13, "erizo" => 14, "ajolote" => 15, "lince" => 16, "panda_gigante" => 17,
            _ => StarterRosterStage(id)
        };

        internal static bool CanDiscover(PlayerSavePayload profile, string id) =>
            Mathf.Max(1, profile.chapter) >= DiscoveryStage(id);

        internal static string DiscoveryPath(PlayerSavePayload profile, string id) =>
            !CanDiscover(profile, id) ? $"Llega al nivel {StageName(DiscoveryStage(id))}" : DiscoveryHint(id);

        internal static int HeroCeiling(int chapter) =>
            Mathf.Min(PlayerProgression.MaxLevel, 3 + 2 * (Mathf.Clamp(chapter, 1, 41) - 1) + Mathf.Clamp(chapter - 20, 0, 21));
        internal static int TrainingCeiling(int chapter) => Mathf.Clamp(1 + (chapter - 1) / 2, 1, AttributeLimit);
        internal static int TrainingBudget(int chapter) => 3 + Mathf.Min(Region(chapter), 5);

        internal static int TrainingLeft(PlayerSavePayload p, int today) =>
            Mathf.Max(0, TrainingBudget(p.chapter) - (today > p.trainingDay ? 0 : Mathf.Max(0, p.trainingSpent)));

        internal static string TrainingGate(PlayerSavePayload p, int level, int today)
        {
            if (level >= HeroCeiling(p.chapter)) return $"Supera {StageName(p.chapter)} para mejorar";
            return TrainingLeft(p, today) == 0 ? "Entrenamientos agotados por hoy" : "";
        }

        internal static bool TryTrainHero(PlayerSavePayload p, UnitCatalogEntry unit, int today)
        {
            if (today <= 0 || unit == null || !Owns(p, unit) ||
                TrainingGate(p, PlayerProgression.Level(p, unit.unit_id), today).Length != 0 ||
                !PlayerProgression.TryUpgrade(p, unit.unit_id, unit.rarity)) return false;
            SpendTraining(p, today);
            return true;
        }

        private static void SpendTraining(PlayerSavePayload p, int today)
        {
            if (today > p.trainingDay) { p.trainingDay = today; p.trainingSpent = 0; }
            p.trainingSpent++;
        }

        internal static bool TryTrainAttribute(PlayerSavePayload p, UnitCatalogEntry unit, int attribute, int today)
        {
            if (today <= 0 || TrainingLeft(p, today) == 0 || !TryFeed(p, unit, attribute)) return false;
            SpendTraining(p, today);
            return true;
        }

        internal static bool Owns(PlayerSavePayload profile, UnitCatalogEntry unit)
        {
            var journey = profile.journey;
            var record = PlayerProgression.Find(profile, unit.unit_id);
            bool rosterUnlocked = unit.unlock_chapter <= 0
                ? profile.chapter >= StarterRosterStage(unit.unit_id)
                : journey.inheritedChapter >= unit.unlock_chapter;
            if (rosterUnlocked ||
                journey.adopted.Contains(unit.unit_id) || record is { level: > 1 } || record is { evolutionStage: > 0 })
                return true;
            if (!CanDiscover(profile, unit.unit_id)) return false;
            if (record?.fragments >= AdoptionFragments) return true;

            return unit.unit_id switch
            {
                "nutria_marina" => journey.puzzleWins >= 1,
                "fenec" => profile.bestMergeRank >= 3,
                "liebre_artica" => profile.frostEventDay > 0,
                "panda_rojo" => profile.memoryRewardDay > 0,
                "armadillo" => profile.hordeRecord >= 6,
                "mapache" => journey.orchardPlays >= 3,
                "colibri" => Stars(journey) >= 12,
                "tejon" => profile.bossRushClears >= 1,
                "bisonte" => profile.arenaTrophies >= 90,
                "buho_nival" => profile.bestMergeRank >= 5,
                "coati" => journey.puzzleWins >= 5,
                "iguana" => profile.waveCardsRecord >= 6,
                "tortuga" => profile.chapter > 8,
                "ajolote" => Stars(journey) >= 35,
                "lince" => profile.hordeRecord >= 12,
                "panda_gigante" => profile.chapter > 16,
                "erizo" => journey.weeklyClaimed,
                _ => false
            };
        }

        internal static string DiscoveryHint(string id) => id switch
        {
            "nutria_marina" => "Completa una receta del huerto",
            "fenec" => "Fusiona hasta rango 3",
            "liebre_artica" => "Gana en Valle nevado",
            "panda_rojo" => "Resuelve Memoria en la cabaña",
            "armadillo" => "Supera 6 oleadas de Horda",
            "mapache" => "Juega 3 veces en la tómbola",
            "colibri" => "Consigue 12 estrellas de campaña",
            "tejon" => "Gana Asalto de jefes",
            "bisonte" => "Alcanza 90 trofeos de liga",
            "buho_nival" => "Fusiona hasta rango 5",
            "coati" => "Completa 5 recetas",
            "iguana" => "Supera 6 oleadas de cartas",
            "tortuga" => "Completa la región 1",
            "ajolote" => "Consigue 35 estrellas de campaña",
            "lince" => "Supera 12 oleadas de Horda",
            "panda_gigante" => "Completa la región 2",
            "erizo" => "Reclama un premio semanal",
            _ => StarterRosterStage(id) > 1 ? $"Llega al nivel {StageName(StarterRosterStage(id))}" : ""
        };

        internal static int AdoptionCost(UnitCatalogEntry unit) => unit.rarity switch
        {
            "Legendary" => 600,
            "Epic" => 400,
            "Rare" => 260,
            _ => 160
        };

        internal static bool TryAdopt(PlayerSavePayload profile, UnitCatalogEntry unit)
        {
            int cost = AdoptionCost(unit);
            if (!CanDiscover(profile, unit.unit_id) || Owns(profile, unit) || profile.gems < cost) return false;
            profile.gems -= cost;
            profile.journey.adopted.Add(unit.unit_id);
            return true;
        }

        internal static int FeedCost(int rank) => 3 + rank * 2;
        internal static int AttributeRank(UnitProgress unit, int attribute) => attribute switch
        {
            0 => unit?.attackTraining ?? 0,
            1 => unit?.guardTraining ?? 0,
            _ => unit?.heartTraining ?? 0
        };

        internal static bool TryFeed(PlayerSavePayload profile, UnitCatalogEntry unit, int attribute)
        {
            if (attribute < 0 || attribute > 2 || !Owns(profile, unit)) return false;
            var record = PlayerProgression.Find(profile, unit.unit_id);
            int rank = AttributeRank(record, attribute);
            if (rank >= TrainingCeiling(profile.chapter) || profile.journey.food < FeedCost(rank)) return false;
            if (record == null)
            {
                record = new UnitProgress { unitId = unit.unit_id };
                profile.units.Add(record);
            }
            profile.journey.food -= FeedCost(rank);
            if (attribute == 0) record.attackTraining++;
            else if (attribute == 1) record.guardTraining++;
            else record.heartTraining++;
            return true;
        }

        // Thursday epoch offset makes each seven-day cycle begin on a Monday in UTC.
        internal static int Week(int utcDay) => (utcDay + 3) / 7;
        internal static int DaysLeft(int utcDay) => 7 - (utcDay + 3) % 7;

        internal static void MarkExpeditionDay(JourneyProgress journey, int day)
        {
            int week = Week(day);
            if (week < journey.expeditionCycle) return;
            if (week > journey.expeditionCycle)
            {
                journey.expeditionCycle = week;
                journey.expeditionMask = 0;
                journey.expeditionPaid = false;
            }
            journey.expeditionMask |= 1 << ((day + 3) % 7);
        }

        internal static int ExpeditionDayCount(JourneyProgress journey, int day)
        {
            if (journey.expeditionCycle != Week(day)) return 0;
            int count = 0;
            for (int i = 0; i < 7; i++)
                if ((journey.expeditionMask & (1 << i)) != 0) count++;
            return count;
        }

        internal static void RollWeek(JourneyProgress journey, int utcDay)
        {
            int week = Week(utcDay);
            if (week <= journey.weeklyCycle) return;
            journey.weeklyCycle = week;
            journey.weeklyPoints = 0;
            journey.weeklyClaimed = false;
        }

        internal static string CleanName(string value)
        {
            var clean = new StringBuilder(22);
            foreach (char letter in (value ?? "").Trim())
            {
                if (clean.Length >= 22) break;
                if (char.IsLetterOrDigit(letter) || letter is ' ' or '_' or '-')
                    clean.Append(letter);
            }
            return clean.ToString().Trim();
        }

        internal static string Share(VisitorCard card) =>
            "JUNCO-" + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(card)));

        internal static bool TryVisit(string code, out VisitorCard card)
        {
            card = null;
            code = code?.Trim();
            if (code == null || !code.StartsWith("JUNCO-", StringComparison.Ordinal) || code.Length > 1024)
                return false;
            try
            {
                var visitor = JsonUtility.FromJson<VisitorCard>(Encoding.UTF8.GetString(Convert.FromBase64String(code.Substring(6))));
                if (visitor == null || visitor.version != 1) return false;
                visitor.name = CleanName(visitor.name);
                if (visitor.name.Length < 2 || visitor.level is < 1 or > 10000 || visitor.stage < 1 ||
                    visitor.stars < 0 || visitor.trophies < 0 || visitor.setting is < 0 or > 3)
                    return false;
                card = visitor;
                return true;
            }
            catch (FormatException) { return false; }
            catch (ArgumentException) { return false; }
        }
    }
}
