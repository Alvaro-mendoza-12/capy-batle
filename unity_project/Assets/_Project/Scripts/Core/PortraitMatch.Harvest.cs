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

        private RectTransform _harvestPanel;
        private Text _harvestEventTitle, _harvestEventInfo, _harvestTitle, _harvestTimer, _harvestScore, _harvestResult, _harvestActionText;
        private RawImage _harvestFruit, _harvestCapi, _harvestActionIcon, _harvestEventFruit;
        private Button _harvestAction;
        private readonly Button[] _harvestButtons = new Button[3];
        private readonly Image[] _harvestLanes = new Image[3];
        private int _harvestDay, _harvestVariant, _harvestLane, _harvestDrop, _harvestCaught, _harvestTarget;
        private float _harvestTime;
        private bool _harvestRunning;

        private static string HarvestArt(string name) => "CapyHarvest/PixelFrog/" + name;
        private static float HarvestLaneX(int lane) => (lane - 1) * 282;

        private void CreateHarvestEvent(Transform events)
        {
            var card = HubCard("Evento de cosecha", events, new Vector2(0, 447), new Vector2(925, 196), HubSlate, HubAmber);
            _harvestEventFruit = AddArt(Rect("Fruta del evento", card, new Vector2(-351, 0), Vector2.one * 152),
                Resources.Load<Texture2D>(HarvestArt("Apple")), Color.white);
            _harvestEventFruit.uvRect = new Rect(0, 0, 1f / 17, 1);
            _harvestEventTitle = Label("Cosecha de hoy", card, "", new Vector2(-38, 44), new Vector2(480, 65), 43, GoldStar, true);
            _harvestEventTitle.alignment = TextAnchor.MiddleLeft;
            _harvestEventInfo = Label("Premio de cosecha", card, "", new Vector2(-38, -38), new Vector2(480, 85), 30, Cream);
            _harvestEventInfo.alignment = TextAnchor.MiddleLeft;
            MakeButton("Jugar cosecha", card, new Vector2(316, 0), new Vector2(233, 94), Moss, OpenHarvest, out var play);
            play.text = "Jugar";
        }

        private void CreateHarvestGame()
        {
            _harvestPanel = HubPanel("Cosecha de temporada", out var body, 1500);
            _harvestTitle = Label("Título de cosecha", body, "", new Vector2(-38, 648), new Vector2(784, 91), 55, Cream, true);
            AddClose("Cerrar cosecha", body, 429, 649, CloseHarvest);
            _harvestScore = Label("Frutas recogidas", body, "", new Vector2(-213, 505), new Vector2(467, 85), 36, Mint, true);
            _harvestTimer = Label("Estado de cosecha", body, "", new Vector2(225, 505), new Vector2(391, 85), 34, GoldStar, true);

            var board = HubCard("Tablero de cosecha", body, new Vector2(0, 35), new Vector2(918, 820), HubSlate, HubAccent);
            var scenery = ScenePreview(board, StoryImage("Refuge"), Vector2.zero, new Vector2(877, 770));
            scenery.color = new Color32(96, 122, 111, 255);
            for (int lane = 0; lane < _harvestButtons.Length; lane++)
            {
                int capturedLane = lane;
                float x = HarvestLaneX(lane);
                _harvestLanes[lane] = Surface(Rect("Carril de cosecha " + lane, board, new Vector2(x, 0), new Vector2(256, 723)),
                    new Color32(7, 35, 33, 151));
                MakeButtonForHarvest(lane, body, x, () => MoveHarvestCapi(capturedLane));
            }

            _harvestFruit = AddArt(Rect("Fruta en caída", board, Vector2.zero, Vector2.one * 138), null, Color.white);
            _harvestCapi = AddArt(Rect("Recolector Capi", board, new Vector2(0, -279), Vector2.one * 182),
                HeroPortrait("mascot"), Color.white);

            _harvestResult = Label("Instrucciones y resultado de cosecha", body, "", new Vector2(0, -564), new Vector2(884, 99), 32, Cream);
            _harvestAction = MakeButton("Iniciar ronda de cosecha", body, new Vector2(0, -649), new Vector2(656, 91), Moss,
                StartHarvestRun, out _harvestActionText);
            _harvestActionIcon = AddArt(Rect("Icono de la acción de cosecha", _harvestAction.transform, new Vector2(-231, 0), new Vector2(50, 52)),
                Resources.Load<Texture2D>(HarvestArt("Play")), Color.white);
            Label("Créditos de cosecha", body, "Pixel Adventure 1 · Pixel Frog · CC BY 4.0",
                new Vector2(0, -704), new Vector2(870, 24), 22, HubAccent);
        }

        private void MakeButtonForHarvest(int lane, RectTransform body, float x, UnityEngine.Events.UnityAction move)
        {
            _harvestButtons[lane] = MakeButton("Mover a " + HarvestLaneNames[lane], body, new Vector2(x, -446),
                new Vector2(261, 102), DeepTeal, move, out var text);
            text.text = HarvestLaneNames[lane];
            text.resizeTextMaxSize = 34;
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
            _harvestDay = UtcDay();
            _harvestVariant = _harvestDay % HarvestNames.Length;
            _harvestTitle.text = HarvestNames[_harvestVariant];
            _harvestActionText.text = "Empezar cosecha";
            _harvestActionIcon.texture = Resources.Load<Texture2D>(HarvestArt("Play"));
            _harvestFruit.gameObject.SetActive(false);
            _harvestCaught = _harvestDrop = 0;
            RefreshHarvestScore();
            _harvestTimer.text = "Cambia cada día";
            _harvestResult.text = $"Mueve a Capi al carril de la fruta antes de que caiga. Atrapa {HarvestGoal} de {HarvestDrops} para ganar {HarvestPrizes[_harvestVariant]} frutas.";
            _harvestAction.interactable = true;
            foreach (var button in _harvestButtons) button.interactable = false;
            MoveHarvestCapi(1);
        }

        private void CloseHarvest()
        {
            _harvestRunning = false;
            _harvestPanel.gameObject.SetActive(false);
            RefreshHarvestEvent();
            if (_hubPage == HubPage.Profile) RefreshJourneyProfile();
        }

        private void StartHarvestRun()
        {
            if (_harvestRunning || !_harvestPanel.gameObject.activeInHierarchy) return;
            _harvestDay = UtcDay();
            _harvestVariant = _harvestDay % HarvestNames.Length;
            _harvestTitle.text = HarvestNames[_harvestVariant];
            _harvestAction.interactable = false;
            _harvestActionText.text = "En juego";
            _harvestResult.text = "La fruta se recoge al llegar abajo. Puedes cambiar de carril.";
            foreach (var button in _harvestButtons) button.interactable = true;
            _harvestRunning = true;
            _harvestCaught = _harvestDrop = 0;
            _harvestTime = -HarvestLeadSeconds;
            _harvestFruit.texture = Resources.Load<Texture2D>(HarvestArt(HarvestFruitNames[_harvestVariant]));
            _harvestFruit.gameObject.SetActive(false);
            MoveHarvestCapi(1);
            QueueHarvestDrop();
            RefreshHarvestScore();
        }

        private void QueueHarvestDrop()
        {
            uint unsigned = unchecked((uint)_harvestDay * 0x9E3779B9u + (uint)(_harvestDrop + 1) * 0x85EBCA6Bu);
            unsigned ^= unsigned >> 16;
            unsigned = unchecked(unsigned * 0x7FEB352Du);
            _harvestTarget = (int)((unsigned ^ (unsigned >> 15)) % 3);
            for (int lane = 0; lane < _harvestLanes.Length; lane++)
                _harvestLanes[lane].color = lane == _harvestTarget
                    ? new Color32(55, 124, 75, 202) : new Color32(7, 35, 33, 151);
        }

        private void MoveHarvestCapi(int lane)
        {
            _harvestLane = lane;
            for (int i = 0; i < _harvestButtons.Length; i++)
                ApplyButtonSkin(_harvestButtons[i], i == lane ? "BtnJade" : "BtnMagic", Color.white, darkText: false);
        }

        private void RefreshHarvestScore()
        {
            _harvestScore.text = $"Recogidas · {_harvestCaught}/{HarvestGoal}";
        }

        internal void AdvanceHarvest(float delta)
        {
            if (!_harvestRunning || !_harvestPanel.gameObject.activeInHierarchy) return;
            _harvestTime += delta;
            if (_harvestTime < 0)
            {
                _harvestTimer.text = $"Empieza en {Mathf.CeilToInt(-_harvestTime)}";
                return;
            }

            float duration = HarvestBeatSeconds[_harvestVariant];
            while (_harvestTime >= duration && _harvestRunning)
            {
                _harvestTime -= duration;
                if (_harvestLane == _harvestTarget)
                {
                    _harvestCaught++;
                    PlayCue(2);
                }
                _harvestDrop++;
                RefreshHarvestScore();
                if (_harvestDrop == HarvestDrops) FinishHarvestRun();
                else QueueHarvestDrop();
            }
            if (!_harvestRunning) return;
            _harvestTimer.text = $"Turno {_harvestDrop + 1} de {HarvestDrops}";
            _harvestFruit.gameObject.SetActive(true);
            float height = Mathf.Lerp(314, -276, _harvestTime / duration);
            _harvestFruit.rectTransform.anchoredPosition = new Vector2(HarvestLaneX(_harvestTarget), height);
            int frame = (int)(_harvestTime * 20) % 17;
            _harvestFruit.uvRect = new Rect(frame / 17f, 0, 1f / 17, 1);
        }

        private void AnimateHarvest(float delta)
        {
            if (_harvestPanel == null || !_harvestPanel.gameObject.activeSelf) return;
            if (!_paused) AdvanceHarvest(delta);
            var capi = _harvestCapi.rectTransform;
            var target = new Vector2(HarvestLaneX(_harvestLane), -279);
            bool moving = capi.anchoredPosition != target;
            capi.anchoredPosition = Vector2.MoveTowards(capi.anchoredPosition, target, delta * 2400);
            var strip = _stripLib.Get(moving ? "mascot_walk" : "mascot_play");
            if (strip != null) Animation.FrameStripLibrary.ApplyLoop(_harvestCapi, strip, Time.unscaledTime, 7);
        }

        private void FinishHarvestRun()
        {
            _harvestRunning = false;
            _harvestFruit.gameObject.SetActive(false);
            foreach (var button in _harvestButtons) button.interactable = false;
            _harvestAction.interactable = true;
            _harvestActionText.text = "Volver a jugar";
            _harvestActionIcon.texture = Resources.Load<Texture2D>(HarvestArt("Restart"));
            bool won = _harvestCaught >= HarvestGoal;
            bool newPrize = won && _harvestDay == UtcDay() && _profile.harvestRewardDay < _harvestDay;
            if (newPrize)
            {
                int prize = HarvestPrizes[_harvestVariant];
                _profile.harvestRewardDay = _harvestDay;
                _profile.journey.food += prize;
                LocalContentRules.Record(_profile.localContent, $"Cosecha de temporada · +{prize} frutas");
                SaveProfile();
                _harvestResult.text = $"+{prize} frutas en tu inventario. Úsalas en Perfil → Mis mascotas.";
                PlayCue(3);
            }
            else
            {
                _harvestResult.text = _harvestDay != UtcDay() ? "Cambió la cosecha del día. Empieza otra ronda."
                    : won ? "Ya recogiste el premio de hoy. Puedes seguir practicando."
                    : $"Recogiste {_harvestCaught} de {HarvestDrops}. Necesitas {HarvestGoal} para ganar el premio.";
            }
            _harvestTimer.text = won ? "¡Cosecha completa!" : "Fin de la ronda";
            RefreshHarvestEvent();
        }
    }
}
