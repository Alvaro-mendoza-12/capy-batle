using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private enum WorkshopDestination { Roadmap, Campaign, Orchard, Supplies, Training, Expedition, Forge }

        private RectTransform _heroUpgradePreviewModal;
        private string _inspectedHeroId;
        private bool _workshopEvolution;
        private WorkshopDestination _workshopDestination;
        private Button _workshopLevelTab, _workshopEvolutionTab, _inspUpgradeBtn, _inspEvolveBtn;
        private Text _workshopName, _workshopClass, _workshopForm, _workshopAbility, _workshopCosts;
        private Text _inspStatsCompare, _workshopHint, _workshopShortcut, _workshopLevelAction, _workshopEvoAction;
        private PortraitArtwork _workshopArt, _workshopAura;
        private readonly Text[] _workshopMetricNames = new Text[4], _workshopMetricValues = new Text[4];
        private FrameStripLibrary.Strip _workshopStrip;

        private void CreateHeroUpgradePreviewModal()
        {
            _heroUpgradePreviewModal = FullHubPage("Inspector de mejora y evolución");
            var page = _heroUpgradePreviewModal;
            AddPortraitShade(page, new Color32(20, 18, 37, 191));
            AddHeaderRibbon(page, "Entrenamiento", new Vector2(-42, 793), new Vector2(743, 119), 55);
            AddClose("Cerrar inspector de mejora", page, 448, 793, () => page.gameObject.SetActive(false));

            var showcase = HubCard("Guardián en entrenamiento", page, new Vector2(0, 563), new Vector2(942, 277), HubSlate, HubAmber);
            _workshopAura = AddArt(Rect("Aura de la forma", showcase, new Vector2(-290, 0), Vector2.one * 224),
                _pulseTexture ?? CreateRingTexture(), Color.clear);
            _workshopArt = AddArt(Rect("Forma del guardián", showcase, new Vector2(-290, 0), Vector2.one * 225), null, Color.white);
            _workshopArt.preserveAspect = true;
            _workshopArt.raycastTarget = _workshopAura.raycastTarget = false;
            _inspClassBadge = AddArt(Rect("Insignia clase inspector", showcase, new Vector2(-137, 81), Vector2.one * 55), null, Color.clear);
            _inspClassBadge.preserveAspect = true;
            _inspClassBadge.raycastTarget = false;
            _workshopClass = WorkshopText("Clasificación", showcase, new Vector2(171, 81), new Vector2(534, 55), 31, Mint);
            _workshopName = WorkshopText("Nombre de héroe", showcase, new Vector2(139, 9), new Vector2(595, 88), 46, Cream, true);
            _workshopForm = WorkshopText("Forma mostrada", showcase, new Vector2(139, -78), new Vector2(595, 65), 31, GoldStar);

            _workshopLevelTab = MakeButton("Ver entrenamiento", page, new Vector2(-235, 347), new Vector2(451, 92),
                Moss, () => SelectWorkshopView(false), out var training);
            training.text = "Subir nivel";
            _workshopEvolutionTab = MakeButton("Ver evolución", page, new Vector2(235, 347), new Vector2(451, 92),
                DeepTeal, () => SelectWorkshopView(true), out var evolution);
            evolution.text = "Evolución";

            _inspStatsCompare = WorkshopText("Cambio previsto", page, new Vector2(0, 234), new Vector2(902, 75), 43, Cream, true);
            var grid = Rect("Cambios de atributos", page, new Vector2(0, 49), new Vector2(920, 272));
            for (int i = 0; i < _workshopMetricNames.Length; i++)
            {
                var cell = Rect("Atributo " + i, grid, new Vector2(i % 2 == 0 ? -232 : 232, i / 2 == 0 ? 70 : -70), new Vector2(448, 125));
                Surface(cell, new Color32(34, 32, 56, 247)).raycastTarget = false;
                Surface(Rect("Línea", cell, new Vector2(0, -60), new Vector2(448, 4)), HubAccent).raycastTarget = false;
                _workshopMetricNames[i] = WorkshopText("Atributo", cell, new Vector2(0, 28), new Vector2(395, 45), 28, Mint);
                _workshopMetricValues[i] = WorkshopText("Valor", cell, new Vector2(0, -23), new Vector2(395, 60), 39, Cream, true);
            }
            var abilityPanel = Rect("Habilidad de la forma", page, new Vector2(0, -169), new Vector2(920, 138));
            Surface(abilityPanel, new Color32(29, 28, 48, 247)).raycastTarget = false;
            _workshopAbility = WorkshopText("Habilidad y alcance", abilityPanel, Vector2.zero, new Vector2(856, 126), 31, Cream);
            var cost = HubCard("Materiales de mejora", page, new Vector2(0, -389), new Vector2(938, 252), HubCoal, HubAccent);
            var costHeading = WorkshopText("Título del coste", cost, new Vector2(0, 77), new Vector2(844, 49), 33, GoldStar, true);
            costHeading.text = "Materiales · tienes / necesitas";
            _workshopCosts = WorkshopText("Materiales", cost, new Vector2(0, -23), new Vector2(844, 140), 30, Cream);
            _workshopHint = Label("Siguiente paso", page, "", new Vector2(0, -572), new Vector2(916, 90), 30, Mint, true);
            var actionAt = new Vector2(0, -694);
            _inspUpgradeBtn = MakeButton("Confirmar mejora de héroe", page, actionAt, new Vector2(920, 101), Saffron, ConfirmUpgradeFromInspector, out _workshopLevelAction);
            _inspEvolveBtn = MakeButton("Evolucionar desde inspector", page, actionAt, new Vector2(920, 101), Saffron, ConfirmEvolutionFromInspector, out _workshopEvoAction);
            MakeButton("Ir a conseguir recursos", page, new Vector2(0, -829), new Vector2(748, 88), DeepTeal,
                OpenMissingResourceActivityFromInspector, out _workshopShortcut);
        }

        private Text WorkshopText(string name, Transform parent, Vector2 position, Vector2 size, int fontSize, Color color, bool bold = false)
        {
            var label = Label(name, parent, "", position, size, fontSize, color, bold);
            label.alignment = TextAnchor.MiddleLeft;
            return label;
        }

        internal void OpenHeroUpgradePreviewModal(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) unitId = _collectionSelectedId ?? "capi_archer";
            if (_playing || _heroUpgradePreviewModal == null || !_catalog.ContainsKey(unitId)) return;
            _inspectedHeroId = unitId;
            _heroUpgradePreviewModal.SetAsLastSibling();
            _heroUpgradePreviewModal.gameObject.SetActive(true);
            SelectWorkshopView(false);
        }

        private void SelectWorkshopView(bool evolution)
        {
            _workshopEvolution = evolution;
            ApplyTabStyle(_workshopLevelTab, !evolution);
            ApplyTabStyle(_workshopEvolutionTab, evolution);
            _inspUpgradeBtn.gameObject.SetActive(!evolution);
            _inspEvolveBtn.gameObject.SetActive(evolution);
            RefreshHeroUpgradePreviewModal();
        }

        private void RefreshHeroUpgradePreviewModal()
        {
            if (_profile == null || !_catalog.TryGetValue(_inspectedHeroId, out var hero)) return;
            _profile.gold = _economy.permanentGold;
            var progress = PlayerProgression.Find(_profile, hero.unit_id);
            int level = progress?.level ?? 1;
            int form = Mathf.Clamp(progress?.evolutionStage ?? 0, 0, PlayerProgression.MaxEvolutionStage);
            int nextLevel = _workshopEvolution ? level : Mathf.Min(level + 1, PlayerProgression.MaxLevel);
            int nextForm = _workshopEvolution ? Mathf.Min(form + 1, PlayerProgression.MaxEvolutionStage) : form;
            bool capped = nextForm == form && nextLevel == level;
            string heroClass = hero.ResolvedHeroClass();
            _workshopName.text = hero.name;
            _workshopClass.text = $"{RarityEs(hero.rarity)} · {heroClass}";
            _workshopForm.text = $"{BattleElements.DisplayName(BattleElements.ForAbility(hero.CombatAbility))} · Forma {EvolutionStageRoman(nextForm)}";
            var badge = ClassBadgeTex(heroClass);
            _inspClassBadge.texture = badge;
            _inspClassBadge.color = badge != null ? Color.white : Color.clear;
            _workshopStrip = TryGetEvolutionStrip(hero.unit_id, nextForm) ?? _stripLib.Get(hero.unit_id + "_idle");
            _workshopArt.texture = HeroPortrait(hero.unit_id);
            _workshopArt.uvRect = WholeImage;
            _workshopAura.color = EvoAuraColors[nextForm];
            AnimateHeroWorkshop(Time.unscaledTime);
            _inspStatsCompare.text = _workshopEvolution
                ? (capped ? "Forma V · Máxima evolución" : $"Forma {EvolutionStageRoman(form)}  →  {EvolutionStageRoman(nextForm)}")
                : (capped ? $"Nv. {level} · Nivel máximo" : $"Nv. {level}  →  Nv. {nextLevel}");

            var next = new UnitProgress { unitId = hero.unit_id, level = nextLevel, evolutionStage = nextForm,
                attackTraining = progress?.attackTraining ?? 0, guardTraining = progress?.guardTraining ?? 0, heartTraining = progress?.heartTraining ?? 0 };
            SetWorkshopMetric(0, "Potencia", PlayerProgression.CalculateUnitPower(hero, progress), PlayerProgression.CalculateUnitPower(hero, next), "0");
            string ability = hero.CombatAbility;
            float baseLife = BattleElements.ForAbility(ability) == BattleElement.Stone ? 148f : hero.unit_id is "capi_archer" or "capi_wind_totem" ? 76f : 99f;
            baseLife += next.heartTraining * 5f;
            SetWorkshopMetric(1, "Vida", baseLife + PlayerProgression.DefenderMaxHealthBonus(level, form),
                baseLife + PlayerProgression.DefenderMaxHealthBonus(nextLevel, nextForm), "0");
            float trainingMultiplier = 1f + .05f * next.attackTraining;
            float firstHit = hero.base_damage * trainingMultiplier;
            if (ability == "capi_wind_totem" && hero.adjacent_attack_speed_bonus > 0)
            {
                float aura = 100f * hero.adjacent_attack_speed_bonus * trainingMultiplier;
                SetWorkshopMetric(2, "Ritmo a vecinos (%)", aura * PlayerProgression.SupportAuraMultiplier(level, form), aura * PlayerProgression.SupportAuraMultiplier(nextLevel, nextForm), "0.#");
            }
            else if (ability == "capi_alchemist")
            {
                float mana = (hero.mana_generation_amount > 0f ? hero.mana_generation_amount : 6f) * trainingMultiplier;
                SetWorkshopMetric(2, "Maná por ciclo", mana * PlayerProgression.ManaGenerationMultiplier(level, form), mana * PlayerProgression.ManaGenerationMultiplier(nextLevel, nextForm), "0.#");
            }
            else SetWorkshopMetric(2, "Daño por golpe", firstHit * PlayerProgression.TotalPowerMultiplier(level, form),
                firstHit * PlayerProgression.TotalPowerMultiplier(nextLevel, nextForm), "0.#");
            float baseInterval = hero.attack_interval > 0 ? hero.attack_interval : 1f;
            float cadence = (1 + Mathf.Max(0, form - 1) * .08f + PlayerProgression.LevelAttackSpeedBonus(level)) / baseInterval;
            float nextCadence = (1 + Mathf.Max(0, nextForm - 1) * .08f + PlayerProgression.LevelAttackSpeedBonus(nextLevel)) / baseInterval;
            if (hero.base_damage > 0) SetWorkshopMetric(3, "Ataques por segundo", cadence, nextCadence, "0.00");
            else if (ability == "capi_alchemist") SetWorkshopMetric(3, "Segundos por ciclo", hero.mana_generation_interval > 0 ? hero.mana_generation_interval : 4, hero.mana_generation_interval > 0 ? hero.mana_generation_interval : 4, "0.#");
            else { _workshopMetricNames[3].text = "Efecto"; _workshopMetricValues[3].text = "Vecinos directos"; }
            float range = (hero.attack_range > 0f ? hero.attack_range : 5.2f) + (nextForm >= 3 ? .45f : 0f);
            _workshopAbility.text = _workshopEvolution ? PlayerProgression.EvolutionPassiveDescription(nextForm) :
                $"{hero.ResolvedSignatureTitle()}{(hero.base_damage > 0 ? $" · Alcance {range:0.#} m" : "")}\n{hero.ResolvedSignatureSummary()}";

            RefreshWorkshopCosts(hero, progress, level, form, capped);
        }

        private void SetWorkshopMetric(int index, string title, float before, float after, string format)
        {
            _workshopMetricNames[index].text = title;
            string first = before.ToString(format), second = after.ToString(format);
            _workshopMetricValues[index].text = first == second ? first : $"{first} → {second}";
        }

        private void AnimateHeroWorkshop(float now)
        {
            if (_workshopStrip == null || !_heroUpgradePreviewModal.gameObject.activeInHierarchy) return;
            FrameStripLibrary.ApplyLoop(_workshopArt, _workshopStrip, IsReducedMotionPreferred ? 0f : now, 6f);
        }

        private void RefreshWorkshopCosts(UnitCatalogEntry hero, UnitProgress progress, int level, int form, bool capped)
        {
            bool evo = _workshopEvolution;
            bool owned = IsUnitUnlocked(hero);
            bool canAct = owned && !capped && (evo ? PlayerProgression.CanEvolve(_profile, hero.unit_id, hero.rarity) :
                PlayerProgression.CanUpgrade(_profile, hero.unit_id, hero.rarity));
            var action = evo ? _inspEvolveBtn : _inspUpgradeBtn;
            var caption = evo ? _workshopEvoAction : _workshopLevelAction;
            action.interactable = canAct;
            ApplyButtonSkin(action, canAct ? "BtnGold" : "TabInactive", Color.white, darkText: canAct);
            caption.text = !owned ? "Por descubrir" : capped ? (evo ? "Evolución V alcanzada" : "Nivel máximo") :
                evo ? $"Evolucionar a forma {EvolutionStageRoman(form + 1)}" : $"Subir a nivel {level + 1}";

            _workshopDestination = WorkshopDestination.Roadmap;
            _workshopHint.color = canAct || capped ? Mint : Peach;
            _workshopHint.text = capped ? "Has completado esta mejora." : "Tienes los materiales para esta mejora.";
            _workshopShortcut.text = "Ver ruta de progreso";
            if (!owned)
            {
                _workshopCosts.text = $"Fragmentos · {progress?.fragments ?? 0} / {JourneyRules.AdoptionFragments}";
                SetWorkshopDestination(WorkshopDestination.Campaign, JourneyRules.DiscoveryHint(hero.unit_id), "Ver mapa de campaña");
                return;
            }
            if (capped) { _workshopCosts.text = "Completado"; return; }

            var costs = new List<string>(7);
            void Cost(string name, long have, long need, WorkshopDestination destination, string target)
            {
                if (need <= 0) return;
                costs.Add($"{name} {have:N0}/{need:N0}");
                if (have < need && _workshopDestination == WorkshopDestination.Roadmap)
                    SetWorkshopDestination(destination, $"{name} · faltan {need - have:N0}", target);
            }
            if (evo) Cost("Nivel", level, PlayerProgression.EvolutionRequiredLevel(form), WorkshopDestination.Training, "Ver entrenamiento");
            Cost("Frutas", _profile.journey?.food ?? 0, evo ? PlayerProgression.EvolutionFruitCost(form, hero.rarity) : PlayerProgression.FruitCost(level, hero.rarity), WorkshopDestination.Orchard, "Ir a la cosecha");
            Cost("Fragmentos", progress?.fragments ?? 0, evo ? PlayerProgression.EvolutionFragmentCost(form, hero.rarity) : PlayerProgression.FragmentCost(level, hero.rarity), WorkshopDestination.Supplies, "Ver canjes de fragmentos");
            Cost("Oro", _economy.permanentGold, evo ? PlayerProgression.EvolutionGoldCost(form, hero.rarity) : PlayerProgression.GoldCost(level, hero.rarity), WorkshopDestination.Campaign, "Ganar oro en campaña");
            if (evo)
            {
                Cost("Esencias", _profile.evolutionEssence, PlayerProgression.EvolutionEssenceCost(form, hero.rarity), WorkshopDestination.Expedition, "Ver expedición semanal");
                Cost("Néctar", _profile.commercial?.ascensionNectar ?? 0, PlayerProgression.EvolutionNectarCost(form, hero.rarity), WorkshopDestination.Forge, "Abrir forja de néctar");
                if (hero.unit_id == "fenec")
                    Cost("Victorias con Fénec", _profile.journey?.fennecWins ?? 0, PlayerProgression.FennecRequiredWins(form), WorkshopDestination.Campaign, "Jugar campaña con Fénec");
            }
            _workshopCosts.text = string.Join("    ·    ", costs);
        }

        private void SetWorkshopDestination(WorkshopDestination destination, string hint, string caption)
        {
            _workshopDestination = destination;
            _workshopHint.text = hint;
            _workshopShortcut.text = caption;
        }

        private void OpenMissingResourceActivityFromInspector()
        {
            if (_workshopDestination == WorkshopDestination.Training) { SelectWorkshopView(false); return; }
            _heroUpgradePreviewModal.gameObject.SetActive(false);
            switch (_workshopDestination)
            {
                case WorkshopDestination.Campaign: OpenCampaignMap(); break;
                case WorkshopDestination.Orchard: OpenHarvest(); break;
                case WorkshopDestination.Supplies: ShowHubPage(HubPage.Market); SelectMarketTab(false); break;
                case WorkshopDestination.Expedition: OpenExpeditionTrack(); break;
                case WorkshopDestination.Forge: ShowHubPage(HubPage.Team); SelectCampTabIndex(3); break;
                default: OpenMissionsPanel(3); break;
            }
        }

        private void ConfirmUpgradeFromInspector()
        {
            if (!ExecuteDirectRosterUpgrade(_inspectedHeroId)) return;
            if (_collectionPanel.gameObject.activeInHierarchy) SelectCollectionHero(_inspectedHeroId);
            RefreshHeroUpgradePreviewModal();
        }

        private void ConfirmEvolutionFromInspector()
        {
            if (_playing || !_catalog.TryGetValue(_inspectedHeroId, out var entry) || !IsUnitUnlocked(entry)) return;
            _profile.gold = _economy.permanentGold;
            int before = PlayerProgression.EvolutionStage(_profile, _inspectedHeroId);
            if (!PlayerProgression.TryEvolve(_profile, _inspectedHeroId, entry.rarity)) return;
            _economy.permanentGold = _profile.gold;
            GrantSeasonXp(60);
            RecordMissionUpgrade();
            RecordTelemetryUpgrade(PlayerProgression.EvolutionGoldCost(before, entry.rarity), PlayerProgression.EvolutionFruitCost(before, entry.rarity), isEvolution: true);
            SaveProfile();
            _audioManager?.PlaySfx("sfx_victory", .9f, .04f);
            if (_collectionPanel.gameObject.activeInHierarchy) SelectCollectionHero(_inspectedHeroId);
            RefreshCamp();
            RefreshHud();
            RefreshHeroUpgradePreviewModal();
        }
    }
}
