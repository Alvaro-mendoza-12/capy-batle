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
        private readonly Text[] _masteryStatus = new Text[MasteryCount];
        private readonly Button[] _masteryButtons = new Button[MasteryCount];
        private readonly Text[] _masteryBtnLabels = new Text[MasteryCount];
        private readonly Button[] _relicButtons = new Button[RelicCount];
        private readonly Text[] _relicBtnLabels = new Text[RelicCount];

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
            if (_profile != null && _profile.equippedRelic == 3 && IsBossWave) m *= 1.20f;
            else if (_profile != null && _profile.equippedRelic == 2 && IsBossWave) m *= 1.15f;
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
                (_mode == DefenseMode.Frost || _mode == DefenseMode.Jungle || _mode == DefenseMode.Desert || _mode == DefenseMode.Flood))
                bonus += 0.12f;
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
            _masteryHeader = Label("ResumenMaestria", _masteryPanel, "", new Vector2(0, 476), new Vector2(910, 56), 31, GoldStar, true);

            var list = VerticalHubList(_masteryPanel, "Lista Maestría", new Vector2(0, -138), new Vector2(952, 1140), 1780);

            // 1. 4 Star-Unlocked Sanctuary Relics (2x2 grid at top of scroll list)
            var relicSection = HubCard("Reliquias del Santuario", list, new Vector2(0, -252), new Vector2(924, 488), HubSlate, HubAmber);
            relicSection.anchorMin = relicSection.anchorMax = new Vector2(0.5f, 1f);
            relicSection.anchoredPosition = new Vector2(0, -252);
            Label("TituloReliquias", relicSection, "Reliquias del Santuario · Por estrellas", new Vector2(0, 196), new Vector2(850, 52), 36, Cream, true);

            for (int i = 0; i < RelicCount; i++)
            {
                int rIdx = i;
                int col = i % 2;
                int row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -220 : 220, 66 - row * 194);
                var cell = HubCard("Reliquia_" + i, relicSection, pos, new Vector2(416, 174), HubCoal, i == 3 ? HubAmber : HubAccent);
                Texture2D iconTex = StoryImage("Lodge/Relic" + i) ?? V2Tex(RelicFallbackIcons[i]);
                var icon = AddArt(Rect("IconoReliquia", cell, new Vector2(-146, 14), new Vector2(78, 78)), iconTex, Color.white);
                icon.preserveAspect = true;
                var title = Label("NombreReliquia", cell, RelicTitles[i], new Vector2(48, 44), new Vector2(276, 40), 25, Cream, true);
                title.alignment = TextAnchor.MiddleLeft;
                var perk = Label("EfectoReliquia", cell, RelicPerks[i], new Vector2(48, 2), new Vector2(276, 38), 20, NovvinAqua);
                perk.alignment = TextAnchor.MiddleLeft;
                _relicButtons[i] = MakeButton("Equipar reliquia " + i, cell, new Vector2(0, -50), new Vector2(360, 56),
                    DeepTeal, () => EquipRelic(rIdx), out _relicBtnLabels[i]);
                _relicBtnLabels[i].resizeTextMaxSize = 24;
            }

            // 2. 6 Permanent Mastery Talents (vertical list of rich cards)
            for (int i = 0; i < MasteryCount; i++)
            {
                int tIdx = i;
                float y = -614 - i * 192;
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
            int stars = JourneyRules.Stars(_profile.journey);
            int totalMastery = 0;
            for (int i = 0; i < MasteryCount; i++) totalMastery += MasteryLevel(i);
            _masteryHeader.text = $"Maestría {totalMastery}/{MasteryCount * MasteryMaxLevel}  ·  {stars}★ Campaña  ·  Esencias: {_profile.evolutionEssence}";

            for (int i = 0; i < RelicCount; i++)
            {
                bool unlocked = stars >= RelicStarReq[i];
                bool equipped = _profile.equippedRelic == i;
                _relicButtons[i].interactable = unlocked && !equipped;
                _relicButtons[i].transition = Selectable.Transition.None;
                ApplyButtonSkin(_relicButtons[i], equipped ? "BtnGold" : unlocked ? "BtnJade" : "TabInactive",
                    unlocked || equipped ? Color.white : new Color32(178, 178, 200, 215), darkText: equipped);
                _relicBtnLabels[i].text = equipped ? "Equipada"
                    : unlocked ? "Equipar"
                    : $"Requiere {RelicStarReq[i]}★";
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
