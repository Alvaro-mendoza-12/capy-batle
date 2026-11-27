using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _fieldCard;
        private Text _fieldName, _fieldStats, _fieldHealText;
        private Button _fieldHeal;
        private int _lastInspectedLife, _lastInspectedMana, _lastInspectedLevel;
        private bool _lastInspectedMergeReady;
        private bool FirstTowerDefense => _mode == DefenseMode.Campaign && _routeLevel == 12 && TwoTowers;
        private bool HasEnemyCounterattacks => (_mode == DefenseMode.Campaign ? _routeLevel >= 2 : true) && !FirstTowerDefense;
        private int SquadBoostSteps => Mathf.Clamp(_economy.matchSummonLevel - 1, 0, 3);

        private void CreateBattleReadout()
        {
            _fieldCard = HubCard("Ficha en combate", _battle, new Vector2(0, -565), new Vector2(982, 109), HubCoal, HubAccent);
            _fieldName = Label("Unidad seleccionada", _fieldCard, "", new Vector2(-132, 25), new Vector2(641, 49), 31, Cream, true);
            _fieldStats = Label("Estadísticas en combate", _fieldCard, "", new Vector2(-132, -23), new Vector2(641, 50), 26, Mint);
            _fieldName.alignment = _fieldStats.alignment = TextAnchor.MiddleLeft;
            _fieldHeal = MakeCombatButton("Curar capi", _fieldCard, new Vector2(355, 0), new Vector2(245, 78), Moss, HealSelectedDefender, out _fieldHealText);
            _fieldCard.gameObject.SetActive(false);
        }

        private void CreateDefenderLifeBar(UnitView view, RectTransform tile)
        {
            var rail = Rect("Vida del defensor", tile, new Vector2(0, -53), new Vector2(90, 8));
            AddArt(rail, null, Ink);
            view.LifeFill = Rect("Vida restante", rail, new Vector2(-44, 0), new Vector2(88, 6));
            view.LifeFill.pivot = new Vector2(0, .5f);
            AddArt(view.LifeFill, null, Mint);
            rail.gameObject.SetActive(false);
        }

        private void ApplySquadStats(UnitView view, bool grantAdditionalHealth)
        {
            GridUnitInstance unit = view.Unit;
            UnitProgress prog = PlayerProgression.Find(_profile, unit.unitId);
            int training = prog?.heartTraining ?? 0;
            int unitLv = prog?.level ?? 1;
            int evoStage = Mathf.Clamp(prog?.evolutionStage ?? 0, 0, PlayerProgression.MaxEvolutionStage);
            float life = view.Combat.Element == BattleElement.Stone ? 148f
                : view.Combat.unitId is "capi_archer" or "capi_wind_totem" ? 76f : 99f;
            float max = life + (unit.rank - 1) * 23f + training * 5f + SquadBoostSteps * 8f
                + PlayerProgression.DefenderMaxHealthBonus(unitLv, evoStage) + RelicDefenderMaxHpBonus();
            if (unit.BattleMaxHealth <= 0) unit.BattleHealth = max;
            else if (grantAdditionalHealth) unit.BattleHealth += max - unit.BattleMaxHealth;
            unit.BattleMaxHealth = max;
            unit.BattleHealth = Mathf.Min(unit.BattleHealth, max);
            view.Combat.SquadDamageMultiplier = 1f + SquadBoostSteps * .10f;
            RefreshDefenderHealth(view);
        }

        private void RefreshDefenderHealth(UnitView view)
        {
            if (view.LifeFill == null) return;
            GridUnitInstance unit = view.Unit;
            bool show = unit != null && unit.BattleMaxHealth > 0 && unit.BattleHealth < unit.BattleMaxHealth;
            view.LifeFill.parent.gameObject.SetActive(show);
            if (show) view.LifeFill.localScale = new Vector3(Mathf.Clamp01(unit.BattleHealth / unit.BattleMaxHealth), 1f, 1f);
        }

        private void RefreshBattleReadout(bool force = false)
        {
            if (_fieldCard == null) return;
            var slot = _selectedSlot >= 0 ? _units[_selectedSlot] : null;
            if (slot?.Unit == null || !_playing || _matchPaused)
            {
                _fieldCard.gameObject.SetActive(false);
                if (_cue != null) _cue.anchoredPosition = new Vector2(0, -514);
                if (_status != null) _status.canvasRenderer.SetAlpha(1f);
                RefreshStudioV4MergePartnerHalos();
                return;
            }

            GridUnitInstance unit = slot.Unit;
            int currentLife = Mathf.CeilToInt(unit.BattleHealth);
            int mana = Mathf.FloorToInt(_economy.currentMana);
            bool mergeReady = FindBestMergePartnerSlot(unit.slotIndex) >= 0;
            if (!force && _fieldCard.gameObject.activeSelf && currentLife == _lastInspectedLife &&
                mana == _lastInspectedMana && SquadBoostSteps == _lastInspectedLevel &&
                mergeReady == _lastInspectedMergeReady) return;
            _lastInspectedLife = currentLife;
            _lastInspectedMana = mana;
            _lastInspectedLevel = SquadBoostSteps;
            _lastInspectedMergeReady = mergeReady;

            _catalog.TryGetValue(unit.unitId, out var stats);
            string name = stats?.name ?? unit.unitId;
            int unitLv = PlayerProgression.Level(_profile, unit.unitId);
            _fieldName.text = $"{name} · Nv.{unitLv} · R{unit.rank}";
            int atk = Mathf.RoundToInt(slot.Combat.AttackPower);
            int liveDps = atk > 0 && slot.Combat.EffectiveAttackInterval > 0.05f
                ? Mathf.RoundToInt(slot.Combat.AttackPower / slot.Combat.EffectiveAttackInterval)
                : 0;
            string power = stats?.CombatAbility switch
            {
                "capi_wind_totem" => $"+{Mathf.RoundToInt(stats.adjacent_attack_speed_bonus * PlayerProgression.SupportAuraMultiplier(unitLv, slot.Combat.evolutionStage) * 100)}% ritmo a vecinos",
                "capi_alchemist" => $"+{Mathf.RoundToInt((stats.mana_generation_amount > 0 ? stats.mana_generation_amount : 6f) * unit.rank * PlayerProgression.ManaGenerationMultiplier(unitLv, slot.Combat.evolutionStage))} maná/ciclo",
                _ => $"Ataque {atk} ({liveDps}/s)"
            };
            string runeTag = SlotRuneAt(unit.slotIndex) switch
            {
                TerrainRuneKind.ThermalVent => " · Veta (+22% vel)",
                TerrainRuneKind.SolarAltar => " · Altar (+24% atq)",
                TerrainRuneKind.SacredSprout => " · Brote (+4% HP/s)",
                _ => ""
            };
            string mergeTag = mergeReady ? " · ★ Par listo" : "";
            _fieldStats.text = $"{currentLife}/{Mathf.RoundToInt(unit.BattleMaxHealth)} vida · {power} · {BattleElements.DisplayName(slot.Combat.Element)}{runeTag}{mergeTag}";
            _fieldHealText.text = $"Curar · {HealManaCost(unit)}";
            _fieldHeal.interactable = unit.BattleHealth < unit.BattleMaxHealth && mana >= HealManaCost(unit);
            RefreshFieldPriorityUi(slot);
            _fieldCard.gameObject.SetActive(true);
            RefreshStudioV4MergePartnerHalos();
            if (_status != null) _status.canvasRenderer.SetAlpha(0f);
            if (_cue != null) _cue.anchoredPosition = new Vector2(0, -464);
        }

        private static int HealManaCost(GridUnitInstance unit) => 16 + unit.rank * 2;

        private void HealSelectedDefender()
        {
            if (!_playing || _matchPaused || _selectedSlot < 0) return;
            UnitView slot = _units[_selectedSlot];
            GridUnitInstance unit = slot.Unit;
            if (unit == null || unit.BattleHealth >= unit.BattleMaxHealth) return;
            int cost = HealManaCost(unit);
            if (_economy.currentMana < cost) return;
            float recovered = Mathf.Min(unit.BattleMaxHealth - unit.BattleHealth, unit.BattleMaxHealth * .42f);
            unit.BattleHealth += recovered;
            _economy.AddMana(-cost);
            Vector2 at = SlotCenter(unit.slotIndex);
            StageBurst(at, Mint, 8);
            SpawnFloatingText(at + Vector2.up * 50, $"+{Mathf.CeilToInt(recovered)} vida", Mint, 25, .62f, 1.05f);
            RefreshDefenderHealth(slot);
            RefreshHud();
        }

        private BattleElement AssignEnemyElement(EnemyKind kind)
        {
            if (!HasEnemyCounterattacks) return BattleElement.Neutral;
            if (kind == EnemyKind.Tank) return BattleElement.Stone;
            if (kind == EnemyKind.Flyer) return BattleElement.Lightning;
            return CampaignClimate switch
            {
                DefenseMode.Frost => BattleElement.Water,
                DefenseMode.Desert => BattleElement.Fire,
                DefenseMode.Jungle => BattleElement.Nature,
                _ => kind == EnemyKind.Queen ? BattleElement.Stone : BattleElement.Nature
            };
        }

        private void TickEnemyCounterattack(EnemyView view)
        {
            if (!HasEnemyCounterattacks || !view.Enemy.IsTargetable || view.Enemy.stunTimer > 0 || _matchClock < view.NextCounterattack) return;
            if (view.Kind is EnemyKind.Scout or EnemyKind.Bandit && _mode == DefenseMode.Campaign && _routeLevel < 4) return;
            view.NextCounterattack = _matchClock + .45f;
            float reach = view.Enemy.isBoss || view.Kind == EnemyKind.Slinger ? 3.25f : 2.15f;
            float bestScore = float.PositiveInfinity;
            UnitView target = null;
            Vector3 origin = view.Enemy.transform.position;
            foreach (var defender in _units)
            {
                if (defender.Unit == null || _matchClock < defender.Unit.NextEnemyHit) continue;
                float distance = (defender.Combat.transform.position - origin).sqrMagnitude;
                if (distance > reach * reach) continue;
                // Stone defenders taunt nearby melee foes; Slingers/Bosses prioritize high-rank carries!
                float score = view.Kind == EnemyKind.Slinger
                    ? -defender.Unit.rank * 4f + distance * 0.25f
                    : defender.Combat.Element == BattleElement.Stone ? distance - .9f : distance;
                if (score >= bestScore) continue;
                target = defender;
                bestScore = score;
            }
            if (target == null) return;

            view.NextCounterattack = _matchClock + (view.Enemy.isBoss ? 2.55f : 3.2f);
            GridUnitInstance unit = target.Unit;
            unit.NextEnemyHit = _matchClock + 1.05f;
            int guard = PlayerProgression.Find(_profile, unit.unitId)?.guardTraining ?? 0;
            float damage = (view.Enemy.isBoss ? 18f : 8.5f) + Mathf.Min(_routeLevel, 40) * .30f;
            float guardianMit = GuardianDamageMitigationFor(unit.slotIndex);
            damage *= BattleElements.Multiplier(view.Enemy.Element, target.Combat.Element) * (1f - Mathf.Clamp(guard, 0, 12) * .02f) * (1f - guardianMit) * (1f - _boardStoneMitigation);
            unit.BattleHealth = Mathf.Max(0, unit.BattleHealth - damage);
            Vector2 at = SlotCenter(unit.slotIndex);
            FlashAttack(origin, target.Combat.transform.position, "marsh_slinger");
            SpawnFloatingText(at + Vector2.up * 51, $"−{Mathf.CeilToInt(damage)} vida", Peach, 23, .58f, 1.02f);
            if (unit.BattleHealth <= 0)
            {
                if (_selectedSlot == unit.slotIndex) ClearSelection();
                _grid.RemoveDefeatedUnit(unit);
                StageBurst(at, Peach, 9);
                return;
            }
            RefreshDefenderHealth(target);
        }
    }
}
