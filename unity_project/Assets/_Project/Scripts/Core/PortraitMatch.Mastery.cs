using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Long-Term Vertical & Horizontal Progression Engine (v1.5.1):
    /// - 6 Permanent Sanctuary Mastery Talents (Lv 0..25 each = 150 total levels, polynomial Gold sink Base * (L+1)^1.85).
    /// - 4 Star-Unlocked Sanctuary Relics (12★, 30★, 60★, 100★ from Campaign Map stars) providing distinct build perks.
    /// Auto-loads Codex's illustrated Relic icons from CapyStory/Lodge/Relic0..3 when available.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        internal const int MasteryCount = 6;
        internal const int MasteryMaxLevel = 25;
        internal const int RelicCount = 4;

        private static readonly string[] MasteryTitles =
        {
            "Fuerza del Manantial",
            "Cadencia de Bambú",
            "Flujo Arcano",
            "Fortuna Dorada",
            "Cristal Sagrado",
            "Maestría de Fusión"
        };

        private static readonly string[] MasteryDescs =
        {
            "+4% daño global por nivel",
            "+2,5% vel. ataque global por nivel",
            "+3 maná inicial por batalla",
            "+6% oro en recompensas de batalla",
            "+1 vida máxima del cristal cada 5 nv",
            "+3% daño adicional en fusiones ★2+"
        };

        private static readonly long[] MasteryBaseGold = { 120, 140, 110, 130, 160, 150 };

        private static readonly string[] RelicTitles =
        {
            "Amuleto de Yuzu",
            "Lente de Escarcha",
            "Tambor Novvin",
            "Corona del Guardián"
        };

        private static readonly string[] RelicPerks =
        {
            "+15% maná por enemigos",
            "+12% vel. ataque en eventos",
            "+15% daño contra jefes",
            "+20% daño jefes y presión Liga"
        };

        private static readonly int[] RelicStarReq = { 12, 30, 60, 100 };

        private static readonly string[] RelicFallbackIcons =
        {
            "UI/IconMana", "UI/IconFestival", "UI/IconBoss", "UI/IconStar"
        };

        private RectTransform _masteryPanel;
        private Text _masteryHeader;
        private Text _nectarForgeStatus, _nectarForgeBtnLabel;
        private Button _nectarForgeButton;
        private readonly Text[] _masteryStatus = new Text[MasteryCount];
        private readonly Button[] _masteryButtons = new Button[MasteryCount];
        private readonly Text[] _masteryBtnLabels = new Text[MasteryCount];
        private readonly Button[] _relicButtons = new Button[RelicCount];
        private readonly Text[] _relicBtnLabels = new Text[RelicCount];
        private readonly Button[] _relicUpgradeButtons = new Button[RelicCount];
        private readonly Text[] _relicUpgradeLabels = new Text[RelicCount];
        private readonly Text[] _relicLevelLabels = new Text[RelicCount];

        internal bool IsVolcanoForgeEventActive =>
            Mathf.Abs(JourneyRules.Week(UtcDay())) % 5 == 3;

        internal int EquippedRelicLevel =>
            _profile != null && _profile.equippedRelic >= 0 ? PlayerProgression.RelicLevel(_profile, _profile.equippedRelic) : 1;

        internal float RelicManaKillMultiplier()
        {
            if (_profile == null || _profile.equippedRelic != 0) return 1f;
            int lv = PlayerProgression.RelicLevel(_profile, 0);
            return 1.15f + (lv - 1) * 0.02f;
        }

        internal float RelicDefenderMaxHpBonus()
        {
            if (_profile == null || _profile.equippedRelic != 3) return 0f;
            int lv = PlayerProgression.RelicLevel(_profile, 3);
            return (lv - 1) * 4f;
        }

        internal static long MasteryGoldCost(int talentIdx, int currentLevel)
        {
            long baseCost = (uint)talentIdx < MasteryBaseGold.Length ? MasteryBaseGold[talentIdx] : 140L;
            return (long)Math.Ceiling(baseCost * Math.Pow(currentLevel + 1, 1.85));
        }

        internal static int MasteryEssenceCost(int currentLevel) =>
            currentLevel >= 10 && currentLevel % 5 == 0 ? 1 + (currentLevel - 10) / 5 : 0;

        internal int MasteryLevel(int idx)
        {
            if (_profile?.masteryLevels == null || (uint)idx >= (uint)_profile.masteryLevels.Length) return 0;
            return Mathf.Clamp(_profile.masteryLevels[idx], 0, MasteryMaxLevel);
        }

        internal float MasteryGlobalDamageMultiplier()
        {
            float m = 1f + MasteryLevel(0) * 0.04f;
            if (_profile != null && _profile.equippedRelic == 3 && IsBossWave)
                m *= 1.20f + (PlayerProgression.RelicLevel(_profile, 3) - 1) * 0.03f;
            else if (_profile != null && _profile.equippedRelic == 2 && IsBossWave)
                m *= 1.15f + (PlayerProgression.RelicLevel(_profile, 2) - 1) * 0.025f;
            int w = _profile?.localContent?.equippedWeapon ?? -1;
            if (w >= 0 && w < LocalContentRules.Weapons.Length && LocalContentRules.OwnsWeapon(_profile.localContent, w))
            {
                var spec = LocalContentRules.Weapons[w];
                if (spec.DamageBonus > 0f) m *= 1f + spec.DamageBonus;
                if (spec.BossDamageBonus > 0f && IsBossWave) m *= 1f + spec.BossDamageBonus;
            }
            return m;
        }

        internal float MasteryGlobalSpeedBonus()
        {
            float bonus = MasteryLevel(1) * 0.025f;
            if (_profile != null && _profile.equippedRelic == 1 &&
                (_mode == DefenseMode.Frost || _mode == DefenseMode.Jungle || _mode == DefenseMode.Desert || _mode == DefenseMode.Flood || _mode == DefenseMode.Campaign))
                bonus += 0.12f + (PlayerProgression.RelicLevel(_profile, 1) - 1) * 0.015f;
            int w = _profile?.localContent?.equippedWeapon ?? -1;
            if (w >= 0 && w < LocalContentRules.Weapons.Length && LocalContentRules.OwnsWeapon(_profile.localContent, w))
                bonus += LocalContentRules.Weapons[w].SpeedBonus;
            return bonus;
        }

        internal int MasteryStartingManaBonus()
        {
            int bonus = MasteryLevel(2) * 3;
            int w = _profile?.localContent?.equippedWeapon ?? -1;
            if (w >= 0 && w < LocalContentRules.Weapons.Length && LocalContentRules.OwnsWeapon(_profile.localContent, w))
                bonus += LocalContentRules.Weapons[w].StartingManaBonus;
            return bonus;
        }
        internal float MasteryGoldMultiplier() => 1f + MasteryLevel(3) * 0.06f;
        internal int MasteryBonusCrystalLives() => MasteryLevel(4) / 5;
        internal float MasteryMergeDamageBonus() => MasteryLevel(5) * 0.03f;

        private void CreateMasteryTab(RectTransform campBody)
        {
            _masteryPanel = Rect("Maestría y Reliquias", campBody, Vector2.zero, Vector2.zero);
            _masteryHeader = Label("ResumenMaestria", _masteryPanel, "", new Vector2(0, 476), new Vector2(910, 56), 29, GoldStar, true);

            var list = VerticalHubList(_masteryPanel, "Lista Maestría", new Vector2(0, -138), new Vector2(952, 1140), 2060);

            // 0. Orchard Nectar Forge (Endgame Fruit + Gold -> Golden Nectar converter!)
            var forgeCard = HubCard("Forja de Néctar", list, new Vector2(0, -104), new Vector2(924, 186), HubSlate, HubAccent);
            forgeCard.anchorMin = forgeCard.anchorMax = new Vector2(0.5f, 1f);
            forgeCard.anchoredPosition = new Vector2(0, -104);
            AddV2Icon(forgeCard, "UI/IconHeart", new Vector2(-386, 0), new Vector2(84, 84));
            var forgeTitle = Label("TituloForja", forgeCard, "Forja del Huerto · Néctar Dorado", new Vector2(-84, 46), new Vector2(500, 44), 29, GoldStar, true);
            forgeTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(forgeTitle, PlumInk, 2);
            _nectarForgeStatus = Label("EstadoForja", forgeCard, "", new Vector2(-84, -20), new Vector2(500, 74), 20, Parchment);
            _nectarForgeStatus.alignment = TextAnchor.MiddleLeft;
            _nectarForgeButton = MakeButton("Forjar Néctar Dorado", forgeCard, new Vector2(310, 0), new Vector2(246, 94),
                Moss, () => CraftNectarFromOrchard(), out _nectarForgeBtnLabel);
            _nectarForgeBtnLabel.resizeTextMaxSize = 24;

            // 1. 4 Star-Unlocked & Upgradeable Sanctuary Relics (Lv 1 -> 10 using Fruits + Nectar + Gold!)
            var relicSection = HubCard("Reliquias del Santuario", list, new Vector2(0, -490), new Vector2(924, 548), HubSlate, HubAmber);
            relicSection.anchorMin = relicSection.anchorMax = new Vector2(0.5f, 1f);
            relicSection.anchoredPosition = new Vector2(0, -490);
            Label("TituloReliquias", relicSection, "Reliquias del Santuario · Equipar y Forjar (Nv. 1–10)", new Vector2(0, 226), new Vector2(870, 50), 32, Cream, true);

            for (int i = 0; i < RelicCount; i++)
            {
                int rIdx = i;
                int col = i % 2;
                int row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -220 : 220, 78 - row * 224);
                var cell = HubCard("Reliquia_" + i, relicSection, pos, new Vector2(416, 206), HubCoal, i == 3 ? HubAmber : HubAccent);
                Texture2D iconTex = StoryImage("Lodge/Relic" + i) ?? V2Tex(RelicFallbackIcons[i]);
                var icon = AddArt(Rect("IconoReliquia", cell, new Vector2(-148, 36), new Vector2(74, 74)), iconTex, Color.white);
                icon.preserveAspect = true;
                var title = Label("NombreReliquia", cell, RelicTitles[i], new Vector2(46, 62), new Vector2(276, 36), 24, Cream, true);
                title.alignment = TextAnchor.MiddleLeft;
                _relicLevelLabels[i] = Label("EfectoReliquia", cell, RelicPerks[i], new Vector2(46, 20), new Vector2(276, 44), 19, NovvinAqua);
                _relicLevelLabels[i].alignment = TextAnchor.MiddleLeft;

                _relicButtons[i] = MakeButton("Equipar reliquia " + i, cell, new Vector2(-94, -56), new Vector2(182, 58),
                    DeepTeal, () => EquipRelic(rIdx), out _relicBtnLabels[i]);
                _relicBtnLabels[i].resizeTextMaxSize = 22;

                _relicUpgradeButtons[i] = MakeButton("Mejorar reliquia " + i, cell, new Vector2(96, -56), new Vector2(188, 58),
                    Moss, () => UpgradeRelicAction(rIdx), out _relicUpgradeLabels[i]);
                _relicUpgradeLabels[i].resizeTextMaxSize = 19;
            }

            // 2. 6 Permanent Mastery Talents (vertical list of rich cards)
            for (int i = 0; i < MasteryCount; i++)
            {
                int tIdx = i;
                float y = -880 - i * 192;
                var card = HubCard("Talento_" + i, list, new Vector2(0, y), new Vector2(924, 172), HubSlate, HubAccent);
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0, y);

                var title = Label("NombreTalento", card, MasteryTitles[i], new Vector2(-128, 42), new Vector2(580, 44), 32, Cream, true);
                title.alignment = TextAnchor.MiddleLeft;
                var desc = Label("DescTalento", card, MasteryDescs[i], new Vector2(-128, -4), new Vector2(580, 38), 23, Parchment);
                desc.alignment = TextAnchor.MiddleLeft;
                _masteryStatus[i] = Label("NivelTalento", card, "", new Vector2(-128, -48), new Vector2(580, 36), 24, NovvinAqua, true);
                _masteryStatus[i].alignment = TextAnchor.MiddleLeft;

                _masteryButtons[i] = MakeButton("Subir talento " + i, card, new Vector2(304, 0), new Vector2(264, 92),
                    Moss, () => UpgradeMasteryTalent(tIdx), out _masteryBtnLabels[i]);
                _masteryBtnLabels[i].resizeTextMaxSize = 26;
            }

            _masteryPanel.gameObject.SetActive(false);
        }

        private void RefreshMasteryTab()
        {
            if (_masteryPanel == null || _profile == null) return;
            _profile.gold = _economy.permanentGold;
            int stars = JourneyRules.Stars(_profile.journey);
            int totalMastery = 0;
            for (int i = 0; i < MasteryCount; i++) totalMastery += MasteryLevel(i);
            int nectar = _profile.commercial?.ascensionNectar ?? 0;
            int fruits = _profile.journey?.food ?? 0;
            bool volcanoDiscount = IsVolcanoForgeEventActive;
            _masteryHeader.text = $"Maestría {totalMastery}/{MasteryCount * MasteryMaxLevel} · {stars}★ · Frutas {fruits} · Néctar {nectar} · Esenc. {_profile.evolutionEssence}";

            if (_nectarForgeStatus != null && _nectarForgeButton != null)
            {
                long nGold = PlayerProgression.NectarCraftGoldCost(volcanoDiscount);
                bool canCraft = PlayerProgression.CanCraftNectar(_profile, volcanoDiscount);
                string evtTag = volcanoDiscount ? " (-20% Forja Volcán)" : "";
                _nectarForgeStatus.text = $"Convierte {PlayerProgression.NectarCraftFruitCost} Frutas + {nGold} Oro{evtTag} → +1 Néctar Dorado\nUsado para Reliquias Nv. 3–10 y Evolución Etapa V · Saldo: {nectar}";
                _nectarForgeButton.interactable = canCraft;
                _nectarForgeButton.transition = Selectable.Transition.None;
                ApplyButtonSkin(_nectarForgeButton, canCraft ? "BtnGold" : "TabInactive",
                    canCraft ? Color.white : new Color32(180, 184, 210, 220), darkText: canCraft);
                _nectarForgeBtnLabel.text = canCraft ? "Forjar +1\nNéctar" : $"{PlayerProgression.NectarCraftFruitCost} frut.\n{nGold} oro";
            }

            for (int i = 0; i < RelicCount; i++)
            {
                bool unlocked = stars >= RelicStarReq[i];
                bool equipped = _profile.equippedRelic == i;
                int rLv = PlayerProgression.RelicLevel(_profile, i);
                bool maxed = rLv >= PlayerProgression.RelicMaxLevel;

                if (_relicLevelLabels[i] != null)
                    _relicLevelLabels[i].text = $"Nv. {rLv}/{PlayerProgression.RelicMaxLevel} · {RelicPerkScaledLabel(i, rLv)}";

                _relicButtons[i].interactable = unlocked && !equipped;
                _relicButtons[i].transition = Selectable.Transition.None;
                ApplyButtonSkin(_relicButtons[i], equipped ? "BtnGold" : unlocked ? "BtnJade" : "TabInactive",
                    unlocked || equipped ? Color.white : new Color32(178, 178, 200, 215), darkText: equipped);
                _relicBtnLabels[i].text = equipped ? "Equipada"
                    : unlocked ? "Equipar"
                    : $"{RelicStarReq[i]}★";

                if (_relicUpgradeButtons[i] != null)
                {
                    int fCost = PlayerProgression.RelicUpgradeFruitCost(rLv);
                    int nCost = PlayerProgression.RelicUpgradeNectarCost(rLv);
                    bool canUp = PlayerProgression.CanUpgradeRelic(_profile, i, stars, RelicStarReq[i], volcanoDiscount);
                    _relicUpgradeButtons[i].interactable = canUp;
                    _relicUpgradeButtons[i].transition = Selectable.Transition.None;
                    ApplyButtonSkin(_relicUpgradeButtons[i], maxed ? "BtnGold" : canUp ? "BtnJade" : "TabInactive",
                        canUp || maxed ? Color.white : new Color32(176, 180, 206, 215), darkText: maxed);
                    _relicUpgradeLabels[i].text = !unlocked ? "Bloqueada"
                        : maxed ? "Nv. MÁX"
                        : nCost > 0 ? $"Forjar ({fCost}f+{nCost}n)" : $"Forjar ({fCost}f)";
                }
            }

            for (int i = 0; i < MasteryCount; i++)
            {
                int lv = MasteryLevel(i);
                bool maxed = lv >= MasteryMaxLevel;
                long goldCost = MasteryGoldCost(i, lv);
                int essCost = MasteryEssenceCost(lv);
                _masteryStatus[i].text = maxed
                    ? $"Nivel MÁX ({MasteryMaxLevel}/{MasteryMaxLevel})"
                    : $"Nivel {lv}/{MasteryMaxLevel}  ·  Siguiente: {goldCost:N0} oro" + (essCost > 0 ? $" + {essCost} esenc." : "");
                bool canAfford = !maxed && _profile.gold >= goldCost && _profile.evolutionEssence >= essCost;
                _masteryButtons[i].interactable = canAfford;
                _masteryButtons[i].transition = Selectable.Transition.None;
                ApplyButtonSkin(_masteryButtons[i], maxed ? "BtnGold" : canAfford ? "BtnJade" : "TabInactive",
                    canAfford || maxed ? Color.white : new Color32(180, 180, 204, 215), darkText: maxed);
                _masteryBtnLabels[i].text = maxed ? "Máximo" : $"Subir ({goldCost:N0})";
            }
        }

        private static string RelicPerkScaledLabel(int idx, int lv) => idx switch
        {
            0 => $"+{15 + (lv - 1) * 2}% maná por bajas",
            1 => $"+{12 + (lv - 1) * 1.5f:0.#}% vel. ataque",
            2 => $"+{15 + (lv - 1) * 2.5f:0.#}% daño a jefes",
            _ => $"+{20 + (lv - 1) * 3}% jefes · +{(lv - 1) * 4} HP"
        };

        internal bool CraftNectarFromOrchard()
        {
            if (_playing || _profile == null) return false;
            _profile.gold = _economy.permanentGold;
            if (!PlayerProgression.TryCraftNectar(_profile, IsVolcanoForgeEventActive)) return false;
            _economy.permanentGold = _profile.gold;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_upgrade", 0.88f, 0.05f);
            RefreshMasteryTab();
            RefreshCamp();
            RefreshHud();
            return true;
        }

        internal bool UpgradeRelicAction(int idx)
        {
            if (_playing || _profile == null || (uint)idx >= RelicCount) return false;
            _profile.gold = _economy.permanentGold;
            int stars = JourneyRules.Stars(_profile.journey);
            if (!PlayerProgression.TryUpgradeRelic(_profile, idx, stars, RelicStarReq[idx], IsVolcanoForgeEventActive))
                return false;
            _economy.permanentGold = _profile.gold;
            GrantSeasonXp(35);
            SaveProfile();
            _audioManager?.PlaySfx("sfx_talent_up", 0.92f, 0.05f);
            RefreshMasteryTab();
            RefreshCamp();
            RefreshHud();
            return true;
        }

        internal void UpgradeMasteryTalent(int idx)
        {
            if (_playing || _profile == null || (uint)idx >= MasteryCount) return;
            if (_profile.masteryLevels == null || _profile.masteryLevels.Length != MasteryCount)
                _profile.masteryLevels = new int[MasteryCount];
            int lv = _profile.masteryLevels[idx];
            if (lv >= MasteryMaxLevel) return;
            long goldCost = MasteryGoldCost(idx, lv);
            int essCost = MasteryEssenceCost(lv);
            if (_profile.gold < goldCost || _profile.evolutionEssence < essCost) return;

            _profile.gold -= goldCost;
            _profile.evolutionEssence -= essCost;
            _profile.masteryLevels[idx] = lv + 1;
            _economy.permanentGold = _profile.gold;
            GrantSeasonXp(25);
            SaveProfile();
            _audioManager?.PlaySfx("sfx_talent_up", 0.90f, 0.04f);
            RefreshMasteryTab();
            RefreshCamp();
            RefreshHud();
        }

        internal void EquipRelic(int idx)
        {
            if (_playing || _profile == null || (uint)idx >= RelicCount) return;
            if (JourneyRules.Stars(_profile.journey) < RelicStarReq[idx]) return;
            _profile.equippedRelic = idx;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_talent_up", 0.85f, 0.06f);
            RefreshMasteryTab();
        }
    }
}
