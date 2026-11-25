using System;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public sealed class UnitCatalog
    {
        public int max_merge_rank = 6;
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
        public string heroClass;
        public string signatureId;
        public string signatureTitle;
        public string signatureSummary;
        public string special_mechanic;
        public float adjacent_attack_speed_bonus;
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

        public string ResolvedHeroClass()
        {
            if (!string.IsNullOrWhiteSpace(heroClass)) return heroClass.Trim();
            return unit_id switch
            {
                "capi_archer" or "coati" or "fenec" or "lince" or "colibri" or "liebre_artica" => "Tirador",
                "capi_pyro" or "capi_rock" or "armadillo" or "erizo" => "Artillero",
                "capi_frost" or "nutria_marina" or "buho_nival" or "capi_lightning" or "capi_solar_valkyrie" => "Conjurador",
                "capi_seismic_golem" or "bisonte" or "panda_gigante" or "tejon" or "tortuga" => "Guardián",
                "capi_wind_totem" or "panda_rojo" => "Bardo",
                "capi_alchemist" or "mapache" or "iguana" or "ajolote" => "Alquimista",
                _ => adjacent_attack_speed_bonus > 0 ? "Bardo" : mana_generation_amount > 0 ? "Alquimista" : "Tirador"
            };
        }

        public string ResolvedSignatureTitle()
        {
            if (!string.IsNullOrWhiteSpace(signatureTitle)) return signatureTitle;
            return unit_id switch
            {
                "capi_archer" => "Flecha Doble de Bambú",
                "capi_pyro" => "Yuzu Piroclástico",
                "capi_frost" => "Cero Profundo",
                "capi_wind_totem" => "Melodía del Junco",
                "capi_alchemist" => "Destilado Termal",
                "capi_lightning" => "Cadena Voltaica",
                "capi_seismic_golem" => "Pulso Sísmico",
                "capi_solar_valkyrie" => "Juicio Solar",
                "nutria_marina" => "Orbe de Marea",
                "fenec" => "Francotirador Solar",
                "liebre_artica" => "Dardo Ventisca",
                "panda_rojo" => "Danza del Sauce",
                "armadillo" => "Caparazón Rebote",
                "mapache" => "Tónico Rápido",
                "colibri" => "Cadencia Zumbido",
                "tejon" => "Garra del Trueno",
                "bisonte" => "Estampida",
                "buho_nival" => "Nova Invernal",
                "coati" => "Virote Perforajefes",
                "iguana" => "Ácido Termal",
                "tortuga" => "Bastión de Jade",
                "ajolote" => "Bruma Curativa",
                "lince" => "Marca de Tormenta",
                "panda_gigante" => "Guardián Ancestral",
                "erizo" => "Púas Piroclásticas",
                _ => "Instinto del Refugio"
            };
        }

        public string ResolvedSignatureSummary()
        {
            if (!string.IsNullOrWhiteSpace(signatureSummary)) return signatureSummary;
            return !string.IsNullOrWhiteSpace(special_mechanic)
                ? special_mechanic
                : "Ataque táctico del escuadrón.";
        }
    }
}
