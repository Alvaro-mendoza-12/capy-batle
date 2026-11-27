using System.Collections.Generic;
using CapyMergeDefense.Data;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private sealed class AttackEffect
        {
            public RawImage Image;
            public Vector2 Start;
            public Vector2 End;
            public float Started;
        }

        private readonly List<AttackEffect> _effects = new List<AttackEffect>(36);
        private readonly List<UnitCatalogEntry> _drawRewards = new List<UnitCatalogEntry>(10);
        private readonly List<Text> _rosterLabels = new List<Text>(8);
        private readonly List<Button> _rosterButtons = new List<Button>(8);
        private readonly List<Text> _rosterCosts = new List<Text>(8);
        private int _effectCursor;
        private Rect _lastSafeArea;
        private Vector2 _lastCanvasSize;
        private Vector2Int _lastScreenSize;
        private Rect _portraitArtBounds;
        private PortraitSceneEdges _portraitSceneEdges;
        private readonly List<RawImage> _portraitScenes = new List<RawImage>();
        private readonly List<(RectTransform element, Vector2 designPosition, bool upper)> _portraitPins = new();
        private readonly List<(RectTransform element, RawImage art)> _portraitCovers = new();
        private readonly List<PortraitBand> _portraitBands = new();
        private bool _responsiveTestOverride;
        private Vector2Int _overrideScreenSize;
        private Rect _overrideSafeArea;

        private sealed class PortraitBand
        {
            public RectTransform Element;
            public float TopReserved;
            public float BottomReserved;
            public float MinHeight;
            public float MaxHeight;
            public RectTransform ScaledChild;
            public Vector2 DesignChildSize;
            public bool StretchChildAxes;
        }
        private Button _pauseButton, _speedToggleButton, _drawOne, _drawTen;
        private Text _speedToggleLabel, _pauseTacticalIntel, _pauseHapticsLabel;
        private float _battleSpeedMultiplier = 1f;
        internal float BattleSpeedMultiplier => _battleSpeedMultiplier;

        internal void SyncBattleTimeScale()
        {
            float target = (_playing && !_matchPaused && !_paused && !IsPurchaseCelebrationVisible)
                ? _battleSpeedMultiplier
                : 1f;
            if (Mathf.Abs(Time.timeScale - target) > 0.001f)
                Time.timeScale = target;
        }

        internal void ResetBattleSpeed()
        {
            _battleSpeedMultiplier = 1f;
            SyncBattleTimeScale();
            RefreshSpeedToggleUi();
        }

        internal void ToggleBattleSpeed()
        {
            if (!_playing || _matchPaused) return;
            _battleSpeedMultiplier = _battleSpeedMultiplier < 1.25f ? 1.5f
                : _battleSpeedMultiplier < 1.75f ? 2.0f : 1.0f;
            SyncBattleTimeScale();
            RefreshSpeedToggleUi();
            TriggerHaptic(0);
            _audioManager?.PlaySfx("sfx_card_select", 0.72f, 0.06f);
        }

        private void RefreshSpeedToggleUi()
        {
            if (_speedToggleButton == null) return;
            _speedToggleButton.gameObject.SetActive(_playing);
            if (_speedToggleLabel != null)
                _speedToggleLabel.text = _battleSpeedMultiplier >= 1.9f ? "×2"
                    : _battleSpeedMultiplier >= 1.4f ? "×1.5" : "×1";
            var plate = _speedToggleButton.targetGraphic as CombatPlateGraphic;
            if (plate != null)
                plate.color = _battleSpeedMultiplier >= 1.9f ? SummonReadyFill
                    : _battleSpeedMultiplier >= 1.4f ? new Color32(42, 134, 108, 255)
                    : new Color32(34, 94, 142, 255);
            if (_speedToggleLabel != null)
                _speedToggleLabel.color = _battleSpeedMultiplier >= 1.9f ? SummonReadyInk : Cream;
        }

        private void RefreshPauseTacticalIntel()
        {
            if (_pauseTacticalIntel != null)
            {
                string syn = string.IsNullOrEmpty(_activeSynergySummary) ? "Sin sinergia elemental aún (despliega 2+ afines)" : _activeSynergySummary;
                var runes = new System.Collections.Generic.List<string>(3);
                for (int i = 0; i < _slotRunes.Length; i++)
                {
                    if (_slotRunes[i] != TerrainRuneKind.None)
                        runes.Add($"Cas.{i + 1}: {RuneDescription(_slotRunes[i])}");
                }
                string runeText = runes.Count > 0 ? string.Join(" · ", runes) : "Sin runas activas";
                _pauseTacticalIntel.text =
                    $"<b>SINERGIAS ACTIVAS:</b> {syn}\n" +
                    $"<b>RUNAS DEL MAPA:</b> {runeText}\n" +
                    $"<b>{NextWaveIntelSummary()}</b>";
            }
            if (_pauseHapticsLabel != null)
                _pauseHapticsLabel.text = $"Vibración háptica: {(HapticsEnabled ? "Activada" : "Desactivada")} · Vel: ×{_battleSpeedMultiplier:0.##}";
        }
        private DragDropUnitController _guidedDrag;
        private Text _dragGuideCaption;
        private static readonly Color32 MoveHint = new Color32(56, 210, 177, 96);
        private static readonly Color32 MergeHint = new Color32(248, 182, 75, 105);

        private void CreateDragGuideCaption()
        {
            var plate = Surface(Rect("Guía de arrastre", _battle, Vector2.zero, new Vector2(940, 56)),
                new Color32(34, 31, 47, 255));
            _dragGuideCaption = Label("Acción prevista", plate.transform, "", Vector2.zero,
                new Vector2(916, 53), 28, Cream, true);
            plate.gameObject.SetActive(false);
        }

        private bool BeginDragGuide(DragDropUnitController controller)
        {
            if (_guidedDrag != null) return false;
            _guidedDrag = controller;
            RefreshDragGuide();
            return true;
        }

        private void RefreshDragGuide()
        {
            if (_guidedDrag == null) return;
            int from = _guidedDrag.slotIndex;
            int hover = _guidedDrag.HoveredSlot;
            int nextRank = (_grid.GetUnitAt(from)?.rank ?? 0) + 1;
            GridDropKind hoveredKind = _grid.GetDropKind(from, hover);
            bool legalDestination = false;
            for (int i = 0; i < _units.Length; i++)
            {
                UnitView slot = _units[i];
                GridDropKind kind = _grid.GetDropKind(from, i);
                bool show = kind != GridDropKind.Invalid;
                slot.DropHighlight.gameObject.SetActive(show);
                slot.DropBadge.gameObject.SetActive(show);
                if (!show) continue;
                legalDestination = true;
                bool merge = kind == GridDropKind.Merge;
                Color tint = merge ? MergeHint : MoveHint;
                if (i == hover) tint.a = .72f;
                slot.DropHighlight.color = tint;
                slot.DropBadge.text = merge ? (i == hover ? $"FUSIÓN R{nextRank}" : "FUSIÓN") : "MOVER";
                slot.DropBadge.color = merge ? GoldStar : Mint;
            }

            RectTransform plate = (RectTransform)_dragGuideCaption.transform.parent;
            plate.anchoredPosition = _status.rectTransform.anchoredPosition;
            plate.gameObject.SetActive(_status.gameObject.activeSelf);
            _dragGuideCaption.text = hoveredKind switch
            {
                GridDropKind.Move => "Mover · conserva tipo y rango",
                GridDropKind.Merge => $"Fusionar · rango {nextRank}, tipo aleatorio",
                _ => legalDestination ? "Suelta sobre MOVER o FUSIÓN" : "No hay destinos válidos para este capi"
            };
        }

        private void EndDragGuide(DragDropUnitController controller)
        {
            if (_guidedDrag != controller) return;
            _guidedDrag = null;
            foreach (var slot in _units)
            {
                if (slot?.DropHighlight != null) slot.DropHighlight.gameObject.SetActive(false);
                if (slot?.DropBadge != null) slot.DropBadge.gameObject.SetActive(false);
            }
            if (_dragGuideCaption != null && _dragGuideCaption.transform.parent != null)
                _dragGuideCaption.transform.parent.gameObject.SetActive(false);
        }
        private RectTransform _pausePanel, _resultPanel, _campPanel, _rosterPanel, _altarPanel, _effectLayer;
        private Text _resultTitle, _resultSummary, _resultBreakdown, _resultGold, _resultPieces, _campBalance, _altarBalance, _pity, _drawStatus;
        private Button _resultNextActionBtn;
        private Text _resultNextActionLabel;
        private bool _resultNextIsCampaignAdvance;
        private PortraitArtwork _resultHero;

        private void FitSafeArea()
        {
            if (_stage == null) return;
            var canvas = (RectTransform)_stage.parent;
            Vector2 size = canvas.rect.size;
            Vector2Int screenSize = _responsiveTestOverride ? _overrideScreenSize : new Vector2Int(Screen.width, Screen.height);
            Rect safe = _responsiveTestOverride ? _overrideSafeArea : Screen.safeArea;
            if (screenSize.x <= 0 || screenSize.y <= 0 || safe.width <= 0 || safe.height <= 0 || size.x <= 0 || size.y <= 0) return;
            if (safe != _lastSafeArea || size != _lastCanvasSize || screenSize != _lastScreenSize)
                LayoutPortrait(canvas, size, safe, screenSize);

            for (int i = _portraitScenes.Count - 1; i >= 0; i--)
            {
                var scene = _portraitScenes[i];
                if (scene == null || !scene.isActiveAndEnabled || scene.texture == null) continue;
                _portraitSceneEdges.SetScene(scene.texture, scene.color, _portraitArtBounds, scene.uvRect);
                return;
            }
            _portraitSceneEdges.SetScene(null, Ink, _portraitArtBounds, new Rect(0, 0, 1, 1));
        }

        internal void ApplyResponsiveLayoutForTest(Vector2Int screenSize, Rect safeArea)
        {
            _responsiveTestOverride = true;
            _overrideScreenSize = screenSize;
            _overrideSafeArea = safeArea;
            var canvas = (RectTransform)_stage.parent;
            // Compute exact ScaleWithScreenSize (Expand, 1080x1920) canvas dimensions for any virtual device!
            float scaleX = screenSize.x / 1080f;
            float scaleY = screenSize.y / 1920f;
            float factor = Mathf.Min(scaleX, scaleY);
            Vector2 virtualCanvas = new Vector2(screenSize.x / factor, screenSize.y / factor);
            LayoutPortrait(canvas, virtualCanvas, safeArea, screenSize);
        }

        internal void ResetResponsiveLayoutForTest()
        {
            _responsiveTestOverride = false;
            _lastScreenSize = Vector2Int.zero;
            FitSafeArea();
        }

        internal Rect CurrentPortraitSafeBounds()
        {
            if (_stage == null || _lastScreenSize.x <= 0 || _lastScreenSize.y <= 0 || _stage.localScale.x <= 0f)
                return new Rect(-540f, -960f, 1080f, 1920f);
            float scale = _stage.localScale.x;
            float safeW = _lastSafeArea.width * _lastCanvasSize.x / _lastScreenSize.x / scale;
            float safeH = _lastSafeArea.height * _lastCanvasSize.y / _lastScreenSize.y / scale;
            return new Rect(-safeW * 0.5f, -safeH * 0.5f, safeW, safeH);
        }

        private void LayoutPortrait(RectTransform canvas, Vector2 size, Rect safe, Vector2Int screenSize)
        {
            if (_portraitSceneEdges == null)
            {
                var extension = Rect("Continuación del paisaje", canvas, Vector2.zero, Vector2.zero);
                extension.anchorMin = Vector2.zero;
                extension.anchorMax = Vector2.one;
                extension.SetAsFirstSibling();
                _portraitSceneEdges = extension.gameObject.AddComponent<PortraitSceneEdges>();
                _portraitSceneEdges.raycastTarget = false;
            }
            _lastSafeArea = safe;
            _lastCanvasSize = size;
            _lastScreenSize = screenSize;
            Vector2 pixelsToCanvas = new Vector2(size.x / screenSize.x, size.y / screenSize.y);
            _stage.anchoredPosition = Vector2.Scale(safe.center - (Vector2)screenSize * .5f, pixelsToCanvas);
            float scale = Mathf.Min(1, safe.width * pixelsToCanvas.x / 1080, safe.height * pixelsToCanvas.y / 1920);
            _stage.localScale = Vector3.one * scale;
            Vector2 artSize = _stage.sizeDelta * scale;
            _portraitArtBounds = new Rect(_stage.anchoredPosition - artSize * .5f, artSize);
            foreach (var (element, designPosition, upper) in _portraitPins)
                PositionAtPortraitEdge(element, designPosition, upper);
            foreach (var band in _portraitBands)
                ResizePortraitBand(band);
            foreach (var (element, art) in _portraitCovers)
                ResizePortraitCover(element, art);
        }

        private void StretchPortraitBand(RectTransform element, float topReserved, float bottomReserved,
            float minHeight = 760f, float maxHeight = 1660f,
            RectTransform scaledChild = null, Vector2 designChildSize = default, bool stretchChildAxes = false)
        {
            var band = new PortraitBand
            {
                Element = element,
                TopReserved = topReserved,
                BottomReserved = bottomReserved,
                MinHeight = minHeight,
                MaxHeight = maxHeight,
                ScaledChild = scaledChild,
                DesignChildSize = designChildSize,
                StretchChildAxes = stretchChildAxes
            };
            _portraitBands.Add(band);
            ResizePortraitBand(band);
        }

        private void SetPortraitBandChild(RectTransform bandElement, RectTransform scaledChild, Vector2 designChildSize, bool stretchChildAxes = false)
        {
            for (int i = 0; i < _portraitBands.Count; i++)
            {
                if (_portraitBands[i].Element != bandElement) continue;
                _portraitBands[i].ScaledChild = scaledChild;
                _portraitBands[i].DesignChildSize = designChildSize;
                _portraitBands[i].StretchChildAxes = stretchChildAxes;
                ResizePortraitBand(_portraitBands[i]);
                return;
            }
        }

        private void ResizePortraitBand(PortraitBand band)
        {
            if (band?.Element == null || _lastScreenSize.y == 0 || _stage.localScale.y <= 0) return;
            float safeHeight = _lastSafeArea.height * _lastCanvasSize.y / _lastScreenSize.y / _stage.localScale.y;
            float topY = safeHeight * 0.5f - band.TopReserved;
            float bottomY = -safeHeight * 0.5f + band.BottomReserved;
            float targetH = Mathf.Clamp(topY - bottomY, band.MinHeight, band.MaxHeight);
            float centerY = (topY + bottomY) * 0.5f;
            band.Element.sizeDelta = new Vector2(band.Element.sizeDelta.x, targetH);
            band.Element.anchoredPosition = new Vector2(band.Element.anchoredPosition.x, centerY);
            if (band.ScaledChild != null && band.DesignChildSize.x > 0f && band.DesignChildSize.y > 0f)
            {
                float sx = band.Element.sizeDelta.x / band.DesignChildSize.x;
                float sy = targetH / band.DesignChildSize.y;
                if (band.StretchChildAxes)
                {
                    // Cap non-uniform ratio so platformers fill tall screens cleanly without squashing sprites
                    float cappedSy = Mathf.Min(sy, sx * 1.18f);
                    band.ScaledChild.localScale = new Vector3(sx, cappedSy, 1f);
                }
                else
                {
                    float s = Mathf.Min(sx, sy);
                    band.ScaledChild.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        private void FillPortraitViewport(RectTransform element, RawImage art = null)
        {
            _portraitCovers.Add((element, art));
            ResizePortraitCover(element, art);
        }

        private void ResizePortraitCover(RectTransform element, RawImage art)
        {
            float scale = _stage.localScale.y;
            if (_lastCanvasSize.x <= 0 || scale <= 0) return;
            Vector2 size = _lastCanvasSize / scale;
            element.sizeDelta = size;
            element.anchoredPosition = -_stage.anchoredPosition / scale;
            if (art == null || art.texture == null) return;
            float ratio = (size.x / size.y) / ((float)art.texture.width / art.texture.height);
            float width = Mathf.Min(1, ratio);
            float height = Mathf.Min(1, 1 / ratio);
            art.uvRect = new Rect((1 - width) * .5f, (1 - height) * .5f, width, height);
        }

        private void AddPortraitShade(RectTransform parent, Color tint)
        {
            var backdrop = Rect("Fondo a pantalla completa", parent, Vector2.zero, _stage.sizeDelta);
            backdrop.gameObject.AddComponent<Image>().color = tint;
            FillPortraitViewport(backdrop);
        }

        private void PinPortraitEdge(RectTransform element, bool upper)
        {
            Vector2 designPosition = element.anchoredPosition;
            _portraitPins.Add((element, designPosition, upper));
            PositionAtPortraitEdge(element, designPosition, upper);
        }

        private void PositionAtPortraitEdge(RectTransform element, Vector2 designPosition, bool upper)
        {
            if (_lastScreenSize.y == 0 || _stage.localScale.y <= 0) return;
            float safeHeight = _lastSafeArea.height * _lastCanvasSize.y / _lastScreenSize.y / _stage.localScale.y;
            float extra = Mathf.Max(0, (safeHeight - _stage.sizeDelta.y) * .5f);
            element.anchoredPosition = designPosition + Vector2.up * (upper ? extra : -extra);
        }

        private void CreateBattleControls()
        {
            _effectLayer = Rect("Destellos de combate", _battleWorld, Vector2.zero, Vector2.zero);
            _speedToggleButton = MakeCombatButton("Velocidad combate", _battle, new Vector2(216, 838), new Vector2(156, 86), DeepTeal, ToggleBattleSpeed, out _speedToggleLabel);
            _speedToggleLabel.text = "×1";
            _speedToggleLabel.fontSize = _speedToggleLabel.resizeTextMaxSize = 36;
            _speedToggleButton.gameObject.SetActive(false);

            _pauseButton = MakeCombatButton("Pausa", _battle, new Vector2(394, 838), new Vector2(174, 86), DeepTeal, PauseMatch, out var pauseLabel);
            AddV2Icon(_pauseButton.transform, "UI/IconPause", new Vector2(-50, 1), new Vector2(46, 46));
            pauseLabel.text = "Pausa";
            pauseLabel.rectTransform.anchoredPosition = new Vector2(22, 1);
            pauseLabel.rectTransform.sizeDelta = new Vector2(106, 56);
            pauseLabel.resizeTextMaxSize = 30;

            _pausePanel = FullHubPage("Partida en pausa");
            var menu = _pausePanel;
            AddPortraitShade(menu, new Color32(22, 20, 40, 185));
            AddHeaderRibbon(menu, "Partida en pausa", new Vector2(-42, 790), new Vector2(749, 120), 54);
            AddClose("Cerrar pausa", menu, 450, 790, ResumeMatch);

            var intelCard = HubCard("Intel táctica pausa", menu, new Vector2(0, 298), new Vector2(912, 474), HubSlate, NovvinAqua);
            Label("Información de batalla", intelCard, "Tu defensa", new Vector2(0, 155), new Vector2(790, 81), 47, GoldStar, true);
            _pauseTacticalIntel = Label("Texto intel pausa", intelCard, "", new Vector2(0, -40), new Vector2(794, 268), 33, Cream);
            _pauseTacticalIntel.alignment = TextAnchor.MiddleLeft;
            _pauseTacticalIntel.resizeTextMinSize = 15;

            MakeCombatButton("Alternar hápticos pausa", menu, new Vector2(0, -81), new Vector2(680, 99), DeepTeal, ToggleHapticsPreference, out _pauseHapticsLabel);
            _pauseHapticsLabel.resizeTextMaxSize = 27;
            MakeCombatButton("Continuar", menu, new Vector2(0, -364), new Vector2(860, 115), Saffron, ResumeMatch, out var resume);
            resume.text = "Continuar la partida";
            MakeCombatButton("Volver al refugio", menu, new Vector2(0, -535), new Vector2(680, 99), DeepTeal, () => EndMatch(false, true), out var leave);
            leave.text = "Volver al refugio";
            Label("Aviso", menu, "Conservas las recompensas de las oleadas superadas.", new Vector2(0, -666), new Vector2(810, 78), 29, Mint);
            _pausePanel.gameObject.SetActive(false);

            _resultPanel = FullHubPage("Resultado de la defensa");
            var result = _resultPanel;
            AddPortraitShade(result, new Color32(22, 19, 38, 199));
            AddHeaderRibbon(result, "Resultado", new Vector2(-43, 790), new Vector2(730, 119), 52);
            AddClose("Salir del resultado", result, 448, 790, () => _resultPanel.gameObject.SetActive(false));
            _resultHero = AddArt(Rect("Guardián", result, new Vector2(0, 384), Vector2.one * 288), null, Color.white);
            _resultHero.preserveAspect = true;
            _resultTitle = Label("Título", result, "", new Vector2(0, 161), new Vector2(928, 104), 71, GoldStar, true);
            AddLabelOutline(_resultTitle, PlumInk, 3);
            Surface(Rect("Fondo del progreso", result, new Vector2(0, 8), new Vector2(922, 184)),
                new Color32(27, 25, 49, 243)).raycastTarget = false;
            _resultSummary = Label("Progreso", result, "", new Vector2(0, 8), new Vector2(903, 186), 37, Mint);
            _resultGold = ResourceChip("Oro ganado", result, new Vector2(-232, -158), 430, Sigil.Coin, Saffron);
            _resultPieces = ResourceChip("Fragmentos", result, new Vector2(232, -158), 430, Sigil.Shield, Mint);
            var breakdownCard = HubCard("Resumen táctico", result, new Vector2(0, -358), new Vector2(923, 229), HubSlate, HubAccent);
            _resultBreakdown = Label("Métricas partida", breakdownCard, "", Vector2.zero, new Vector2(819, 170), 31, Cream);

            MakeButton("Reintentar defensa", result, new Vector2(-233, -594), new Vector2(441, 109), Moss, () =>
            {
                _resultPanel.gameObject.SetActive(false);
                StartDefense(_mode, _mode == DefenseMode.Campaign ? _routeLevel : 0);
            }, out var retryLbl);
            retryLbl.text = "Reintentar";
            retryLbl.resizeTextMaxSize = 32;

            _resultNextActionBtn = MakeButton("Acción táctica resultado", result, new Vector2(233, -594), new Vector2(441, 109), Saffron, () =>
            {
                _resultPanel.gameObject.SetActive(false);
                if (_resultNextIsCampaignAdvance && _mode == DefenseMode.Campaign && _routeLevel + 1 <= _economy.currentChapter)
                    StartDefense(DefenseMode.Campaign, _routeLevel + 1);
                else
                    ShowHubPage(HubPage.Team);
            }, out _resultNextActionLabel);
            _resultNextActionLabel.text = "Mejorar equipo";
            _resultNextActionLabel.resizeTextMaxSize = 30;

            MakeButton("Cerrar resultado", result, new Vector2(0, -767), new Vector2(663, 94), DeepTeal, () => _resultPanel.gameObject.SetActive(false), out var resultBack);
            resultBack.text = "Volver al refugio";
            _resultPanel.gameObject.SetActive(false);
        }

        private RectTransform Modal(string name, out RectTransform panel, Vector2 size)
        {
            var overlay = Rect(name, _stage, Vector2.zero, new Vector2(1080, 1920));
            AddPortraitShade(overlay, new Color(.065f, .035f, .12f, .82f));
            panel = FramedPlate("Panel", overlay, Vector2.zero, size + Vector2.one * 12, Ink, NovvinAqua);
            overlay.gameObject.AddComponent<ModalMotion>().Initialize(panel);
            return overlay;
        }

        private void PauseMatch()
        {
            if (!_playing) return;
            if (_aiming) _status.text = "Pulso listo para usar.";
            CancelAim();
            _matchPaused = true;
            _audioManager?.SetBattlePaused(true);
            SyncBattleTimeScale();
            _guidedDrag?.CancelDrag();
            RefreshBattleLessonVisibility();
            RefreshPauseTacticalIntel();
            _pausePanel.SetAsLastSibling();
            _pausePanel.gameObject.SetActive(true);
            RefreshHud();
        }

        private void ResumeMatch()
        {
            _matchPaused = false;
            _audioManager?.SetBattlePaused(false);
            SyncBattleTimeScale();
            RefreshBattleLessonVisibility();
            _pausePanel.gameObject.SetActive(false);
            RefreshHud();
        }

        private void HandleBack()
        {
            if (_guestAccess.gameObject.activeSelf) return;
            if (IsPurchaseCelebrationVisible) { ClosePurchaseCelebration(); return; }
            if (_resultPanel.gameObject.activeSelf) _resultPanel.gameObject.SetActive(false);
            else if (_lesson.gameObject.activeSelf) EndFirstPlayTutorial();
            else if (BackFromHubOverlay()) return;
            else if (!_playing && _lodge.gameObject.activeSelf) LeaveLodge();
            else if (!_playing && _hubPage != HubPage.Home) ShowHubPage(HubPage.Home);
            else if (_matchPaused) ResumeMatch();
            else if (_aiming) TogglePulse();
            else if (_playing) PauseMatch();
        }

        private void ClearSelection()
        {
            if (_selectedSlot >= 0) _units[_selectedSlot].Tile.color = Color.clear;
            _selectionRange.gameObject.SetActive(false);
            _selectedSlot = -1;
            RefreshBattleReadout();
        }

        private void TapSlot(int index)
        {
            // In Modo Oleada, if a card in hand is selected, tapping any slot deploys or merges it!
            if (IsWaveCardsMode && _selectedCard >= 0)
            {
                if (TryDeploySelectedCardAt(index)) return;
            }

            GridUnitInstance target = _grid.GetUnitAt(index);
            if (_selectedSlot == index)
            {
                ClearSelection();
                return;
            }
            if (_selectedSlot >= 0 && (target == null || _grid.CanMerge(_selectedSlot, index)))
            {
                TryPlace(_selectedSlot, index);
                return;
            }
            ClearSelection();
            if (target == null) return;
            _selectedSlot = index;
            _units[index].Tile.color = new Color(0.96f, 0.78f, 0.32f, 0.36f);
            ShowAttackReach(index);
            RefreshBattleReadout(force: true);
            if (_catalog.TryGetValue(target.unitId, out UnitCatalogEntry unit))
                _status.text = $"{unit.name} · rango {target.rank}. Toca otra casilla para mover o fusionar.";
        }

        private bool TryPlace(int from, int to)
        {
            if (!_playing || _matchPaused) return false;
            ClearSelection();
            bool merged = _grid.CanMerge(from, to);
            bool placed = _grid.TryMoveOrMerge(from, to);
            if (!placed) _status.text = "Elige una casilla libre o un capi idéntico del mismo rango.";
            else
            {
                CheckMeteorDodgeOnSlotMovedOrMerged(from);
                if (!merged)
                {
                    if (_units[to]?.Unit != null)
                    {
                        _units[to].Unit.MudSlowUntil = 0f;
                        if (_units[to].Combat != null) _units[to].Combat.blizzardSelfSlowUntil = -1f;
                    }
                    ApplyTerrainRuneModifiersToBoard();
                    TriggerHaptic(0);
                    _audioManager?.PlaySfx("sfx_card_deploy", 0.65f);
                    _status.text = "Unidad reubicada.";
                }
            }
            return placed;
        }

        private void ShowMerge(int from, int to, GridUnitInstance result)
        {
            RollFestivalDay();
            _profile.festivalMerges = Mathf.Min(FestivalGoal, _profile.festivalMerges + 1);
            if (result.rank > _profile.bestMergeRank)
            {
                _profile.bestMergeRank = result.rank;
                SaveProfile();
            }
            ApplyTerrainRuneModifiersToBoard();
            Vector2 center = SlotCenter(to);
            Color fxColor = EquippedMergeVfxColor(GoldStar);
            SpawnMergeConvergenceGhost(from, to, HeroPortrait(result.unitId));
            ShowPulseEffect(center);
            StageBurst(center, fxColor, 16);
            SpawnRingBurst(center, fxColor, 210f, 0.38f);
            SpawnFloatingText(center + Vector2.up * 32, $"¡FUSIÓN ★{result.rank}!", fxColor, 38, 0.85f, 1.35f);
            PlayCue(3);
            TriggerHaptic(1);
            NotifyCompetitiveMerge(result);
            TriggerMergeOverdrive(result);
            RecordMissionMerge();
            if (_battleLessonStep == LessonStep.Merge) SetBattleLessonStep(LessonStep.Watch);
            if (_catalog.TryGetValue(result.unitId, out UnitCatalogEntry unit))
                _status.text = $"Fusión · {unit.name} de rango {result.rank}";
        }

        private void AddMatchFragments(string id, int count)
        {
            _earnedFragments.TryGetValue(id, out int previous);
            _earnedFragments[id] = previous + count;
        }

        private void ShowResults(bool won, bool abandoned, int fragments, bool record)
        {
            _resultTitle.text = record ? "¡Nuevo récord!" : _horde ? "Fin de la horda" :
                won ? (_mode == DefenseMode.Frost ? "¡Valle nevado a salvo!" : TwoTowers ? "¡Las torres resisten!" : IsWaveCardsMode ? "¡Oleada completada!" : IsBossRushMode ? "¡Jefes vencidos!" : "¡Cristal a salvo!") :
                abandoned ? "Defensa cerrada" :
                _matchTimedOut ? (_mode == DefenseMode.TimeTrial ? "Faltaron invasores" : "Se acabó el tiempo") :
                TwoTowers ? "Una torre cayó" : _wave.crystalLives == 0 ? "El cristal cayó" : "La defensa cedió";

            _resultTitle.color = won || record ? GoldStar : abandoned ? Cream : Peach;

            string progress = _mode == DefenseMode.TimeTrial ? $"{_trialKills}/{TrialKillTarget} invasores vencidos" :
                (TwoTowers || IsWaveCardsMode || IsBossRushMode)
                ? $"{ModeName}  ·  {_clearedWaves}/{WaveLimit} oleadas"
                : _horde
                    ? $"{_clearedWaves} oleadas superadas · Récord {_profile.hordeRecord}"
                    : _mode == DefenseMode.Campaign ? $"Nivel {JourneyRules.StageName(_routeLevel)} · {_clearedWaves}/{WaveLimit} oleadas"
                        : $"{ModeName} · {_clearedWaves}/{WaveLimit} oleadas";

            _resultSummary.text = progress + _journeyResult;
            if (_floodReward > 0) _resultSummary.text += $"\nPremio diario de la crecida · +{_floodReward} oro";
            if (IsArenaDuelMode && _duelTrophyDelta != 0)
                _resultSummary.text += $"\n{LeagueNameFor(_profile.arenaTrophies)} · {(_duelTrophyDelta > 0 ? "+" : "")}{_duelTrophyDelta} trofeos";
            if (_duelEssenceEarned > 0)
                _resultSummary.text += $"  ·  +{_duelEssenceEarned} Esencia de evolución";
            _resultGold.text = $"+{_earnedGold:N0} oro";
            _resultPieces.text = $"+{fragments + _journeyBonusFragments} fragmentos";
            ResolveMatchMvpHero(out string mvpId, out string mvpName, out int mvpPct);
            if (_resultBreakdown != null)
            {
                int secs = Mathf.Max(0, Mathf.RoundToInt(_matchClock));
                string lead = mvpPct > 0 ? $"{mvpName} · {mvpPct} % del daño\n" : "";
                _resultBreakdown.text = $"{lead}{_matchDefeated} derrotados · {secs / 60}:{secs % 60:00}\n" +
                    $"{_matchElementalCombos} combos · {_matchSupremeMerges} fusiones de rango alto";
            }
            _resultNextIsCampaignAdvance = won && _mode == DefenseMode.Campaign && _routeLevel + 1 <= _economy.currentChapter;
            if (_resultNextActionLabel != null)
                _resultNextActionLabel.text = _resultNextIsCampaignAdvance
                    ? $"Nivel {JourneyRules.StageName(_routeLevel + 1)}"
                    : "Mejorar equipo";
            _resultHero.texture = HeroPortrait(mvpPct > 0 ? mvpId : (won || record ? "mascot" : "capi_frost"));
            _resultHero.color = _resultHero.texture != null ? Color.white : Color.clear;
            RefreshStudioV4ResultTheatre(won || record);
            if (_studioV4ResultStarsRoot != null)
            {
                _studioV4ResultStarsRoot.gameObject.SetActive(_starsThisRun > 0);
                for (int i = 0; i < _resultStarsV4.Length; i++)
                    if (_resultStarsV4[i] != null) _resultStarsV4[i].gameObject.SetActive(i < _starsThisRun);
            }
            _audioManager?.PlaySfx(won || record ? "sfx_victory" : "sfx_defeat", 0.92f, 0f);
            _resultPanel.SetAsLastSibling();
            _resultPanel.gameObject.SetActive(true);
        }

        private void FlashAttack(Vector3 from, Vector3 to, string role)
        {
            if (_effectLayer == null) return;
            AttackEffect effect;
            if (_effects.Count < 36)
            {
                var rect = Rect("Proyectil", _effectLayer, Vector2.zero, new Vector2(68, 36));
                effect = new AttackEffect { Image = AddArt(rect, null, Cream) };
                _effects.Add(effect);
            }
            else
            {
                effect = _effects[_effectCursor++ % _effects.Count];
            }

            effect.Start = (Vector2)from * 100;
            effect.End = (Vector2)to * 100;
            effect.Started = Time.time;
            StyleProjectileVisual(effect, role);
            if (role != "marsh_slinger") _audioManager?.PlayAttack(role);

            var visual = effect.Image.rectTransform;
            Vector2 direction = effect.End - effect.Start;
            visual.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            visual.anchoredPosition = effect.Start;
            visual.gameObject.SetActive(true);
        }

        private void AnimateEffects(float now)
        {
            foreach (var effect in _effects)
            {
                if (!effect.Image.gameObject.activeSelf) continue;
                float t = (now - effect.Started) / 0.18f;
                if (t >= 1)
                    effect.Image.gameObject.SetActive(false);
                else
                    effect.Image.rectTransform.anchoredPosition = Vector2.Lerp(effect.Start, effect.End, t);
            }
        }

        private readonly Button[] _campTabs = new Button[4];

        private void CreateCampPanels()
        {
            _campPanel = FullHubPage("Refugio");
            var body = Rect("Equipo", _campPanel, new Vector2(0, 37), new Vector2(1000, 1590));
            AddHeaderRibbon(body, "Equipo", new Vector2(-34, 750), new Vector2(730, 124), 60);
            _campBalance = Label("Bienes", body, "", new Vector2(0, 656), new Vector2(874, 56), 37, NovvinAqua, true);
            AddLabelOutline(_campBalance, PlumInk, 2);
            _rosterPanel = Rect("Mejoras del equipo", body, Vector2.zero, Vector2.zero);
            _altarPanel = Rect("Altar", body, Vector2.zero, Vector2.zero);

            // 4 Navigation Tabs: Equipo | Colección | Maestría | Santuario
            _campTabs[0] = MakeButton("Pestaña equipo", body, new Vector2(-348, 566), new Vector2(222, 88), Moss, () => SelectCampTabIndex(0), out var teamLabel);
            teamLabel.text = "Equipo";
            teamLabel.resizeTextMaxSize = 31;
            _campTabs[1] = MakeButton("Coleccion", body, new Vector2(-116, 566), new Vector2(222, 88), DeepTeal, () => SelectCampTabIndex(1), out var colLabel);
            colLabel.text = "Colección";
            colLabel.resizeTextMaxSize = 31;
            _campTabs[3] = MakeButton("Maestria", body, new Vector2(116, 566), new Vector2(222, 88), DeepTeal, () => SelectCampTabIndex(3), out var mastLabel);
            mastLabel.text = "Maestría";
            mastLabel.resizeTextMaxSize = 31;
            _campTabs[2] = MakeButton("Santuario", body, new Vector2(348, 566), new Vector2(222, 88), Saffron, () => SelectCampTabIndex(2), out var altarLabel);
            altarLabel.text = "Santuario";
            altarLabel.resizeTextMaxSize = 31;

            CreateLineupSummary();
            int rosterRows = (_catalogOrder.Count + 1) / 2;
            var rosterList = VerticalHubList(_rosterPanel, "Lista del equipo", new Vector2(0, -239),
                new Vector2(948, 894), rosterRows * 289, showPosition: true);
            for (int i = 0; i < _catalogOrder.Count; i++)
            {
                var unit = _catalogOrder[i];
                float x = i % 2 == 0 ? -235 : 235;
                float y = -143 - i / 2 * 289;
                var card = HubCard(unit.name, rosterList, new Vector2(x, y), new Vector2(443, 264),
                    HubSlate, RarityColor(unit.rarity));
                card.anchorMin = card.anchorMax = new Vector2(.5f, 1f);
                card.anchoredPosition = new Vector2(x, y);
                AddRarityPortraitBadge(card, unit.rarity, new Vector2(-130, 60), new Vector2(104, 115));
                var art = AddArt(Rect("Retrato", card, new Vector2(-130, 60), new Vector2(97, 97)),
                    HeroPortrait(unit.unit_id), Color.white);
                art.preserveAspect = true;
                Texture2D rosterClsTex = ClassBadgeTex(unit.ResolvedHeroClass());
                if (rosterClsTex != null)
                {
                    var clsBadge = AddArt(Rect("Clase", card, new Vector2(-178, 102), new Vector2(36, 36)), rosterClsTex, Color.white);
                    clsBadge.preserveAspect = true;
                    clsBadge.raycastTarget = false;
                }
                var heroName = Label("Nombre", card, ShortHeroName(unit.unit_id), new Vector2(81, 79), new Vector2(240, 63), 39, Cream, true);
                AddLabelOutline(heroName, PlumInk, 2);
                _rosterLabels.Add(Label("Progreso", card, "", new Vector2(83, 22), new Vector2(235, 56), 27, Parchment));
                AddLineupButton(card, unit);
                _rosterButtons.Add(MakeButton("Mejorar " + unit.unit_id, card, new Vector2(0, -100), new Vector2(382, 59), Moss,
                    () => UpgradeRoster(unit.unit_id), out Text cost));
                cost.resizeTextMaxSize = 29;
                _rosterCosts.Add(cost);
            }

            CreateCollectionTab(body);
            CreateMasteryTab(body);

            var altarHead = HubCard("Ritual del yuzu", _altarPanel, new Vector2(0, 284), new Vector2(930, 413), HubSlate, HubAmber);
            var garden = ScenePreview(altarHead, StoryImage("Refuge"), new Vector2(0, 47), new Vector2(860, 264));
            garden.color = new Color(.45f, .48f, .54f, 1);
            AddV2Icon(altarHead, "UI/IconGem", new Vector2(0, 125), new Vector2(83, 86));
            var altarTitle = Label("Título", altarHead, "Altar del yuzu", new Vector2(0, 27), new Vector2(822, 88), 61, GoldStar, true);
            AddLabelOutline(altarTitle, PlumInk, 3);
            _altarBalance = Label("Gemas", altarHead, "", new Vector2(0, -59), new Vector2(800, 60), 40, NovvinAqua, true);
            AddLabelOutline(_altarBalance, PlumInk, 2);
            _pity = Label("Garantía", altarHead, "", new Vector2(0, -118), new Vector2(820, 52), 32, Cream);
            Label("Tasas", altarHead, "65% común   ·   25% rara   ·   8,5% épica   ·   1,5% legendaria",
                new Vector2(0, -160), new Vector2(850, 44), 25, Mint);
            _drawOne = MakeButton("Tirada", _altarPanel, new Vector2(-226, 10), new Vector2(392, 102), Moss, () => Draw(1), out var one);
            one.text = "1 tirada · 100";
            _drawTen = MakeButton("Diez tiradas", _altarPanel, new Vector2(226, 10), new Vector2(392, 102), Saffron, () => Draw(10), out var ten);
            ten.text = "10 tiradas · 900";
            _drawStatus = Label("Recompensa", _altarPanel, "Canjea oro por fragmentos directos o visita la Boutique (cosméticos sin azar).",
                new Vector2(0, -105), new Vector2(910, 100), 31, Cream);
            CreateGachaRevealRow(_altarPanel);
            CreateAltarFragment(_altarPanel);
            var fragment = HubCard("Retrato del Arquero", _altarPanel, new Vector2(0, -301), new Vector2(812, 257), HubSlate, HubAccent);
            _altarTokenCard = fragment.gameObject;
            var archer = AddArt(Rect("Arquero", fragment, new Vector2(-230, 0), Vector2.one * 191), HeroPortrait("capi_archer"), Color.white);
            archer.preserveAspect = true;
            var archTitle = Label("Título", fragment, "Arquero de Bambú", new Vector2(100, 40), new Vector2(495, 73), 39, Cream, true);
            AddLabelOutline(archTitle, PlumInk, 2);
            Label("Recompensa", fragment, $"1 fragmento · {FragmentGold} de oro", new Vector2(100, -33), new Vector2(481, 66), 34, NovvinAqua);

            MakeButton("Abrir recargas del Santuario", _altarPanel, new Vector2(0, -510), new Vector2(780, 92),
                Saffron, OpenGemsRecharge, out var rechargeLabel);
            rechargeLabel.text = "Recargar gemas";
            AddClose("Cerrar refugio", body, 451, 750, () => ShowHubPage(HubPage.Home));
            _campPanel.gameObject.SetActive(false);
        }

        private void SelectCampTabIndex(int tab)
        {
            _rosterPanel.gameObject.SetActive(tab == 0);
            if (_collectionPanel != null) _collectionPanel.gameObject.SetActive(tab == 1);
            _altarPanel.gameObject.SetActive(tab == 2);
            if (_masteryPanel != null) _masteryPanel.gameObject.SetActive(tab == 3);
            for (int i = 0; i < _campTabs.Length; i++)
                ApplyTabStyle(_campTabs[i], i == tab);
            if (tab == 1) SelectCollectionHero(_collectionSelectedId);
            if (tab == 3) RefreshMasteryTab();
            RefreshCamp();
        }

        private void UpgradeRoster(string id)
        {
            OpenHeroUpgradePreviewModal(id);
        }

        internal bool ExecuteDirectRosterUpgrade(string id)
        {
            if (_playing || string.IsNullOrEmpty(id)) return false;
            _profile.gold = _economy.permanentGold;
            _catalog.TryGetValue(id, out var entry);
            string rarity = entry?.rarity ?? "Common";
            if (entry != null && !IsUnitUnlocked(entry)) return false;
            int prevLv = PlayerProgression.Level(_profile, id);
            long goldSpent = PlayerProgression.GoldCost(prevLv, rarity);
            int fruitsSpent = PlayerProgression.FruitCost(prevLv, rarity);
            if (!PlayerProgression.TryUpgrade(_profile, id, rarity)) return false;
            _economy.permanentGold = _profile.gold;
            RecordMissionUpgrade();
            RecordTelemetryUpgrade(goldSpent, fruitsSpent, isEvolution: false);
            _audioManager?.PlaySfx("sfx_upgrade", 0.88f);
            SaveProfile();
            RefreshCamp();
            RefreshHud();
            return true;
        }

        private void Draw(int count)
        {
            if (!PlayerProgression.TryDraw(_profile, _gacha, _catalogOrder, count, _drawRewards)) return;
            _economy.gems = _profile.gems;
            SaveProfile();
            var summarized = new Dictionary<string, int>();
            foreach (var reward in _drawRewards)
            {
                summarized.TryGetValue(reward.name, out int previous);
                summarized[reward.name] = previous + 3;
            }
            var lines = new List<string>(summarized.Count);
            foreach (var reward in summarized)
                lines.Add($"+{reward.Value} fragmentos de {reward.Key}");
            _drawStatus.text = string.Join("\n", lines);
            ShowGachaRevealCards(_drawRewards);
            RefreshCamp();
        }

        private void RefreshCamp()
        {
            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;
            RefreshLineup();
            int squadPwr = PlayerProgression.CalculateSquadPower(_profile, ActiveLineup());
            _campBalance.text = $"Oro {_profile.gold:N0} · Gemas {_profile.gems:N0} · Frutas {_profile.journey.food:N0} · PWR {squadPwr}";
            _altarBalance.text = $"{_profile.gems:N0} gemas";
            _pity.text = $"Legendaria garantizada en {Gacha.GachaSystem.PityLimit - _gacha.pullsWithoutLegendary} tiradas o antes";
            _buyFragment.interactable = _economy.permanentGold >= FragmentGold;
            _drawOne.interactable = _profile.gems >= PlayerProgression.SinglePullGems;
            _drawTen.interactable = _profile.gems >= PlayerProgression.TenPullGems;
            for (int i = 0; i < _catalogOrder.Count; i++)
            {
                UnitCatalogEntry item = _catalogOrder[i];
                UnitProgress record = PlayerProgression.Find(_profile, item.unit_id);
                int level = record?.level ?? 1, fragments = record?.fragments ?? 0;
                int unitPwr = PlayerProgression.CalculateUnitPower(item, record);
                _rosterLabels[i].text = $"Nv. {level} · {RarityEs(item.rarity)} · {unitPwr} PWR\n{fragments} fragmentos";
                bool capped = level >= PlayerProgression.MaxLevel;
                long gold = PlayerProgression.GoldCost(level, item.rarity);
                int pieces = PlayerProgression.FragmentCost(level, item.rarity);
                int fruits = PlayerProgression.FruitCost(level, item.rarity);
                bool unlocked = IsUnitUnlocked(item);
                bool canUpgrade = unlocked && !capped && PlayerProgression.CanUpgrade(_profile, item.unit_id, item.rarity);
                string fruitPart = fruits > 0 ? $" + {fruits} frut." : "";
                _rosterCosts[i].text = !unlocked ? $"Ver requisitos · {JourneyRules.DiscoveryHint(item.unit_id)}"
                    : capped ? "Nivel máximo · Ver ficha"
                    : canUpgrade ? $"Mejorar · {gold:N0} oro + {pieces} frag.{fruitPart}"
                    : $"Requisitos · {gold:N0} oro + {pieces} frag.{fruitPart}";
                _rosterButtons[i].interactable = true;
                _rosterButtons[i].transition = Selectable.Transition.None;
                ApplyButtonSkin(_rosterButtons[i], capped ? "BtnGold" : canUpgrade ? "BtnJade" : "TabInactive",
                    canUpgrade || capped ? Color.white : new Color32(214, 216, 236, 235), darkText: capped);
            }
        }
    }
}
