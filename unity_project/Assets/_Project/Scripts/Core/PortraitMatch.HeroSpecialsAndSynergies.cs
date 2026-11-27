using System;
using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Studio V3 Gameplay Core:
    /// 1. 6 Hero Tactical Classes (Tirador, Artillero, Conjurador, Guardián, Bardo, Alquimista)
    ///    with active Board Class Synergies.
    /// 2. Active "Sobrecarga del Líder" Ultimate ability charging from merges, combos & kills,
    ///    available from Stage 1 even before forging a Sanctuary Relic.
    /// 3. Real-time MVP Hero damage tracker (displayed on Victory/Defeat).
    /// 4. Zero-permission native Android haptic feedback bridge + PlayerPrefs toggle.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const string KeyHapticsOff = "CAPY_HAPTICS_OFF";

        // Hero Overdrive ("Sobrecarga del Líder")
        private Button _heroOverdriveBtn;
        private Text _heroOverdriveLabel;
        private float _heroOverdriveCharge; // 0..100
        private float _boardClassCritChance;
        private float _boardClassComboBonus;
        private float _boardClassSpeedBonus;
        private float _boardClassAoeBonus;
        private float _boardClassSlowBonus;
        private float _boardClassManaMult = 1f;
        private float _boardOverdriveChargeMult = 1f;
        private string _activeClassSynergySummary = "";
        private bool _guardianBastion2Active;
        private bool _guardianBastion4Active;

        // Per-match damage tracking for true MVP Hero attribution
        private readonly Dictionary<string, float> _matchDamageByHero = new Dictionary<string, float>(12);
        private readonly Dictionary<string, float> _pendingHitTotals = new Dictionary<string, float>(8);
        private float _matchTotalDamageDealt;

        internal bool HapticsEnabled => PlayerPrefs.GetInt(KeyHapticsOff, 0) == 0;
        internal float HeroOverdriveCharge => _heroOverdriveCharge;
        internal string ActiveClassSynergySummary => _activeClassSynergySummary;

        internal void ToggleHapticsPreference()
        {
            bool nextEnabled = !HapticsEnabled;
            PlayerPrefs.SetInt(KeyHapticsOff, nextEnabled ? 0 : 1);
            PlayerPrefs.Save();
            if (nextEnabled) TriggerHaptic(0);
            RefreshSettingsLabels();
            RefreshPauseTacticalIntel();
        }

        internal void TriggerHaptic(int kind)
        {
            if (!HapticsEnabled || Application.isBatchMode) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("com.novvin.capybattle.CapyDeviceDiagnosticsBridge");
                bridge.CallStatic("performHaptic", activity, Mathf.Clamp(kind, 0, 2));
            }
            catch { }
