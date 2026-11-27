using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Cycle 1 Commercial Combat Depth:
    /// - Live Elemental Board Synergies HUD (Armonía del Junco, Brasa Termal, Corriente Clara, Brote Vivo)
    /// - Per-unit Tactical Targeting Priority (Cercano / Avanzado / Fuerte-Jefe / Débil)
    /// - Rank 3+ Merge Overdrive shockwave burst (¡FUSIÓN SUPREMA!)
    /// - Multi-Phase Boss 1 (Reina del Fango: Mud Armor + Mud Puddle + Frenzy) &
    ///   Boss 2 (Coloso Obsidiana: Obsidian Shield Bar + Escort Summon + Seismic Slam + Volcanic Crit Window)
    /// - Elemental Combo VFX callouts (¡VAPOR TERMAL!, ¡ELECTROCUCIÓN!, ¡GRIETA!)
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private RectTransform _synergyPill;
        private Text _synergyText;
        private Button _fieldPriorityBtn;
        private Text _fieldPriorityLabel;
        private RectTransform _bossShieldBack;
        private RectTransform _bossShieldFill;
        private Text _stageModifierChip;

        private float _boardSynergyDamageBonus;
        private float _boardSynergySpeedBonus;
        private float _boardSynergyAoeBonus;
        private float _boardSynergySlowBonus;
        private float _boardSynergyManaKillMult = 1f;
        private float _boardStoneMitigation;
        private float _boardElementOverdriveMult = 1f;
        private string _activeSynergySummary = "";
        private int _matchElementalCombos;
        private int _matchSupremeMerges;
        private int _matchShieldsBroken;
        private CampaignTacticProgress _campaignTactics;

        internal string ActiveSynergySummary => _activeSynergySummary;
        internal int MatchElementalCombos => _matchElementalCombos;
        internal int MatchSupremeMerges => _matchSupremeMerges;
        internal float BoardStoneMitigation => _boardStoneMitigation;

        private void CreateCombatDepthHud()
        {
            // Compact tactical synergy + stage modifier strip cleanly tucked at y=605 (hidden while _bossMeter is visible!)
            _synergyPill = HubCard("Sinergias tácticas", _battle, new Vector2(0, 605), new Vector2(960, 50), HubCoal, HubAccent);
            _synergyText = Label("Resumen sinergias", _synergyPill, "", Vector2.zero, new Vector2(920, 40), 23, NovvinAqua, true);
            _synergyText.resizeTextMinSize = 16;
            AddLabelOutline(_synergyText, PlumInk, 2);
            _synergyPill.gameObject.SetActive(false);

            // Obsidian Shield sub-bar beneath Boss HP bar (visible only when boss has shieldHp > 0)
            if (_bossMeter != null)
            {
                _bossShieldBack = Rect("Marco escudo jefe", _bossMeter, new Vector2(16, -24), new Vector2(444, 10));
                AddArt(_bossShieldBack, null, new Color32(24, 14, 44, 235));
                _bossShieldFill = Rect("Escudo jefe", _bossShieldBack, new Vector2(-220, 0), new Vector2(440, 6));
                _bossShieldFill.pivot = new Vector2(0f, 0.5f);
                AddArt(_bossShieldFill, null, new Color32(190, 120, 255, 255));
                _bossShieldBack.gameObject.SetActive(false);
            }

            // Tactical target priority toggle inside _fieldCard (cleanly beside Curar without overlap)
            if (_fieldCard != null)
            {
                _fieldName.rectTransform.anchoredPosition = new Vector2(-202, 25);
                _fieldName.rectTransform.sizeDelta = new Vector2(510, 46);
                _fieldStats.rectTransform.anchoredPosition = new Vector2(-202, -23);
                _fieldStats.rectTransform.sizeDelta = new Vector2(510, 46);
                _fieldHeal.GetComponent<RectTransform>().anchoredPosition = new Vector2(368, 0);
                _fieldHeal.GetComponent<RectTransform>().sizeDelta = new Vector2(210, 78);
                _fieldPriorityBtn = MakeCombatButton("Prioridad objetivo", _fieldCard, new Vector2(150, 0), new Vector2(204, 78),
                    DeepTeal, CycleSelectedDefenderPriority, out _fieldPriorityLabel);
                _fieldPriorityLabel.fontSize = _fieldPriorityLabel.resizeTextMaxSize = 24;
                _fieldPriorityLabel.resizeTextMinSize = 15;
                _fieldPriorityLabel.text = "Foco:\nCercano";
            }
        }

        private void ResetCombatDepthMatchState()
        {
            _matchElementalCombos = 0;
            _matchSupremeMerges = 0;
            _matchShieldsBroken = 0;
            _campaignTactics = default;
            if (_bossShieldBack != null) _bossShieldBack.gameObject.SetActive(false);
            ResetStudioV4TacticalState();
            RecalculateBoardSynergies();
        }

        private void CycleSelectedDefenderPriority()
        {
            if (!_playing || _matchPaused || _selectedSlot < 0 || _selectedSlot >= _units.Length) return;
            var slot = _units[_selectedSlot];
            if (slot?.Unit == null || slot.Combat == null) return;
            slot.Combat.CycleTargetPriority();
            PlayCue(0);
            RefreshBattleReadout(force: true);
        }

        private void RefreshFieldPriorityUi(UnitView slot)
        {
            if (_fieldPriorityLabel == null || slot?.Combat == null) return;
            _fieldPriorityLabel.text = "Foco:\n" + UnitCombatController.TargetPriorityLabel(slot.Combat.targetPriority);
        }

        private void RecalculateBoardSynergies()
        {
            int fire = 0, water = 0, nature = 0, lightning = 0, stone = 0;
            for (int i = 0; i < _units.Length; i++)
            {
                var u = _units[i]?.Unit;
                if (u == null) continue;
                var elem = _units[i].Combat.Element;
                switch (elem)
                {
                    case BattleElement.Fire: fire++; break;
                    case BattleElement.Water: water++; break;
                    case BattleElement.Nature: nature++; break;
                    case BattleElement.Lightning: lightning++; break;
                    case BattleElement.Stone: stone++; break;
                }
            }

            int distinct = (fire > 0 ? 1 : 0) + (water > 0 ? 1 : 0) + (nature > 0 ? 1 : 0) + (lightning > 0 ? 1 : 0) + (stone > 0 ? 1 : 0);
            _boardSynergyDamageBonus = 0f;
            _boardSynergySpeedBonus = 0f;
            _boardSynergyAoeBonus = 0f;
            _boardSynergySlowBonus = 0f;
            _boardSynergyManaKillMult = 1f;
            _boardStoneMitigation = 0f;
            _boardElementOverdriveMult = 1f;

            var tags = new List<string>(6);
            if (distinct >= 3)
            {
                _boardSynergyDamageBonus += 0.12f;
                _boardSynergySpeedBonus += 0.10f;
                tags.Add($"Armonía ({distinct} elem): +12% daño, +10% vel.");
            }
            if (fire >= 2)
            {
                _boardSynergyDamageBonus += 0.12f;
                _boardSynergyAoeBonus += 0.35f;
                tags.Add("Brasa ×2: +12% daño fuego");
            }
            if (water >= 2)
            {
                _boardSynergySlowBonus += 0.25f;
                tags.Add("Corriente ×2: +25% escarcha");
            }
            if (nature >= 2)
            {
                _boardSynergyManaKillMult = 1.15f;
                tags.Add("Brote ×2: +15% maná");
            }
            if (lightning >= 2)
            {
                _boardSynergySpeedBonus += 0.14f;
                _boardElementOverdriveMult = 1.10f;
                tags.Add("Tormenta ×2: +14% vel.");
            }
            if (stone >= 2)
            {
                _boardSynergyDamageBonus += 0.15f;
                _boardStoneMitigation = 0.16f;
                tags.Add("Monolito ×2: +15% daño, -16% recib.");
            }

            ComputeClassBoardSynergies(out _boardClassCritChance, out _boardClassComboBonus,
                out _boardClassSpeedBonus, out _boardClassAoeBonus, out _boardClassSlowBonus,
                out _boardClassManaMult, out _activeClassSynergySummary);

            float stageLightningBonus = _mode == DefenseMode.Campaign ? CampaignStageCatalog.Get(_routeLevel).LightningSpeedBonus : 0f;

            for (int i = 0; i < _units.Length; i++)
            {
                var slot = _units[i];
                if (slot?.Combat == null) continue;
                slot.Combat.synergyDamageBonus = _boardSynergyDamageBonus;
                slot.Combat.synergyAoeBonus = _boardSynergyAoeBonus + _boardClassAoeBonus;
                slot.Combat.synergySlowDurationBonus = _boardSynergySlowBonus + _boardClassSlowBonus;
                slot.Combat.classCritChance = _boardClassCritChance;
                slot.Combat.classComboPotencyBonus = _boardClassComboBonus;
                float extraSpd = _boardSynergySpeedBonus + _boardClassSpeedBonus;
                if (stageLightningBonus > 0f && slot.Unit != null &&
                    (slot.Combat.Element == BattleElement.Lightning || slot.Unit.unitId == "capi_wind_totem"))
                    extraSpd += stageLightningBonus;
                slot.Combat.attackSpeedBonusFromSynergy += extraSpd;
            }

            string combined = _activeClassSynergySummary.Length > 0 && tags.Count > 0
                ? $"{string.Join("  ·  ", tags)}  ·  {_activeClassSynergySummary}"
                : tags.Count > 0 ? string.Join("  ·  ", tags) : _activeClassSynergySummary;
            if (combined.Length > 0) _campaignTactics.synergy = true;
            _activeSynergySummary = combined;
            RefreshSynergyBannerVisibility();
            RefreshWaveThreatIntelUi();
        }

        private void RefreshSynergyBannerVisibility()
        {
            if (_synergyPill == null) return;
            bool blockedByHud = !_playing || TwoTowers || IsWaveCardsMode || (_bossMeter != null && _bossMeter.gameObject.activeSelf);
            if (blockedByHud)
            {
                _synergyPill.gameObject.SetActive(false);
                return;
            }
            if (!string.IsNullOrEmpty(_activeSynergySummary))
            {
                _synergyText.text = "SINERGIA · " + _activeSynergySummary;
                _synergyText.color = GoldStar;
                _synergyPill.gameObject.SetActive(true);
            }
            else if (_mode == DefenseMode.Campaign)
            {
                var spec = CampaignStageCatalog.Get(_routeLevel);
                _synergyText.text = $"{spec.Code} {spec.Title} · {spec.Modifier}";
                _synergyText.color = NovvinAqua;
                _synergyPill.gameObject.SetActive(true);
            }
            else
            {
                _synergyPill.gameObject.SetActive(false);
            }
        }

        private void HandleElementalCombo(Vector3 worldPos, string label, Color color)
        {
            _matchElementalCombos++;
            _campaignTactics.synergy = true;
            AddOverdriveCharge(12f);
            Vector2 pos = (Vector2)worldPos * 100f;
            SpawnFloatingText(pos + Vector2.up * 36f, label, color, 34, 0.85f, 1.38f);
            SpawnRingBurst(pos, color, 230f, 0.36f);
            StageBurst(pos, color, 10);
            _audioManager?.PlaySfx("sfx_merge_nova", 0.55f, 0.14f, minCooldown: 0.16f);
        }

        private void TriggerMergeOverdrive(GridUnitInstance merged)
        {
            if (!_playing || merged == null) return;
            if (merged.rank >= 2) _campaignTactics.merged = true;
            AddOverdriveCharge(merged.rank >= 3 ? 40f : 28f);
            RefreshHeroOverdriveUi();
            if (merged.rank < 3) return;
            _matchSupremeMerges++;
            Vector2 center = SlotCenter(merged.slotIndex);
            Color vfxTint = EquippedMergeVfxColor(GoldStar);
            SpawnRingBurst(center, vfxTint, 340f, 0.48f);
            StageBurst(center, vfxTint, 18);
            TriggerScreenShake(0.16f, 9f);
            TriggerHaptic(2);
            _audioManager?.PlaySfx("sfx_merge_nova", 0.90f, 0.05f);

            int manaBonus = 4 + merged.rank;
            _economy.AddMana(manaBonus);
            float novaDamage = 22f * merged.rank * (1f + _boardSynergyDamageBonus);
            int hits = 0;
            foreach (EnemyEntity enemy in _targets)
            {
                if (enemy == null || !enemy.gameObject.activeSelf) continue;
                enemy.TakeDamage(novaDamage, isCrit: true, bonusVsShield: true);
                if (enemy.gameObject.activeSelf) enemy.ApplySlow(0.32f, 1.4f);
                hits++;
            }
            SpawnFloatingText(center + Vector2.up * 54f, $"¡FUSIÓN SUPREMA R{merged.rank}! +{manaBonus} Maná", vfxTint, 35, 1.0f, 1.38f);
            if (hits > 0)
                _status.text = $"¡Fusión Suprema R{merged.rank}! Onda expansiva alcanzó a {hits} invasores (+{manaBonus} maná).";
        }

        private CampaignBossArchetype ResolveBossArchetypeForMatch()
        {
            if (_mode == DefenseMode.BossRush)
                return _wave.currentWave switch
                {
                    >= 3 => CampaignBossArchetype.EclipseSovereign,
                    2 => CampaignBossArchetype.ObsidianColossus,
                    _ => CampaignBossArchetype.MudQueen
                };
            if (_mode == DefenseMode.Campaign)
                return CampaignStageCatalog.Get(_routeLevel).Boss;
            if (_mode == DefenseMode.EclipseTower)
            {
                if (_eclipseTowerCurrentFloor >= 10 || _eclipseTowerCurrentFloor % 5 == 0)
                    return CampaignBossArchetype.EclipseSovereign;
                if (_eclipseTowerCurrentFloor >= 6)
                    return CampaignBossArchetype.MagmaEmperor;
                return CampaignBossArchetype.VenomHydra;
            }
            if (_mode == DefenseMode.Horde)
            {
                if (_wave.currentWave >= 25) return CampaignBossArchetype.EclipseSovereign;
                if (_wave.currentWave >= 20) return CampaignBossArchetype.MagmaEmperor;
                if (_wave.currentWave >= 15) return CampaignBossArchetype.VenomHydra;
                if (_wave.currentWave >= 10) return CampaignBossArchetype.ObsidianColossus;
            }
            return CampaignBossArchetype.MudQueen;
        }

        private void ConfigureSpawnedBossDepth(EnemyView view)
        {
            var archetype = ResolveBossArchetypeForMatch();
            view.Enemy.bossArchetype = (int)archetype - 1; // 0=MudQueen, 1=ObsidianColossus, 2=VenomHydra, 3=MagmaEmperor, 4=EclipseSovereign
            view.Enemy.bossPhase = 0;
            view.ActionDelay = 4.5f;

            if (archetype == CampaignBossArchetype.ObsidianColossus)
            {
                string title = IsBossRushMode
                    ? $"Coloso Obsidiana · Fase {_wave.currentWave}"
                    : CampaignStageCatalog.BossDisplayName(archetype, _routeLevel);
                _bossName.text = title;
                view.Enemy.SetShield(view.Enemy.maxHp * 0.22f);
                view.Enemy.stunResistance = 0.20f;
                view.Enemy.Element = BattleElement.Stone;
                Texture2D colossusTex = StoryImage("Enemies/ObsidianColossus");
                if (colossusTex != null)
                {
                    view.Animation = new[] { colossusTex };
                    view.WalkStrip = _stripLib.Get("enemy_ObsidianColossus_walk");
                    view.RoarStrip = _stripLib.Get("enemy_ObsidianColossus_roar");
                    view.Art.texture = colossusTex;
                    view.Art.uvRect = WholeImage;
                }
                BattleCue(title, "Escudo de Obsidiana (débil a Rayo/Roca) · 3 Fases", view.Animation[0]);
            }
            else if (archetype == CampaignBossArchetype.VenomHydra)
            {
                string title = CampaignStageCatalog.BossDisplayName(archetype, _routeLevel);
                _bossName.text = title;
                view.Enemy.Element = BattleElement.Nature;
                view.Enemy.stunResistance = 0.15f;
                Texture2D hydraTex = StoryImage("Enemies/VenomHydra");
                var hydraWalk = _stripLib.Get("enemy_VenomHydra_walk");
                if (hydraTex != null || hydraWalk != null)
                {
                    view.Animation = new[] { hydraTex ?? StoryImage("Enemies/Queen") };
                    view.WalkStrip = hydraWalk;
                    view.RoarStrip = _stripLib.Get("enemy_VenomHydra_roar");
                    if (hydraWalk != null) FrameStripLibrary.ApplyFrame(view.Art, hydraWalk, 0);
                    else
                    {
                        view.Art.texture = hydraTex;
                        view.Art.uvRect = WholeImage;
                    }
                    view.Tint = Color.white;
                }
                else
                {
                    view.Tint = new Color32(146, 245, 168, 255);
                }
                view.Art.color = view.Tint;
                BattleCue(title, "Regeneración del Manglar · Usa Fuego o Hielo para cortarla", view.Animation[0]);
            }
            else if (archetype == CampaignBossArchetype.MagmaEmperor)
            {
                string title = CampaignStageCatalog.BossDisplayName(archetype, _routeLevel);
                _bossName.text = title;
                view.Enemy.SetShield(view.Enemy.maxHp * 0.28f);
                view.Enemy.Element = BattleElement.Fire;
                view.Enemy.stunResistance = 0.25f;
                Texture2D magmaTex = StoryImage("Enemies/MagmaEmperor") ?? StoryImage("Enemies/ObsidianColossus");
                var magmaWalk = _stripLib.Get("enemy_MagmaEmperor_walk");
                if (magmaTex != null || magmaWalk != null)
                {
                    view.Animation = new[] { magmaTex ?? StoryImage("Enemies/Queen") };
                    view.WalkStrip = magmaWalk;
                    view.RoarStrip = _stripLib.Get("enemy_MagmaEmperor_roar");
                    if (magmaWalk != null) FrameStripLibrary.ApplyFrame(view.Art, magmaWalk, 0);
                    else
                    {
                        view.Art.texture = magmaTex;
                        view.Art.uvRect = WholeImage;
                    }
                    view.Tint = (magmaWalk != null || magmaTex.name == "MagmaEmperor") ? Color.white : new Color32(255, 134, 92, 255);
                }
                else
                {
                    view.Tint = new Color32(255, 134, 92, 255);
                }
                view.Art.color = view.Tint;
                BattleCue(title, "Coraza de Magma (débil a Hielo/Agua) · Ola Piroclástica", view.Animation[0]);
            }
            else if (archetype == CampaignBossArchetype.EclipseSovereign)
            {
                string title = IsBossRushMode
                    ? $"Soberano del Eclipse · Fase {_wave.currentWave}"
                    : _mode == DefenseMode.EclipseTower
                        ? $"Soberano · Piso {_eclipseTowerCurrentFloor}"
                        : CampaignStageCatalog.BossDisplayName(archetype, _routeLevel);
                _bossName.text = title;
                view.Enemy.SetShield(view.Enemy.maxHp * 0.32f);
                view.Enemy.Element = BattleElement.Lightning;
                view.Enemy.stunResistance = 0.28f;
                Texture2D eclipseTex = StoryImage("Enemies/EclipseSovereign") ?? StoryImage("Enemies/ObsidianColossus");
                var eclipseWalk = _stripLib.Get("enemy_EclipseSovereign_walk");
                if (eclipseTex != null || eclipseWalk != null)
                {
                    view.Animation = new[] { eclipseTex ?? StoryImage("Enemies/Queen") };
                    view.WalkStrip = eclipseWalk;
                    view.RoarStrip = _stripLib.Get("enemy_EclipseSovereign_roar");
                    if (eclipseWalk != null) FrameStripLibrary.ApplyFrame(view.Art, eclipseWalk, 0);
                    else
                    {
                        view.Art.texture = eclipseTex;
                        view.Art.uvRect = WholeImage;
                    }
                    view.Tint = (eclipseWalk != null || eclipseTex.name == "EclipseSovereign") ? Color.white : new Color32(198, 144, 255, 255);
                }
                else
                {
                    view.Tint = new Color32(198, 144, 255, 255);
                }
                view.Art.color = view.Tint;
                BattleCue(title, "Escudo Astral · Interrumpe el Eclipse Drenador con Pulso", view.Animation[0]);
            }
            else
            {
                // Reina del Fango: gentle on 1-01 tutorial, full 3-phase on 1-04+ and BossRush
                if (_mode != DefenseMode.Campaign || _routeLevel >= 4)
                    view.Enemy.damageReduction = 0.12f;
            }
            RefreshBossShieldHud();
        }

        private void HandleBossShieldBroken(EnemyEntity boss)
        {
            if (boss == null) return;
            _matchShieldsBroken++;
            if (boss.isBoss && boss.bossArchetype is 1 or 4) _campaignTactics.shieldBroken = true;
            boss.ApplyStun(1.25f);
            Vector2 pos = (Vector2)boss.transform.localPosition * 100f;
            SpawnRingBurst(pos, NovvinAqua, 320f, 0.45f);
            StageBurst(pos, GoldStar, 20);
            SpawnFloatingText(pos + Vector2.up * 52f, "¡ESCUDO ROTO!", NovvinAqua, 40, 1.05f, 1.45f);
            TriggerScreenShake(0.22f, 12f);
            _audioManager?.PlaySfx("sfx_boss_shield_break", 0.95f, 0.04f);
            if (boss.isBoss) BattleCue("¡Escudo roto!", "El jefe queda expuesto", null);
            RefreshBossShieldHud();
        }

        private void AdvanceMultiPhaseBoss(EnemyView view, float delta)
        {
            if (!view.Enemy.isBoss) return;
            float hpPct = view.Enemy.maxHp > 0f ? view.Enemy.currentHp / view.Enemy.maxHp : 0f;

            if (view.Enemy.bossArchetype == 2)
            {
                // BOSS 3: Hidra del Manglar — regenerates 3.5% HP every 4.5s unless Burning or Frosted!
                view.ActionDelay -= delta;
                if (view.ActionDelay <= 0f)
                {
                    view.ActionDelay = 4.5f;
                    if (hpPct < 1f && (view.Enemy.IsBurning || view.Enemy.IsWetOrFrosted))
                        _campaignTactics.regenerationStopped = true;
                    else if (hpPct < 1f && view.Enemy.stunTimer <= 0f)
                    {
                        float heal = view.Enemy.maxHp * 0.035f;
                        view.Enemy.currentHp = Mathf.Min(view.Enemy.maxHp, view.Enemy.currentHp + heal);
                        Vector2 pos = (Vector2)view.Enemy.transform.localPosition * 100f;
                        SpawnRingBurst(pos, Mint, 240f, 0.36f);
                        SpawnFloatingText(pos + Vector2.up * 44f, "¡Regeneración!", Mint, 26, 0.80f, 1.2f);
                    }
                }
                if (view.Enemy.bossPhase < 1 && hpPct <= 0.60f)
                {
                    view.Enemy.bossPhase = 1;
                    SpawnBossEscortMinions(2);
                    BattleCue("¡Hidra Fase II: Enjambre!", "Libera esporas veloces · Aplica Fuego/Hielo", view.Animation[0]);
                    _audioManager?.PlaySfx("sfx_boss_roar", 0.9f, 0.04f);
                }
                else if (view.Enemy.bossPhase < 2 && hpPct <= 0.30f)
                {
                    view.Enemy.bossPhase = 2;
                    view.Raged = true;
                    view.Enemy.baseSpeed *= 1.18f;
                    view.Enemy.critVulnerabilityMultiplier = 1.40f;
                    BattleCue("¡Hidra Fase III: Frenesí!", "Vulnerable a críticos ×1,4", view.Animation[0]);
                }
                return;
            }

            if (view.Enemy.bossArchetype == 3)
            {
                if (view.Enemy.shieldHp > 0f && view.Enemy.IsWetOrFrosted) _campaignTactics.armorChilled = true;
                // BOSS 4: Emperador Magma — Phase 2 (<= 65%): Refreshes 15% Magma Shell + Escorts
                if (view.Enemy.bossPhase < 1 && hpPct <= 0.65f)
                {
                    view.Enemy.bossPhase = 1;
                    view.Enemy.SetShield(view.Enemy.maxHp * 0.15f);
                    SpawnBossEscortMinions(2);
                    _bossSpecialTimer = Mathf.Min(_bossSpecialTimer, 1.5f);
                    BattleCue("¡Emperador Fase II: Ola Piroclástica!", "Renueva Coraza de Magma · Usa Hielo/Pulso", view.Animation[0]);
                    _audioManager?.PlaySfx("sfx_boss_roar", 0.92f, 0.04f);
                }
                else if (view.Enemy.bossPhase < 2 && hpPct <= 0.32f)
                {
                    view.Enemy.bossPhase = 2;
                    view.Raged = true;
                    view.Enemy.baseSpeed *= 1.24f;
                    view.Enemy.critVulnerabilityMultiplier = 1.55f;
                    BattleCue("¡Emperador Fase III: Erupción!", "Avance volcánico · ¡Críticos ×1,55!", view.Animation[0]);
                }
                return;
            }

            if (view.Enemy.bossArchetype == 4)
            {
                // BOSS 5: Soberano del Eclipse — Phase 2 (<= 65%): Astral Shield + Escorts; Phase 3 (<= 30%): Eclipse Mana Drain!
                if (view.Enemy.bossPhase < 1 && hpPct <= 0.65f)
                {
                    view.Enemy.bossPhase = 1;
                    view.Enemy.SetShield(view.Enemy.maxHp * 0.18f);
                    SpawnBossEscortMinions(3);
                    _bossSpecialTimer = Mathf.Min(_bossSpecialTimer, 1.4f);
                    BattleCue("¡Soberano Fase II: Escudo Astral!", "Invoca escoltas del vacío · Rompe su barrera", view.Animation[0]);
                    _audioManager?.PlaySfx("sfx_boss_roar", 0.94f, 0.03f);
                }
                else if (view.Enemy.bossPhase < 2 && hpPct <= 0.30f)
                {
                    view.Enemy.bossPhase = 2;
                    view.Raged = true;
                    view.Enemy.baseSpeed *= 1.22f;
                    view.Enemy.critVulnerabilityMultiplier = 1.60f;
                    if (view.Enemy.stunTimer <= 0f)
                    {
                        float drain = Mathf.Min(12f, _economy.currentMana);
                        if (drain > 0f) _economy.AddMana(-drain);
                    }
                    Vector2 pos = (Vector2)view.Enemy.transform.localPosition * 100f;
                    SpawnRingBurst(pos, NovvinViolet, 380f, 0.52f);
                    BattleCue("¡Fase III: Eclipse Total!", "Drena maná · ¡Críticos y Etapa V hacen ×1,6!", view.Animation[0]);
                    TriggerScreenShake(0.22f, 11f);
                }
                return;
            }

            if (view.Enemy.bossArchetype == 1)
            {
                // BOSS 2: Coloso Obsidiana — Phase 2 (<= 65%): Summon 2 fast Scouts + Seismic warning
                if (view.Enemy.bossPhase < 1 && hpPct <= 0.65f)
                {
                    view.Enemy.bossPhase = 1;
                    view.Tint = new Color32(255, 212, 180, 255);
                    Vector2 pos = (Vector2)view.Enemy.transform.localPosition * 100f;
                    SpawnRingBurst(pos, NovvinViolet, 300f, 0.42f);
                    StageBurst(pos, NovvinViolet, 16);
                    BattleCue("¡Coloso Fase II: Escolta!", "Invoca exploradores y carga Terremoto", view.Animation[0]);
                    _bossSpecialTimer = Mathf.Min(_bossSpecialTimer, 1.4f);
                    SpawnBossEscortMinions(2);
                    _audioManager?.PlaySfx("sfx_boss_roar", 0.9f, 0.04f);
                }
                // BOSS 2: Phase 3 (<= 30%): Volcanic Frenzy + 1.5x Crit Vulnerability Window!
                else if (view.Enemy.bossPhase < 2 && hpPct <= 0.30f)
                {
                    view.Enemy.bossPhase = 2;
                    view.Raged = true;
                    view.Enemy.baseSpeed *= 1.22f;
                    view.Enemy.critVulnerabilityMultiplier = 1.50f;
                    view.Tint = Peach;
                    Vector2 pos = (Vector2)view.Enemy.transform.localPosition * 100f;
                    SpawnRingBurst(pos, Clay, 360f, 0.50f);
                    StageBurst(pos, GoldStar, 20);
                    TriggerScreenShake(0.20f, 10f);
                    BattleCue("¡Fase III: Furia Volcánica!", "Avanza rápido · ¡Críticos hacen ×1,5!", view.Animation[0]);
                    PlayCue(1);
                }
                return;
            }

            // BOSS 1: Reina del Fango — Phase 2 (<= 62% on stage >= 4 or BossRush): Mud Puddle disruption
            bool fullMudPhases = _mode != DefenseMode.Campaign || _routeLevel >= 4;
            if (fullMudPhases && view.Enemy.bossPhase < 1 && hpPct <= 0.62f)
            {
                view.Enemy.bossPhase = 1;
                view.Enemy.damageReduction = 0f; // Sheds mud armor into a board puddle!
                UnitView victim = PickRandomActiveDefender();
                if (victim != null)
                {
                    victim.Unit.MudSlowUntil = Time.time + 2.5f;
                    Vector2 slotPos = SlotCenter(victim.Unit.slotIndex);
                    StageBurst(slotPos, new Color32(168, 122, 82, 255), 12);
                    SpawnFloatingText(slotPos + Vector2.up * 46f, "¡Charco de barro!", Peach, 26, 0.95f, 1.15f);
                }
                BattleCue("¡Reina Fase II: Charco!", "Enloda un defensor · Muévelo o usa Pulso", view.Animation[0]);
            }
        }

        private void SpawnBossEscortMinions(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_enemies.Count >= 18) break;
                EnemyView view = _pool.Count > 0 ? _pool.Pop() : CreateEnemy();
                float hp = _wave.ComputeEnemyHp(Mathf.Min(_wave.currentWave, 30), false) * 0.52f;
                float speed = 1.55f * 1.38f;
                int lane = SpawnLane(_wave.currentWave, i);
                List<Vector3> route = RouteFor(lane);
                view.Enemy.Initialize(route, hp, speed, boss: false);
                view.Enemy.Lane = lane;
                view.Enemy.Element = BattleElement.Nature;
                view.Kind = EnemyKind.Scout;
                view.NextCounterattack = _matchClock + 2.5f;
                view.ActionDelay = 4f;
                view.Raged = false;
                view.Animation = EnemyArt(EnemyKind.Scout);
                view.WalkStrip = _stripLib.Get("enemy_Scout_walk");
                view.RoarStrip = null;
                view.WalkTime = 0f;
                view.LastHp = hp;
                view.HitFlashUntil = -1f;
                view.Tint = Color.white;
                view.Art.color = Color.white;
                view.Facing = 1;
                view.Art.rectTransform.localScale = Vector3.one;
                view.Art.texture = view.Animation[0];
                view.Art.uvRect = WholeImage;
                FrameStripLibrary.ApplyFrame(view.Art, view.WalkStrip, 0);
                view.Art.rectTransform.sizeDelta = Vector2.one * 132f;
                Vector2 startAt = (Vector2)route[0] * 100f;
                ShowEnemyArt(view, startAt);
                if (view.Shadow != null)
                {
                    view.Shadow.rectTransform.sizeDelta = new Vector2(90f, 30f);
                    view.Shadow.rectTransform.anchoredPosition = startAt + new Vector2(0, -44f);
                    view.Shadow.gameObject.SetActive(true);
                }
                if (view.HealthImage != null) view.HealthImage.color = Mint;
                _enemies.Add(view);
                _targets.Add(view.Enemy);
            }
        }

        private UnitView PickRandomActiveDefender()
        {
            var candidates = new List<UnitView>(12);
            for (int i = 0; i < _units.Length; i++)
                if (_units[i]?.Unit != null) candidates.Add(_units[i]);
            if (candidates.Count == 0) return null;
            return candidates[_visualRandom.Next(candidates.Count)];
        }

        private void ClearAllMudSlows()
        {
            for (int i = 0; i < _units.Length; i++)
                if (_units[i]?.Unit != null) _units[i].Unit.MudSlowUntil = 0f;
        }

        private void RefreshBossShieldHud()
        {
            if (_bossShieldBack == null || _bossShieldFill == null) return;
            bool hasShield = _activeBoss != null && _activeBoss.gameObject.activeSelf && _activeBoss.maxShieldHp > 0f && _activeBoss.shieldHp > 0f;
            _bossShieldBack.gameObject.SetActive(hasShield);
            if (hasShield)
                _bossShieldFill.localScale = new Vector3(Mathf.Clamp01(_activeBoss.shieldHp / _activeBoss.maxShieldHp), 1f, 1f);
        }

        private Color EquippedMergeVfxColor(Color fallback)
        {
            string fx = ActiveEquippedVfxId();
            return fx switch
            {
                "vfx_sakura_petals" => new Color32(255, 162, 212, 255),
                "vfx_novvin_aurora" => NovvinAqua,
                "vfx_solar_flare" => new Color32(255, 198, 62, 255),
                _ => fallback
            };
        }

        private string ActiveEquippedVfxId() => _profile?.commercial?.equippedVfxId ?? "";
    }
}
