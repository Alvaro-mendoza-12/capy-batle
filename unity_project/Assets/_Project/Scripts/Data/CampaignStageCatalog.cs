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

        public CampaignStageSpec(int stage, string code, string title, string modifier, string tip,
            CampaignBossArchetype boss, float speedMult, float hpMult, float manaKillMult,
            float lightningSpeedBonus, int firstClearGems, bool grantsPantryChest,
            int recommendedPower = 100, string featuredShardUnitId = "capi_archer", int firstClearShards = 0)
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
        }
    }

    /// <summary>
    /// Handcrafted 10-Stage Chapter 1 Saga (Stages 1..10) plus procedural scaling for 11+,
    /// ensuring distinct tactical identity, modifiers, escalating complexity, recommended squad power,
    /// guaranteed first-clear hero shards, and 2 multi-phase bosses.
    /// </summary>
    public static class CampaignStageCatalog
    {
        public const int HandcraftedStageCount = 10;

        private static readonly CampaignStageSpec[] Stages =
        {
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
                recommendedPower: 760, featuredShardUnitId: "capi_solar_valkyrie", firstClearShards: 6)
        };

        public static CampaignStageSpec Get(int stage)
        {
            int s = Mathf.Max(1, stage);
            if (s <= Stages.Length) return Stages[s - 1];
            bool colossus = JourneyRules.LocalStage(s) == JourneyRules.StagesPerRegion || s % 5 == 0;
            string code = JourneyRules.StageName(s);
            string region = JourneyRules.RegionName(s);
            int recPower = 760 + (s - 10) * 85;
            return new CampaignStageSpec(
                s, code, $"{region} · Tramo {JourneyRules.LocalStage(s)}",
                colossus ? "Encuentro de Coloso Obsidiana (3 Fases)" : "Oleadas tácticas de región",
                colossus ? "Rompe su Escudo con Rayo/Roca y guarda el Pulso Termal." : "Combina 3+ elementos para activar Armonía del Junco (+12% daño).",
                colossus ? CampaignBossArchetype.ObsidianColossus : CampaignBossArchetype.MudQueen,
                1.0f + Mathf.Min(0.14f, (s - 10) * 0.004f),
                1.0f,
                1.10f,
                0f,
                colossus ? 25 : 10,
                false,
                recommendedPower: recPower,
                featuredShardUnitId: colossus ? "capi_seismic_golem" : "capi_archer",
                firstClearShards: colossus ? 5 : 3);
        }

        public static string BossDisplayName(CampaignBossArchetype boss, int stage) => boss switch
        {
            CampaignBossArchetype.ObsidianColossus => JourneyRules.Region(stage) == 2
                ? "Coloso Obsidiana Glacial"
                : "Coloso Obsidiana",
            _ => "Reina del Fango"
        };
    }
}
