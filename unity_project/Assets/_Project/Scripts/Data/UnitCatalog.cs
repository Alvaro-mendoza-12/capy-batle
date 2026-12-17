using System;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public sealed class UnitCatalog
    {
        public UnitCatalogEntry[] units;
    }

    [Serializable]
    public sealed class UnitCatalogEntry
    {
        public string unit_id;
        public string name;
        public string ability;
        public int unlock_chapter;
        public string CombatAbility => string.IsNullOrEmpty(ability) ? unit_id : ability;
        public string rarity;
        public bool TacticalSupport => unit_id is "oveja_sanadora" or "garza_cartografa" or "salamandra_cristal";
        public string special_mechanic;
        public float adjacent_attack_speed_bonus;
        public float base_health;
        public float BaseHealth => base_health > 0 ? base_health : 99f;
        public float base_damage;
        public float attack_interval;
        public float attack_range;
        public float boss_damage_multiplier;
        public float aoe_radius;
        public float slow_factor;
        public float slow_duration;
        public float mana_generation_amount;
        public float mana_generation_interval;
        public int chain_bounces;
        public float chain_damage_falloff;
        public int stun_every_n_hits;
        public float stun_duration;
        public float stun_radius;
        public float execute_hp_threshold;
        public float execute_damage_multiplier;
    }
}
