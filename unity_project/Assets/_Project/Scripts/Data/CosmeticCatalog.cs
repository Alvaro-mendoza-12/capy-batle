using System;
using System.Collections.Generic;
using UnityEngine;

namespace CapyMergeDefense.Data
{
    public enum CosmeticCategory
    {
        Skin = 0,
        Hat = 1,
        Vfx = 2,
        Emote = 3,
        Frame = 4,
        RefugeDecor = 5
    }

    public readonly struct CosmeticItemSpec
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;
        public readonly CosmeticCategory Category;
        public readonly string Rarity; // Common, Rare, Epic, Legendary
        public readonly int Price;
        public readonly bool UsesGems; // false = Free Gold, true = Playable Gems
        public readonly string ArtResource; // Resources path under CapyV2/ or CapyStory/
        public readonly string EmoteText;   // Optional speech text for Emotes
        public readonly Color AccentColor;

        public CosmeticItemSpec(string id, string name, string description, CosmeticCategory category,
            string rarity, int price, bool usesGems, string artResource, Color accentColor, string emoteText = "")
        {
            Id = id;
            Name = name;
            Description = description;
            Category = category;
            Rarity = rarity;
            Price = price;
            UsesGems = usesGems;
            ArtResource = artResource;
            AccentColor = accentColor;
            EmoteText = emoteText;
        }
    }

    /// <summary>
    /// Ethical 18-item Commercial Cosmetic Boutique catalog across 6 categories.
    /// Zero Pay-to-Win combat stats and zero monetized loot-box randomness.
    /// </summary>
    public static class CosmeticCatalog
    {
        public static readonly CosmeticItemSpec[] Items =
        {
            // --- 1. SKINS DE CAPIBARA (4) ---
            new CosmeticItemSpec(
                "skin_moon_archer", "Arquero de la Luna",
                "Aspecto lunar animado con capa nocturna para el Arquero de Bambú en combate y vitrina.",
                CosmeticCategory.Skin, "Epic", 180, true, "CapyV2/Anims/capi_archer_moon_idle",
                new Color32(126, 214, 255, 255)),
            new CosmeticItemSpec(
                "skin_samurai", "Capi Samurái del Junco",
                "Armadura esmeralda de bambú dorado, bufanda carmesí y katana reluciente para tu guardián.",
                CosmeticCategory.Skin, "Epic", 240, true, "CapyV2/Cosmetics/skin_samurai",
                new Color32(108, 224, 168, 255)),
            new CosmeticItemSpec(
                "skin_astral", "Capi Explorador Astral",
                "Túnica estelar índigo con constelaciones doradas y farol de cristal aguamarina.",
                CosmeticCategory.Skin, "Legendary", 320, true, "CapyV2/Cosmetics/skin_astral",
                new Color32(196, 122, 255, 255)),
            new CosmeticItemSpec(
                "skin_pirate", "Capi Capitán Termal",
                "Tricornio azul marino con pluma de yuzu, abrigo turquesa y catalejo de capitán.",
                CosmeticCategory.Skin, "Rare", 1400, false, "CapyV2/Cosmetics/skin_pirate",
                new Color32(72, 214, 255, 255)),

            // --- 2. SOMBREROS Y ACCESORIOS (3) ---
            new CosmeticItemSpec(
                "hat_yuzu_crown", "Corona de Yuzu Real",
                "Corona áurea engastada con fruto de yuzu y esmeraldas portada sobre la cabeza de Capi en el Refugio.",
                CosmeticCategory.Hat, "Epic", 140, true, "CapyV2/Cosmetics/hat_yuzu_crown",
                new Color32(255, 211, 90, 255)),
            new CosmeticItemSpec(
                "hat_lotus_leaf", "Sombrero Hoja de Loto",
                "Hoja esmeralda de manantial con flor de loto rosada y gota de rocío termal.",
                CosmeticCategory.Hat, "Common", 650, false, "CapyV2/Cosmetics/hat_lotus_leaf",
                new Color32(110, 232, 168, 255)),
            new CosmeticItemSpec(
                "hat_novvin_shades", "Gafas de Sol Novvin",
                "Lentes cristalinos aguamarina con montura dorada y destello estelar en el Lobby.",
                CosmeticCategory.Hat, "Rare", 950, false, "CapyV2/Cosmetics/hat_novvin_shades",
                new Color32(43, 224, 216, 255)),

            // --- 3. EFECTOS VISUALES DE FUSIÓN Y COMBATE (3) ---
            new CosmeticItemSpec(
                "vfx_sakura_petals", "Estela Pétalos de Cerezo",
                "Tus fusiones, Fusión Suprema y golpes críticos estallan en pétalos rosa-oro.",
                CosmeticCategory.Vfx, "Rare", 110, true, "CapyV2/Props/PropPetals",
                new Color32(255, 162, 212, 255)),
            new CosmeticItemSpec(
                "vfx_novvin_aurora", "Destello Aurora Novvin",
                "Anillos eléctricos aguamarina y chispas armónicas en cada fusión de tablero.",
                CosmeticCategory.Vfx, "Epic", 160, true, "CapyV2/VFX/ProjLightning",
                new Color32(43, 224, 216, 255)),
            new CosmeticItemSpec(
                "vfx_solar_flare", "Llamarada Solar Dorada",
                "Explosión solar incandescente en fusiones de rango alto y victorias.",
                CosmeticCategory.Vfx, "Legendary", 220, true, "CapyV2/VFX/ProjSolar",
                new Color32(255, 198, 62, 255)),

            // --- 4. EMOTES INTERACTIVOS (3) ---
            new CosmeticItemSpec(
                "emote_yuzu_happy", "Emote: ¡Yuzu Feliz!",
                "Muestra una burbuja radiante con corazones y melodía alegre al saludar en el Refugio.",
                CosmeticCategory.Emote, "Common", 450, false, "CapyV2/Cosmetics/hat_yuzu_crown",
                new Color32(255, 206, 86, 255), "¡Yuzu feliz! ♥"),
            new CosmeticItemSpec(
                "emote_charge", "Emote: ¡A la Carga!",
                "Grito de ánimo dorado con estandarte del santuario para motivar a tus defensores.",
                CosmeticCategory.Emote, "Rare", 800, false, "CapyV2/UI/IconBoss",
                new Color32(236, 110, 76, 255), "¡A la carga, equipo! ★"),
            new CosmeticItemSpec(
                "emote_thermal_nap", "Emote: Siesta Termal",
                "Burbuja relajante de vapor termal y estrellitas para disfrutar en Aguas de Junco.",
                CosmeticCategory.Emote, "Rare", 90, true, "CapyV2/Props/PropLotus",
                new Color32(118, 228, 255, 255), "Zzz... termas tibias ♪"),

            // --- 5. MARCOS DE PERFIL (3) ---
            new CosmeticItemSpec(
                "frame_bamboo_laurel", "Marco Laureles de Bambú",
                "Aro circular tallado en bambú esmeralda y hojas de yuzu alrededor de tu Medallón.",
                CosmeticCategory.Frame, "Common", 700, false, "CapyV2/Cosmetics/frame_bamboo_laurel",
                new Color32(108, 224, 168, 255)),
            new CosmeticItemSpec(
                "frame_frost_crystal", "Marco Cristal de Escarcha",
                "Aro facetado de hielo reluciente visible en tu ficha de Lobby y Perfil de Guardián.",
                CosmeticCategory.Frame, "Epic", 150, true, "CapyV2/Cosmetics/frame_frost_crystal",
                new Color32(118, 228, 255, 255)),
            new CosmeticItemSpec(
                "frame_solar_crown", "Marco Corona Solar",
                "Aro legendario de rayos dorados, turquesas y corona real sobre tu Medallón.",
                CosmeticCategory.Frame, "Legendary", 280, true, "CapyV2/Cosmetics/frame_solar_crown",
                new Color32(255, 211, 90, 255)),

            // --- 6. DECORACIONES DEL REFUGIO (2) ---
            new CosmeticItemSpec(
                "decor_lantern_pond", "Fuente de Linternas",
                "Instala linternas de loto doradas flotando con brillo suave sobre el manantial del Lobby.",
                CosmeticCategory.RefugeDecor, "Rare", 1200, false, "CapyV2/Cosmetics/decor_lantern_pond",
                new Color32(255, 198, 92, 255)),
            new CosmeticItemSpec(
                "decor_torii_arch", "Arco Torii del Manantial",
                "Coloca un arco Torii bermellón con cerezos en flor y faroles encendidos en tu Refugio.",
                CosmeticCategory.RefugeDecor, "Legendary", 260, true, "CapyV2/Cosmetics/decor_torii_arch",
                new Color32(236, 110, 76, 255))
        };

        public static string CategoryTitle(CosmeticCategory cat) => cat switch
        {
            CosmeticCategory.Skin => "Skins",
            CosmeticCategory.Hat => "Sombreros",
            CosmeticCategory.Vfx => "Efectos",
            CosmeticCategory.Emote => "Emotes",
            CosmeticCategory.Frame => "Marcos",
            CosmeticCategory.RefugeDecor => "Refugio",
            _ => "Cosméticos"
        };

        public static bool TryGet(string id, out CosmeticItemSpec spec)
        {
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].Id == id)
                {
                    spec = Items[i];
                    return true;
                }
            }
            spec = default;
            return false;
        }

        public static List<CosmeticItemSpec> ByCategory(CosmeticCategory cat)
        {
            var result = new List<CosmeticItemSpec>(6);
            for (int i = 0; i < Items.Length; i++)
                if (Items[i].Category == cat) result.Add(Items[i]);
            return result;
        }

        public static bool Owns(PlayerSavePayload profile, string id)
        {
            if (profile == null || string.IsNullOrEmpty(id)) return false;
            if (id == "skin_moon_archer" && profile.localContent?.ownsMoonArcher == true) return true;
            return profile.commercial?.ownedCosmetics != null && profile.commercial.ownedCosmetics.Contains(id);
        }

        public static int OwnedCount(PlayerSavePayload profile)
        {
            if (profile == null) return 0;
            int count = 0;
            for (int i = 0; i < Items.Length; i++)
                if (Owns(profile, Items[i].Id)) count++;
            return count;
        }

        public static string EquippedForCategory(PlayerSavePayload profile, CosmeticCategory cat)
        {
            if (profile?.commercial == null) return "";
            return cat switch
            {
                CosmeticCategory.Skin => !string.IsNullOrEmpty(profile.commercial.equippedBoutiqueSkinId)
                    ? profile.commercial.equippedBoutiqueSkinId
                    : (profile.localContent?.equipsMoonArcher == true ? "skin_moon_archer" : ""),
                CosmeticCategory.Hat => profile.commercial.equippedHatId ?? "",
                CosmeticCategory.Vfx => profile.commercial.equippedVfxId ?? "",
                CosmeticCategory.Emote => profile.commercial.equippedEmoteId ?? "",
                CosmeticCategory.Frame => profile.commercial.equippedFrameId ?? "",
                CosmeticCategory.RefugeDecor => profile.commercial.equippedRefugeDecorId ?? "",
                _ => ""
            };
        }

        public static bool IsEquipped(PlayerSavePayload profile, string id)
        {
            if (!TryGet(id, out var spec)) return false;
            if (id == "skin_moon_archer" && profile?.localContent?.equipsMoonArcher == true) return true;
            return EquippedForCategory(profile, spec.Category) == id;
        }

        public static bool TryPurchase(PlayerSavePayload profile, string id)
        {
            if (profile == null || !TryGet(id, out var spec)) return false;
            if (Owns(profile, id)) return false;
            profile.commercial ??= new CommercialProgress();
            profile.commercial.ownedCosmetics ??= new List<string>();
            profile.localContent ??= new LocalContentProgress();

            if (spec.UsesGems)
            {
                if (profile.gems < spec.Price) return false;
                profile.gems -= spec.Price;
            }
            else
            {
                if (profile.gold < spec.Price) return false;
                profile.gold -= spec.Price;
            }

            if (!profile.commercial.ownedCosmetics.Contains(id))
                profile.commercial.ownedCosmetics.Add(id);
            if (id == "skin_moon_archer")
                profile.localContent.ownsMoonArcher = true;

            SetEquipped(profile, spec, equip: true);
            string currency = spec.UsesGems ? $"{spec.Price} gemas" : $"{spec.Price:N0} oro";
            LocalContentRules.Record(profile.localContent, $"Boutique: {spec.Name} · −{currency}");
            return true;
        }

        public static bool ToggleEquip(PlayerSavePayload profile, string id)
        {
            if (profile == null || !TryGet(id, out var spec) || !Owns(profile, id)) return false;
            bool currently = IsEquipped(profile, id);
            SetEquipped(profile, spec, equip: !currently);
            return true;
        }

        private static void SetEquipped(PlayerSavePayload profile, CosmeticItemSpec spec, bool equip)
        {
            profile.commercial ??= new CommercialProgress();
            profile.localContent ??= new LocalContentProgress();
            string val = equip ? spec.Id : "";
            switch (spec.Category)
            {
                case CosmeticCategory.Skin:
                    if (spec.Id == "skin_moon_archer")
                    {
                        profile.localContent.equipsMoonArcher = equip;
                        if (equip) profile.commercial.equippedBoutiqueSkinId = "";
                    }
                    else
                    {
                        profile.commercial.equippedBoutiqueSkinId = val;
                        if (equip) profile.localContent.equipsMoonArcher = false;
                    }
                    break;
                case CosmeticCategory.Hat:
                    profile.commercial.equippedHatId = val;
                    break;
                case CosmeticCategory.Vfx:
                    profile.commercial.equippedVfxId = val;
                    break;
                case CosmeticCategory.Emote:
                    profile.commercial.equippedEmoteId = val;
                    break;
                case CosmeticCategory.Frame:
                    profile.commercial.equippedFrameId = val;
                    break;
                case CosmeticCategory.RefugeDecor:
                    profile.commercial.equippedRefugeDecorId = val;
                    break;
            }
        }
    }
}
