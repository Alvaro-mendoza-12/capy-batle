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
        private RectTransform _currentPanel, _currentBoat;
        private readonly RectTransform[] _currentRocks = new RectTransform[CurrentLanes];
        private readonly Button[] _currentLanes = new Button[CurrentLanes];
        private readonly RectTransform[] _currentRipples = new RectTransform[10];
        private RawImage _currentFruit, _currentPilot;
        private Text _currentStatus, _currentGuide;
        private Button _currentRetry;
        private int _currentLane, _currentWave, _currentHealth, _currentCollected;
        private float _currentElapsed, _currentHitFlash;
        private bool _currentPlaying, _currentFinished;

        private static float CurrentLaneX(int lane) => (lane - 1) * 340f;

        private void CreateRiverCrossing()
        {
            _currentPanel = ArcadePage("Cruce de corrientes");
            var header = Rect("Cabecera del río", _currentPanel, new Vector2(0, 823), new Vector2(1080, 182));
            PinPortraitEdge(header, upper: true);
            Label("Título del cruce", header, "Cruce de corrientes", Vector2.zero, new Vector2(820, 108), 59, Cream, true);
            AddClose("Cerrar cruce", header, 455, 1, CloseRiverCrossing);
            _currentStatus = Label("Estado del cruce", _currentPanel, "", new Vector2(0, 630), new Vector2(1010, 76), 40, CurrentFoam, true);

            var river = Rect("Cauce de tres carriles", _currentPanel, new Vector2(0, -36), new Vector2(1044, 1200));
            river.gameObject.AddComponent<RectMask2D>();
            var bank = river.gameObject.AddComponent<Image>();
            bank.color = new Color32(38, 81, 68, 255);
            bank.raycastTarget = false;
            for (int lane = 0; lane < CurrentLanes; lane++)
            {
                var flow = Rect("Corriente " + (lane + 1), river, new Vector2(CurrentLaneX(lane), 0), new Vector2(324, 1200))
                    .gameObject.AddComponent<Image>();
                flow.color = lane == 1 ? new Color32(31, 120, 120, 255) : new Color32(30, 101, 109, 255);
                flow.raycastTarget = false;
            }
            for (int i = 0; i < _currentRipples.Length; i++)
            {
                var ripple = Rect("Espuma " + i, river, new Vector2(CurrentLaneX(i % 3) + ((i % 2) == 0 ? 85 : -84), 0),
                    new Vector2(93 - i % 4 * 11, 7));
                var foam = ripple.gameObject.AddComponent<Image>();
                foam.color = new Color(0.66f, .93f, .87f, .3f);
                foam.raycastTarget = false;
                _currentRipples[i] = ripple;
            }

            var crate = LoadJumpArt("RiverCrate");
            for (int lane = 0; lane < CurrentLanes; lane++)
            {
                var barrier = Rect("Caja flotante " + (lane + 1), river, Vector2.zero, new Vector2(135, 135));
                AddArt(barrier, crate, Color.white).preserveAspect = true;
                _currentRocks[lane] = barrier;
            }
            _currentFruit = AddArt(Rect("Fruta del río", river, Vector2.zero, Vector2.one * 94), LoadJumpArt("Cherries"), Color.white);
            _currentBoat = Rect("Balsa del río", river, new Vector2(0, -403), new Vector2(181, 133));
            AddArt(Rect("Balsa de madera", _currentBoat, new Vector2(0, -35), new Vector2(214, 111)),
                LoadJumpArt("ReedRaft"), Color.white);
            _currentPilot = AddArt(Rect("Tripulante", _currentBoat, new Vector2(0, 19), Vector2.one * 118),
                LoadJumpArt("Idle"), Color.white);

            var bottom = Rect("Mandos del cruce", _currentPanel, new Vector2(0, -817), new Vector2(1080, 239));
            PinPortraitEdge(bottom, upper: false);
            _currentGuide = Label("Cómo cruzar", bottom, "", new Vector2(0, 75), new Vector2(1010, 117), 31, Cream);
            for (int lane = 0; lane < CurrentLanes; lane++)
            {
                int target = lane;
                string caption = new[] { "Izquierda", "Centro", "Derecha" }[lane];
                _currentLanes[lane] = ArcadeKey("Balsa a " + caption.ToLowerInvariant(), bottom, caption,
                    new Vector2(CurrentLaneX(lane), -49), new Vector2(314, 112), ArcadeGreen,
                    () => SteeringRiverCrossing(target), out _);
            }
            _currentRetry = ArcadeKey("Repetir cruce", _currentPanel, "Repetir", new Vector2(0, -80), new Vector2(482, 117),
                Saffron, ResetRiverCrossing, out _);
        }

        private void OpenRiverCrossing()
        {
            _currentPanel.SetAsLastSibling();
            _currentPanel.gameObject.SetActive(true);
            ResetRiverCrossing();
        }

        private void CloseRiverCrossing()
        {
            if (_currentPanel == null) return;
            _currentPlaying = false;
            _currentPanel.gameObject.SetActive(false);
        }

        private int CurrentLevel => Mathf.Min(_currentWave / CurrentWavesPerLevel, CurrentSpeeds.Length - 1);

        private void ResetRiverCrossing()
        {
            _currentLane = 1;
            _currentWave = _currentCollected = 0;
            _currentHealth = 3;
            _currentElapsed = _currentHitFlash = 0;
            _currentPlaying = _currentFinished = false;
            _currentRetry.gameObject.SetActive(false);
            _currentBoat.anchoredPosition = new Vector2(0, -403);
            SetCurrentLane(1);
            _currentGuide.text = "Elige un carril. Esquiva las cajas y recoge fruta en el paso libre.";
            RefreshRiverStatus();
            DrawRiverCrossing(0);
        }

        private void SteeringRiverCrossing(int lane)
        {
            if (_currentFinished) return;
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
            if (_currentPanel == null || !_currentPanel.gameObject.activeSelf) return;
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
            _currentBoat.anchoredPosition = new Vector2(Mathf.MoveTowards(at.x, CurrentLaneX(_currentLane), delta * 3200), at.y);
            DrawRiverCrossing(Time.unscaledTime);
        }

        private void DrawRiverCrossing(float now)
        {
            for (int i = 0; i < _currentRipples.Length; i++)
            {
                var foam = _currentRipples[i];
                foam.anchoredPosition = new Vector2(foam.anchoredPosition.x, 595 - Mathf.Repeat(now * 162f + i * 139f, 1190f));
            }
            int clear = CurrentSafeLanes[Mathf.Min(_currentWave, CurrentSafeLanes.Length - 1)];
            float progress = Mathf.Clamp01(_currentElapsed / CurrentSpeeds[CurrentLevel]);
            float y = Mathf.Lerp(420, -424, progress);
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
            _currentPlaying = false;
            _currentFinished = true;
            _currentRetry.gameObject.SetActive(true);
            if (!won)
            {
                _currentGuide.text = "La balsa se quedó sin vidas. Mira la fila superior para elegir el paso libre.";
                return;
            }
            if (_profile.arcadeCurrentRewardDay >= UtcDay())
            {
                _currentGuide.text = "¡Río cruzado! Ya recogiste el premio de hoy.";
                return;
            }
            int reward = Mathf.Min(_currentCollected, 6);
            _profile.arcadeCurrentRewardDay = UtcDay();
            _profile.journey.food += reward;
            LocalContentRules.Record(_profile.localContent, $"Cruce de corrientes · +{reward} frutas");
            SaveProfile();
            PlayCue(2);
            _currentGuide.text = $"¡Río cruzado! +{reward} frutas para tu equipo.";
        }
    }
}
