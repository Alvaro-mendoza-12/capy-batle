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
        internal static int AdoptionFragments(string rarity) => rarity switch
        {
            "Common" => 3,
            "Rare" => 4,
            _ => 5
        };

        // A guaranteed path for every campaign card. Activities can unlock them earlier.
        internal static readonly (string id, int stage)[] CampaignRoster =
        {
            ("capi_archer", 1), ("capi_pyro", 2), ("capi_frost", 3), ("capi_wind_totem", 4),
            ("fenec", 5), ("capi_alchemist", 6), ("oveja_sanadora", 3), ("coati", 7),
            ("liebre_artica", 8), ("capi_lightning", 9), ("nutria_marina", 10), ("tortuga", 9),
            ("panda_rojo", 11), ("armadillo", 12), ("capi_seismic_golem", 13), ("mapache", 14),
            ("colibri", 15), ("iguana", 16), ("capi_solar_valkyrie", 17), ("tejon", 18),
            ("erizo", 19), ("bisonte", 20), ("buho_nival", 22), ("ajolote", 24),
            ("panda_gigante", 17), ("lince", 28), ("garza_cartografa", 32), ("salamandra_cristal", 40)
        };

        internal static int GuaranteedRosterSize(int chapter)
        {
            int count = 0;
            foreach (var card in CampaignRoster)
                if (chapter >= card.stage) count++;
            return count;
        }

        internal static int FormationFragments(int stage) => stage <= 4 ? 1 : stage <= 16 ? 2 : stage <= 32 ? 3 : 4 + Mathf.Clamp((stage - 40) / 60, 0, 4);
        internal static int FirstClearFruit(int stage) => 4 + Mathf.Clamp((stage - 40) / 12, 0, 22);
        internal static int FirstClearEssence(int stage) => stage % StagesPerRegion == 0
            ? Mathf.Min(5, 1 + Region(stage)) : stage % 4 == 0 ? Mathf.Min(5, Region(stage)) : 0;
        internal const int WeeklyTarget = 5;
        internal const int AttributeLimit = 16;

        internal static int GuardianLevel(int experience) => 1 + Mathf.FloorToInt(Mathf.Sqrt(Mathf.Max(0, experience) / 40f));
        internal static int Region(int number) => (Mathf.Max(1, number) - 1) / StagesPerRegion + 1;
        internal static int LocalStage(int number) => (Mathf.Max(1, number) - 1) % StagesPerRegion + 1;
        internal static string StageName(int number) => $"{Region(number)}-{LocalStage(number):00}";
        internal static int CampaignExtraEnemies(int number) => Mathf.Clamp((Mathf.Max(1, number) - 2) / 3, 0, 10);
        internal static float CampaignWavePressure(int number, int wave, bool boss)
        {
            int stage = Mathf.Max(1, number);
            if (stage <= 1) return 1f;
            float progressPressure = Mathf.Min(.40f, (stage - 1) * (boss ? .012f : .009f));
            float lateWavePressure = Mathf.Min(.12f, Mathf.Max(0, wave - 2) * .015f);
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

        internal static int FirstClearGold(int number) =>
            number <= 1 ? 180 : 100 + Mathf.Min(number - 1, 25) * 25
                + Mathf.Clamp(number - 40, 0, 280) * 10 + (LocalStage(number) == StagesPerRegion ? 90 : 0);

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

        internal static int StarterRosterStage(string id)
        {
            foreach (var card in CampaignRoster)
                if (card.id == id) return card.stage;
            return int.MaxValue;
        }

        internal static bool Owns(PlayerSavePayload profile, UnitCatalogEntry unit)
        {
            var journey = profile.journey;
            var record = PlayerProgression.Find(profile, unit.unit_id);
            bool rosterUnlocked = profile.chapter >= StarterRosterStage(unit.unit_id)
                || (unit.unlock_chapter > 0 && journey.inheritedChapter >= unit.unlock_chapter);
            if (rosterUnlocked ||
                journey.adopted.Contains(unit.unit_id) || record is { level: > 1 } ||
                record?.fragments >= AdoptionFragments(unit.rarity))
                return true;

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
                    "ajolote" => Stars(journey) >= 35,
                "lince" => profile.hordeRecord >= 12,
                    "erizo" => journey.weeklyClaimed,
                    "garza_cartografa" => Stars(journey) >= 48,
                "salamandra_cristal" => Stars(journey) >= 72,
                _ => false
            };
        }

        internal static string DiscoveryHint(string id)
        {
            string task = ActivityHint(id);
            int stage = StarterRosterStage(id);
            if (stage == int.MaxValue || stage <= 1) return task;
            return string.IsNullOrEmpty(task) ? $"Llega a {StageName(stage)}" : $"Llega a {StageName(stage)} o {task.ToLowerInvariant()}";
        }

        private static string ActivityHint(string id) => id switch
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
            "ajolote" => "Consigue 35 estrellas de campaña",
            "lince" => "Supera 12 oleadas de Horda",
            "erizo" => "Reclama un premio semanal",
            "garza_cartografa" => "Consigue 48 estrellas de campaña",
            "salamandra_cristal" => "Consigue 72 estrellas de campaña",
            _ => ""
        };

        internal static int AdoptionCost(UnitCatalogEntry unit) => unit.rarity switch
        {
            "Mythic" => 800,
            "Legendary" => 600,
            "Epic" => 400,
            "Rare" => 260,
            _ => 160
        };

        internal static bool TryAdopt(PlayerSavePayload profile, UnitCatalogEntry unit)
        {
            int cost = AdoptionCost(unit);
            if (Owns(profile, unit) || profile.gems < cost) return false;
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
            if (rank >= AttributeLimit || profile.journey.food < FeedCost(rank)) return false;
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
