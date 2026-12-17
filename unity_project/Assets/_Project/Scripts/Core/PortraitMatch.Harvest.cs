using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int HarvestDrops = 12;
        private const int HarvestGoal = 8;
        private const int HarvestLeadSeconds = 2;
        private static readonly string[] HarvestNames = { "Lluvia de manzanas", "Senda del kiwi", "Piñas del manantial" };
        private static readonly string[] HarvestFruitNames = { "Apple", "Kiwi", "Pineapple" };
        private static readonly string[] HarvestLaneNames = { "Izquierda", "Centro", "Derecha" };
        private static readonly int[] HarvestPrizes = { 12, 14, 16 };
        private static readonly float[] HarvestBeatSeconds = { 1.50f, 1.35f, 1.20f };

        private RectTransform _harvestPanel, _harvestBoard, _harvestPausePanel;
        private RectTransform _harvestGoalFill, _harvestCatchBurst, _harvestPopRect;
        private Text _harvestEventTitle, _harvestEventInfo, _harvestTitle, _harvestTimer, _harvestScore, _harvestResult, _harvestActionText;
        private Text _harvestStreakLabel, _harvestPopText;
        private RawImage _harvestFruit, _harvestFruitHalo, _harvestFruitShadow, _harvestCapi, _harvestCapiShadow, _harvestActionIcon, _harvestEventFruit;
        private RawImage _harvestBurstImg;
        private readonly RawImage[] _harvestCanopyFruits = new RawImage[6];
        private Button _harvestAction;
        private readonly Button[] _harvestButtons = new Button[3];
        private readonly Image[] _harvestLanes = new Image[3];
        private int _harvestDay, _harvestVariant, _harvestLane, _harvestDrop, _harvestCaught, _harvestTarget, _harvestStreak, _harvestPoints;
        private float _harvestTime, _harvestCatchAnim, _harvestPopAnim, _harvestDropSpawnAge;
        private Vector2 _harvestPopOrigin;
        private bool _harvestRunning, _harvestPaused, _harvestGoldenDrop;

        private static string HarvestArt(string name) => "CapyHarvest/PixelFrog/" + name;
        // 336px spacing fills the 1044px orchard cleanly while RoundToInt(x / 282) still yields -1, 0, +1!
        private static float HarvestLaneX(int lane) => (lane - 1) * 336f;

        private void CreateHarvestEvent(Transform events)
        {
            var card = HubCard("Evento de cosecha", events, new Vector2(0, 384), new Vector2(944, 292), HubSlate, HubAmber);
            Postcard(card,"Horizon",1,6,4,Vector2.zero,new Vector2(923,269),FlightWeather.Sky.Meadow);
            ShadeBanner(card,new Vector2(923,269));
            _harvestEventFruit = AddArt(Rect("Fruta del evento", card, new Vector2(-392, 66), Vector2.one * 95),
                Resources.Load<Texture2D>(HarvestArt("Apple")), Color.white);
            _harvestEventFruit.uvRect = new Rect(0, 0, 1f / 17, 1);
            PostcardActor(_harvestEventFruit, null, 13).columns = 17;
            _harvestEventTitle = Label("Cosecha de hoy", card, "", new Vector2(-127, 74), new Vector2(416, 75), 49, GoldStar, true);
            _harvestEventTitle.alignment = TextAnchor.MiddleLeft;
            _harvestEventInfo = Label("Premio de cosecha", card, "", new Vector2(-175, 1), new Vector2(515, 65), 29, Cream);
            _harvestEventInfo.alignment = TextAnchor.MiddleLeft;
            MakeButton("Jugar cosecha", card, new Vector2(-217, -78), new Vector2(427, 84), Saffron, OpenHarvest, out var play);
            play.text = "Recoger frutas";
        }

        private void CreateHarvestGame()
        {
            _harvestPanel = CreateMinigameChrome(
                "Cosecha de temporada",
                "Cosecha de temporada",
                GoldStar,
                "Cerrar cosecha",
                "Pausar cosecha",
                CloseHarvest,
                ToggleHarvestPause,
                out var topHud,
                out var bottomDock,
                out _harvestTitle,
                topHeight: 204f,
                bottomHeight: 306f);

            // Top HUD status chips + visual goal progress rail
            CreateHudPill(topHud, "Frutas recogidas", new Vector2(-264f, -38f), new Vector2(468f, 68f),
                "UI/IconHeart", Mint, out _harvestScore);
            _harvestScore.color = Mint;
            CreateHudPill(topHud, "Estado de cosecha", new Vector2(264f, -38f), new Vector2(468f, 68f),
                "UI/IconStar", GoldStar, out _harvestTimer);
            _harvestTimer.color = GoldStar;

            var goalTrack = Rect("Barra meta cosecha", topHud, new Vector2(-60f, -84f), new Vector2(820f, 12f));
            Surface(goalTrack, new Color32(12, 16, 36, 225));
            _harvestGoalFill = Rect("Progreso meta cosecha", goalTrack, Vector2.zero, Vector2.zero);
            _harvestGoalFill.anchorMin = Vector2.zero;
            _harvestGoalFill.anchorMax = Vector2.up;
            _harvestGoalFill.pivot = new Vector2(0f, 0.5f);
            AddArt(_harvestGoalFill, null, NovvinAqua);

            _harvestStreakLabel = Label("Racha cosecha", topHud, "", new Vector2(424f, -84f), new Vector2(150f, 30f), 22, GoldStar, true);
            _harvestStreakLabel.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_harvestStreakLabel, PlumInk, 2);

            // Full-screen stretching orchard playfield (fills the ENTIRE center between HUD and bottom dock!)
            _harvestBoard = CreateFramedPlayfield(_harvestPanel, "Tablero de cosecha", 1044f, 1344f,
                new Color32(166, 204, 178, 255), StoryImage("Refuge"));
            StretchPortraitBand(_harvestBoard, topReserved: 234f, bottomReserved: 334f, minHeight: 960f, maxHeight: 1680f);

            // Subtle sunlit canopy header + wooden orchard floor strip inside playfield
            var canopy = Rect("Copa del huerto", _harvestBoard, Vector2.zero, Vector2.zero);
            canopy.anchorMin = new Vector2(0f, 0.85f);
            canopy.anchorMax = new Vector2(1f, 1f);
            canopy.offsetMin = canopy.offsetMax = Vector2.zero;
            AddArt(canopy, null, new Color(0.06f, 0.20f, 0.14f, 0.42f));

            var ground = Rect("Suelo del huerto", _harvestBoard, Vector2.zero, Vector2.zero);
            ground.anchorMin = new Vector2(0f, 0f);
            ground.anchorMax = new Vector2(1f, 0.18f);
            ground.offsetMin = ground.offsetMax = Vector2.zero;
            AddArt(ground, null, new Color(0.11f, 0.24f, 0.14f, 0.52f));

            // 6 ambient ripening fruits nestled in the orchard canopy for rich visual life
            for (int i = 0; i < _harvestCanopyFruits.Length; i++)
            {
                float fx = -415f + i * 166f;
                float fy = (i % 2 == 0) ? -44f : -78f;
                var cf = Rect("Fruta de copa " + i, canopy, new Vector2(fx, fy), Vector2.one * 74f);
                cf.anchorMin = cf.anchorMax = new Vector2(0.5f, 1f);
                cf.anchoredPosition = new Vector2(fx, fy);
                _harvestCanopyFruits[i] = AddArt(cf, Resources.Load<Texture2D>(HarvestArt("Apple")),
                    new Color(1f, 1f, 1f, 0.72f));
                _harvestCanopyFruits[i].uvRect = new Rect((i * 2 % 17) / 17f, 0f, 1f / 17f, 1f);
            }

            // 3 wide full-height interactive sunlit orchard lanes (tappable directly + via thumb buttons!)
            for (int lane = 0; lane < _harvestButtons.Length; lane++)
            {
                int capturedLane = lane;
                float x = HarvestLaneX(lane);
                var laneRect = Rect("Carril de cosecha " + lane, _harvestBoard, new Vector2(x, 0f), new Vector2(316f, 0f));
                laneRect.anchorMin = new Vector2(0.5f, 0.03f);
                laneRect.anchorMax = new Vector2(0.5f, 0.97f);
                laneRect.offsetMin = new Vector2(x - 158f, 0f);
                laneRect.offsetMax = new Vector2(x + 158f, 0f);
                _harvestLanes[lane] = Surface(laneRect, new Color32(10, 42, 40, 118));
                _harvestLanes[lane].raycastTarget = true;
                var laneTap = laneRect.gameObject.AddComponent<Button>();
                laneTap.targetGraphic = _harvestLanes[lane];
                laneTap.transition = Selectable.Transition.None;
                laneTap.onClick.AddListener(() => { if (_harvestRunning && !_harvestPaused) { PlayCue(0); MoveHarvestCapi(capturedLane); } });

                MakeButtonForHarvest(lane, bottomDock, x, () => MoveHarvestCapi(capturedLane));
            }

            // Falling fruit ground shadow + golden halo + main crisp PixelFrog fruit sprite
            _harvestFruitShadow = GroundShadow(_harvestBoard, 118f);
            _harvestFruitShadow.color = new Color(0.08f, 0.06f, 0.14f, 0.42f);
            _harvestFruitShadow.gameObject.SetActive(false);

            _harvestFruitHalo = AddArt(Rect("Aura fruta cosecha", _harvestBoard, Vector2.zero, Vector2.one * 188f),
                _pulseTexture ?? CreateRingTexture(), new Color(1f, 0.88f, 0.36f, 0.72f));
            _harvestFruitHalo.gameObject.SetActive(false);

            _harvestFruit = AddArt(Rect("Fruta en caída", _harvestBoard, Vector2.zero, Vector2.one * 156f), null, Color.white);

            // Collector Capi with soft ground shadow
            _harvestCapiShadow = GroundShadow(_harvestBoard, 198f);
            _harvestCapiShadow.color = new Color(0.09f, 0.06f, 0.16f, 0.56f);
            _harvestCapi = AddArt(Rect("Recolector Capi", _harvestBoard, new Vector2(0f, -440f), Vector2.one * 212f),
                HeroPortrait("mascot"), Color.white);

            // Juicy catch ring burst + floating "+1 FRUTA!" feedback
            _harvestCatchBurst = Rect("Destello captura cosecha", _harvestBoard, Vector2.zero, Vector2.one * 80f);
            _harvestBurstImg = AddArt(_harvestCatchBurst, _pulseTexture ?? CreateRingTexture(), GoldStar);
            _harvestCatchBurst.gameObject.SetActive(false);

            _harvestPopRect = Rect("Pop captura cosecha", _harvestBoard, Vector2.zero, new Vector2(320f, 64f));
            _harvestPopText = Label("Texto pop cosecha", _harvestPopRect, "+1 FRUTA!", Vector2.zero, new Vector2(320f, 64f), 42, GoldStar, true);
            _harvestPopText.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_harvestPopText, PlumInk, 3);
            _harvestPopRect.gameObject.SetActive(false);

            // Bottom Thumb Dock: clear instructions/result + 3 big lane controls + Start/Replay CTA + CC credit
            _harvestResult = Label("Instrucciones y resultado de cosecha", bottomDock, "",
                new Vector2(0f, 108f), new Vector2(980f, 68f), 27, Cream);
            _harvestResult.resizeTextMinSize = 18;
            _harvestResult.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_harvestResult, PlumInk, 2);

            _harvestAction = MakeButton("Iniciar ronda de cosecha", bottomDock, new Vector2(0f, -94f), new Vector2(720f, 78f), Moss,
                StartHarvestRun, out _harvestActionText);
            _harvestActionText.resizeTextMaxSize = 34;
            _harvestActionIcon = AddArt(Rect("Icono de la acción de cosecha", _harvestAction.transform, new Vector2(-248f, 0f), new Vector2(44f, 46f)),
                Resources.Load<Texture2D>(HarvestArt("Play")), Color.white);

            Label("Créditos de cosecha", bottomDock, "Pixel Adventure 1 · Pixel Frog · CC BY 4.0",
                new Vector2(0f, -142f), new Vector2(920f, 24f), 19, HubAccent);

            // Pause modal overlay
            _harvestPausePanel = CreateMinigamePauseOverlay(
                _harvestPanel,
                "Cosecha",
                "Continuar cosecha",
                "Reiniciar cosecha",
                "Salir cosecha",
                () => _harvestPaused = false,
                () => { _harvestPaused = false; OpenHarvest(); StartHarvestRun(); },
                CloseHarvest);
        }

        private void MakeButtonForHarvest(int lane, RectTransform bottomDock, float x, UnityEngine.Events.UnityAction move)
        {
            _harvestButtons[lane] = MakeButton("Mover a " + HarvestLaneNames[lane], bottomDock, new Vector2(x, 12f),
                new Vector2(316f, 104f), DeepTeal, move, out var text);
            text.text = lane == 0 ? "◀ Izquierda" : lane == 1 ? "● Centro" : "Derecha ▶";
            text.resizeTextMaxSize = 33;
            text.resizeTextMinSize = 20;
        }

        private void ToggleHarvestPause()
        {
            if (_harvestPanel == null || !_harvestPanel.gameObject.activeSelf) return;
            _harvestPaused = !_harvestPaused;
            if (_harvestPausePanel != null)
            {
                _harvestPausePanel.SetAsLastSibling();
                _harvestPausePanel.gameObject.SetActive(_harvestPaused);
            }
        }

        private void RefreshHarvestEvent()
        {
            int day = UtcDay();
            int variant = day % HarvestNames.Length;
            _harvestEventFruit.texture = Resources.Load<Texture2D>(HarvestArt(HarvestFruitNames[variant]));
            _harvestEventTitle.text = HarvestNames[variant];
            _harvestEventInfo.text = _profile.harvestRewardDay >= day
                ? "Premio recogido · Sigue practicando"
                : $"Cosecha de hoy · {HarvestPrizes[variant]} frutas para tus mascotas";
        }

        private void OpenHarvest()
        {
            _journeyPet.gameObject.SetActive(false);
            _harvestPanel.SetAsLastSibling();
            _harvestPanel.gameObject.SetActive(true);
            _harvestRunning = false;
            _harvestPaused = false;
            if (_harvestPausePanel != null) _harvestPausePanel.gameObject.SetActive(false);
            _harvestDay = UtcDay();
            _harvestVariant = _harvestDay % HarvestNames.Length;
            _harvestTitle.text = HarvestNames[_harvestVariant];
            _harvestActionText.text = "Empezar cosecha";
            _harvestActionIcon.texture = Resources.Load<Texture2D>(HarvestArt("Play"));
            Texture2D fruitTex = Resources.Load<Texture2D>(HarvestArt(HarvestFruitNames[_harvestVariant]));
            foreach (var cf in _harvestCanopyFruits)
                if (cf != null) cf.texture = fruitTex;
            _harvestFruit.gameObject.SetActive(false);
            if (_harvestFruitHalo != null) _harvestFruitHalo.gameObject.SetActive(false);
            if (_harvestFruitShadow != null) _harvestFruitShadow.gameObject.SetActive(false);
            if (_harvestCatchBurst != null) _harvestCatchBurst.gameObject.SetActive(false);
            if (_harvestPopRect != null) _harvestPopRect.gameObject.SetActive(false);
            _harvestCaught = _harvestDrop = _harvestStreak = _harvestPoints = 0;
            _harvestGoldenDrop = false;
            _harvestCatchAnim = _harvestPopAnim = 0f;
            RefreshHarvestScore();
            _harvestTimer.text = "Cambia cada día";
            _harvestResult.text = $"Mueve a Capi al carril de la fruta antes de que caiga. Atrapa {HarvestGoal} de {HarvestDrops} para ganar {HarvestPrizes[_harvestVariant]} frutas.";
            _harvestAction.interactable = true;
            foreach (var button in _harvestButtons) button.interactable = false;
            MoveHarvestCapi(1);
            PositionHarvestCapiImmediate();
        }

        private void CloseHarvest()
        {
            _harvestRunning = false;
            _harvestPaused = false;
            if (_harvestPausePanel != null) _harvestPausePanel.gameObject.SetActive(false);
            _harvestPanel.gameObject.SetActive(false);
            RefreshHarvestEvent();
            if (_hubPage == HubPage.Profile) RefreshJourneyProfile();
        }

        private float HarvestCapiY => _harvestBoard != null ? -_harvestBoard.rect.height * 0.5f + 168f : -440f;
        private float HarvestDropTopY => _harvestBoard != null ? _harvestBoard.rect.height * 0.5f - 178f : 440f;
        private float HarvestDropBottomY => HarvestCapiY + 12f;

        private void PositionHarvestCapiImmediate()
        {
            if (_harvestCapi == null) return;
            var pos = new Vector2(HarvestLaneX(_harvestLane), HarvestCapiY);
            _harvestCapi.rectTransform.anchoredPosition = pos;
            if (_harvestCapiShadow != null) _harvestCapiShadow.rectTransform.anchoredPosition = pos + new Vector2(0f, -72f);
        }

        private void StartHarvestRun()
        {
            if (_harvestRunning || !_harvestPanel.gameObject.activeInHierarchy) return;
            _harvestDay = UtcDay();
            _harvestVariant = _harvestDay % HarvestNames.Length;
            _harvestTitle.text = HarvestNames[_harvestVariant];
            _harvestAction.interactable = false;
            _harvestActionText.text = "En juego";
            _harvestResult.text = "Toca los botones o un carril del huerto para atrapar la fruta.";
            foreach (var button in _harvestButtons) button.interactable = true;
            _harvestRunning = true;
            _harvestPaused = false;
            _harvestCaught = _harvestDrop = _harvestStreak = _harvestPoints = 0;
            _harvestGoldenDrop = false;
            _harvestTime = -HarvestLeadSeconds;
            _harvestDropSpawnAge = 0f;
            Texture2D fruitTex = Resources.Load<Texture2D>(HarvestArt(HarvestFruitNames[_harvestVariant]));
            _harvestFruit.texture = fruitTex;
            foreach (var cf in _harvestCanopyFruits)
                if (cf != null) cf.texture = fruitTex;
            _harvestFruit.gameObject.SetActive(false);
            if (_harvestFruitHalo != null) _harvestFruitHalo.gameObject.SetActive(false);
            if (_harvestFruitShadow != null) _harvestFruitShadow.gameObject.SetActive(false);
            MoveHarvestCapi(1);
            PositionHarvestCapiImmediate();
            QueueHarvestDrop();
            RefreshHarvestScore();
        }

        private void QueueHarvestDrop()
        {
            uint unsigned = unchecked((uint)_harvestDay * 0x9E3779B9u + (uint)(_harvestDrop + 1) * 0x85EBCA6Bu);
            unsigned ^= unsigned >> 16;
            unsigned = unchecked(unsigned * 0x7FEB352Du);
            _harvestTarget = (int)((unsigned ^ (unsigned >> 15)) % 3);
            _harvestGoldenDrop = (_harvestDrop > 0 && _harvestDrop % 4 == 3);
            _harvestDropSpawnAge = 0f;
            if (_harvestFruit != null)
                _harvestFruit.color = _harvestGoldenDrop ? new Color32(255, 224, 96, 255) : Color.white;
            for (int lane = 0; lane < _harvestLanes.Length; lane++)
                _harvestLanes[lane].color = lane == _harvestTarget
                    ? (_harvestGoldenDrop ? new Color32(182, 148, 42, 185) : new Color32(64, 152, 92, 168))
                    : new Color32(10, 42, 40, 118);
        }

        private void MoveHarvestCapi(int lane)
        {
            _harvestLane = Mathf.Clamp(lane, 0, 2);
            for (int i = 0; i < _harvestButtons.Length; i++)
                ApplyButtonSkin(_harvestButtons[i], i == _harvestLane ? "BtnJade" : "BtnMagic", Color.white, darkText: false);
        }

        private void RefreshHarvestScore()
        {
            int best = _profile?.commercial?.harvestBestScore ?? 0;
            string bestTag = best > 0 ? $" · Réc. {best}" : "";
            _harvestScore.text = $"{_harvestCaught}/{HarvestGoal} · {_harvestPoints} pts{bestTag}";
            if (_harvestGoalFill != null)
            {
                float ratio = Mathf.Clamp01(_harvestCaught / (float)HarvestGoal);
                _harvestGoalFill.sizeDelta = new Vector2(820f * ratio, 0f);
            }
            if (_harvestStreakLabel != null)
                _harvestStreakLabel.text = _harvestStreak >= 2 ? $"Combo ×{Mathf.Min(3, 1 + _harvestStreak / 3)} (Racha {_harvestStreak})" : "";
        }

        private void TriggerHarvestCatchFeedback(bool caught, Vector2 at)
        {
            if (caught)
            {
                _harvestCatchAnim = 0.36f;
                _harvestPopAnim = 0.68f;
                _harvestPopOrigin = at + Vector2.up * 88f;
                if (_harvestCatchBurst != null)
                {
                    _harvestCatchBurst.anchoredPosition = at;
                    _harvestCatchBurst.sizeDelta = Vector2.one * 72f;
                    _harvestCatchBurst.gameObject.SetActive(true);
                }
                if (_harvestPopRect != null)
                {
                    _harvestPopText.text = _harvestGoldenDrop ? "¡YUZU DORADO! +30"
                        : _harvestStreak >= 3 ? $"¡RACHA ×{_harvestStreak}!" : "+10 PTS!";
                    _harvestPopText.color = _harvestGoldenDrop || _harvestStreak >= 3 ? GoldStar : Mint;
                    _harvestPopRect.anchoredPosition = _harvestPopOrigin;
                    _harvestPopRect.gameObject.SetActive(true);
                }
            }
            else
            {
                _harvestPopAnim = 0.50f;
                _harvestPopOrigin = at + Vector2.up * 60f;
                if (_harvestPopRect != null)
                {
                    _harvestPopText.text = "¡Casi!";
                    _harvestPopText.color = Peach;
                    _harvestPopRect.anchoredPosition = _harvestPopOrigin;
                    _harvestPopRect.gameObject.SetActive(true);
                }
            }
        }

        internal void AdvanceHarvest(float delta)
        {
            if (!_harvestRunning || _harvestPaused || !_harvestPanel.gameObject.activeInHierarchy) return;
            _harvestTime += delta;
            if (_harvestTime < 0)
            {
                _harvestTimer.text = $"Empieza en {Mathf.CeilToInt(-_harvestTime)}";
                return;
            }

            // Progressive speed escalation per tier (gets snappier every 4 drops!)
            float tierMult = _harvestDrop >= 8 ? 0.88f : _harvestDrop >= 4 ? 0.94f : 1.0f;
            float duration = HarvestBeatSeconds[_harvestVariant] * tierMult;
            while (_harvestTime >= duration && _harvestRunning)
            {
                _harvestTime -= duration;
                Vector2 impactAt = new Vector2(HarvestLaneX(_harvestTarget), HarvestDropBottomY);
                if (_harvestLane == _harvestTarget)
                {
                    _harvestCaught++;
                    _harvestStreak++;
                    int mult = Mathf.Min(3, 1 + _harvestStreak / 3);
                    _harvestPoints += (_harvestGoldenDrop ? 30 : 10) * mult;
                    _audioManager?.PlaySfx(_harvestGoldenDrop ? "sfx_achievement_unlock" : "sfx_fruit_link", 0.90f, 0.08f);
                    TriggerHarvestCatchFeedback(true, impactAt);
                }
                else
                {
                    _harvestStreak = 0;
                    PlayCue(1);
                    TriggerHarvestCatchFeedback(false, impactAt);
                }
                _harvestDrop++;
                RefreshHarvestScore();
                if (_harvestDrop == HarvestDrops) FinishHarvestRun();
                else QueueHarvestDrop();
            }
            if (!_harvestRunning) return;
            _harvestDropSpawnAge += delta;
            _harvestTimer.text = $"Turno {_harvestDrop + 1} de {HarvestDrops}";
            float progress = Mathf.Clamp01(_harvestTime / duration);
            float height = Mathf.Lerp(HarvestDropTopY, HarvestDropBottomY, progress);
            float x = HarvestLaneX(_harvestTarget);
            Vector2 fruitPos = new Vector2(x, height);

            // Spawn pop-in spring scale (0.25 -> 1.18 -> 1.0)
            float spawnT = Mathf.Clamp01(_harvestDropSpawnAge / 0.24f);
            float popScale = spawnT < 0.65f
                ? Mathf.Lerp(0.28f, 1.18f, spawnT / 0.65f)
                : Mathf.Lerp(1.18f, 1.0f, (spawnT - 0.65f) / 0.35f);

            _harvestFruit.gameObject.SetActive(true);
            _harvestFruit.rectTransform.anchoredPosition = fruitPos;
            _harvestFruit.rectTransform.localScale = Vector3.one * popScale;
            int frame = (int)(_harvestTime * 20) % 17;
            _harvestFruit.uvRect = new Rect(frame / 17f, 0, 1f / 17, 1);

            if (_harvestFruitHalo != null)
            {
                _harvestFruitHalo.gameObject.SetActive(true);
                _harvestFruitHalo.rectTransform.anchoredPosition = fruitPos;
                float haloScale = popScale * (0.94f + 0.09f * Mathf.Sin(_harvestTime * 10f));
                _harvestFruitHalo.rectTransform.localScale = Vector3.one * haloScale;
            }
            if (_harvestFruitShadow != null)
            {
                _harvestFruitShadow.gameObject.SetActive(true);
                _harvestFruitShadow.rectTransform.anchoredPosition = new Vector2(x, HarvestCapiY - 72f);
                float shScale = Mathf.Lerp(0.45f, 1.15f, progress);
                _harvestFruitShadow.rectTransform.localScale = Vector3.one * shScale;
            }
        }

        private void AnimateHarvest(float delta)
        {
            if (_harvestPanel == null || !_harvestPanel.gameObject.activeSelf) return;
            if (_harvestRunning && !_harvestPaused && !_paused)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) MoveHarvestCapi(_harvestLane - 1);
                if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) MoveHarvestCapi(_harvestLane + 1);
                AdvanceHarvest(delta);
            }

            float now = Time.unscaledTime;
            // Gentle breeze sway on decorative canopy fruits
            for (int i = 0; i < _harvestCanopyFruits.Length; i++)
            {
                var cf = _harvestCanopyFruits[i];
                if (cf == null) continue;
                int f = (int)((now * 10f + i * 3f)) % 17;
                cf.uvRect = new Rect(f / 17f, 0f, 1f / 17f, 1f);
                cf.rectTransform.localScale = Vector3.one * (0.94f + 0.06f * Mathf.Sin(now * 2.4f + i));
            }

            // Capi smooth lane dash + squash-and-stretch catch cheer
            var capi = _harvestCapi.rectTransform;
            var target = new Vector2(HarvestLaneX(_harvestLane), HarvestCapiY);
            bool moving = Vector2.Distance(capi.anchoredPosition, target) > 2f;
            if (!_harvestPaused)
                capi.anchoredPosition = Vector2.MoveTowards(capi.anchoredPosition, target, delta * 2800f);
            if (_harvestCapiShadow != null)
                _harvestCapiShadow.rectTransform.anchoredPosition = capi.anchoredPosition + new Vector2(0f, -72f);

            if (_harvestCatchAnim > 0f)
            {
                _harvestCatchAnim = Mathf.Max(0f, _harvestCatchAnim - delta);
                float ct = 1f - _harvestCatchAnim / 0.36f;
                float bounce = Mathf.Sin(ct * Mathf.PI);
                capi.localScale = new Vector3(1f - bounce * 0.08f, 1f + bounce * 0.16f, 1f);
                if (_harvestCatchBurst != null)
                {
                    _harvestCatchBurst.sizeDelta = Vector2.one * Mathf.Lerp(72f, 260f, ct);
                    Color bc = GoldStar;
                    bc.a = 1f - ct;
                    _harvestBurstImg.color = bc;
                    if (_harvestCatchAnim <= 0f) _harvestCatchBurst.gameObject.SetActive(false);
                }
            }
            else
            {
                capi.localScale = Vector3.one;
            }

            if (_harvestPopAnim > 0f && _harvestPopRect != null)
            {
                _harvestPopAnim = Mathf.Max(0f, _harvestPopAnim - delta);
                float pt = 1f - _harvestPopAnim / 0.68f;
                _harvestPopRect.anchoredPosition = _harvestPopOrigin + Vector2.up * (pt * 92f);
                Color tc = _harvestPopText.color;
                tc.a = pt > 0.6f ? 1f - (pt - 0.6f) / 0.4f : 1f;
                _harvestPopText.color = tc;
                if (_harvestPopAnim <= 0f) _harvestPopRect.gameObject.SetActive(false);
            }

            var strip = _stripLib.Get(moving ? "mascot_walk" : "mascot_play");
            if (strip != null) Animation.FrameStripLibrary.ApplyLoop(_harvestCapi, strip, now, 7);
        }

        private void FinishHarvestRun()
        {
            _harvestRunning = false;
            _harvestFruit.gameObject.SetActive(false);
            if (_harvestFruitHalo != null) _harvestFruitHalo.gameObject.SetActive(false);
            if (_harvestFruitShadow != null) _harvestFruitShadow.gameObject.SetActive(false);
            foreach (var button in _harvestButtons) button.interactable = false;
            _harvestAction.interactable = true;
            _harvestActionText.text = "Volver a jugar";
            _harvestActionIcon.texture = Resources.Load<Texture2D>(HarvestArt("Restart"));
            bool won = _harvestCaught >= HarvestGoal;
            bool newBest = _profile?.commercial != null && _harvestPoints > _profile.commercial.harvestBestScore;
            if (newBest) _profile.commercial.harvestBestScore = _harvestPoints;
            if (won) RecordMissionMinigameWin(0);
            bool newPrize = won && _harvestDay == UtcDay() && _profile.harvestRewardDay < _harvestDay;
            if (newPrize)
            {
                int prize = HarvestPrizes[_harvestVariant];
                _profile.harvestRewardDay = _harvestDay;
                _profile.journey.food += prize;
                LocalContentRules.Record(_profile.localContent, $"Cosecha de temporada · +{prize} frutas ({_harvestPoints} pts)");
                SaveProfile();
                _harvestResult.text = $"¡Victoria! {_harvestPoints} pts{(newBest ? " · ¡NUEVO RÉCORD!" : "")} · +{prize} frutas al inventario.";
                _audioManager?.PlaySfx("sfx_victory", 0.90f, 0f);
                PlayCue(3);
            }
            else
            {
                if (newBest || won) SaveProfile();
                _harvestResult.text = _harvestDay != UtcDay() ? "Cambió la cosecha del día. Empieza otra ronda."
                    : won ? $"¡Cosecha completada! {_harvestPoints} pts{(newBest ? " · ¡NUEVO RÉCORD!" : "")} · Premio diario ya recogido."
                    : $"Recogiste {_harvestCaught}/{HarvestDrops} ({_harvestPoints} pts). Necesitas {HarvestGoal} para ganar.";
                if (won) _audioManager?.PlaySfx("sfx_recipe_done", 0.88f, 0f);
            }
            RefreshHarvestScore();
            _harvestTimer.text = won ? "¡Cosecha completa!" : "Fin de la ronda";
            RefreshHarvestEvent();
        }
    }
}
