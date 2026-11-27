using System;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    public enum CampaignBossArchetype
    {
        None = 0,
        MudQueen = 1,
        ObsidianColossus = 2,
        VenomHydra = 3,
        MagmaEmperor = 4,
        EclipseSovereign = 5
    }

    internal enum CampaignTactic { FirstDefense, Merge, Combo, DefeatBoss, Obsidian, Hydra, Magma, Eclipse }

    internal struct CampaignTacticProgress
    {
        internal bool merged, synergy, shieldBroken, regenerationStopped, armorChilled, roarInterrupted;

        internal bool Achieved(CampaignTactic tactic, int crystalLives, bool defeatedBoss) => tactic switch
        {
            CampaignTactic.Merge => merged && crystalLives >= 7,
            CampaignTactic.Combo => synergy,
            CampaignTactic.DefeatBoss => defeatedBoss && crystalLives >= 6,
            CampaignTactic.Obsidian => shieldBroken && crystalLives >= 5,
            CampaignTactic.Hydra => regenerationStopped,
            CampaignTactic.Magma => armorChilled && crystalLives >= 5,
            CampaignTactic.Eclipse => shieldBroken && roarInterrupted,
            _ => false
        };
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
        internal readonly CampaignTactic Tactic;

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
            Tactic = stage == 1 ? CampaignTactic.FirstDefense : boss switch
            {
                CampaignBossArchetype.EclipseSovereign => CampaignTactic.Eclipse,
                CampaignBossArchetype.MagmaEmperor => CampaignTactic.Magma,
                CampaignBossArchetype.VenomHydra => CampaignTactic.Hydra,
                CampaignBossArchetype.ObsidianColossus => CampaignTactic.Obsidian,
                _ when stage % 4 == 0 => CampaignTactic.DefeatBoss,
                _ when stage % 3 == 0 => CampaignTactic.Combo,
                _ => CampaignTactic.Merge
            };
            SecondaryObjective = string.IsNullOrEmpty(secondaryObjective)
                ? DescribeTactic(Tactic)
                : secondaryObjective;
        }

        private static string DescribeTactic(CampaignTactic tactic) => tactic switch
        {
            CampaignTactic.Eclipse => "Rompe el escudo del Soberano e interrumpe su rugido.",
            CampaignTactic.Magma => "Frena al Emperador con su coraza activa y conserva 5 vidas.",
            CampaignTactic.Hydra => "Corta una regeneración de la Hidra con quemadura o escarcha.",
            CampaignTactic.Obsidian => "Rompe el escudo del Coloso y conserva 5 vidas.",
            CampaignTactic.DefeatBoss => "Vence al jefe y conserva 6 vidas del cristal.",
            CampaignTactic.Combo => "Activa un combo elemental o una sinergia de formación.",
            CampaignTactic.Merge => "Fusiona dos defensores y conserva 7 vidas del cristal.",
            _ => "Protege el cristal hasta vencer a la Reina del Fango."
        };
    }

    /// <summary>
    /// Handcrafted 40-Stage Commercial Campaign Saga across 5 Chapters & 5 Biomes:
    /// - Chapter 1 (1-01..1-08): Aguas de Junco (Thermal Springs — MudQueen & ObsidianColossus)
    /// - Chapter 2 (2-01..2-08): Valle Nevado (Frost Valley — Glacial Colossus)
    /// - Chapter 3 (3-01..3-08): Selva del Manantial (Emerald Jungle — VenomHydra Boss 3!)
    /// - Chapter 4 (4-01..4-08): Cráter de Basalto (Volcanic Magma — AshShaman + MagmaEmperor Boss 4!)
    /// - Chapter 5 (5-01..5-08): Ciudadela del Eclipse (Astral Eclipse — VoidStalker + EclipseSovereign Boss 5!)
    /// Plus procedural scaling for Stage 41+.
    /// </summary>
    public static class CampaignStageCatalog
    {
        public const int HandcraftedStageCount = 40;

        private static readonly CampaignStageSpec[] Stages =
        {
            // ================= CAPÍTULO 1: AGUAS DE JUNCO (1-01 .. 1-08) =================
            new CampaignStageSpec(1, "1-01", "Brote del Manantial", "Senda de entrenamiento",
                "Fusiona arqueros y usa el Pulso Termal cuando se acerque la Reina.",
                CampaignBossArchetype.MudQueen, 1.00f, 1.00f, 1.00f, 0f, 0, false, 100, "capi_pyro", 0),
            new CampaignStageSpec(2, "1-02", "Corriente Rápida", "Exploradores veloces (+6% vel.)",
                "El Piromante quema grupos y aplica Quemadura continua.",
                CampaignBossArchetype.MudQueen, 1.06f, 1.00f, 1.00f, 0f, 10, false, 135, "capi_archer", 3),
            new CampaignStageSpec(3, "1-03", "Niebla Termal", "Polillas aéreas (63% res. aturdimiento)",
                "Combina Hielo + Fuego para detonar ¡VAPOR TERMAL! en área.",
                CampaignBossArchetype.MudQueen, 1.04f, 1.00f, 1.05f, 0f, 12, false, 175, "capi_frost", 3),
            new CampaignStageSpec(4, "1-04", "Corte de la Reina", "JEFE 3 FASES: Reina del Fango",
                "Usa Foco «Fuerte/Jefe» y mueve defensores si cae Charco de Barro.",
                CampaignBossArchetype.MudQueen, 1.02f, 1.00f, 1.05f, 0f, 20, false, 230, "capi_wind_totem", 4),
            new CampaignStageSpec(5, "1-05", "Asalto de Hondistas", "Contraataque + Maná abundante (+15%)",
                "Cura a tus defensores tocándolos y protege la primera línea.",
                CampaignBossArchetype.MudQueen, 1.04f, 1.02f, 1.15f, 0f, 15, false, 290, "capi_pyro", 4),
            new CampaignStageSpec(6, "1-06", "Rocas del Vado", "Tanques con escudo frontal (+10% dureza)",
                "Usa Roca (Grieta) y combos de Vapor para derretir tanques.",
                CampaignBossArchetype.MudQueen, 0.98f, 1.10f, 1.10f, 0f, 15, false, 360, "capi_alchemist", 4),
            new CampaignStageSpec(7, "1-07", "Tormenta de Juncos", "Brisa Eléctrica (+15% cadencia Rayo/Viento)",
                "Combina Hielo + Rayo para disparar ¡ELECTROCUCIÓN! en cadena.",
                CampaignBossArchetype.MudQueen, 1.06f, 1.04f, 1.10f, 0.15f, 18, false, 440, "capi_frost", 5),
            new CampaignStageSpec(8, "1-08", "Trono de Obsidiana", "JEFE FINAL CAP. 1: Coloso Obsidiana",
                "Rompe su Escudo con Rayo/Roca e interrumpe su Terremoto con Pulso.",
                CampaignBossArchetype.ObsidianColossus, 1.00f, 1.02f, 1.15f, 0.08f, 35, false, 540, "capi_seismic_golem", 6),

            // ================= CAPÍTULO 2: VALLE NEVADO (2-01 .. 2-08) =================
            new CampaignStageSpec(9, "2-01", "Ventisca Glacial", "Valle Nevado · Zorros Glaciares (+8% vel.)",
                "Los enemigos de Agua son vulnerables a Rayo (+25% daño).",
                CampaignBossArchetype.MudQueen, 1.08f, 1.04f, 1.10f, 0.05f, 20, false, 640, "capi_lightning", 5),
            new CampaignStageSpec(10, "2-02", "Bastión de Escarcha", "HITO 10 ETAPAS · Coloso Obsidiana Glacial",
                "Al llegar al 30% de vida entra en Furia: ¡los críticos hacen ×1,5!",
                CampaignBossArchetype.ObsidianColossus, 1.04f, 1.06f, 1.15f, 0.10f, 40, true, 760, "capi_solar_valkyrie", 6),
            new CampaignStageSpec(11, "2-03", "Paso Congelado", "Hielo quebradizo · Escolta de cangrejos polares",
                "Aplica Escarcha (+15% daño recibido) antes de golpear con Piromante.",
                CampaignBossArchetype.MudQueen, 1.05f, 1.08f, 1.10f, 0.05f, 20, false, 860, "capi_frost", 5),
            new CampaignStageSpec(12, "2-04", "Torres del Glaciar", "Dos rutas · Defiende ambas torres glaciares",
                "Cubre las dos columnas exteriores. En la última oleada la escolta se acerca en grupos. Guarda el Pulso.",
                CampaignBossArchetype.MudQueen, 1.00f, 1.00f, 1.12f, 0.08f, 25, false, 960, "capi_wind_totem", 5),
            new CampaignStageSpec(13, "2-05", "Enjambre Boreal", "Oleadas aéreas rápidas (+10% vel.)",
                "Usa Foco «Avanzado» en tus Arqueros y Rayos para frenar voladores.",
                CampaignBossArchetype.MudQueen, 1.10f, 1.06f, 1.12f, 0.12f, 22, false, 1080, "capi_lightning", 5),
            new CampaignStageSpec(14, "2-06", "Coraza de Permafrost", "Blindados glaciares (+14% vida) + Hondistas",
                "El Gólem Sísmico rompe un 20% de armadura y aturde en área cada 5 golpes.",
                CampaignBossArchetype.ObsidianColossus, 1.02f, 1.14f, 1.15f, 0.06f, 25, false, 1200, "capi_seismic_golem", 6),
            new CampaignStageSpec(15, "2-07", "Aurora Eléctrica", "Tormenta Polar (+18% cadencia Rayo/Viento)",
                "Rodea al Bardo con Caballero Rayo y Hechicero de Hielo para electrocutar filas.",
                CampaignBossArchetype.MudQueen, 1.08f, 1.12f, 1.15f, 0.18f, 25, false, 1340, "capi_alchemist", 6),
            new CampaignStageSpec(16, "2-08", "Trono del Glaciar Eterno", "JEFE FINAL CAP. 2: Coloso Obsidiana Boreal",
                "Rompe su Escudo Obsidiana rápido y guarda el Pulso para su Terremoto.",
                CampaignBossArchetype.ObsidianColossus, 1.06f, 1.16f, 1.18f, 0.12f, 45, true, 1480, "capi_solar_valkyrie", 7),

            // ================= CAPÍTULO 3: SELVA DEL MANANTIAL (3-01 .. 3-08) =================
            new CampaignStageSpec(17, "3-01", "Sendero de Lianas", "Selva Esmeralda · Exploradores ágiles (+9% vel.)",
                "Activa Brasa ×2 (2 capibaras de Fuego) para ganar +12% daño y +35% área.",
                CampaignBossArchetype.MudQueen, 1.09f, 1.14f, 1.12f, 0.05f, 25, false, 1580, "capi_pyro", 6),
            new CampaignStageSpec(18, "3-02", "Vapores del Manglar", "Humedad Termal · Enemigos de Naturaleza y Piedra",
                "Combina 3+ elementos en el tablero para activar Armonía del Junco (+12% daño).",
                CampaignBossArchetype.MudQueen, 1.07f, 1.16f, 1.15f, 0.08f, 25, false, 1680, "capi_frost", 6),
            new CampaignStageSpec(19, "3-03", "Emboscada del Dosel", "Asalto mixto de Élites curadores y Hondistas",
                "Evoluciona a Etapa II+ para ganar +10% daño directo contra Élites y Jefes.",
                CampaignBossArchetype.ObsidianColossus, 1.08f, 1.18f, 1.15f, 0.10f, 30, false, 1760, "capi_seismic_golem", 6),
            new CampaignStageSpec(20, "3-04", "Pantano de la Hidra", "JEFE NUEVO: Hidra del Manglar (Regeneración)",
                "Aplica Quemadura (Fuego) o Escarcha (Hielo) para cortar la regeneración de la Hidra.",
                CampaignBossArchetype.VenomHydra, 1.06f, 1.20f, 1.18f, 0.10f, 50, true, 1880, "capi_pyro", 7),
            new CampaignStageSpec(21, "3-05", "Raíces Trenzadas", "Esporas rápidas (+11% vel.) + Enjambre",
                "Usa Hechicero de Hielo + Bardo para controlar grupos veloces en curva.",
                CampaignBossArchetype.VenomHydra, 1.11f, 1.22f, 1.15f, 0.08f, 26, false, 2000, "capi_frost", 6),
            new CampaignStageSpec(22, "3-06", "Cascada de Jade", "Maná Selvático (+20%) · Tanques de Musgo",
                "Forja tus Reliquias con Frutas y Néctar para multiplicar daño a jefes y maná.",
                CampaignBossArchetype.ObsidianColossus, 1.04f, 1.25f, 1.20f, 0.08f, 28, false, 2120, "capi_alchemist", 6),
            new CampaignStageSpec(23, "3-07", "Templo Sumergido", "Élites Chamanes + Voladores veloces",
                "Prioriza «Fuerte/Jefe» para derribar Chamanes antes de que curen la oleada.",
                CampaignBossArchetype.VenomHydra, 1.09f, 1.26f, 1.18f, 0.14f, 30, false, 2250, "capi_lightning", 7),
            new CampaignStageSpec(24, "3-08", "Corazón del Manglar", "JEFE FINAL CAP. 3: Hidra Ancestral del Manglar",
                "Mantén Quemadura/Escarcha constante y usa Fusión Suprema R3+ en Fase II.",
                CampaignBossArchetype.VenomHydra, 1.08f, 1.28f, 1.20f, 0.12f, 55, true, 2400, "capi_solar_valkyrie", 8),

            // ================= CAPÍTULO 4: CRÁTER DE BASALTO — BIOMA VOLCÁNICO (4-01 .. 4-08) =================
            new CampaignStageSpec(25, "4-01", "Ladera de Ceniza", "BIOMA VOLCÁNICO · Llegan Chamanes de Ceniza",
                "Los Chamanes de Ceniza otorgan escudo de magma: usa Rayo y Hielo para romperlo.",
                CampaignBossArchetype.ObsidianColossus, 1.08f, 1.30f, 1.16f, 0.10f, 30, false, 2540, "capi_frost", 6),
            new CampaignStageSpec(26, "4-02", "Río de Magma", "Calor Volcánico (+12% vel. enemiga)",
                "Los enemigos de Fuego sufren +25% daño por ataques de Agua/Hielo.",
                CampaignBossArchetype.ObsidianColossus, 1.12f, 1.32f, 1.16f, 0.08f, 30, false, 2680, "capi_lightning", 6),
            new CampaignStageSpec(27, "4-03", "Puente de Escoria", "Blindados ígneos + Chamanes de Ceniza",
                "Combina Hielo + Rayo para ¡ELECTROCUCIÓN! y frenar escudos de magma.",
                CampaignBossArchetype.MagmaEmperor, 1.06f, 1.35f, 1.18f, 0.12f, 32, false, 2820, "capi_seismic_golem", 7),
            new CampaignStageSpec(28, "4-04", "Forja del Cráter", "JEFE NUEVO: Emperador Magma (Dos Torres)",
                "Defiende ambas rutas y enfría la Coraza de Magma del Emperador con Hielo.",
                CampaignBossArchetype.MagmaEmperor, 1.04f, 1.32f, 1.20f, 0.12f, 45, false, 2960, "capi_frost", 7),
            new CampaignStageSpec(29, "4-05", "Géiseres Ardientes", "Enjambre rápido + Contraataque intenso",
                "Mejora Corona del Guardián y Evolución Etapa III+ para resistir contraataques.",
                CampaignBossArchetype.MagmaEmperor, 1.12f, 1.36f, 1.18f, 0.14f, 34, false, 3100, "capi_wind_totem", 7),
            new CampaignStageSpec(30, "4-06", "Muralla de Obsidiana", "Tanques con escudo + Chamanes de Ceniza",
                "El Gólem Sísmico y el Caballero Rayo destrozan escudos a velocidad doble.",
                CampaignBossArchetype.ObsidianColossus, 1.05f, 1.40f, 1.20f, 0.12f, 35, false, 3240, "capi_seismic_golem", 7),
            new CampaignStageSpec(31, "4-07", "Caldera Furiosa", "Tormenta Piroclástica (+18% vel. Rayo/Viento)",
                "Usa Armonía del Junco (3+ elementos) y guarda el Pulso para la Ola Piroclástica.",
                CampaignBossArchetype.MagmaEmperor, 1.10f, 1.42f, 1.20f, 0.18f, 36, false, 3380, "capi_pyro", 7),
            new CampaignStageSpec(32, "4-08", "Trono del Emperador Magma", "JEFE FINAL CAP. 4: Emperador Magma Supremo",
                "Rompe su Coraza de Magma con Hielo/Rayo e interrumpe su Ola Piroclástica.",
                CampaignBossArchetype.MagmaEmperor, 1.08f, 1.45f, 1.22f, 0.15f, 60, true, 3540, "capi_solar_valkyrie", 8),

            // ================= CAPÍTULO 5: CIUDADELA DEL ECLIPSE — BIOMA ASTRAL (5-01 .. 5-08) =================
            new CampaignStageSpec(33, "5-01", "Umbral del Eclipse", "BIOMA ASTRAL · Llegan Acosadores del Vacío",
                "Los Acosadores entran en Fase Espectral al 50% HP: disípalos con Rayo o Pulso.",
                CampaignBossArchetype.VenomHydra, 1.10f, 1.46f, 1.18f, 0.12f, 35, false, 3660, "capi_lightning", 7),
            new CampaignStageSpec(34, "5-02", "Galería de Cometas", "Velocidad Astral (+13%) + Voladores",
                "Combina Hielo + Fuego y Evolución Etapa IV para rematar objetivos veloces.",
                CampaignBossArchetype.MagmaEmperor, 1.13f, 1.48f, 1.18f, 0.14f, 35, false, 3760, "capi_archer", 7),
            new CampaignStageSpec(35, "5-03", "Observatorio Roto", "Acosadores del Vacío + Chamanes de Ceniza",
                "Despierta tu primera Evolución Etapa V (Néctar Dorado) para Destello Astral.",
                CampaignBossArchetype.ObsidianColossus, 1.08f, 1.52f, 1.20f, 0.15f, 38, false, 3860, "capi_alchemist", 7),
            new CampaignStageSpec(36, "5-04", "Bastión del Crepúsculo", "JEFE NUEVO: Soberano del Eclipse (Dos Torres)",
                "Protege ambas torres e interrumpe el Drenaje de Maná del Soberano con Pulso.",
                CampaignBossArchetype.EclipseSovereign, 1.06f, 1.50f, 1.22f, 0.15f, 50, false, 3960, "capi_solar_valkyrie", 8),
            new CampaignStageSpec(37, "5-05", "Órbita Sombría", "Enjambre espectral + Chamanes curadores",
                "Etapa V (Vínculo Ancestral) atraviesa escudos cada 5 golpes y devuelve maná.",
                CampaignBossArchetype.EclipseSovereign, 1.12f, 1.54f, 1.20f, 0.16f, 40, false, 4040, "capi_lightning", 8),
            new CampaignStageSpec(38, "5-06", "Pilar de los Ancestros", "Blindados astrales (+58% HP) + Acosadores",
                "Reliquia Tambor Novvin / Corona del Guardián a Nv. 5+ marca la diferencia.",
                CampaignBossArchetype.MagmaEmperor, 1.08f, 1.58f, 1.22f, 0.15f, 42, false, 4120, "capi_seismic_golem", 8),
            new CampaignStageSpec(39, "5-07", "Cámara de la Corona", "Prueba Suprema: Todos los arquetipos enemigos",
                "Activa Armonía del Junco + Brasa/Corriente y reserva Fusiones R3+ para Fase II.",
                CampaignBossArchetype.EclipseSovereign, 1.12f, 1.60f, 1.24f, 0.20f, 45, false, 4180, "capi_pyro", 8),
            new CampaignStageSpec(40, "5-08", "Trono del Eclipse Eterno", "JEFE FINAL CAP. 5: Soberano del Eclipse (3 Fases)",
                "Rompe su doble Escudo Astral, interrumpe el Eclipse Total y ejecuta con Etapa V.",
                CampaignBossArchetype.EclipseSovereign, 1.10f, 1.65f, 1.25f, 0.20f, 80, true, 4250, "capi_solar_valkyrie", 10)
        };

        public static CampaignStageSpec Get(int stage)
        {
            int s = Mathf.Max(1, stage);
            if (s <= Stages.Length) return Stages[s - 1];
            int cycle = (s - 1) % 5;
            CampaignBossArchetype boss = cycle switch
            {
                4 => CampaignBossArchetype.EclipseSovereign,
                3 => CampaignBossArchetype.MagmaEmperor,
                2 => CampaignBossArchetype.VenomHydra,
                1 => CampaignBossArchetype.ObsidianColossus,
                _ => CampaignBossArchetype.MudQueen
            };
            string code = JourneyRules.StageName(s);
            string region = JourneyRules.RegionName(s);
            int recPower = 4250 + (s - 40) * 120;
            return new CampaignStageSpec(
                s, code, $"{region} · Tramo {JourneyRules.LocalStage(s)}",
                $"Desafío Ascendido · {BossDisplayName(boss, s)}",
                "Usa Evolución Etapa V, Reliquias forjadas y sinergias elementales.",
                boss,
                1.10f + Mathf.Min(0.18f, (s - 40) * 0.005f),
                1.65f + Mathf.Min(0.60f, (s - 40) * 0.02f),
                1.22f,
                0.15f,
                JourneyRules.LocalStage(s) == JourneyRules.StagesPerRegion ? 45 : 18,
                false,
                recommendedPower: recPower,
                featuredShardUnitId: boss == CampaignBossArchetype.EclipseSovereign ? "capi_solar_valkyrie" : "capi_seismic_golem",
                firstClearShards: 6);
        }

        public static string BossDisplayName(CampaignBossArchetype boss, int stage) => boss switch
        {
            CampaignBossArchetype.EclipseSovereign => stage >= 40 ? "Soberano del Eclipse Eterno" : "Soberano del Eclipse",
            CampaignBossArchetype.MagmaEmperor => stage >= 32 ? "Emperador Magma Supremo" : "Emperador Magma",
            CampaignBossArchetype.VenomHydra => stage >= 24 ? "Hidra Ancestral del Manglar" : "Hidra del Manglar",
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
