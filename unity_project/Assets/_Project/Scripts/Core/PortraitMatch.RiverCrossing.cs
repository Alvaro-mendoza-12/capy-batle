using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int CurrentLanes = 3, CurrentWavesPerLevel = 5;
        private static readonly int[] CurrentSafeLanes = { 0, 2, 1, 0, 2, 1, 2, 0, 1, 2, 0, 1, 2, 1, 0 };
        private static readonly float[] CurrentSpeeds = { 1.95f, 1.55f, 1.18f };
        private static readonly Color CurrentFoam = new Color32(183, 235, 225, 255);
        private RectTransform _currentPanel, _currentRiver, _currentBoat, _currentPausePanel;
        private readonly RectTransform[] _currentRocks = new RectTransform[CurrentLanes];
        private readonly Button[] _currentLanes = new Button[CurrentLanes];
        private readonly RectTransform[] _currentRipples = new RectTransform[12];
        private RawImage _currentFruit, _currentPilot;
        private Text _currentStatus, _currentGuide;
        private ArcadeLaneSteering _currentSteering;
        private ArcadeRoundResult _currentResult;
        private int _currentLane, _currentWave, _currentHealth, _currentCollected;
        private float _currentElapsed, _currentHitFlash;
        private bool _currentPlaying, _currentFinished, _currentPaused;

        private static float CurrentLaneX(int lane) => (lane - 1) * 336f;

        private void CreateRiverCrossing()
        {
            _currentPanel = CreateMinigameChrome(
                "Cruce de corrientes",
                "Cruce de corrientes",
                NovvinAqua,
                "Cerrar cruce",
                "Pausar cruce",
                CloseRiverCrossing,
                ToggleRiverCrossingPause,
                out var topHud,
                out var bottomDock,
                out _,
                topHeight: 204f,
                bottomHeight: 246f,
                bottomInset: 56f);

            // Top HUD live stage/fruit/lives pill
            CreateHudPill(topHud, "Estado del cruce", new Vector2(0f, -44f), new Vector2(968f, 72f),
                "UI/IconMana", NovvinAqua, out _currentStatus);
            _currentStatus.color = CurrentFoam;
            _currentStatus.resizeTextMaxSize = 35;

            // Stretched full-screen 3-lane river playfield!
            _currentRiver = CreateFramedPlayfield(_currentPanel, "Cauce de tres carriles", 1044f, 1400f,
                new Color32(28, 72, 64, 255));
            StretchPortraitBand(_currentRiver, topReserved: 234f, bottomReserved: 320f, minHeight: 960f, maxHeight: 1700f);
            _currentRiver.GetComponent<Image>().raycastTarget = true;
            _currentSteering = _currentRiver.gameObject.AddComponent<ArcadeLaneSteering>();
            _currentSteering.LaneCount = CurrentLanes;
            _currentSteering.Steer = SteeringRiverCrossing;

            for (int lane = 0; lane < CurrentLanes; lane++)
            {
                var flowRect = Rect("Corriente " + (lane + 1), _currentRiver, new Vector2(CurrentLaneX(lane), 0f), new Vector2(318f, 0f));
                flowRect.anchorMin = new Vector2(0.5f, 0f);
                flowRect.anchorMax = new Vector2(0.5f, 1f);
                flowRect.offsetMin = new Vector2(CurrentLaneX(lane) - 159f, 0f);
                flowRect.offsetMax = new Vector2(CurrentLaneX(lane) + 159f, 0f);
                var flow = flowRect.gameObject.AddComponent<Image>();
                flow.color = lane == 1 ? new Color32(31, 124, 126, 255) : new Color32(26, 102, 112, 255);
                flow.raycastTarget = false;

                // Subtle lane divider foam highlight
                var edge = Rect("Orilla carril " + lane, flowRect, Vector2.zero, Vector2.zero);
                edge.anchorMin = new Vector2(0.49f, 0f);
                edge.anchorMax = new Vector2(0.51f, 1f);
                edge.offsetMin = edge.offsetMax = Vector2.zero;
                AddArt(edge, null, new Color(0.72f, 0.96f, 0.94f, 0.08f));
            }
            for (int i = 0; i < _currentRipples.Length; i++)
            {
                var ripple = Rect("Espuma " + i, _currentRiver,
                    new Vector2(CurrentLaneX(i % 3) + ((i % 2) == 0 ? 86f : -84f), 0f),
                    new Vector2(98f - (i % 4) * 11f, 8f));
                var foam = ripple.gameObject.AddComponent<Image>();
                foam.color = new Color(0.70f, .95f, .90f, .34f);
                foam.raycastTarget = false;
                _currentRipples[i] = ripple;
            }

            var crate = LoadJumpArt("RiverCrate");
            for (int lane = 0; lane < CurrentLanes; lane++)
            {
                var barrier = Rect("Caja flotante " + (lane + 1), _currentRiver, Vector2.zero, new Vector2(148f, 148f));
                AddArt(barrier, crate, Color.white).preserveAspect = true;
                _currentRocks[lane] = barrier;
            }
            _currentFruit = AddArt(Rect("Fruta del río", _currentRiver, Vector2.zero, Vector2.one * 106f), LoadJumpArt("Cherries"), Color.white);
            _currentBoat = Rect("Balsa del río", _currentRiver, new Vector2(0f, -440f), new Vector2(194f, 144f));
            AddArt(Rect("Balsa de madera", _currentBoat, new Vector2(0f, -38f), new Vector2(228f, 118f)),
                LoadJumpArt("ReedRaft"), Color.white);
            _currentPilot = AddArt(Rect("Tripulante", _currentBoat, new Vector2(0f, 20f), Vector2.one * 126f),
                LoadJumpArt("Idle"), Color.white);

            // Bottom Thumb-Zone Controls
            _currentGuide = Label("Cómo cruzar", bottomDock, "", new Vector2(0f, 82f), new Vector2(980f, 54f), 30, Cream, true);
            _currentGuide.resizeTextMinSize = 18;
            _currentGuide.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_currentGuide, PlumInk, 2);

            for (int lane = 0; lane < CurrentLanes; lane++)
            {
                int target = lane;
                string caption = new[] { "Izquierda", "Centro", "Derecha" }[lane];
                _currentLanes[lane] = ArcadeKey("Balsa a " + caption.ToLowerInvariant(), bottomDock,
                    lane == 0 ? "◀ Izquierda" : lane == 1 ? "● Centro" : "Derecha ▶",
                    new Vector2(CurrentLaneX(lane), -16f), new Vector2(316f, 122f), ArcadeGreen,
                    () => SteeringRiverCrossing(target), out var laneLbl);
                laneLbl.resizeTextMaxSize = 33;
            }

            _currentPausePanel = CreateMinigamePauseOverlay(
                _currentPanel,
                "Cruce de corrientes",
                "Continuar cruce",
                "Reiniciar cruce pausa",
                "Salir cruce",
                () => _currentPaused = false,
                () => { _currentPaused = false; ResetRiverCrossing(); },
                CloseRiverCrossing);
        }

        private float RiverBoatY => _currentRiver != null ? -_currentRiver.rect.height * 0.5f + 168f : -440f;

        private void ToggleRiverCrossingPause()
        {
            if (_currentPanel == null || !_currentPanel.gameObject.activeSelf) return;
            _currentPaused = !_currentPaused;
            _currentSteering.Cancel();
            if (_currentPausePanel != null)
            {
                _currentPausePanel.SetAsLastSibling();
                _currentPausePanel.gameObject.SetActive(_currentPaused);
            }
        }

        private void OpenRiverCrossing()
        {
            _currentPaused = false;
            if (_currentPausePanel != null) _currentPausePanel.gameObject.SetActive(false);
            _currentPanel.SetAsLastSibling();
            _currentPanel.gameObject.SetActive(true);
            ResetRiverCrossing();
        }

        private void CloseRiverCrossing()
        {
            if (_currentPanel == null) return;
            _currentPlaying = false;
            _currentPaused = false;
            if (_currentPausePanel != null) _currentPausePanel.gameObject.SetActive(false);
            _currentPanel.gameObject.SetActive(false);
        }

        private int CurrentLevel => Mathf.Min(_currentWave / CurrentWavesPerLevel, CurrentSpeeds.Length - 1);

        private void ResetRiverCrossing()
        {
            _currentLane = 1;
            _currentWave = _currentCollected = 0;
            _currentHealth = 3;
            _currentElapsed = _currentHitFlash = 0;
            _currentPlaying = _currentFinished = _currentPaused = false;
            _currentSteering.Cancel();
            _currentResult?.Hide();
            _currentBoat.anchoredPosition = new Vector2(0f, RiverBoatY);
            SetCurrentLane(1);
            _currentGuide.text = "Desliza el dedo hacia la fruta para esquivar las cajas.";
            RefreshRiverStatus();
            DrawRiverCrossing(0);
        }

        private void SteeringRiverCrossing(int lane)
        {
            if (_currentFinished || _currentPaused) return;
            _currentPlaying = true;
            SetCurrentLane(lane);
        }

        private void SetCurrentLane(int lane)
        {
            _currentLane = Mathf.Clamp(lane, 0, CurrentLanes - 1);
            for (int i = 0; i < _currentLanes.Length; i++)
                _currentLanes[i].image.color = i == _currentLane ? ArcadeGreen : ArcadeInk;
        }

        private void TickRiverCrossing(float delta)
        {
            if (_currentPanel == null || !_currentPanel.gameObject.activeSelf || _currentPaused || _currentFinished) return;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) SteeringRiverCrossing(_currentLane - 1);
            if (Input.GetKeyDown(KeyCode.RightArrow)) SteeringRiverCrossing(_currentLane + 1);
            _currentHitFlash = Mathf.Max(0, _currentHitFlash - delta);
            if (_currentPlaying)
            {
                _currentElapsed += delta;
                float duration = CurrentSpeeds[CurrentLevel];
                if (_currentElapsed >= duration)
                {
                    if (_currentLane == CurrentSafeLanes[_currentWave])
                    {
                        _currentCollected++;
                        _audioManager?.PlaySfx("sfx_fruit_link", 0.84f, 0.08f);
                        PlayCue(0);
                    }
                    else
                    {
                        _currentHealth--;
                        _currentHitFlash = .4f;
                        PlayCue(1);
                    }
                    _currentElapsed -= duration;
                    _currentWave++;
                    if (_currentHealth <= 0 || _currentWave >= CurrentSafeLanes.Length)
                        FinishRiverCrossing(_currentHealth > 0);
                    RefreshRiverStatus();
                }
            }
            Vector2 at = _currentBoat.anchoredPosition;
            _currentBoat.anchoredPosition = new Vector2(Mathf.MoveTowards(at.x, CurrentLaneX(_currentLane), delta * 3200), RiverBoatY);
            DrawRiverCrossing(Time.unscaledTime);
        }

        private void DrawRiverCrossing(float now)
        {
            float halfH = _currentRiver != null ? _currentRiver.rect.height * 0.5f : 650f;
            float spanH = halfH * 2f;
            for (int i = 0; i < _currentRipples.Length; i++)
            {
                var foam = _currentRipples[i];
                foam.anchoredPosition = new Vector2(foam.anchoredPosition.x, halfH - Mathf.Repeat(now * 192f + i * 142f, spanH));
            }
            int clear = CurrentSafeLanes[Mathf.Min(_currentWave, CurrentSafeLanes.Length - 1)];
            float progress = Mathf.Clamp01(_currentElapsed / CurrentSpeeds[CurrentLevel]);
            float y = Mathf.Lerp(halfH - 96f, RiverBoatY - 12f, progress);
            for (int i = 0; i < CurrentLanes; i++)
            {
                bool blocked = !_currentFinished && i != clear;
                _currentRocks[i].gameObject.SetActive(blocked);
                _currentRocks[i].anchoredPosition = new Vector2(CurrentLaneX(i), y);
            }
            _currentFruit.gameObject.SetActive(!_currentFinished);
            _currentFruit.rectTransform.anchoredPosition = new Vector2(CurrentLaneX(clear), y);
            DrawJumpFrames(_currentFruit, _currentFruit.texture as Texture2D, now);
            DrawJumpFrames(_currentPilot, _currentPilot.texture as Texture2D, now);
            _currentPilot.color = _currentHitFlash > 0 ? new Color(1f, .57f, .57f) : Color.white;
        }

        private void RefreshRiverStatus() =>
            _currentStatus.text = $"Tramo {CurrentLevel + 1}/3   ·   {_currentCollected} frutas   ·   {_currentHealth}/3 vidas";

        private void FinishRiverCrossing(bool won)
        {
            if (_currentFinished) return;
            _currentPlaying = false;
            _currentFinished = true;
            _currentSteering.Cancel();
            string reward = "Sin premio en este intento";
            if (won)
            {
                RecordMissionMinigameWin(6);
                reward = "Premio de hoy ya recogido";
                if (_profile.arcadeCurrentRewardDay < UtcDay())
                {
                    int fruit = Mathf.Min(_currentCollected, 6);
                    _profile.arcadeCurrentRewardDay = UtcDay();
                    _profile.journey.food += fruit;
                    LocalContentRules.Record(_profile.localContent, $"Cruce de corrientes · +{fruit} frutas");
                    reward = $"+{fruit} frutas para tu equipo";
                }
                SaveProfile();
                _audioManager?.PlaySfx("sfx_victory", 0.88f, 0f);
            }
            PlayCue(won ? 2 : 1);
            _currentResult ??= CreateArcadeRoundResult(_currentPanel, "Cruce", "Repetir cruce", ResetRiverCrossing, CloseRiverCrossing);
            _currentResult.Show(won, won ? "¡Río cruzado!" : "La balsa se quedó sin vidas",
                $"Tramo {CurrentLevel + 1}/3 · {_currentCollected} frutas · {_currentHealth}/3 vidas", reward);
        }
    }
}
