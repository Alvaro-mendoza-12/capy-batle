using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Modo "Oleada" (Frontline 3-Lane Card-Deck Defense + Optional Direct Tactical AI Commander)
    /// and Modo "Asalto de Jefes" (Boss Rush with telegraphed boss specials).
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const int HandSize = 4;
        private const int RerollCost = 5;
        private const int WaveCardsLimit = 8;
        private const int BossRushWaves = 3;

        private static readonly List<Vector3>[] FrontlineTrails =
        {
            new List<Vector3> { new Vector3(-3.76f, 4.95f), new Vector3(-3.76f, -3.55f) },
            new List<Vector3> { new Vector3(0.00f, 4.95f), new Vector3(0.00f, -3.55f) },
            new List<Vector3> { new Vector3(3.76f, 4.95f), new Vector3(3.76f, -3.55f) }
        };

        private sealed class CardSlotView
        {
            public RectTransform Root;
            public Button Button;
            public Image FrameImage;
            public RawImage Portrait;
            public RawImage BgGlow;
            public Text CostLabel;
            public Text NameLabel;
            public Text RarityTag;
            public string UnitId;
            public int ManaCost;
            public int Rank;
        }

        private readonly CardSlotView[] _hand = new CardSlotView[HandSize];
        private string _nextCardUnitId;
        private int _selectedCard = -1;
        private bool _aiCommanderActive;
        private float _aiThinkTimer;
        private RectTransform _cardTrayRoot;
        private RectTransform _classicControlsRoot;
        private Button _aiToggleButton, _rerollButton;
        private Text _aiToggleLabel, _rerollLabel, _nextCardLabel;
        private PortraitArtwork _nextCardArt;
        private RectTransform _bossTelegraphRing;
        private float _bossSpecialTimer = 7.5f;
        private float _bossTelegraphCountdown;

        internal bool IsWaveCardsMode => _mode == DefenseMode.WaveCards || _mode == DefenseMode.Frost || _mode == DefenseMode.Jungle || _mode == DefenseMode.LaneSiege;
        internal bool IsBossRushMode => _mode == DefenseMode.BossRush;
        internal bool IsAiCommanderActive => _aiCommanderActive;

        private void CreateWaveCardsHud()
        {
            // Card Hand Tray for Modo Oleada (sits cleanly inside the lower combat tray!)
            _cardTrayRoot = Rect("Bandeja de cartas Oleada", _battle, new Vector2(0, -766), new Vector2(1010, 310));

            for (int i = 0; i < HandSize; i++)
            {
                float x = -345f + i * 230f;
                RectTransform card = Rect("Carta " + (i + 1), _cardTrayRoot, new Vector2(x, 12), new Vector2(204, 200));
                var bgGlow = AddArt(Rect("Brillo carta", card, Vector2.zero, new Vector2(216, 209)), null, Color.clear);
                var innerBg = AddArt(Rect("Fondo carta", card, Vector2.zero, new Vector2(166, 171)), null, new Color32(38, 28, 56, 245));
                var portrait = AddArt(Rect("Héroe carta", card, new Vector2(0, 12), new Vector2(116, 116)), null, Color.white);
                portrait.preserveAspect = true;

                // Illustrated Collectible Card Frame over portrait (transparent center!)
                var frameObj = Rect("Marco carta", card, Vector2.zero, new Vector2(204, 200));
                var frameImg = frameObj.gameObject.AddComponent<Image>();
                frameImg.sprite = V2NineSlice("CardFrameCommon", new Vector4(48, 48, 48, 48));
                frameImg.type = Image.Type.Simple;
                frameImg.preserveAspect = false;
                frameImg.raycastTarget = true;

                // Mana cost badge top-left
                var manaIcon = AddV2Icon(card, "UI/IconMana", new Vector2(-68, 69), new Vector2(54, 54));
                var costLbl = Label("Costo", card, "10", new Vector2(-68, 69), new Vector2(52, 42), 30, Color.white, true);
                AddLabelOutline(costLbl, PlumInk, 2);

                // Name + rarity strip at bottom of card
                var nameLbl = Label("Nombre", card, "", new Vector2(0, -58), new Vector2(174, 34), 24, Cream, true);
                AddLabelOutline(nameLbl, PlumInk, 2);
                var rarityLbl = Label("Rareza", card, "", new Vector2(0, -81), new Vector2(160, 24), 18, GoldStar, true);
                AddLabelOutline(rarityLbl, PlumInk, 1);

                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = frameImg;
                card.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(btn);
                int idx = i;
                btn.onClick.AddListener(() => SelectHandCard(idx));

                _hand[i] = new CardSlotView
                {
                    Root = card,
                    Button = btn,
                    FrameImage = frameImg,
                    Portrait = portrait,
                    BgGlow = bgGlow,
                    CostLabel = costLbl,
                    NameLabel = nameLbl,
                    RarityTag = rarityLbl
                };
            }

            // Top mini-row inside the WaveCards HUD (next card preview, Reroll, and Direct AI Toggle!)
            _rerollButton = MakeButton("Barajar mano", _cardTrayRoot, new Vector2(-280, -121), new Vector2(276, 68),
                Saffron, RerollHand, out _rerollLabel);
            _rerollLabel.text = $"Barajar · {RerollCost}";
            _rerollLabel.resizeTextMaxSize = 30;

            _aiToggleButton = MakeButton("Comandante IA", _cardTrayRoot, new Vector2(20, -121), new Vector2(300, 68),
                DeepTeal, ToggleAiCommander, out _aiToggleLabel);
            AddV2Icon(_aiToggleButton.transform, "UI/IconAI", new Vector2(-108, 2), new Vector2(46, 52));
            _aiToggleLabel.rectTransform.anchoredPosition = new Vector2(22, 2);
            _aiToggleLabel.rectTransform.sizeDelta = new Vector2(208, 56);
            _aiToggleLabel.resizeTextMaxSize = 28;

            var nextBox = FramedPlate("Siguiente carta", _cardTrayRoot, new Vector2(335, -121), new Vector2(280, 68), Ink, NovvinAqua);
            _nextCardArt = AddArt(Rect("SigHeroe", nextBox, new Vector2(-94, 0), new Vector2(54, 54)), null, Color.white);
            _nextCardArt.preserveAspect = true;
            _nextCardLabel = Label("SigTexto", nextBox, "Sig.", new Vector2(32, 0), new Vector2(184, 54), 24, Cream, true);

            // Boss special telegraph ring
            _bossTelegraphRing = Rect("Telegrafiado jefe", _battleWorld, Vector2.zero, Vector2.one * 260);
            var teleImg = AddArt(_bossTelegraphRing, _pulseTexture ?? CreateRingTexture(), new Color(0.95f, 0.28f, 0.45f, 0.85f));
            _bossTelegraphRing.gameObject.SetActive(false);

            _cardTrayRoot.gameObject.SetActive(false);
        }

        private int CardCostFor(UnitCatalogEntry entry)
        {
            int baseCost = (entry?.rarity) switch
            {
                "Rare" => 15,
                "Epic" => 22,
                "Legendary" => 30,
                _ => 10
            };
            int deployEscalation = _economy != null ? Mathf.Max(0, _economy.summonsInMatch) * 4 : 0;
            return baseCost + deployEscalation;
        }

        private void RefreshAllHandCardCosts()
        {
            for (int i = 0; i < HandSize; i++)
            {
                CardSlotView card = _hand[i];
                if (card == null || string.IsNullOrEmpty(card.UnitId)) continue;
                _catalog.TryGetValue(card.UnitId, out UnitCatalogEntry entry);
                card.ManaCost = CardCostFor(entry) + (_mode == DefenseMode.Frost ? 2 : 0);
                if (card.CostLabel != null) card.CostLabel.text = card.ManaCost.ToString();
            }
        }

        private string ShortHeroName(string unitId) => unitId switch
        {
            "capi_archer" => "Arquero",
            "capi_pyro" => "Piromante",
            "capi_frost" => "Hielo",
            "capi_wind_totem" => "Bardo",
            "capi_alchemist" => "Alquimista",
            "capi_lightning" => "Rayo",
            "capi_seismic_golem" => "Gólem",
            "capi_solar_valkyrie" => "Valquiria",
            _ => _catalog.TryGetValue(unitId, out var animal) ? animal.name : "Capi"
        };

        private string DrawRandomCardUnitId(bool guaranteeAttacker = false)
        {
            float r = Random.value;
            string desiredRarity = r < 0.46f ? "Common" : r < 0.74f ? "Rare" : r < 0.92f ? "Epic" : "Legendary";
            var pool = new List<UnitCatalogEntry>(8);
            foreach (UnitCatalogEntry u in _battleLineup)
            {
                if (guaranteeAttacker && !IsUnitAttacker(u)) continue;
                if (u.rarity == desiredRarity) pool.Add(u);
            }
            if (pool.Count == 0)
            {
                foreach (UnitCatalogEntry u in _battleLineup)
                    if (!guaranteeAttacker || IsUnitAttacker(u))
                        pool.Add(u);
            }
            return pool[Random.Range(0, pool.Count)].unit_id;
        }

        private void ResetWaveCardsHand()
        {
            _selectedCard = -1;
            _aiCommanderActive = false;
            _aiThinkTimer = 0.35f;
            _bossSpecialTimer = 7.0f;
            _bossTelegraphCountdown = 0f;
            if (_bossTelegraphRing != null) _bossTelegraphRing.gameObject.SetActive(false);

            var opening = new List<UnitCatalogEntry>(_battleLineup);
            UnitCatalogEntry attacker = opening.Find(IsUnitAttacker);
            opening.Remove(attacker);
            opening.Insert(0, attacker);
            for (int i = 0; i < HandSize; i++)
                AssignCardSlot(i, i < opening.Count ? opening[i].unit_id : DrawRandomCardUnitId());
            _nextCardUnitId = DrawRandomCardUnitId(false);
            RefreshWaveCardsUi();
        }

        private void AssignCardSlot(int slotIdx, string unitId)
        {
            CardSlotView card = _hand[slotIdx];
            if (card == null) return;
            card.UnitId = unitId;
            _catalog.TryGetValue(unitId, out UnitCatalogEntry entry);
            card.ManaCost = CardCostFor(entry) + (_mode == DefenseMode.Frost ? 2 : 0);
            card.Rank = 1;
            card.Portrait.texture = HeroPortrait(unitId);
            card.CostLabel.text = card.ManaCost.ToString();
            card.NameLabel.text = ShortHeroName(unitId);
            card.RarityTag.text = RarityEs(entry?.rarity);
            card.RarityTag.color = RarityColor(entry?.rarity);
            bool premium = entry != null && (entry.rarity == "Epic" || entry.rarity == "Legendary");
            Sprite frame = V2NineSlice(premium ? "CardFrameEpic" : "CardFrameCommon", new Vector4(48, 48, 48, 48));
            if (frame != null) card.FrameImage.sprite = frame;
        }

        internal void SelectHandCard(int index)
        {
            if (!_playing || _matchPaused || !IsWaveCardsMode) return;
            if (index < 0 || index >= HandSize) return;
            CardSlotView card = _hand[index];
            if (_economy.currentMana < card.ManaCost)
            {
                _status.text = $"Necesitas {card.ManaCost} maná para {ShortHeroName(card.UnitId)}.";
                _audioManager?.PlaySfx("sfx_btn_back", 0.55f);
                return;
            }
            if (_selectedCard == index)
            {
                _selectedCard = -1;
                ClearCardSlotHighlights();
                RefreshWaveCardsUi();
                return;
            }
            ClearSelection();
            _selectedCard = index;
            _audioManager?.PlaySfx("sfx_card_select", 0.85f);
            HighlightDeployTargetsFor(card.UnitId, card.Rank);
            _status.text = $"Carta seleccionada: {ShortHeroName(card.UnitId)} · Toca una casilla libre o igual para fusionar.";
            RefreshWaveCardsUi();
        }

        private void HighlightDeployTargetsFor(string unitId, int rank)
        {
            for (int i = 0; i < _units.Length; i++)
            {
                GridUnitInstance existing = _grid.GetUnitAt(i);
                if (existing == null)
                    _units[i].Tile.color = new Color(0.15f, 0.94f, 0.85f, 0.34f); // Novvin Aqua = deployable
                else if (existing.unitId == unitId && existing.rank == rank && existing.rank < MergeGridManager.MaxRank)
                    _units[i].Tile.color = new Color(1.00f, 0.80f, 0.25f, 0.52f); // Yuzu Gold = instant merge!
                else
                    _units[i].Tile.color = Color.clear;
            }
        }

        private void ClearCardSlotHighlights()
        {
            for (int i = 0; i < _units.Length; i++)
                if (i != _selectedSlot) _units[i].Tile.color = Color.clear;
        }

        internal bool TryDeploySelectedCardAt(int boardSlot)
        {
            if (!IsWaveCardsMode || _selectedCard < 0 || _selectedCard >= HandSize) return false;
            return TryDeployCardAt(_selectedCard, boardSlot);
        }

        internal bool TryDeployCardAt(int cardIndex, int boardSlot)
        {
            if (!_playing || _matchPaused || !IsWaveCardsMode) return false;
            if (cardIndex < 0 || cardIndex >= HandSize || boardSlot < 0 || boardSlot >= MergeGridManager.TotalSlots) return false;

            CardSlotView card = _hand[cardIndex];
            if (_economy.currentMana < card.ManaCost) return false;

            GridUnitInstance existing = _grid.GetUnitAt(boardSlot);
            bool placed = false;
            bool merged = false;

            if (existing == null)
            {
                placed = _grid.TrySpawnUnitAt(boardSlot, card.UnitId, card.Rank, out _);
            }
            else if (existing.unitId == card.UnitId && existing.rank == card.Rank && existing.rank < MergeGridManager.MaxRank)
            {
                placed = _grid.TryMergeCardOntoSlot(boardSlot, card.UnitId, card.Rank, out GridUnitInstance result);
                merged = placed && result != null;
            }

            if (!placed)
            {
                _status.text = "Elige una casilla libre o un capi igual para fusionar.";
                return false;
            }

            _status.text = merged ? $"Fusionaste {ShortHeroName(card.UnitId)}." : $"Desplegaste {ShortHeroName(card.UnitId)}.";
            _economy.AddMana(-card.ManaCost);
            _economy.summonsInMatch++;
            if (_economy.summonsInMatch == 1 && _wave.currentWave == 1 && _remainingToSpawn == _plannedEnemies && _spawnDelay > 2.2f)
                _spawnDelay = 2.2f;
            RecordTelemetrySummon(card.ManaCost);
            _audioManager?.PlaySfx(merged ? "sfx_merge" : "sfx_card_deploy", 0.9f);
            Vector2 slotPos = SlotCenter(boardSlot);
            StageBurst(slotPos, merged ? GoldStar : NovvinAqua, merged ? 16 : 9);
            if (!merged)
                SpawnFloatingText(slotPos + Vector2.up * 36, ShortHeroName(card.UnitId), NovvinAqua, 30);

            // Cycle the used card from Next preview & update escalating mana costs across hand
            AssignCardSlot(cardIndex, _nextCardUnitId);
            RefreshAllHandCardCosts();
            _nextCardUnitId = DrawRandomCardUnitId(false);
            _selectedCard = -1;
            ClearCardSlotHighlights();
            RefreshHud();
            return true;
        }

        internal void RerollHand()
        {
            if (!_playing || _matchPaused || !IsWaveCardsMode) return;
            if (_economy.currentMana < RerollCost)
            {
                _status.text = $"Necesitas {RerollCost} maná para barajar nuevas cartas.";
                return;
            }
            _economy.AddMana(-RerollCost);
            for (int i = 0; i < HandSize; i++)
                AssignCardSlot(i, DrawRandomCardUnitId(i == 0));
            _nextCardUnitId = DrawRandomCardUnitId(false);
            _selectedCard = -1;
            ClearCardSlotHighlights();
            _audioManager?.PlaySfx("sfx_card_select", 0.9f);
            _status.text = "¡Nueva mano de cartas lista!";
            RefreshHud();
        }

        internal void ToggleAiCommander()
        {
            if (!IsWaveCardsMode) return;
            _aiCommanderActive = !_aiCommanderActive;
            _selectedCard = -1;
            ClearCardSlotHighlights();
            _audioManager?.PlaySfx("sfx_upgrade", 0.72f);
            _status.text = _aiCommanderActive
                ? "Comandante IA activo · Elige cartas, posiciona y fusiona automáticamente."
                : "Control manual · Selecciona cualquier carta abajo para desplegar.";
            RefreshWaveCardsUi();
        }

        private void TickWaveCardsAi(float delta)
        {
            if (!_playing || _matchPaused || !IsWaveCardsMode || !_aiCommanderActive) return;
            _aiThinkTimer -= delta;
            if (_aiThinkTimer > 0f) return;
            _aiThinkTimer = 0.45f;

            // 1. Cast Thermal Pulse if ready and enemies are clustering or near rampart
            if (_pulseRemaining <= 0f && _enemies.Count >= 3)
            {
                EnemyView urgent = MostDangerousEnemy();
                if (urgent != null && urgent.Enemy.transform.localPosition.y < 0.8f)
                {
                    _aiming = true;
                    CastPulse(urgent.Enemy.transform.localPosition);
                    return;
                }
            }

            // 2. If board has <= 2 empty slots (or pair available), merge two identical units on board
            int emptyCount = 0;
            for (int i = 0; i < MergeGridManager.TotalSlots; i++)
                if (_grid.GetUnitAt(i) == null) emptyCount++;

            if (emptyCount <= 3)
            {
                for (int a = 0; a < MergeGridManager.TotalSlots; a++)
                {
                    for (int b = a + 1; b < MergeGridManager.TotalSlots; b++)
                    {
                        if (_grid.CanMerge(b, a))
                        {
                            TryPlace(b, a);
                            return;
                        }
                    }
                }
            }

            // 3. Look for direct card-to-board merge first (high value!)
            for (int c = 0; c < HandSize; c++)
            {
                if (_economy.currentMana < _hand[c].ManaCost) continue;
                for (int s = 0; s < MergeGridManager.TotalSlots; s++)
                {
                    GridUnitInstance u = _grid.GetUnitAt(s);
                    if (u != null && u.unitId == _hand[c].UnitId && u.rank == _hand[c].Rank && u.rank < MergeGridManager.MaxRank)
                    {
                        TryDeployCardAt(c, s);
                        return;
                    }
                }
            }

            // 4. Otherwise pick the best affordable card for the current frontline threat!
            if (emptyCount <= 0) return;
            EnemyView danger = MostDangerousEnemy();
            int bestCard = -1;
            float bestScore = -1f;
            bool hasBoss = _activeBoss != null;
            bool manyEnemies = _enemies.Count >= 4;
            bool earlyMatch = _wave.currentWave <= 2;

            for (int c = 0; c < HandSize; c++)
            {
                if (_economy.currentMana < _hand[c].ManaCost) continue;
                string id = _hand[c].UnitId;
                float score = 10f;
                if (hasBoss && (id == "capi_solar_valkyrie" || id == "capi_archer")) score += 28f;
                if (manyEnemies && (id == "capi_pyro" || id == "capi_lightning" || id == "capi_seismic_golem")) score += 22f;
                if (danger != null && danger.Kind == EnemyKind.Scout && id == "capi_frost") score += 20f;
                if (earlyMatch && id == "capi_alchemist" && emptyCount >= 6) score += 16f;
                if (id == "capi_wind_totem" && emptyCount <= 9) score += 12f;
                if (id == "capi_solar_valkyrie") score += 18f;
                if (score > bestScore) { bestScore = score; bestCard = c; }
            }

            if (bestCard < 0) return;

            // Choose the empty board slot closest to the threatened lane (col 0=left, 1=center, 2=right)
            int preferredCol = danger != null && danger.Enemy.Lane >= 0 ? Mathf.Clamp(danger.Enemy.Lane, 0, 2) : 1;
            int targetSlot = -1;
            float bestSlotDist = float.MaxValue;
            for (int s = 0; s < MergeGridManager.TotalSlots; s++)
            {
                if (_grid.GetUnitAt(s) != null) continue;
                int col = s % MergeGridManager.Cols;
                int row = s / MergeGridManager.Cols;
                // Prefer front/middle rows aligned with threat lane
                float dist = Mathf.Abs(col - preferredCol) * 2.5f + Mathf.Abs(row - 1.2f);
                if (dist < bestSlotDist) { bestSlotDist = dist; targetSlot = s; }
            }
            if (targetSlot >= 0) TryDeployCardAt(bestCard, targetSlot);
        }

        private EnemyView MostDangerousEnemy()
        {
            EnemyView worst = null;
            float lowestY = float.MaxValue;
            foreach (EnemyView e in _enemies)
            {
                if (!e.Enemy.gameObject.activeSelf) continue;
                float y = e.Enemy.transform.localPosition.y;
                if (y < lowestY) { lowestY = y; worst = e; }
            }
            return worst;
        }

        private void InterruptRoar(EnemyEntity enemy)
        {
            if (enemy != _activeBoss || _bossTelegraphCountdown <= 0) return;
            if (enemy.bossArchetype == 4) _campaignTactics.roarInterrupted = true;
            _bossTelegraphCountdown = 0;
            _bossSpecialTimer = 8.5f;
            _bossTelegraphRing.gameObject.SetActive(false);
            Vector2 center = (Vector2)enemy.transform.localPosition * 100;
            SpawnFloatingText(center + Vector2.up * 44, "¡RUGIDO INTERRUMPIDO!", NovvinAqua, 33, 1f, 1.3f);
        }

        private void TickBossSpecialTelegraph(float delta)
        {
            if (_matchPaused) return;
            if (!_playing || _activeBoss == null || !_activeBoss.gameObject.activeSelf)
            {
                if (_bossTelegraphRing != null && _bossTelegraphRing.gameObject.activeSelf)
                    _bossTelegraphRing.gameObject.SetActive(false);
                _bossTelegraphCountdown = 0f;
                return;
            }

            if (_bossTelegraphCountdown > 0f)
            {
                _bossTelegraphCountdown -= delta;
                Vector2 bossUi = (Vector2)_activeBoss.transform.localPosition * 100f;
                _bossTelegraphRing.anchoredPosition = bossUi;
                float pulse = 0.85f + 0.35f * Mathf.Abs(Mathf.Sin(_matchClock * 16f));
                _bossTelegraphRing.localScale = Vector3.one * pulse;

                if (_bossTelegraphCountdown <= 0f)
                {
                    _bossTelegraphRing.gameObject.SetActive(false);
                    // Execute telegraphed boss shockwave: delays nearby defenders slightly unless stunned!
                    if (_activeBoss.stunTimer <= 0f)
                    {
                        ReleaseBossRoarPose();
                        int affected = 0;
                        Vector3 bossPos = _activeBoss.transform.position;
                        foreach (UnitView slot in _units)
                        {
                            if (slot.Unit == null) continue;
                            if ((slot.Combat.transform.position - bossPos).sqrMagnitude <= 4.6f * 4.6f)
                            {
                                slot.Combat.DelayAttack(1.25f);
                                affected++;
                            }
                        }
                        SpawnRingBurst(bossUi, NovvinViolet, 340f, 0.45f);
                        SpawnFloatingText(bossUi + Vector2.up * 44, "¡RUGIDO DE JEFE!", Peach, 38, 0.9f, 1.35f);
                        TriggerScreenShake(0.24f, 13f);
                        _audioManager?.PlaySfx("sfx_boss_roar", 0.95f, 0.04f);
                        if (affected > 0) _status.text = "¡El rugido del jefe aturdió momentáneamente a tus capis!";
                    }
                    else
                    {
                        SpawnFloatingText(bossUi + Vector2.up * 44, "¡INTERRUMPIDO!", NovvinAqua, 38, 0.9f, 1.3f);
                    }
                    _bossSpecialTimer = 8.5f;
                }
                return;
            }

            _bossSpecialTimer -= delta;
            if (_bossSpecialTimer <= 0f)
            {
                _bossTelegraphCountdown = BossRoarWindup;
                _bossTelegraphRing.gameObject.SetActive(true);
                Vector2 bossUi = (Vector2)_activeBoss.transform.localPosition * 100f;
                _bossTelegraphRing.anchoredPosition = bossUi;
                SpawnFloatingText(bossUi + Vector2.up * 55, "¡CARGANDO RUGIDO!", GoldStar, 36, 1.1f, 1.3f);
                _status.text = "¡El jefe prepara un rugido! ¡Lanza el Pulso Termal para interrumpirlo!";
                _audioManager?.PlaySfx("sfx_boss_roar", 0.65f, 0.06f);
            }
        }

        private void RefreshWaveCardsUi()
        {
            if (_cardTrayRoot == null) return;
            bool waveCards = IsWaveCardsMode;
            _cardTrayRoot.gameObject.SetActive(waveCards);
            if (_classicControlsRoot != null) _classicControlsRoot.gameObject.SetActive(!waveCards);
            if (!waveCards) return;

            for (int i = 0; i < HandSize; i++)
            {
                CardSlotView c = _hand[i];
                if (c == null) continue;
                bool affordable = _playing && !_matchPaused && _economy.currentMana >= c.ManaCost;
                bool selected = _selectedCard == i;
                c.Button.interactable = affordable;
                c.Portrait.color = affordable ? Color.white : new Color(0.58f, 0.55f, 0.65f, 0.9f);
                c.FrameImage.color = affordable ? Color.white : new Color(0.66f, 0.62f, 0.72f, 0.92f);
                c.BgGlow.color = selected ? new Color(1f, 0.85f, 0.28f, 0.92f) : Color.clear;
                c.Root.anchoredPosition = new Vector2(-345f + i * 230f, selected ? 32f : 12f);
            }

            if (_rerollButton != null)
                _rerollButton.interactable = _playing && !_matchPaused && _economy.currentMana >= RerollCost;
            if (_aiToggleLabel != null)
                _aiToggleLabel.text = _aiCommanderActive ? "IA: ACTIVA" : "IA: MANUAL";
            if (_nextCardArt != null && !string.IsNullOrEmpty(_nextCardUnitId))
            {
                _nextCardArt.texture = HeroPortrait(_nextCardUnitId);
                _nextCardLabel.text = "Sig: " + ShortHeroName(_nextCardUnitId);
            }
        }
    }
}
