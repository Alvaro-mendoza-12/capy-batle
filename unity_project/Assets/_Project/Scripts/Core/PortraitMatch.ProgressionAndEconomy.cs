using System;
using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Cycle 6 Deep Gameplay, Progression, Economy & Commercial Monetization Engine:
    /// 1) Hero Upgrade & Evolution Preview Inspector Modal (_heroUpgradePreviewModal):
    ///    - Shows Current Level -> Next Level, Current Evolution -> Next Evolution, Unlock Requirements
    ///    - Shows Current Combat Stats vs Next Combat Stats (ATQ/Aura/Mana, Combat HP, Speed, Range, PWR, Evolution Passive)
    ///    - Shows Required vs Available vs Missing Resources (Gold, Hero Shards, Apples/Fruits, Evolution Essences)
    ///    - Live Result Preview portrait + Direct Contextual Resource Shortcut ("Ir a conseguir recursos")
    /// 2) Short / Mid / Long-Term Progression Roadmap (Tab 3 in Missions & Achievements + shortcut in Equipo)
    /// 3) Transparent Commercial Supply Bundles in Mercado -> Canjes (Orchard Basket, Guardian Shard Chest, Master Evolution Kit)
    /// </summary>
    public sealed partial class PortraitMatch
    {
        // Hero Upgrade & Evolution Preview Inspector Modal
        private RectTransform _heroUpgradePreviewModal;
        private string _inspectedHeroId = "capi_archer";
        private PortraitArtwork _inspCurrentArt;
        private readonly Image[] _inspSteps = new Image[PlayerProgression.MaxEvolutionStage + 1];
        private Coroutine _inspectorAnimation;
        private Text _inspHeaderTitle, _inspRarityRole, _inspUnlockState;
        private Text _inspBeforeTitle, _inspAfterTitle;
        private Text _inspStatsCompare, _inspPassivePreview;
        private Text _inspResourceTable, _inspMissingHint;
        private Button _inspUpgradeBtn, _inspEvolveBtn, _inspFarmShortcutBtn;
        private Text _inspUpgradeBtnLbl, _inspEvolveBtnLbl, _inspFarmShortcutLbl;

        // Commercial Supply Bundles UI in Mercado -> Canjes
        private readonly Button[] _marketSupplyBtns = new Button[3];
        private readonly Text[] _marketSupplyBtnLabels = new Text[3];
        private readonly Text[] _marketSupplyStockLabels = new Text[3];

        private void CreateProgressionAndEconomySystems()
        {
            CreateHeroUpgradePreviewModal();
            CreateRelicActiveAndEclipseTowerSystems();
        }

        private void CreateHeroUpgradePreviewModal()
        {
            _heroUpgradePreviewModal = HubPanel("Inspector de mejora y evolución", out var shell, 1340f);
            AddClose("Cerrar inspector de mejora", shell, 428, 598, () => _heroUpgradePreviewModal.gameObject.SetActive(false));

            _inspHeaderTitle = Label("Título inspector", shell, "", new Vector2(-42, 602), new Vector2(780, 64), 44, GoldStar, true);
            _inspHeaderTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_inspHeaderTitle, PlumInk, 3);

            _inspRarityRole = Label("Rareza y rol inspector", shell, "", new Vector2(-42, 548), new Vector2(780, 38), 25, NovvinAqua, true);
            _inspRarityRole.alignment = TextAnchor.MiddleLeft;

            _inspUnlockState = Label("Estado desbloqueo inspector", shell, "", new Vector2(0, 504), new Vector2(884, 38), 24, Mint, true);

            var hero = HubCard("Senda del guardián", shell, new Vector2(0, 342), new Vector2(892, 254), HubSlate, HubAmber);
            _inspCurrentArt = AddArt(Rect("ArteActual", hero, new Vector2(-303, 0), Vector2.one * 218f), null, Color.white);
            _inspCurrentArt.preserveAspect = true;
            _inspBeforeTitle = Label("TituloActual", hero, "", new Vector2(114, 78), new Vector2(584, 48), 34, Cream, true);
            for (int i = 0; i < _inspSteps.Length; i++)
            {
                float x = 114 + (i - 2) * 112;
                Label("Etapa", hero, EvolutionStageRoman(i), new Vector2(x, 22), new Vector2(100, 40), 26, Cream, true);
                _inspSteps[i] = Surface(Rect("Avance de evolución", hero, new Vector2(x, -11), new Vector2(101, 13)), FlightInk);
            }
            _inspAfterTitle = Label("TituloResultado", hero, "", new Vector2(114, -71), new Vector2(584, 60), 24, GoldStar, true);

            // Stats Comparison Card (Current Stats -> Next Level & Next Evolution Stats)
            var statsCard = HubCard("ComparativaEstadisticasCard", shell, new Vector2(0, 74), new Vector2(892, 236), HubCoal, NovvinAqua);
            var stHdr = Label("HeaderStats", statsCard, "PODER EN COMBATE", new Vector2(0, 86), new Vector2(844, 34), 26, GoldStar, true);
            AddLabelOutline(stHdr, PlumInk, 1);
            _inspStatsCompare = Label("TablaStats", statsCard, "", new Vector2(0, 6), new Vector2(848, 118), 23, Cream);
            _inspPassivePreview = Label("PasivaEvolucion", statsCard, "", new Vector2(0, -82), new Vector2(848, 42), 22, NovvinAqua, true);

            // Resource Requirements Table Card (Required / Available / Missing)
            var reqCard = HubCard("RequisitosRecursosCard", shell, new Vector2(0, -196), new Vector2(892, 258), HubSlate, HubAmber);
            var rqHdr = Label("HeaderRequisitos", reqCard, "COSTE DE LAS MEJORAS", new Vector2(0, 96), new Vector2(844, 34), 26, GoldStar, true);
            AddLabelOutline(rqHdr, PlumInk, 1);
            _inspResourceTable = Label("TablaRecursos", reqCard, "", new Vector2(0, 6), new Vector2(848, 134), 22, Cream);
            _inspMissingHint = Label("AvisoFaltantes", reqCard, "", new Vector2(0, -92), new Vector2(848, 46), 22, Peach, true);

            // Action Buttons inside Inspector
            _inspUpgradeBtn = MakeButton("Confirmar mejora de héroe", shell, new Vector2(-228, -408), new Vector2(432, 92),
                Moss, ConfirmUpgradeFromInspector, out _inspUpgradeBtnLbl);
            _inspUpgradeBtnLbl.fontSize = _inspUpgradeBtnLbl.resizeTextMaxSize = 27;

            _inspEvolveBtn = MakeButton("Evolucionar desde inspector", shell, new Vector2(228, -408), new Vector2(432, 92),
                Saffron, ConfirmEvolutionFromInspector, out _inspEvolveBtnLbl);
            _inspEvolveBtnLbl.fontSize = _inspEvolveBtnLbl.resizeTextMaxSize = 27;

            _inspFarmShortcutBtn = MakeButton("Ir a conseguir recursos", shell, new Vector2(0, -528), new Vector2(888, 84),
                DeepTeal, OpenMissingResourceActivityFromInspector, out _inspFarmShortcutLbl);
            _inspFarmShortcutLbl.fontSize = _inspFarmShortcutLbl.resizeTextMaxSize = 26;
        }

        internal void OpenHeroUpgradePreviewModal(string unitId)
        {
            if (_playing || _heroUpgradePreviewModal == null) return;
            if (string.IsNullOrEmpty(unitId) || !_catalog.ContainsKey(unitId))
                unitId = _collectionSelectedId ?? "capi_archer";
            _inspectedHeroId = unitId;
            _heroUpgradePreviewModal.SetAsLastSibling();
            _heroUpgradePreviewModal.gameObject.SetActive(true);
            RefreshHeroUpgradePreviewModal();
        }

        private System.Collections.IEnumerator AnimateInspectorHero(FrameStripLibrary.Strip strip)
        {
            while (_heroUpgradePreviewModal != null && _heroUpgradePreviewModal.gameObject.activeInHierarchy)
            {
                FrameStripLibrary.ApplyLoop(_inspCurrentArt, strip, Time.unscaledTime, 7f);
                yield return null;
            }
            _inspectorAnimation = null;
        }

        private void RefreshHeroUpgradePreviewModal()
        {
            if (_heroUpgradePreviewModal == null || _profile == null || !_catalog.TryGetValue(_inspectedHeroId, out var u))
                return;

            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;

            UnitProgress prog = PlayerProgression.Find(_profile, u.unit_id);
            int lv = prog?.level ?? 1;
            int nextLv = Mathf.Min(PlayerProgression.MaxLevel, lv + 1);
            int evo = Mathf.Clamp(prog?.evolutionStage ?? 0, 0, PlayerProgression.MaxEvolutionStage);
            int nextEvo = Mathf.Min(PlayerProgression.MaxEvolutionStage, evo + 1);
            int frags = prog?.fragments ?? 0;
            int food = _profile.journey?.food ?? 0;
            int essences = _profile.evolutionEssence;
            long gold = _profile.gold;
            bool unlocked = IsUnitUnlocked(u);
            bool cappedLv = lv >= PlayerProgression.MaxLevel;
            bool cappedEvo = evo >= PlayerProgression.MaxEvolutionStage;

            string elemName = BattleElements.DisplayName(BattleElements.ForAbility(u.CombatAbility));
            string roleName = !IsUnitAttacker(u)
                ? (u.adjacent_attack_speed_bonus > 0 ? "Apoyo Táctico" : "Economía Maná")
                : u.aoe_radius > 0 ? "Artillería Área"
                : u.slow_duration > 0 || u.stun_every_n_hits > 0 ? "Control"
                : "Atacante";

            int curPwr = PlayerProgression.CalculateUnitPower(u, prog);
            var simNextProg = new UnitProgress
            {
                unitId = u.unit_id,
                level = nextLv,
                evolutionStage = evo,
                attackTraining = prog?.attackTraining ?? 0,
                guardTraining = prog?.guardTraining ?? 0,
                heartTraining = prog?.heartTraining ?? 0
            };
            int nextPwr = PlayerProgression.CalculateUnitPower(u, simNextProg);

            _inspHeaderTitle.text = $"{u.name}  ·  {RarityEs(u.rarity)}";
            _inspHeaderTitle.color = RarityColor(u.rarity);
            string power = cappedLv ? $"{curPwr}" : $"{curPwr} → {nextPwr}";
            _inspRarityRole.text = $"{elemName}   ·   {roleName}   ·   Poder {power}";

            if (unlocked)
            {
                _inspUnlockState.text = EvolutionStageTitle(u.unit_id, evo);
                _inspUnlockState.color = Mint;
            }
            else
            {
                _inspUnlockState.text = $"Requisito de desbloqueo: {JourneyRules.DiscoveryPath(_profile, u.unit_id)} ({frags}/{JourneyRules.AdoptionFragments} frag. o adoptar)";
                _inspUnlockState.color = GoldStar;
            }

            _inspBeforeTitle.text = $"Nivel {lv}  ·  Etapa {EvolutionStageRoman(evo)}";
            for (int i = 0; i < _inspSteps.Length; i++)
                _inspSteps[i].color = i <= evo ? FlightSun : FlightInk;
            int unlockLevel = PlayerProgression.EvolutionRequiredLevel(evo);
            _inspAfterTitle.text = cappedEvo ? "Guardián ancestral"
                : lv < unlockLevel ? $"Evolución {EvolutionStageRoman(nextEvo)} a partir del nivel {unlockLevel}"
                : $"Evolución {EvolutionStageRoman(nextEvo)}  ·  Nivel requerido alcanzado";

            if (_inspectorAnimation != null) StopCoroutine(_inspectorAnimation);
            var strip = TryGetEvolutionStrip(u.unit_id, evo) ?? _stripLib.Get(u.unit_id + "_idle")
                ?? _stripLib.Get(u.unit_id + "_attack") ?? _stripLib.Get(u.unit_id + "_walk");
            if (strip != null)
                _inspectorAnimation = StartCoroutine(AnimateInspectorHero(strip));
            else
            {
                _inspectorAnimation = null;
                _inspCurrentArt.texture = HeroPortrait(u.unit_id);
                _inspCurrentArt.uvRect = WholeImage;
            }

            // Combat Stats Current -> Next Level calculation
            float baseHp = BattleElements.ForAbility(u.CombatAbility) == BattleElement.Stone ? 148f
                : u.unit_id is "capi_archer" or "capi_wind_totem" ? 76f : 99f;
            float trainHp = (prog?.heartTraining ?? 0) * 5f;
            float curHp = baseHp + trainHp + PlayerProgression.DefenderMaxHealthBonus(lv, evo);
            float nxtHp = baseHp + trainHp + PlayerProgression.DefenderMaxHealthBonus(nextLv, evo);

            float trainAtk = 1f + 0.05f * (prog?.attackTraining ?? 0);
            float curDmg = u.base_damage * PlayerProgression.TotalPowerMultiplier(lv, evo) * trainAtk;
            float nxtDmg = u.base_damage * PlayerProgression.TotalPowerMultiplier(nextLv, evo) * trainAtk;

            float rawInt = u.attack_interval > 0f ? u.attack_interval : 1.0f;
            float evoSpd = evo >= 2 ? 0.08f * (evo - 1) : 0f;
            float curCadence = 1f / (rawInt / (1f + evoSpd + PlayerProgression.LevelAttackSpeedBonus(lv)));
            float nxtCadence = 1f / (rawInt / (1f + evoSpd + PlayerProgression.LevelAttackSpeedBonus(nextLv)));

            string primaryLine;
            if (u.CombatAbility == "capi_wind_totem" && u.adjacent_attack_speed_bonus > 0f)
            {
                int curAura = Mathf.RoundToInt(u.adjacent_attack_speed_bonus * PlayerProgression.SupportAuraMultiplier(lv, evo) * 100f);
                int nxtAura = Mathf.RoundToInt(u.adjacent_attack_speed_bonus * PlayerProgression.SupportAuraMultiplier(nextLv, evo) * 100f);
                primaryLine = $"Aura Velocidad Vecinos: +{curAura}%  →  +{nxtAura}% (+{nxtAura - curAura}%)";
            }
            else if (u.CombatAbility == "capi_alchemist")
            {
                float baseMana = u.mana_generation_amount > 0f ? u.mana_generation_amount : 6f;
                float curMana = baseMana * PlayerProgression.ManaGenerationMultiplier(lv, evo);
                float nxtMana = baseMana * PlayerProgression.ManaGenerationMultiplier(nextLv, evo);
                primaryLine = $"Generación de Maná: +{curMana:0.0}  →  +{nxtMana:0.0} maná/ciclo   ·   Daño: {curDmg:0.0} → {nxtDmg:0.0}";
            }
            else
            {
                float curDps = curDmg * curCadence;
                float nxtDps = nxtDmg * nxtCadence;
                primaryLine = $"Daño por golpe: {curDmg:0.0}  →  {nxtDmg:0.0} (+{nxtDmg - curDmg:0.0})   ·   DPS: {curDps:0.0}  →  {nxtDps:0.0}";
            }

            float curRange = (u.attack_range > 0f ? u.attack_range : 5.2f) + (evo >= 3 ? 0.45f : 0f);
            _inspStatsCompare.text = cappedLv
                ? $"Nivel máximo  ·  {curHp:0} de vida  ·  {curDmg:0.0} de daño\nCadencia {curCadence:0.00}/s  ·  Alcance {curRange:0.0} m"
                : $"Nv. {lv}  →  Nv. {nextLv}   ·   Vida {curHp:0}  →  {nxtHp:0} (+{nxtHp - curHp:0})\n" +
                  $"{primaryLine}\n" +
                  $"Cadencia {curCadence:0.00}  →  {nxtCadence:0.00}/s   ·   Alcance {curRange:0.0} m";

            _inspPassivePreview.text = cappedEvo
                ? $"Activa: {PlayerProgression.EvolutionPassiveDescription(evo)}"
                : $"Próxima Evolución ({EvolutionStageRoman(evo + 1)}): {PlayerProgression.EvolutionPassiveDescription(evo + 1)}";

            // Resource Requirements Table (Upgrade & Evolution)
            long reqGold = PlayerProgression.GoldCost(lv, u.rarity);
            int reqFrag = PlayerProgression.FragmentCost(lv, u.rarity);
            int reqFruit = PlayerProgression.FruitCost(lv, u.rarity);

            long missGold = Math.Max(0L, reqGold - gold);
            int missFrag = Mathf.Max(0, reqFrag - frags);
            int missFruit = Mathf.Max(0, reqFruit - food);

            string upgradeCost = cappedLv ? "Nivel máximo alcanzado"
                : $"Nv. {nextLv}   ·   Oro {gold:N0}/{reqGold:N0}   ·   Fragmentos {frags}/{reqFrag}"
                  + (reqFruit > 0 ? $"   ·   Frutas {food}/{reqFruit}" : "   ·   Sin coste de frutas");

            string evoReqLine;
            if (cappedEvo)
            {
                evoReqLine = "Evolución V completada";
            }
            else
            {
                int eLv = PlayerProgression.EvolutionRequiredLevel(evo);
                long eGold = PlayerProgression.EvolutionGoldCost(evo, u.rarity);
                int eFrag = PlayerProgression.EvolutionFragmentCost(evo, u.rarity);
                int eFruit = PlayerProgression.EvolutionFruitCost(evo, u.rarity);
                int eEss = PlayerProgression.EvolutionEssenceCost(evo, u.rarity);
                int eNectar = PlayerProgression.EvolutionNectarCost(evo, u.rarity);
                int nectar = _profile.commercial?.ascensionNectar ?? 0;
                string nectarTxt = eNectar > 0 ? $" · Néctar {nectar}/{eNectar}" : "";
                evoReqLine = $"Evolución {EvolutionStageRoman(nextEvo)}   ·   Nv. {lv}/{eLv}   ·   Oro {gold:N0}/{eGold:N0}   ·   Fragmentos {frags}/{eFrag}\n" +
                             $"Frutas {food}/{eFruit}   ·   Esencias {essences}/{eEss}{nectarTxt}";
            }

            _inspResourceTable.text = $"{upgradeCost}\n{evoReqLine}";

            string gate = JourneyRules.TrainingGate(_profile, lv, UtcDay());
            bool canUpgrade = unlocked && !cappedLv && gate.Length == 0 && PlayerProgression.CanUpgrade(_profile, u.unit_id, u.rarity);
            bool canEvolve = unlocked && !cappedEvo && PlayerProgression.CanEvolve(_profile, u.unit_id, u.rarity);

            if (!unlocked)
            {
                _inspMissingHint.text = JourneyRules.CanDiscover(_profile, u.unit_id)
                    ? $"{JourneyRules.DiscoveryHint(u.unit_id)} o reúne {JourneyRules.AdoptionFragments} fragmentos."
                    : $"Primero llega a {JourneyRules.StageName(JourneyRules.DiscoveryStage(u.unit_id))}. Conservas tus fragmentos.";
                _inspMissingHint.color = GoldStar;
                _inspFarmShortcutLbl.text = "Ver mapa de campaña";
            }
            else if (cappedLv)
            {
                _inspMissingHint.text = cappedEvo ? "Has completado la senda del guardián." : "Todavía puedes evolucionar a tu guardián.";
                _inspMissingHint.color = Mint;
                _inspFarmShortcutLbl.text = "Ver misiones";
            }
            else if (gate.Length > 0)
            {
                _inspMissingHint.text = gate + $" · Límite actual Nv. {JourneyRules.HeroCeiling(_profile.chapter)}";
                _inspMissingHint.color = GoldStar;
                _inspFarmShortcutLbl.text = "Ver mapa de campaña";
            }
            else if (canUpgrade)
            {
                _inspMissingHint.text = $"Entrenos disponibles hoy · {JourneyRules.TrainingLeft(_profile, UtcDay())}/{JourneyRules.TrainingBudget(_profile.chapter)} · Esta mejora usa 1";
                _inspMissingHint.color = Mint;
                _inspFarmShortcutLbl.text = "Ver misiones";
            }
            else if (missFruit > 0)
            {
                _inspMissingHint.text = $"Te faltan {missFruit} frutas. Cosecha en el huerto para conseguirlas.";
                _inspMissingHint.color = Peach;
                _inspFarmShortcutLbl.text = "Ir al huerto";
            }
            else if (missFrag > 0)
            {
                _inspMissingHint.text = $"Te faltan {missFrag} Fragmentos de {ShortHeroName(u.unit_id)}. Consíguelos en Campaña, Santuario o Mercado.";
                _inspMissingHint.color = Peach;
                _inspFarmShortcutLbl.text = "Ver fragmentos del mercado";
            }
            else if (missGold > 0)
            {
                _inspMissingHint.text = $"Te faltan {missGold:N0} de Oro. Gana batallas, abre el Cofre del Refugio o reclama Misiones.";
                _inspMissingHint.color = Peach;
                _inspFarmShortcutLbl.text = "Ver mapa de campaña";
            }
            else
            {
                _inspMissingHint.text = "Nivel máximo alcanzado.";
                _inspMissingHint.color = Mint;
                _inspFarmShortcutLbl.text = "Ver Hoja de Ruta";
            }

            _inspUpgradeBtn.interactable = canUpgrade;
            ApplyButtonSkin(_inspUpgradeBtn, cappedLv ? "BtnGold" : canUpgrade ? "BtnJade" : "TabInactive",
                canUpgrade || cappedLv ? Color.white : new Color32(184, 188, 214, 220), darkText: cappedLv);
            _inspUpgradeBtnLbl.text = !unlocked ? "Héroe bloqueado"
                : cappedLv ? "Nivel Máximo"
                : gate.Length > 0 ? "Entrenamiento en pausa"
                : canUpgrade ? $"Confirmar Nv. {lv} → {nextLv}"
                : $"Faltan recursos (Nv. {nextLv})";

            _inspEvolveBtn.interactable = canEvolve;
            ApplyButtonSkin(_inspEvolveBtn, cappedEvo ? "BtnGold" : canEvolve ? "BtnGold" : "TabInactive",
                canEvolve || cappedEvo ? Color.white : new Color32(184, 188, 214, 220), darkText: canEvolve || cappedEvo);
            _inspEvolveBtnLbl.text = cappedEvo ? "Etapa V completada"
                : canEvolve ? $"Evolucionar a Etapa {EvolutionStageRoman(evo + 1)}"
                : $"Evo. {EvolutionStageRoman(evo + 1)} (Nv.{PlayerProgression.EvolutionRequiredLevel(evo)}+)";
        }

        private void ConfirmUpgradeFromInspector()
        {
            if (!ExecuteDirectRosterUpgrade(_inspectedHeroId)) return;
            if (_collectionPanel != null && _collectionPanel.gameObject.activeInHierarchy)
                SelectCollectionHero(_inspectedHeroId);
            RefreshHeroUpgradePreviewModal();
        }

        private void ConfirmEvolutionFromInspector()
        {
            if (_playing || string.IsNullOrEmpty(_inspectedHeroId)) return;
            _profile.gold = _economy.permanentGold;
            _catalog.TryGetValue(_inspectedHeroId, out var entry);
            string rarity = entry?.rarity ?? "Common";
            if (!PlayerProgression.TryEvolve(_profile, _inspectedHeroId, rarity)) return;
            _economy.permanentGold = _profile.gold;
            GrantSeasonXp(60);
            RecordMissionUpgrade();
            SaveProfile();
            _audioManager?.PlaySfx("sfx_victory", 0.90f, 0.04f);
            if (_collectionPanel != null && _collectionPanel.gameObject.activeInHierarchy)
                SelectCollectionHero(_inspectedHeroId);
            RefreshCamp();
            RefreshHud();
            RefreshHeroUpgradePreviewModal();
        }

        private void OpenMissingResourceActivityFromInspector()
        {
            if (_profile == null || !_catalog.TryGetValue(_inspectedHeroId, out var u)) return;
            UnitProgress prog = PlayerProgression.Find(_profile, u.unit_id);
            int lv = prog?.level ?? 1;
            int frags = prog?.fragments ?? 0;
            int food = _profile.journey?.food ?? 0;
            long gold = _economy.permanentGold;

            int missFruit = Mathf.Max(0, PlayerProgression.FruitCost(lv, u.rarity) - food);
            int missFrag = Mathf.Max(0, PlayerProgression.FragmentCost(lv, u.rarity) - frags);
            long missGold = Math.Max(0L, PlayerProgression.GoldCost(lv, u.rarity) - gold);

            _heroUpgradePreviewModal.gameObject.SetActive(false);

            if (!IsUnitUnlocked(u) || (lv < PlayerProgression.MaxLevel && JourneyRules.TrainingGate(_profile, lv, UtcDay()).Length > 0))
            {
                OpenCampaignMap();
            }
            else if (lv >= PlayerProgression.MaxLevel)
            {
                OpenMissionsPanel(3);
            }
            else if (missFruit > 0)
            {
                OpenHarvest();
            }
            else if (missFrag > 0)
            {
                ShowHubPage(HubPage.Market);
                SelectMarketTab(false);
            }
            else if (missGold > 0)
            {
                OpenCampaignMap();
            }
            else
            {
                OpenMissionsPanel(3);
            }
        }

        // ============================================================
        // SHORT / MID / LONG-TERM PROGRESSION ROADMAP (TAB 3 IN MISSIONS)
        // ============================================================

        private void RebuildRoadmapTabRows()
        {
            int count = MissionsAndAlbumCatalog.RoadmapGoals.Length;
            _missionsListContent.sizeDelta = new Vector2(_missionsListContent.sizeDelta.x, count * 239f + 16f);
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var goal = MissionsAndAlbumCatalog.RoadmapGoals[i];
                int prog = MissionsAndAlbumCatalog.RoadmapProgress(_profile, _catalogOrder, goal.Id);
                bool claimed = MissionsAndAlbumCatalog.IsRoadmapGoalClaimed(_profile, goal.BitIndex);
                string horizonTag = goal.Horizon switch
                {
                    RoadmapHorizon.ShortTerm => "I",
                    RoadmapHorizon.MidTerm => "II",
                    _ => i < 9 ? "III" : "IV"
                };
                string detail = goal.HowToAchieve;
                string rew = FormatRoadmapReward(goal);
                AddMissionRow(i, $"{horizonTag} · {goal.Title}", detail, prog, goal.Target, rew, claimed,
                    () => ClaimRoadmapGoalAction(idx), "CobrarRuta_" + goal.Id, GoalLocation(goal.Id));
            }
        }

        private string FormatRoadmapReward(RoadmapGoalSpec g)
        {
            var parts = new List<string>(4);
            if (g.RewardGold > 0) parts.Add($"+{g.RewardGold} oro");
            if (g.RewardGems > 0) parts.Add($"+{g.RewardGems} gemas");
            if (g.RewardFruits > 0) parts.Add($"+{g.RewardFruits} frutas");
            if (g.RewardEssences > 0) parts.Add($"+{g.RewardEssences} esencias");
            if (g.RewardShards > 0) parts.Add($"+{g.RewardShards} frag. {ShortHeroName(g.RewardShardUnitId)}");
            return string.Join(" · ", parts);
        }

        private void ClaimRoadmapGoalAction(int idx)
        {
            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;
            if (!MissionsAndAlbumCatalog.TryClaimRoadmapGoal(_profile, _catalogOrder, idx)) return;
            _economy.permanentGold = _profile.gold;
            _economy.gems = _profile.gems;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_achievement_unlock", 0.95f, 0.04f);
            RebuildMissionsList();
            RefreshLobbyMissionsBadge();
            RefreshCamp();
            RefreshHud();
        }

        // ============================================================
        // TRANSPARENT COMMERCIAL SUPPLY BUNDLES IN MERCADO -> CANJES
        // ============================================================

        private void BuildMarketSupplyBundleCards(RectTransform parent)
        {
            if (parent == null) return;
            for (int i = 0; i < MissionsAndAlbumCatalog.MarketSupplyBundles.Length; i++)
            {
                int idx = i;
                var spec = MissionsAndAlbumCatalog.MarketSupplyBundles[i];
                float y = 212f - i * 234f;
                var card = HubCard("Suministro_" + spec.Id, parent, new Vector2(0, y), new Vector2(931, 212),
                    HubSlate, spec.UsesGems ? HubAmber : HubAccent);
                AddV2Icon(card, spec.IconKey, new Vector2(-378, 10), new Vector2(92, 92));

                var tagLbl = Label("EtiquetaValor", card, spec.ValueTag, new Vector2(-106, 68), new Vector2(416, 30), 21,
                    spec.UsesGems ? GoldStar : NovvinAqua, true);
                tagLbl.alignment = TextAnchor.MiddleLeft;

                var titleLbl = Label("TituloSuministro", card, spec.Title, new Vector2(-106, 30), new Vector2(416, 44), 31, Cream, true);
                titleLbl.alignment = TextAnchor.MiddleLeft;
                AddLabelOutline(titleLbl, PlumInk, 2);

                var descLbl = Label("ContenidoSuministro", card, spec.ContentsSummary, new Vector2(-106, -34), new Vector2(416, 76), 20, Parchment);
                descLbl.alignment = TextAnchor.MiddleLeft;

                _marketSupplyStockLabels[i] = Label("CupoDiario", card, "", new Vector2(292, 58), new Vector2(284, 32), 21, Mint, true);

                _marketSupplyBtns[i] = MakeButton("ComprarSuministro_" + spec.Id, card, new Vector2(292, -18), new Vector2(284, 82),
                    spec.UsesGems ? Saffron : Moss, () => PromptPurchaseMarketSupplyBundle(idx), out _marketSupplyBtnLabels[i]);
                _marketSupplyBtnLabels[i].fontSize = _marketSupplyBtnLabels[i].resizeTextMaxSize = 26;
            }
        }

        private void RefreshMarketSupplyBundlesUi()
        {
            if (_profile == null) return;
            int today = UtcDay();
            for (int i = 0; i < MissionsAndAlbumCatalog.MarketSupplyBundles.Length; i++)
            {
                if (_marketSupplyBtns[i] == null) continue;
                var spec = MissionsAndAlbumCatalog.MarketSupplyBundles[i];
                int left = MissionsAndAlbumCatalog.RemainingMarketSupplyStock(_profile, today, spec.Id);
                bool canAfford = spec.UsesGems ? _economy.gems >= spec.Price : _economy.permanentGold >= spec.Price;
                bool available = left > 0 && canAfford;

                _marketSupplyStockLabels[i].text = left > 0 ? $"Disponible hoy: {left}/{spec.DailyLimit}" : "Agotado por hoy (UTC)";
                _marketSupplyStockLabels[i].color = left > 0 ? Mint : Peach;
                _marketSupplyBtns[i].interactable = left > 0;
                ApplyButtonSkin(_marketSupplyBtns[i], left == 0 ? "TabInactive" : spec.UsesGems ? "BtnGold" : "BtnJade",
                    left > 0 ? Color.white : new Color32(180, 184, 210, 220), darkText: spec.UsesGems && left > 0);
                string currency = spec.UsesGems ? "gemas" : "oro";
                _marketSupplyBtnLabels[i].text = left == 0 ? "Vuelve mañana" : $"{spec.Price} {currency}";
            }
        }

        private string ResolveTargetShardUnitId()
        {
            if (!string.IsNullOrEmpty(_inspectedHeroId) && _catalog.ContainsKey(_inspectedHeroId))
                return _inspectedHeroId;
            if (!string.IsNullOrEmpty(_collectionSelectedId) && _catalog.ContainsKey(_collectionSelectedId))
                return _collectionSelectedId;
            var lineup = ActiveLineup();
            return lineup != null && lineup.Count > 0 ? lineup[0].unit_id : "capi_archer";
        }

        private void PromptPurchaseMarketSupplyBundle(int index)
        {
            if (_playing || index < 0 || index >= MissionsAndAlbumCatalog.MarketSupplyBundles.Length) return;
            RecordTelemetryStoreView();
            var spec = MissionsAndAlbumCatalog.MarketSupplyBundles[index];
            AnalyticsAndRetentionTracker.RecordProductConsulted(_profile, spec.Id);
            int today = UtcDay();
            int left = MissionsAndAlbumCatalog.RemainingMarketSupplyStock(_profile, today, spec.Id);
            string targetUnit = ResolveTargetShardUnitId();
            string heroName = ShortHeroName(targetUnit);
            int curLv = PlayerProgression.Level(_profile, targetUnit);
            bool canAfford = spec.UsesGems ? _economy.gems >= spec.Price : _economy.permanentGold >= spec.Price;
            string currency = spec.UsesGems ? $"{spec.Price} gemas (Saldo: {_economy.gems:N0})" : $"{spec.Price} oro (Saldo: {_economy.permanentGold:N0})";
            string shardInfo = spec.GrantShards > 0 ? $"\n• Destinatario: {heroName} Nv.{curLv} (+{spec.GrantShards} frag.)" : "";
            string utilityInfo = spec.GrantEssences > 0
                ? $"• Utilidad: Acelera Evolución Etapa {EvolutionStageRoman(PlayerProgression.EvolutionStage(_profile, targetUnit) + 1)} y Nv.{curLv + 1}"
                : $"• Utilidad: Impulsa mejora Nv.{curLv} → Nv.{curLv + 1} y entrenamiento";
            string freeAlt = "• Alternativa jugando: Cosecha del Huerto + Campaña + Misiones UTC";

            OpenConfirmation(
                "Confirmar adquisición",
                $"{spec.Title} · [{spec.ValueTag}]\n{spec.ContentsSummary}{shardInfo}\n{utilityInfo}\n{freeAlt}\nPrecio: {currency} · Cupo hoy: {left}/{spec.DailyLimit}",
                left > 0 && canAfford,
                () => ExecuteMarketSupplyBundlePurchase(spec.Id, targetUnit));
        }

        internal bool ExecuteMarketSupplyBundlePurchase(string bundleId, string targetUnitId = "")
        {
            if (_playing || _profile == null) return false;
            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;
            int foodBefore = _profile.journey?.food ?? 0;
            long goldBefore = _profile.gold;
            string unitId = string.IsNullOrEmpty(targetUnitId) ? ResolveTargetShardUnitId() : targetUnitId;
            if (!MissionsAndAlbumCatalog.TryPurchaseMarketSupplyBundle(_profile, UtcDay(), bundleId, unitId))
                return false;
            _economy.permanentGold = _profile.gold;
            _economy.gems = _profile.gems;
            int foodDelta = Mathf.Max(0, (_profile.journey?.food ?? 0) - foodBefore);
            if (foodDelta > 0) RecordTelemetryFruitsEarned(foodDelta);
            if (_profile.gold < goldBefore) RecordTelemetryGoldSpent(goldBefore - _profile.gold);
            RecordTelemetryStorePurchase();
            AnalyticsAndRetentionTracker.RecordVirtualPurchase(_profile, bundleId, isCosmetic: false);
            SaveProfile();
            _audioManager?.PlaySfx("sfx_chest_open", 0.90f, 0.04f);
            RefreshMarket();
            RefreshCamp();
            RefreshHud();
            for (int i = 0; i < MissionsAndAlbumCatalog.MarketSupplyBundles.Length; i++)
            {
                if (MissionsAndAlbumCatalog.MarketSupplyBundles[i].Id != bundleId) continue;
                var spec = MissionsAndAlbumCatalog.MarketSupplyBundles[i];
                ShowPurchaseCelebration(
                    subtitle: "¡Suministros acreditados en tu cuenta!",
                    itemTitle: spec.Title,
                    itemDetail: spec.ContentsSummary,
                    artwork: V2Tex(spec.IconKey) ?? V2Tex("Props/PropChest"),
                    badgeText: spec.ValueTag,
                    accentColor: spec.UsesGems ? GoldStar : Mint,
                    primaryLabel: "¡Genial!",
                    primaryAction: null,
                    secondaryLabel: "Ver inventario",
                    secondaryAction: OpenInventory);
                break;
            }
            return true;
        }

        // ============================================================
        // PHASE 11: PRIVACY-SAFE LIVE TELEMETRY & BALANCE DIAGNOSTICS
        // ============================================================

        private GameplayTelemetrySnapshot Telemetry
        {
            get
            {
                if (_profile == null) return null;
                _profile.commercial ??= new CommercialProgress();
                _profile.commercial.telemetry ??= new GameplayTelemetrySnapshot();
                return _profile.commercial.telemetry;
            }
        }

        internal void RecordTelemetryMatchStart()
        {
            var t = Telemetry;
            if (t != null) t.levelsStarted++;
        }

        internal void RecordTelemetryMatchEnd(bool won, float durationSeconds, long goldEarned, int fruitsEarned, int fragmentsEarned)
        {
            var t = Telemetry;
            if (t == null) return;
            t.totalMatchSeconds += Mathf.Max(0f, durationSeconds);
            if (won) t.levelsCompleted++;
            else t.defeats++;
            if (goldEarned > 0) t.goldEarnedTotal += goldEarned;
            if (fruitsEarned > 0)
            {
                t.fruitsEarnedTotal += fruitsEarned;
                _profile.commercial.totalFruitsCollected += fruitsEarned;
            }
            if (fragmentsEarned > 0) t.fragmentsEarnedTotal += fragmentsEarned;
        }

        internal void RecordTelemetrySummon(int manaCost)
        {
            var t = Telemetry;
            if (t == null) return;
            t.unitsSummonedTotal++;
            t.manaSpentTotal += Mathf.Max(0, manaCost);
        }

        internal void RecordTelemetryManaGenerated(int amount)
        {
            var t = Telemetry;
            if (t != null && amount > 0) t.manaGeneratedTotal += amount;
        }

        internal void RecordTelemetryUpgrade(long goldSpent, int fruitsSpent, bool isEvolution)
        {
            var t = Telemetry;
            if (t == null) return;
            if (isEvolution) t.evolutionsPerformed++;
            else t.upgradesPerformed++;
            if (goldSpent > 0) t.goldSpentTotal += goldSpent;
            if (fruitsSpent > 0) t.fruitsSpentTotal += fruitsSpent;
        }

        internal void RecordTelemetryFruitsEarned(int fruits)
        {
            var t = Telemetry;
            if (t == null || fruits <= 0) return;
            t.fruitsEarnedTotal += fruits;
            _profile.commercial.totalFruitsCollected += fruits;
        }

        internal void RecordTelemetryGoldSpent(long gold)
        {
            var t = Telemetry;
            if (t != null && gold > 0) t.goldSpentTotal += gold;
        }

        internal void RecordTelemetryStoreView()
        {
            var t = Telemetry;
            if (t != null) t.storeViewsTotal++;
        }

        internal void RecordTelemetryStorePurchase()
        {
            var t = Telemetry;
            if (t != null) t.storePurchasesTotal++;
        }

        internal string GenerateTelemetryBalanceDiagnosticReport()
        {
            var t = Telemetry;
            if (t == null) return "Sin datos de telemetría.";
            float winRate = t.levelsStarted > 0 ? (t.levelsCompleted / (float)t.levelsStarted) * 100f : 100f;
            float goldAbsorption = t.goldEarnedTotal > 0 ? (t.goldSpentTotal / (float)t.goldEarnedTotal) * 100f : 0f;
            float fruitAbsorption = t.fruitsEarnedTotal > 0 ? (t.fruitsSpentTotal / (float)t.fruitsEarnedTotal) * 100f : 0f;
            string difficultyVerdict = winRate > 92f && t.levelsStarted >= 5
                ? "ALERTA: Victoria >92% (considerar subir presión de oleada)"
                : winRate < 40f && t.levelsStarted >= 5
                    ? "ALERTA: Victoria <40% (revisar curva de poder recomendado)"
                    : "EQUILIBRADO (curva de dificultad saludable)";
            return $"[Telemetría Local CAPY-BATTLE] Partidas: {t.levelsCompleted}/{t.levelsStarted} ({winRate:0.0}% victorias · {difficultyVerdict}) | " +
                   $"Tiempo jugado: {t.totalMatchSeconds:0.0}s | Invocaciones: {t.unitsSummonedTotal} (Maná +{t.manaGeneratedTotal}/-{t.manaSpentTotal}) | " +
                   $"Mejoras: {t.upgradesPerformed} Nv / {t.evolutionsPerformed} Evo | Absorción Oro: {goldAbsorption:0.0}% | Absorción Frutas: {fruitAbsorption:0.0}%";
        }
    }
}
