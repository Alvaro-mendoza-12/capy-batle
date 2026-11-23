using System;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    public enum CampaignBossArchetype
    {
        None = 0,
        MudQueen = 1,
        ObsidianColossus = 2
    }

    public readonly struct CampaignStageSpec
    {
        public readonly int Stage;
        public readonly string Code;
        public readonly string Title;
        public readonly string Modifier;
        public readonly string TacticalTip;
        public readonly CampaignBossArchetype Boss;
        public readonly float SpeedMult;
        public readonly float HpMult;
        public readonly float ManaKillMult;
        public readonly float LightningSpeedBonus;
        public readonly int FirstClearGems;
        public readonly bool GrantsPantryChest;
        public readonly int RecommendedPower;
        public readonly string FeaturedShardUnitId;
        public readonly int FirstClearShards;
        public readonly string SecondaryObjective;

        public CampaignStageSpec(int stage, string code, string title, string modifier, string tip,
            CampaignBossArchetype boss, float speedMult, float hpMult, float manaKillMult,
            float lightningSpeedBonus, int firstClearGems, bool grantsPantryChest,
            int recommendedPower = 100, string featuredShardUnitId = "capi_archer", int firstClearShards = 0,
            string secondaryObjective = "")
        {
            Stage = stage;
            Code = code;
            Title = title;
            Modifier = modifier;
            TacticalTip = tip;
            Boss = boss;
            SpeedMult = speedMult;
            HpMult = hpMult;
            ManaKillMult = manaKillMult;
            LightningSpeedBonus = lightningSpeedBonus;
            FirstClearGems = firstClearGems;
            GrantsPantryChest = grantsPantryChest;
            RecommendedPower = recommendedPower;
            FeaturedShardUnitId = featuredShardUnitId;
            FirstClearShards = firstClearShards;
            SecondaryObjective = string.IsNullOrEmpty(secondaryObjective)
                ? ResolveDefaultSecondaryObjective(stage, boss)
                : secondaryObjective;
        }

        private static string ResolveDefaultSecondaryObjective(int stage, CampaignBossArchetype boss)
        {
            if (boss == CampaignBossArchetype.ObsidianColossus)
                return "Obj. 2.º: Rompe el Escudo Obsidiana y conserva 5+ vidas (+2 frutas)";
            if (stage % 4 == 0)
                return "Obj. 2.º: Vence al Jefe de fase conservando 6+ vidas (+2 frutas)";
            if (stage % 3 == 0)
                return "Obj. 2.º: Activa 1+ Combo Elemental o Sinergia (+2 frutas)";
            return "Obj. 2.º: Despliega un defensor Rango 2+ y conserva 7+ vidas (+2 frutas)";
        }
    }

    /// <summary>
    /// Handcrafted 20-Stage Campaign Saga across 3 Chapters/Regions:
    /// - Chapter 1 (1-01..1-08): Aguas de Junco (Thermal Springs)
    /// - Chapter 2 (2-01..2-08): Valle Nevado (Frost Valley)
    /// - Chapter 3 (3-01..3-04): Selva del Manantial (Emerald Jungle)
    /// Plus procedural scaling for Stage 21+. Every stage introduces a distinct tactical modifier,
    /// secondary challenge, recommended squad power (PWR), and guaranteed first-clear hero shards.
    /// </summary>
    public static class CampaignStageCatalog
    {
        public const int HandcraftedStageCount = 20;

        private static readonly CampaignStageSpec[] Stages =
        {
            // ================= CAPÍTULO 1: AGUAS DE JUNCO (1-01 .. 1-08) =================
            new CampaignStageSpec(
                1, "1-01", "Brote del Manantial",
                "Senda de entrenamiento",
                "Fusiona arqueros y usa el Pulso Termal cuando se acerque la Reina.",
                CampaignBossArchetype.MudQueen, 1.00f, 1.00f, 1.00f, 0f, 0, false,
                recommendedPower: 100, featuredShardUnitId: "capi_pyro", firstClearShards: 0),
            new CampaignStageSpec(
                2, "1-02", "Corriente Rápida",
                "Exploradores veloces (+6% vel.)",
                "El Piromante quema grupos y aplica Quemadura continua.",
                CampaignBossArchetype.MudQueen, 1.06f, 1.00f, 1.00f, 0f, 10, false,
                recommendedPower: 135, featuredShardUnitId: "capi_archer", firstClearShards: 3),
            new CampaignStageSpec(
                3, "1-03", "Niebla Termal",
                "Polillas aéreas (63% res. aturdimiento)",
                "Combina Hielo + Fuego para detonar ¡VAPOR TERMAL! en área.",
                CampaignBossArchetype.MudQueen, 1.04f, 1.00f, 1.05f, 0f, 12, false,
                recommendedPower: 175, featuredShardUnitId: "capi_frost", firstClearShards: 3),
            new CampaignStageSpec(
                4, "1-04", "Corte de la Reina",
                "JEFE 3 FASES: Reina del Fango",
                "Usa Foco «Fuerte/Jefe» y mueve defensores si cae Charco de Barro.",
                CampaignBossArchetype.MudQueen, 1.02f, 1.00f, 1.05f, 0f, 20, false,
                recommendedPower: 230, featuredShardUnitId: "capi_wind_totem", firstClearShards: 4),
            new CampaignStageSpec(
                5, "1-05", "Asalto de Hondistas",
                "Contraataque + Maná abundante (+15%)",
                "Cura a tus defensores tocándolos y protege la primera línea.",
                CampaignBossArchetype.MudQueen, 1.04f, 1.02f, 1.15f, 0f, 15, false,
                recommendedPower: 290, featuredShardUnitId: "capi_pyro", firstClearShards: 4),
            new CampaignStageSpec(
                6, "1-06", "Rocas del Vado",
                "Tanques acorazados (+10% dureza)",
                "Usa Roca (Grieta) y combos de Vapor para derretir tanques.",
                CampaignBossArchetype.MudQueen, 0.98f, 1.10f, 1.10f, 0f, 15, false,
                recommendedPower: 360, featuredShardUnitId: "capi_alchemist", firstClearShards: 4),
            new CampaignStageSpec(
                7, "1-07", "Tormenta de Juncos",
                "Brisa Eléctrica (+15% cadencia Rayo/Viento)",
                "Combina Hielo + Rayo para disparar ¡ELECTROCUCIÓN! en cadena.",
                CampaignBossArchetype.MudQueen, 1.06f, 1.04f, 1.10f, 0.15f, 18, false,
                recommendedPower: 440, featuredShardUnitId: "capi_frost", firstClearShards: 5),
            new CampaignStageSpec(
                8, "1-08", "Trono de Obsidiana",
                "JEFE FINAL CAP. 1: Coloso Obsidiana",
                "Rompe su Escudo con Rayo/Roca e interrumpe su Terremoto con Pulso.",
                CampaignBossArchetype.ObsidianColossus, 1.00f, 1.02f, 1.15f, 0.08f, 35, false,
                recommendedPower: 540, featuredShardUnitId: "capi_seismic_golem", firstClearShards: 6),

            // ================= CAPÍTULO 2: VALLE NEVADO (2-01 .. 2-08) =================
            new CampaignStageSpec(
                9, "2-01", "Ventisca Glacial",
                "Valle Nevado · Zorros Glaciares (+8% vel.)",
                "Los enemigos de Agua son vulnerables a Rayo (+25% daño).",
                CampaignBossArchetype.MudQueen, 1.08f, 1.04f, 1.10f, 0.05f, 20, false,
                recommendedPower: 640, featuredShardUnitId: "capi_lightning", firstClearShards: 5),
            new CampaignStageSpec(
                10, "2-02", "Bastión de Escarcha",
                "HITO 10 ETAPAS · Coloso Obsidiana Glacial",
                "Al llegar al 30% de vida entra en Furia: ¡los críticos hacen ×1,5!",
                CampaignBossArchetype.ObsidianColossus, 1.04f, 1.06f, 1.15f, 0.10f, 40, true,
                recommendedPower: 760, featuredShardUnitId: "capi_solar_valkyrie", firstClearShards: 6),
            new CampaignStageSpec(
                11, "2-03", "Paso Congelado",
                "Hielo quebradizo · Escolta de cangrejos polares",
                "Aplica Escarcha (+15% daño recibido) antes de golpear con Piromante.",
                CampaignBossArchetype.MudQueen, 1.05f, 1.08f, 1.10f, 0.05f, 20, false,
                recommendedPower: 860, featuredShardUnitId: "capi_frost", firstClearShards: 5),
            new CampaignStageSpec(
                12, "2-04", "Torres del Glaciar",
                "Dos rutas · Defiende ambas torres glaciares",
                "Reparte atacantes en las columnas izquierda y derecha y usa al Bardo en el centro.",
                CampaignBossArchetype.MudQueen, 1.00f, 1.00f, 1.12f, 0.08f, 25, false,
                recommendedPower: 960, featuredShardUnitId: "capi_wind_totem", firstClearShards: 5),
            new CampaignStageSpec(
                13, "2-05", "Enjambre Boreal",
                "Oleadas aéreas rápidas (+10% vel.)",
                "Usa Foco «Avanzado» en tus Arqueros y Rayos para frenar voladores.",
                CampaignBossArchetype.MudQueen, 1.10f, 1.06f, 1.12f, 0.12f, 22, false,
                recommendedPower: 1080, featuredShardUnitId: "capi_lightning", firstClearShards: 5),
            new CampaignStageSpec(
                14, "2-06", "Coraza de Permafrost",
                "Blindados glaciares (+14% vida) + Hondistas",
                "El Gólem Sísmico rompe un 20% de armadura y aturde en área cada 5 golpes.",
                CampaignBossArchetype.ObsidianColossus, 1.02f, 1.14f, 1.15f, 0.06f, 25, false,
                recommendedPower: 1200, featuredShardUnitId: "capi_seismic_golem", firstClearShards: 6),
            new CampaignStageSpec(
                15, "2-07", "Aurora Eléctrica",
                "Tormenta Polar (+18% cadencia Rayo/Viento)",
                "Rodea al Bardo con Caballero Rayo y Hechicero de Hielo para electrocutar filas.",
                CampaignBossArchetype.MudQueen, 1.08f, 1.12f, 1.15f, 0.18f, 25, false,
                recommendedPower: 1340, featuredShardUnitId: "capi_alchemist", firstClearShards: 6),
            new CampaignStageSpec(
                16, "2-08", "Trono del Glaciar Eterno",
                "JEFE FINAL CAP. 2: Coloso Obsidiana Boreal",
                "Rompe su Escudo Obsidiana rápido y guarda el Pulso para su Terremoto.",
                CampaignBossArchetype.ObsidianColossus, 1.06f, 1.16f, 1.18f, 0.12f, 45, true,
                recommendedPower: 1480, featuredShardUnitId: "capi_solar_valkyrie", firstClearShards: 7),

            // ================= CAPÍTULO 3: SELVA DEL MANANTIAL (3-01 .. 3-04) =================
            new CampaignStageSpec(
                17, "3-01", "Sendero de Lianas",
                "Selva Esmeralda · Exploradores ágiles (+9% vel.)",
                "Activa Brasa ×2 (2 capibaras de Fuego) para ganar +12% daño y +35% área.",
                CampaignBossArchetype.MudQueen, 1.09f, 1.14f, 1.12f, 0.05f, 25, false,
                recommendedPower: 1580, featuredShardUnitId: "capi_pyro", firstClearShards: 6),
            new CampaignStageSpec(
                18, "3-02", "Vapores del Manglar",
                "Humedad Termal · Enemigos de Naturaleza y Piedra",
                "Combina 3+ elementos en el tablero para activar Armonía del Junco (+12% daño).",
                CampaignBossArchetype.MudQueen, 1.07f, 1.16f, 1.15f, 0.08f, 25, false,
                recommendedPower: 1680, featuredShardUnitId: "capi_frost", firstClearShards: 6),
            new CampaignStageSpec(
                19, "3-03", "Emboscada del Dosel",
                "Asalto mixto de Élites y Hondistas selváticos",
                "Evoluciona a Etapa II+ para ganar +10% daño directo contra Élites y Jefes.",
                CampaignBossArchetype.ObsidianColossus, 1.08f, 1.18f, 1.15f, 0.10f, 30, false,
                recommendedPower: 1760, featuredShardUnitId: "capi_seismic_golem", firstClearShards: 6),
            new CampaignStageSpec(
                20, "3-04", "Santuario del Monolito",
                "HITO 20 ETAPAS · Coloso Ancestral del Manantial",
                "Usa Fusión Suprema (Rango 3+) y Valquiria Solar para ejecutar en Fase III.",
                CampaignBossArchetype.ObsidianColossus, 1.08f, 1.20f, 1.20f, 0.14f, 55, true,
                recommendedPower: 1860, featuredShardUnitId: "capi_solar_valkyrie", firstClearShards: 8)
        };

        public static CampaignStageSpec Get(int stage)
        {
            int s = Mathf.Max(1, stage);
            if (s <= Stages.Length) return Stages[s - 1];
            bool colossus = JourneyRules.LocalStage(s) == JourneyRules.StagesPerRegion || s % 5 == 0;
            string code = JourneyRules.StageName(s);
            string region = JourneyRules.RegionName(s);
            int recPower = 1860 + (s - 20) * 95;
            return new CampaignStageSpec(
                s, code, $"{region} · Tramo {JourneyRules.LocalStage(s)}",
                colossus ? "Encuentro de Coloso Obsidiana (3 Fases)" : "Oleadas tácticas de región",
                colossus ? "Rompe su Escudo con Rayo/Roca y guarda el Pulso Termal." : "Combina 3+ elementos para activar Armonía del Junco (+12% daño).",
                colossus ? CampaignBossArchetype.ObsidianColossus : CampaignBossArchetype.MudQueen,
                1.0f + Mathf.Min(0.16f, (s - 10) * 0.004f),
                1.0f + Mathf.Min(0.24f, (s - 10) * 0.01f),
                1.12f,
                0f,
                colossus ? 30 : 12,
                false,
                recommendedPower: recPower,
                featuredShardUnitId: colossus ? "capi_seismic_golem" : "capi_archer",
                firstClearShards: colossus ? 5 : 3);
        }

        public static string BossDisplayName(CampaignBossArchetype boss, int stage) => boss switch
        {
            CampaignBossArchetype.ObsidianColossus => JourneyRules.Region(stage) switch
            {
                2 => "Coloso Obsidiana Glacial",
                3 => "Coloso Ancestral del Manantial",
                _ => "Coloso Obsidiana"
            },
            _ => "Reina del Fango"
        };
    }
}
