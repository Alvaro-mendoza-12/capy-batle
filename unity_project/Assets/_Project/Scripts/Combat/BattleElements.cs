namespace CapyMergeDefense.Combat
{
    internal enum BattleElement { Neutral, Nature, Fire, Water, Lightning, Stone }

    internal static class BattleElements
    {
        internal static BattleElement ForAbility(string ability) => ability switch
        {
            "capi_pyro" or "capi_solar_valkyrie" => BattleElement.Fire,
            "capi_frost" or "capi_alchemist" => BattleElement.Water,
            "capi_lightning" => BattleElement.Lightning,
            "capi_seismic_golem" or "salamandra_cristal" => BattleElement.Stone,
            _ => BattleElement.Nature
        };

        internal static BattleElement AdvantageOver(BattleElement element) => element switch
        {
            BattleElement.Fire => BattleElement.Nature,
            BattleElement.Nature => BattleElement.Stone,
            BattleElement.Stone => BattleElement.Lightning,
            BattleElement.Lightning => BattleElement.Water,
            BattleElement.Water => BattleElement.Fire,
            _ => BattleElement.Neutral
        };

        internal static float Multiplier(BattleElement attack, BattleElement target)
        {
            if (attack == BattleElement.Neutral || target == BattleElement.Neutral) return 1f;
            if (AdvantageOver(attack) == target) return 1.25f;
            return AdvantageOver(target) == attack ? .80f : 1f;
        }

        internal static string DisplayName(BattleElement element) => element switch
        {
            BattleElement.Fire => "Fuego",
            BattleElement.Nature => "Naturaleza",
            BattleElement.Stone => "Roca",
            BattleElement.Lightning => "Rayo",
            BattleElement.Water => "Agua",
            _ => "Sin elemento"
        };
    }
}