#endif
        }

        private void CreateHeroOverdriveControl()
        {
            if (_battle == null) return;
            _heroOverdriveBtn = MakeCombatButton("Sobrecarga del Líder", _battle, new Vector2(264, -645), new Vector2(414, 72),
                Saffron, () => TriggerHeroOverdrive(), out _heroOverdriveLabel);
            _heroOverdriveLabel.fontSize = _heroOverdriveLabel.resizeTextMaxSize = 24;
            _heroOverdriveLabel.resizeTextMinSize = 15;
            _heroOverdriveBtn.gameObject.SetActive(false);
        }

        private void ResetHeroSpecialsMatchState()
        {
            _heroOverdriveCharge = 20f;
            _matchDamageByHero.Clear();
            _pendingHitTotals.Clear();
            _matchTotalDamageDealt = 0f;
            RefreshHeroOverdriveUi();
        }

        internal void AddOverdriveCharge(float amount)
        {
            if (!_playing || _matchPaused || amount <= 0f) return;
            _heroOverdriveCharge = Mathf.Min(100f, _heroOverdriveCharge + amount * _boardOverdriveChargeMult * _boardElementOverdriveMult);
        }

        private void HandleUnitDamageAttributed(string unitId, float dmg)
        {
            if (!_playing || string.IsNullOrEmpty(unitId) || dmg <= 0f) return;
            _matchDamageByHero.TryGetValue(unitId, out float prev);
            _matchDamageByHero[unitId] = prev + dmg;
            _matchTotalDamageDealt += dmg;
        }

        private void HandleRequestedAllyHeal(int sourceSlot, float healFraction, bool neighborsOnly)
        {
            if (!_playing || _matchPaused) return;
            float healBoost = _boardClassManaMult > 1f ? 1.20f : 1f;
            UnitView bestTarget = null;
            float lowestPct = 1f;

            if (neighborsOnly)
            {
                int healed = 0;
                foreach (int neighbor in _grid.GetOrthogonalNeighbors(sourceSlot))
                {
                    UnitView v = _units[neighbor];
                    if (v?.Unit == null || v.Unit.BattleMaxHealth <= 0f || v.Unit.BattleHealth >= v.Unit.BattleMaxHealth) continue;
                    float gain = Mathf.Min(v.Unit.BattleMaxHealth - v.Unit.BattleHealth, v.Unit.BattleMaxHealth * healFraction * healBoost);
                    v.Unit.BattleHealth += gain;
                    RefreshDefenderHealth(v);
                    Vector2 at = SlotCenter(neighbor);
                    StageBurst(at, Mint, 4);
                    healed++;
                }
                if (healed > 0)
                    SpawnFloatingText(SlotCenter(sourceSlot) + Vector2.up * 44f, $"¡Bastión +{healed}!", Mint, 22, 0.6f, 1.08f);
                return;
            }

            for (int i = 0; i < _units.Length; i++)
            {
                UnitView v = _units[i];
                if (v?.Unit == null || v.Unit.BattleMaxHealth <= 0f) continue;
                float pct = v.Unit.BattleHealth / v.Unit.BattleMaxHealth;
                if (pct < lowestPct)
                {
                    lowestPct = pct;
                    bestTarget = v;
                }
            }
            if (bestTarget?.Unit == null || bestTarget.Unit.BattleHealth >= bestTarget.Unit.BattleMaxHealth) return;
            float recovered = Mathf.Min(bestTarget.Unit.BattleMaxHealth - bestTarget.Unit.BattleHealth,
                bestTarget.Unit.BattleMaxHealth * healFraction * healBoost);
            bestTarget.Unit.BattleHealth += recovered;
            RefreshDefenderHealth(bestTarget);
            Vector2 pos = SlotCenter(bestTarget.Unit.slotIndex);
            StageBurst(pos, Mint, 5);
            SpawnFloatingText(pos + Vector2.up * 44f, $"+{Mathf.CeilToInt(recovered)} HP", Mint, 22, 0.58f, 1.1f);
        }

        private void ComputeClassBoardSynergies(out float critChance, out float comboBonus, out float classSpeed,
            out float classAoe, out float classSlow, out float classManaMult, out string summary)
        {
            int tirador = 0, artillero = 0, conjurador = 0, guardian = 0, bardo = 0, alquimista = 0;
            for (int i = 0; i < _units.Length; i++)
            {
                GridUnitInstance u = _units[i]?.Unit;
                if (u == null || !_catalog.TryGetValue(u.unitId, out var entry)) continue;
                switch (entry.ResolvedHeroClass())
                {
                    case "Tirador": tirador++; break;
                    case "Artillero": artillero++; break;
                    case "Conjurador": conjurador++; break;
                    case "Guardián": guardian++; break;
                    case "Bardo": bardo++; break;
                    case "Alquimista": alquimista++; break;
                }
            }

            critChance = tirador >= 4 ? 0.24f : tirador >= 2 ? 0.12f : 0f;
            comboBonus = conjurador >= 4 ? 0.30f : conjurador >= 2 ? 0.15f : 0f;
            classSpeed = (bardo >= 2 ? 0.14f : 0f) + (tirador >= 4 ? 0.10f : 0f);
            classAoe = artillero >= 4 ? 0.40f : artillero >= 2 ? 0.20f : 0f;
            classSlow = conjurador >= 4 ? 0.30f : conjurador >= 2 ? 0.15f : 0f;
            classManaMult = alquimista >= 2 ? 1.15f : 1f;
            _boardOverdriveChargeMult = bardo >= 2 ? 1.15f : 1f;
            _guardianBastion2Active = guardian >= 2;
            _guardianBastion4Active = guardian >= 4;

            var parts = new List<string>(4);
            if (tirador >= 2) parts.Add($"Tirador ×{tirador} (+{Mathf.RoundToInt(critChance * 100)}% crít)");
            if (artillero >= 2) parts.Add($"Artillero ×{artillero} (+área)");
            if (conjurador >= 2) parts.Add($"Conjurador ×{conjurador} (+combo)");
            if (guardian >= 2) parts.Add($"Guardián ×{guardian} (-{(_guardianBastion4Active ? 32 : 18)}% daño)");
            if (bardo >= 2) parts.Add($"Bardo ×{bardo} (+14% vel.)");
            if (alquimista >= 2) parts.Add($"Alquimista ×{alquimista} (+15% maná)");
            summary = parts.Count > 0 ? string.Join(" · ", parts) : "";
        }

        private float GuardianDamageMitigationFor(int slotIndex)
        {
            float baseRed = _guardianBastion4Active ? 0.32f : _guardianBastion2Active ? 0.18f : 0f;
            if (baseRed <= 0f) return 0f;
            foreach (int n in _grid.GetOrthogonalNeighbors(slotIndex))
            {
                var adj = _units[n]?.Unit;
                if (adj != null && _catalog.TryGetValue(adj.unitId, out var e) && e.ResolvedHeroClass() == "Guardián")
                    return baseRed;
            }
            return _guardianBastion4Active ? 0.14f : 0f;
        }

        private UnitView ResolveLeadHeroOnBoard()
        {
            UnitView best = null;
            int bestScore = -1;
            for (int i = 0; i < _units.Length; i++)
            {
                UnitView v = _units[i];
                if (v?.Unit == null) continue;
                int rarBonus = _catalog.TryGetValue(v.Unit.unitId, out var e)
                    ? (e.rarity == "Legendary" ? 40 : e.rarity == "Epic" ? 30 : e.rarity == "Rare" ? 20 : 10)
                    : 10;
                int score = v.Unit.rank * 100 + rarBonus - i;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = v;
                }
            }
            return best;
        }

        internal bool TriggerHeroOverdrive()
        {
            if (!_playing || _matchPaused || _heroOverdriveCharge < 99.9f || IsWaveCardsMode || _mode == DefenseMode.LocalCoop)
                return false;

            UnitView lead = ResolveLeadHeroOnBoard();
            BattleElement elem = lead?.Combat != null ? lead.Combat.Element : BattleElement.Nature;
            string leadId = lead?.Unit?.unitId ?? "capi_archer";
            string leadName = ShortHeroName(leadId);
            int leadRank = lead?.Unit?.rank ?? 1;

            _heroOverdriveCharge = 0f;
            float baseUltimateDmg = (42f + leadRank * 28f + _wave.currentWave * 10f) * (1f + _boardSynergyDamageBonus);

            int impacted = 0;
            foreach (EnemyEntity enemy in _targets)
            {
                if (enemy == null || !enemy.gameObject.activeSelf) continue;
                float dmg = baseUltimateDmg * BattleElements.Multiplier(elem, enemy.Element);
                enemy.TakeDamage(dmg, isCrit: true, bonusVsShield: true);
                HandleUnitDamageAttributed(leadId, dmg);
                if (enemy.gameObject.activeSelf)
                {
                    if (elem == BattleElement.Water) enemy.ApplySlow(0.55f, 3.2f);
                    else if (elem == BattleElement.Fire) enemy.ApplyBurn(baseUltimateDmg * 0.28f, 3.5f);
                    else if (elem == BattleElement.Stone) enemy.ApplyStun(1.4f);
                    else if (elem == BattleElement.Lightning) enemy.ApplyArmorShred(0.25f, 3.5f);
                    else enemy.ApplyVulnerable(0.20f, 3.2f);
                }
                impacted++;
            }

            int manaGain = elem == BattleElement.Nature ? 14 : 6;
            _economy.AddMana(manaGain);
            RecordTelemetryManaGenerated(manaGain);

            // Restore 20% HP on injured defenders
            for (int i = 0; i < _units.Length; i++)
            {
                UnitView v = _units[i];
                if (v?.Unit == null || v.Unit.BattleMaxHealth <= 0f) continue;
                v.Unit.BattleHealth = Mathf.Min(v.Unit.BattleMaxHealth, v.Unit.BattleHealth + v.Unit.BattleMaxHealth * 0.20f);
                RefreshDefenderHealth(v);
            }

            Color fxColor = elem switch
            {
                BattleElement.Fire => Peach,
                BattleElement.Water => NovvinAqua,
                BattleElement.Lightning => GoldStar,
                BattleElement.Stone => Saffron,
                _ => Mint
            };
            Vector2 center = lead?.Unit != null ? SlotCenter(lead.Unit.slotIndex) : new Vector2(0, 60);
            SpawnRingBurst(center, fxColor, 420f, 0.55f);
            StageBurst(center, fxColor, 20);
            TriggerScreenShake(0.20f, 11f);
            TriggerHaptic(2);
            _audioManager?.PlaySfx("sfx_merge_nova", 0.92f, 0.04f);

            string title = elem switch
            {
                BattleElement.Fire => "¡Cataclismo Solar!",
                BattleElement.Water => "¡Cero Absoluto!",
                BattleElement.Lightning => "¡Tempestad Voltaica!",
                BattleElement.Stone => "¡Juicio Sísmico!",
                _ => "¡Lluvia Esmeralda!"
            };
            SpawnFloatingText(new Vector2(0, 120), $"{title} ({leadName})", fxColor, 36, 1.0f, 1.38f);
            _status.text = $"{title} ({leadName}): +{manaGain} maná · {impacted} invasores impactados.";
            RefreshHeroOverdriveUi();
            RefreshHud();
            return true;
        }

        private void RefreshHeroOverdriveUi()
        {
            if (_heroOverdriveBtn == null) return;
            bool show = _playing && !IsWaveCardsMode && _mode != DefenseMode.LocalCoop;
            _heroOverdriveBtn.gameObject.SetActive(show);
            if (!show) return;

            int rIdx = _profile != null ? _profile.equippedRelic : -1;
            bool hasRelic = rIdx >= 0 && rIdx < RelicCount;

            // Dynamically share or occupy the right side of the y=-645 Mana bar cleanly!
            var rt = (RectTransform)_heroOverdriveBtn.transform;
            if (hasRelic)
            {
                rt.anchoredPosition = new Vector2(146, -645);
                rt.sizeDelta = new Vector2(224, 72);
                if (_relicSkillBtn != null)
                {
                    var rrt = (RectTransform)_relicSkillBtn.transform;
                    rrt.anchoredPosition = new Vector2(382, -645);
                    rrt.sizeDelta = new Vector2(204, 72);
                }
            }
            else
            {
                rt.anchoredPosition = new Vector2(264, -645);
                rt.sizeDelta = new Vector2(414, 72);
            }

            bool ready = _heroOverdriveCharge >= 99.9f && !_matchPaused;
            _heroOverdriveBtn.interactable = ready;
            _heroOverdriveLabel.text = ready
                ? "¡Sobrecarga Lista!"
                : $"Sobrecarga · {Mathf.FloorToInt(_heroOverdriveCharge)}%";
            var plate = _heroOverdriveBtn.targetGraphic as CombatPlateGraphic;
            if (plate != null)
                plate.color = ready ? SummonReadyFill : new Color32(42, 46, 98, 248);
            _heroOverdriveLabel.color = ready ? SummonReadyInk : Cream;
        }

        internal void ResolveMatchMvpHero(out string heroId, out string heroName, out int sharePct)
        {
            heroId = _battleLineup != null && _battleLineup.Count > 0 ? _battleLineup[0].unit_id : "mascot";
            float bestDmg = 0f;
            foreach (var kv in _matchDamageByHero)
            {
                if (kv.Value > bestDmg)
                {
                    bestDmg = kv.Value;
                    heroId = kv.Key;
                }
            }
            heroName = ShortHeroName(heroId);
            sharePct = _matchTotalDamageDealt > 1f
                ? Mathf.Clamp(Mathf.RoundToInt((bestDmg / _matchTotalDamageDealt) * 100f), 1, 100)
                : 0;
        }
    }
}
