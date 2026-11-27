using System.Collections.Generic;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Progress milestones and fixed-price supply exchanges in the market.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        // Commercial Supply Bundles UI in Mercado -> Canjes
        private readonly Button[] _marketSupplyBtns = new Button[3];
        private readonly Text[] _marketSupplyBtnLabels = new Text[3];
        private readonly Text[] _marketSupplyStockLabels = new Text[3];

        private void CreateProgressionAndEconomySystems()
        {
            CreateHeroUpgradePreviewModal();
            CreateRelicActiveAndEclipseTowerSystems();
        }

        // ============================================================
        // SHORT / MID / LONG-TERM PROGRESSION ROADMAP (TAB 3 IN MISSIONS)
        // ============================================================

        private void RebuildRoadmapTabRows()
        {
            int count = MissionsAndAlbumCatalog.RoadmapGoals.Length;
            _missionsListContent.sizeDelta = new Vector2(_missionsListContent.sizeDelta.x, count * 214f + 40f);
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var goal = MissionsAndAlbumCatalog.RoadmapGoals[i];
                int prog = MissionsAndAlbumCatalog.RoadmapProgress(_profile, _catalogOrder, goal.Id);
                bool claimed = MissionsAndAlbumCatalog.IsRoadmapGoalClaimed(_profile, goal.BitIndex);
                string horizonTag = goal.Horizon switch
                {
                    RoadmapHorizon.ShortTerm => "[CORTO PLAZO]",
                    RoadmapHorizon.MidTerm => "[MEDIO PLAZO]",
                    _ => "[LARGO PLAZO]"
                };
                string detail = $"{goal.HowToAchieve} · {goal.UnlockBenefit}";
                string rew = FormatRoadmapReward(goal);
                AddMissionRow(i, $"{horizonTag} {goal.Title}", detail, prog, goal.Target, rew, claimed,
                    () => ClaimRoadmapGoalAction(idx), "CobrarRuta_" + goal.Id);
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
