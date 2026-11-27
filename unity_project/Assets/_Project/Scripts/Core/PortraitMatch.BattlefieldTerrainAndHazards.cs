using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Studio V3 Interactive Battlefield Terrain, Tactical Rune Tiles & Biome Hazards:
    /// 1. Three authored Strategic Rune Tiles per match on the 3x4 board:
    ///    - Veta Termal (+22% Vel. Ataque)
    ///    - Altar Rúnico (+24% Daño & +15% Alcance)
    ///    - Brote Sagrado (+4% Vida Máx/s + limpia lodo/escarcha)
    /// 2. Interactive Biome Environmental Node button (tap when charged):
    ///    - Aguas de Junco: Géiser Termal (AoE vapor + slow + 6 maná)
    ///    - Valle Nevado: Cristal Polar (40% slow global 2.8s)
    ///    - Selva: Cepa Enredadora (inmoviliza terrestres 1.3s; voladores sobrevuelan!)
    ///    - Cráter de Basalto: Falla Magmática (daño + rompe escudos)
    ///    - Eclipse: Obelisco Astral (retroceso gravitatorio -0.12 + vulnerabilidad +25%)
    /// 3. Dynamic Biome Environmental Hazards:
    ///    - Valle Nevado Ventisca (enfría 1 casilla sin aliado de Fuego cerca)
    ///    - Cráter de Basalto Meteoro Telegráfico (mueve o fusiona en 2.5s para ganar +8 Maná!)
    /// </summary>
    public sealed partial class PortraitMatch
    {
        internal enum TerrainRuneKind { None = 0, ThermalVent = 1, SolarAltar = 2, SacredSprout = 3 }

        private readonly TerrainRuneKind[] _slotRunes = new TerrainRuneKind[MergeGridManager.TotalSlots];
        private readonly RawImage[] _slotRuneRings = new RawImage[MergeGridManager.TotalSlots];
        private readonly Text[] _slotRuneBadges = new Text[MergeGridManager.TotalSlots];

        // Interactive Biome Environmental Node
        private Button _biomeHazardNodeBtn;
        private Text _biomeHazardNodeLabel;
        private float _biomeNodeCooldown;
        private float _biomeHazardEventTimer = 14f;
        private int _meteorTargetSlot = -1;
        private float _meteorCountdown;
        private RawImage _meteorTelegraphRing;
        private Text _waveThreatStripLabel;
        private RectTransform _waveThreatStrip;

        internal TerrainRuneKind SlotRuneAt(int slotIndex) =>
            (uint)slotIndex < (uint)_slotRunes.Length ? _slotRunes[slotIndex] : TerrainRuneKind.None;

        internal float BiomeNodeCooldownRemaining => _biomeNodeCooldown;
        internal int ActiveMeteorTargetSlot => _meteorTargetSlot;

        private void AttachTerrainSlotVisual(int index, RectTransform slotRoot)
        {
            if (slotRoot == null) return;
            var ring = AddArt(Rect("Runa del escenario", slotRoot, Vector2.zero, new Vector2(148, 120)),
                _pulseTexture ?? CreateRingTexture(), Color.clear);
            ring.transform.SetAsFirstSibling();
            ring.gameObject.SetActive(false);
            _slotRuneRings[index] = ring;

            var badge = Label("Etiqueta runa", slotRoot, "", new Vector2(-42, 48), new Vector2(68, 24), 16, GoldStar, true);
            badge.resizeTextMinSize = 13;
            badge.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(badge, PlumInk, 2);
            badge.gameObject.SetActive(false);
            _slotRuneBadges[index] = badge;
        }

        private void CreateBiomeInteractiveControls()
        {
            if (_battle == null) return;
            // Sits paired cleanly on bottom tray (+236, -882) in classic modes OR (+236, 602) in WaveCards
            _biomeHazardNodeBtn = MakeCombatButton("Nodo ambiental del bioma", _battle, new Vector2(236, -882), new Vector2(420, 68),
                Moss, () => TriggerBiomeInteractiveNode(), out _biomeHazardNodeLabel);
            _biomeHazardNodeLabel.fontSize = _biomeHazardNodeLabel.resizeTextMaxSize = 23;
            _biomeHazardNodeLabel.resizeTextMinSize = 15;
            _biomeHazardNodeBtn.gameObject.SetActive(false);

            if (_battleWorld != null)
            {
                _meteorTelegraphRing = AddArt(Rect("Aviso meteoro", _battleWorld, Vector2.zero, new Vector2(168, 146)),
                    _pulseTexture ?? CreateRingTexture(), new Color(1f, 0.24f, 0.18f, 0.92f));
                _meteorTelegraphRing.gameObject.SetActive(false);
            }

            // Clean upcoming Wave Threat Intelligence Strip above enemy perimeter path
            _waveThreatStrip = HubCard("Inteligencia de oleada", _battle, new Vector2(0, 558), new Vector2(920, 30),
                new Color32(18, 22, 42, 232), GoldStar);
            _waveThreatStripLabel = Label("Texto intel oleada", _waveThreatStrip, "", Vector2.zero, new Vector2(890, 28), 19, Cream, true);
            _waveThreatStripLabel.resizeTextMinSize = 14;
            AddLabelOutline(_waveThreatStripLabel, PlumInk, 1);
            _waveThreatStrip.gameObject.SetActive(false);
        }

        private DefenseMode ActiveBiomeClimate()
        {
            if (_mode == DefenseMode.Campaign)
            {
                int reg = Data.JourneyRules.Region(_routeLevel);
                if (reg >= 5) return DefenseMode.EclipseTower;
                if (reg == 4) return DefenseMode.Desert; // Basalt Crater handles volcano flag via _routeLevel >= 25
                return CampaignClimate;
            }
            return _mode;
        }

        private bool IsVolcanoBiomeActive =>
            _mode == DefenseMode.Campaign && Data.JourneyRules.Region(_routeLevel) == 4;

        private bool IsEclipseBiomeActive =>
            _mode == DefenseMode.EclipseTower || (_mode == DefenseMode.Campaign && Data.JourneyRules.Region(_routeLevel) >= 5);

        private string CurrentBiomeNodeTitle()
        {
            if (IsEclipseBiomeActive) return "Obelisco Astral";
            if (IsVolcanoBiomeActive) return "Falla Magmática";
            return ActiveBiomeClimate() switch
            {
                DefenseMode.Frost => "Cristal Polar",
                DefenseMode.Jungle => "Cepa Enredadora",
                DefenseMode.Desert => "Falla Magmática",
                _ => "Géiser Termal"
            };
        }

        internal static string RuneShortLabel(TerrainRuneKind kind) => kind switch
        {
            TerrainRuneKind.ThermalVent => "+VEL",
            TerrainRuneKind.SolarAltar => "+ATQ",
            TerrainRuneKind.SacredSprout => "+HP",
            _ => ""
        };

        internal static string RuneDescription(TerrainRuneKind kind) => kind switch
        {
            TerrainRuneKind.ThermalVent => "Veta Termal (+22% vel. ataque)",
            TerrainRuneKind.SolarAltar => "Altar Rúnico (+24% daño y +15% alcance)",
            TerrainRuneKind.SacredSprout => "Brote Sagrado (+4% HP/s y limpia barro)",
            _ => ""
        };

        private void InitializeMatchTerrainRunesAndHazards()
        {
            for (int i = 0; i < _slotRunes.Length; i++)
                _slotRunes[i] = TerrainRuneKind.None;

            // Deterministically place 3 strategic runes spread across columns/rows
            int seed = _mode == DefenseMode.Campaign ? _routeLevel * 37
                : _mode == DefenseMode.EclipseTower ? _eclipseTowerCurrentFloor * 53
                : _mode == DefenseMode.DailyChallenge ? UtcDay()
                : ((int)_mode + 1) * 19 + _wave.currentWave;
            var rng = new System.Random(seed);
            var pool = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
            TerrainRuneKind[] kinds = { TerrainRuneKind.ThermalVent, TerrainRuneKind.SolarAltar, TerrainRuneKind.SacredSprout };
            for (int k = 0; k < kinds.Length && pool.Count > 0; k++)
            {
                int pickIdx = rng.Next(pool.Count);
                int slot = pool[pickIdx];
                pool.RemoveAt(pickIdx);
                _slotRunes[slot] = kinds[k];
            }

            for (int i = 0; i < _units.Length; i++)
            {
                TerrainRuneKind rune = _slotRunes[i];
                bool has = rune != TerrainRuneKind.None;
                Color runeColor = rune switch
                {
                    TerrainRuneKind.ThermalVent => NovvinAqua,
                    TerrainRuneKind.SolarAltar => GoldStar,
                    TerrainRuneKind.SacredSprout => Mint,
                    _ => Color.clear
                };
                if (_slotRuneRings[i] != null)
                {
                    _slotRuneRings[i].color = has ? new Color(runeColor.r, runeColor.g, runeColor.b, 0.72f) : Color.clear;
                    _slotRuneRings[i].gameObject.SetActive(has);
                }
                if (_slotRuneBadges[i] != null)
                {
                    _slotRuneBadges[i].text = RuneShortLabel(rune);
                    _slotRuneBadges[i].color = runeColor;
                    _slotRuneBadges[i].gameObject.SetActive(has);
                }
            }

            _biomeNodeCooldown = 4.0f; // Ready shortly after match opens
            _biomeHazardEventTimer = 15.5f;
            _meteorTargetSlot = -1;
            _meteorCountdown = 0f;
            if (_meteorTelegraphRing != null) _meteorTelegraphRing.gameObject.SetActive(false);
            ApplyTerrainRuneModifiersToBoard();
            RefreshBiomeInteractiveNodeUi();
            RefreshWaveThreatIntelUi();
            RefreshStudioV4BattlefieldLandmarks();
        }

        private void ClearTerrainHazardsState()
        {
            _meteorTargetSlot = -1;
            _meteorCountdown = 0f;
            if (_meteorTelegraphRing != null) _meteorTelegraphRing.gameObject.SetActive(false);
            if (_biomeHazardNodeBtn != null) _biomeHazardNodeBtn.gameObject.SetActive(false);
            if (_waveThreatStrip != null) _waveThreatStrip.gameObject.SetActive(false);
            ResetStudioV4TacticalState();
            HideStudioV4BattlefieldLandmarks();
        }

        private void ApplyTerrainRuneModifiersToBoard()
        {
            for (int i = 0; i < _units.Length; i++)
            {
                UnitView slot = _units[i];
                if (slot?.Combat == null) continue;
                TerrainRuneKind rune = SlotRuneAt(i);
                slot.Combat.tileAttackSpeedBonus = rune == TerrainRuneKind.ThermalVent ? 0.22f : 0f;
                slot.Combat.tileDamageBonus = rune == TerrainRuneKind.SolarAltar ? 0.24f : 0f;
                slot.Combat.tileRangeBonus = rune == TerrainRuneKind.SolarAltar ? 0.15f : 0f;
            }
        }

        internal bool TriggerBiomeInteractiveNode()
        {
            if (!_playing || _matchPaused || BattleLessonHoldsWaves || _biomeNodeCooldown > 0f) return false;
            _biomeNodeCooldown = 13.5f;
            float potency = _boardClassManaMult > 1f ? 1.20f : 1f;
            string nodeTitle = CurrentBiomeNodeTitle();
            int hitCount = 0;
            float baseDmg = (26f + _wave.currentWave * 10f) * potency;

            if (IsEclipseBiomeActive)
            {
                foreach (var e in _targets)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    e.KnockbackProgress(0.12f);
                    e.ApplyVulnerable(0.25f, 4.5f);
                    e.TakeDamage(baseDmg, isCrit: true, bonusVsShield: true);
                    hitCount++;
                }
                SpawnFloatingText(new Vector2(0, 90), $"¡{nodeTitle}! ({hitCount})", NovvinViolet, 32, 0.90f, 1.3f);
            }
            else if (IsVolcanoBiomeActive || ActiveBiomeClimate() == DefenseMode.Desert)
            {
                foreach (var e in _targets)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    e.TakeDamage(baseDmg * 1.25f, isCrit: true, bonusVsShield: true);
                    e.ApplyBurn(14f * potency, 3.0f);
                    hitCount++;
                }
                SpawnFloatingText(new Vector2(0, 90), $"¡{nodeTitle} +{hitCount}!", Clay, 32, 0.90f, 1.3f);
            }
            else if (ActiveBiomeClimate() == DefenseMode.Frost)
            {
                foreach (var e in _targets)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    e.ApplySlow(0.40f, 2.8f * potency);
                    e.ApplyBrittle(0.18f, 2.8f);
                    e.TakeDamage(baseDmg * 0.65f, isCrit: false, bonusVsShield: false);
                    hitCount++;
                }
                SpawnFloatingText(new Vector2(0, 90), $"¡{nodeTitle} · {hitCount} helados!", NovvinAqua, 32, 0.90f, 1.3f);
            }
            else if (ActiveBiomeClimate() == DefenseMode.Jungle)
            {
                foreach (var e in _targets)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    if (e.isFlying) continue; // Flyers bypass ground roots!
                    e.ApplyStun(1.3f * potency);
                    e.ApplyBurn(12f * potency, 3.0f);
                    hitCount++;
                }
                SpawnFloatingText(new Vector2(0, 90), $"¡{nodeTitle} · {hitCount} enredados!", Mint, 32, 0.90f, 1.3f);
            }
            else // Aguas de Junco — Géiser Termal (+6 Maná + Wet/Frost + Steam dmg)
            {
                _economy.AddMana(6);
                RecordTelemetryManaGenerated(6);
                foreach (var e in _targets)
                {
                    if (e == null || !e.gameObject.activeSelf) continue;
                    e.ApplySlow(0.32f, 2.4f);
                    e.TakeDamage(baseDmg * 0.85f, isCrit: false, bonusVsShield: false);
                    hitCount++;
                }
                SpawnFloatingText(new Vector2(0, 90), $"¡Géiser Termal +6 Maná!", NovvinAqua, 32, 0.90f, 1.3f);
            }

            SpawnRingBurst(new Vector2(0, 40), GoldStar, 320f, 0.42f);
            _audioManager?.PlaySfx("sfx_merge_nova", 0.78f, 0.08f);
            TriggerHaptic(1);
            _status.text = $"{nodeTitle} activado sobre {hitCount} invasores.";
            RefreshBiomeInteractiveNodeUi();
            RefreshHud();
            return true;
        }

        private void CheckMeteorDodgeOnSlotMovedOrMerged(int sourceSlot)
        {
            if (!_playing || _meteorTargetSlot != sourceSlot || _meteorCountdown <= 0f) return;
            _meteorTargetSlot = -1;
            _meteorCountdown = 0f;
            if (_meteorTelegraphRing != null) _meteorTelegraphRing.gameObject.SetActive(false);
            _economy.AddMana(8);
            RecordTelemetryManaGenerated(8);
            Vector2 pos = SlotCenter(sourceSlot);
            SpawnFloatingText(pos + Vector2.up * 44f, "¡ESQUIVA TÁCTICA! +8 Maná", GoldStar, 30, 0.95f, 1.28f);
            StageBurst(pos, GoldStar, 12);
            TriggerHaptic(1);
            _status.text = "¡Esquiva táctica de meteoro! +8 de maná.";
        }

        private void TickTerrainAndHazards(float delta)
        {
            if (!_playing || _matchPaused) return;
            if (_biomeNodeCooldown > 0f)
                _biomeNodeCooldown = Mathf.Max(0f, _biomeNodeCooldown - delta);

            // Regenerate HP & cleanse mud on SacredSprout tiles
            for (int i = 0; i < _units.Length; i++)
            {
                if (_slotRunes[i] != TerrainRuneKind.SacredSprout) continue;
                UnitView v = _units[i];
                if (v?.Unit == null || v.Unit.BattleMaxHealth <= 0f) continue;
                v.Unit.MudSlowUntil = Mathf.Min(v.Unit.MudSlowUntil, Time.time);
                if (v.Unit.BattleHealth < v.Unit.BattleMaxHealth)
                {
                    v.Unit.BattleHealth = Mathf.Min(v.Unit.BattleMaxHealth,
                        v.Unit.BattleHealth + v.Unit.BattleMaxHealth * 0.04f * delta);
                    RefreshDefenderHealth(v);
                }
            }

            // Volcano Meteor Countdown
            if (_meteorTargetSlot >= 0 && _meteorCountdown > 0f)
            {
                _meteorCountdown -= delta;
                if (_meteorTelegraphRing != null)
                {
                    float pulse = 0.86f + 0.16f * Mathf.Sin(_matchClock * 16f);
                    _meteorTelegraphRing.rectTransform.anchoredPosition = SlotCenter(_meteorTargetSlot);
                    _meteorTelegraphRing.rectTransform.localScale = Vector3.one * pulse;
                }
                if (_meteorCountdown <= 0f)
                {
                    int hitSlot = _meteorTargetSlot;
                    _meteorTargetSlot = -1;
                    if (_meteorTelegraphRing != null) _meteorTelegraphRing.gameObject.SetActive(false);
                    Vector2 at = SlotCenter(hitSlot);
                    SpawnRingBurst(at, Clay, 260f, 0.42f);
                    StageBurst(at, Peach, 14);
                    TriggerScreenShake(0.16f, 8f);
                    UnitView victim = _units[hitSlot];
                    if (victim?.Unit != null && victim.Unit.BattleMaxHealth > 0f)
                    {
                        float burnDmg = victim.Unit.BattleMaxHealth * 0.18f * (1f - GuardianDamageMitigationFor(hitSlot));
                        victim.Unit.BattleHealth = Mathf.Max(1f, victim.Unit.BattleHealth - burnDmg);
                        RefreshDefenderHealth(victim);
                        SpawnFloatingText(at + Vector2.up * 44f, $"¡Meteoro −{Mathf.CeilToInt(burnDmg)} HP!", Peach, 26, 0.8f, 1.15f);
                    }
                }
            }

            // Periodic Biome Hazard Spawner (Valle Nevado Blizzard / Cráter Meteor on single-lane stages)
            if (!TwoTowers && (IsVolcanoBiomeActive || ActiveBiomeClimate() == DefenseMode.Frost))
            {
                _biomeHazardEventTimer -= delta;
                if (_biomeHazardEventTimer <= 0f)
                {
                    _biomeHazardEventTimer = IsVolcanoBiomeActive ? 18f : 16f;
                    UnitView candidate = PickRandomActiveDefender();
                    if (candidate?.Unit != null)
                    {
                        int slotIdx = candidate.Unit.slotIndex;
                        if (IsVolcanoBiomeActive)
                        {
                            _meteorTargetSlot = slotIdx;
                            _meteorCountdown = 2.5f;
                            if (_meteorTelegraphRing != null)
                            {
                                _meteorTelegraphRing.rectTransform.anchoredPosition = SlotCenter(slotIdx);
                                _meteorTelegraphRing.gameObject.SetActive(true);
                            }
                            SpawnFloatingText(SlotCenter(slotIdx) + Vector2.up * 52f, "¡Meteoro en 2,5s! Mueve", Peach, 25, 1.0f, 1.15f);
                        }
                        else // Frost Blizzard unless warmed by adjacent Fire ally!
                        {
                            bool warmedByFire = false;
                            foreach (int n in _grid.GetOrthogonalNeighbors(slotIdx))
                            {
                                if (_units[n]?.Unit != null && _units[n].Combat.Element == BattleElement.Fire)
                                {
                                    warmedByFire = true;
                                    break;
                                }
                            }
                            if (!warmedByFire)
                            {
                                candidate.Combat.blizzardSelfSlowUntil = Time.time + 3.5f;
                                Vector2 pos = SlotCenter(slotIdx);
                                StageBurst(pos, NovvinAqua, 8);
                                SpawnFloatingText(pos + Vector2.up * 46f, "¡Ventisca! (-22% vel.)", NovvinAqua, 23, 0.85f, 1.1f);
                            }
                        }
                    }
                }
            }
        }

        private void RefreshBiomeInteractiveNodeUi()
        {
            if (_biomeHazardNodeBtn == null) return;
            bool blockedByLesson = (_lesson != null && _lesson.gameObject.activeSelf) || (_battleLesson != null && _battleLesson.gameObject.activeSelf);
            bool show = _playing && !BattleLessonHoldsWaves && !blockedByLesson;
            _biomeHazardNodeBtn.gameObject.SetActive(show);
            if (!show) return;

            var rt = (RectTransform)_biomeHazardNodeBtn.transform;
            if (IsWaveCardsMode)
            {
                rt.anchoredPosition = new Vector2(236, 602);
                rt.sizeDelta = new Vector2(420, 54);
            }
            else
            {
                rt.anchoredPosition = new Vector2(236, -882);
                rt.sizeDelta = new Vector2(420, 68);
            }

            bool ready = _biomeNodeCooldown <= 0f && !_matchPaused;
            _biomeHazardNodeBtn.interactable = ready;
            string title = CurrentBiomeNodeTitle();
            _biomeHazardNodeLabel.text = ready ? $"{title} · ¡Listo!" : $"{title} · {Mathf.CeilToInt(_biomeNodeCooldown)} s";
            var plate = _biomeHazardNodeBtn.targetGraphic as CombatPlateGraphic;
            if (plate != null)
                plate.color = ready ? new Color32(36, 134, 98, 255) : new Color32(42, 46, 98, 248);
        }

        private string NextWaveIntelSummary()
        {
            int nextW = _remainingToSpawn == 0 && _enemies.Count == 0 ? _wave.currentWave + 1 : _wave.currentWave;
            if ((nextW % 5 == 0 || nextW == WaveLimit) && ShowsWaveLimit)
                return $"INTEL OL.{nextW}: ¡JEFE CON ESCOLTA! · Sugerido: Pulso + Tirador/Guardián";
            if (nextW >= 4)
                return $"INTEL OL.{nextW}: Divisible + Volador + Hondista · Sugerido: Artillero + Tirador";
            if (nextW == 3)
                return $"INTEL OL.{nextW}: Divisible + Tanque blindado · Sugerido: Artillero + Rayo";
            if (nextW == 2)
                return $"INTEL OL.{nextW}: Exploradores veloces · Sugerido: Conjurador Hielo + Runas";
            return "INTEL OL.1: Toma las Runas Tácticas (+VEL / +ATQ / +HP) antes del portal";
        }

        private void RefreshWaveThreatIntelUi()
        {
            if (_waveThreatStrip == null) return;
            bool show = _playing && !TwoTowers && _enemies.Count == 0;
            _waveThreatStrip.gameObject.SetActive(show);
            if (!show) return;
            _waveThreatStripLabel.text = NextWaveIntelSummary();
        }
    }
}
