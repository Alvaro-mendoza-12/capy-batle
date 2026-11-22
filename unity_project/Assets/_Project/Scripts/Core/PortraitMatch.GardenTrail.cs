using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const int TrailWidth = 4;
        private const int TrailSteps = 14;
        private const int TrailFruitReward = 8;
        private const float TrailWalkSeconds = .32f;

        private static readonly string[] TrailLayouts =
        {
            "S..#.F...#F....F",
            "S.F...#.#..F.F..",
            "S...#.F.F..#..F."
        };

        private readonly Button[] _trailTiles = new Button[TrailWidth * TrailWidth];
        private readonly Text[] _trailLabels = new Text[TrailWidth * TrailWidth];
        private readonly RawImage[] _trailFruit = new RawImage[TrailWidth * TrailWidth];
        private RectTransform _gardenTrail, _trailPausePanel;
        private RawImage _trailActor;
        private Text _trailStatus, _trailReward, _trailRestartLabel;
        private string _trailLayout;
        private int _trailDay, _trailPosition, _trailDestination, _trailCollectedMask, _trailCollected, _trailMoves;
        private float _trailWalkStarted;
        private bool _trailWalking, _trailFinished, _trailPaused;

        private void CreateGardenTrail()
        {
            _gardenTrail = CreateMinigameChrome(
                "Paseo de huellas",
                "Paseo de huellas",
                GoldStar,
                "Cerrar paseo",
                "Pausar paseo",
                CloseGardenTrail,
                ToggleGardenTrailPause,
                out var topHud,
                out var bottomDock,
                out _,
                topHeight: 204f,
                bottomHeight: 226f);

            // Top HUD live objective & steps pill
            CreateHudPill(topHud, "Progreso del paseo", new Vector2(0f, -44f), new Vector2(968f, 74f),
                "UI/IconMap", NovvinAqua, out _trailStatus);
            _trailStatus.resizeTextMaxSize = 34;

            // Stretched full-screen garden meadow playfield
            var meadow = CreateFramedPlayfield(_gardenTrail, "Sendero", 1044f, 1410f,
                new Color(.76f, .90f, .74f), StoryImage("PetPark") ?? StoryImage("JourneyMap"));
            var boardInner = Rect("Tablero paseo", meadow, Vector2.zero, new Vector2(980f, 1140f));
            StretchPortraitBand(meadow, topReserved: 234f, bottomReserved: 254f, minHeight: 960f, maxHeight: 1700f,
                scaledChild: boardInner, designChildSize: new Vector2(980f, 1140f));

            var tipBar = Rect("Cómo jugar caja", boardInner, new Vector2(0f, 512f), new Vector2(944f, 78f));
            StyleBeveledSurface(tipBar, new Color32(18, 28, 44, 218), new Color32(154, 216, 174, 200), shadowY: -3);
            var tipLbl = Label("Cómo jugar", tipBar, "Recoge 3 frutas y vuelve a Casa · Toca una piedra vecina",
                Vector2.zero, new Vector2(912f, 64f), 29, Cream, true);
            AddLabelOutline(tipLbl, PlumInk, 2);

            var gridRoot = Rect("Piedras paseo", boardInner, new Vector2(0f, -44f), new Vector2(960f, 960f));
            for (int i = 0; i < _trailTiles.Length; i++)
            {
                int index = i;
                var tile = _trailTiles[i] = MakeButton("Piedra del paseo " + i, gridRoot,
                    TrailCell(i), new Vector2(218f, 214f), DeepTeal, () => WalkGardenTrail(index), out _trailLabels[i]);
                _trailLabels[i].rectTransform.anchoredPosition = new Vector2(0f, -66f);
                _trailLabels[i].rectTransform.sizeDelta = new Vector2(198f, 44f);
                _trailLabels[i].resizeTextMaxSize = 29;
                _trailFruit[i] = AddArt(Rect("Fruta", tile.transform, new Vector2(0f, 18f), new Vector2(96f, 96f)),
                    StoryImage("Lodge/OrchardFruit" + i % 3), Color.white);
                _trailFruit[i].raycastTarget = false;
            }

            _trailActor = AddArt(Rect("Capi", gridRoot, TrailCell(0), new Vector2(152f, 152f)), null, Color.white);
            _trailActor.raycastTarget = false;

            // Bottom Thumb-Zone Dock: daily reward status + large Restart CTA
            _trailReward = Label("Premio del paseo", bottomDock, "", new Vector2(0f, 62f),
                new Vector2(960f, 54f), 29, HubAmber, true);
            _trailReward.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_trailReward, PlumInk, 2);

            MakeButton("Reiniciar paseo", bottomDock, new Vector2(0f, -34f), new Vector2(900f, 104f), Saffron,
                ResetGardenTrail, out _trailRestartLabel);
            _trailRestartLabel.resizeTextMaxSize = 36;

            _trailPausePanel = CreateMinigamePauseOverlay(
                _gardenTrail,
                "Paseo",
                "Continuar paseo",
                "Reiniciar paseo pausa",
                "Salir paseo",
                () => _trailPaused = false,
                () => { _trailPaused = false; ResetGardenTrail(); },
                CloseGardenTrail);
        }

        private static Vector2 TrailCell(int cell) =>
            new Vector2(236f * (cell % TrailWidth - 1.5f), 232f * (1.5f - cell / TrailWidth));

        internal static int TrailLayoutIndex(int day) => (day % TrailLayouts.Length + TrailLayouts.Length) % TrailLayouts.Length;

        private void ToggleGardenTrailPause()
        {
            if (_gardenTrail == null || !_gardenTrail.gameObject.activeSelf) return;
            _trailPaused = !_trailPaused;
            if (_trailPausePanel != null)
            {
                _trailPausePanel.SetAsLastSibling();
                _trailPausePanel.gameObject.SetActive(_trailPaused);
            }
        }

        private void OpenGardenTrail()
        {
            _trailPaused = false;
            if (_trailPausePanel != null) _trailPausePanel.gameObject.SetActive(false);
            ResetGardenTrail();
            _gardenTrail.SetAsLastSibling();
            _gardenTrail.gameObject.SetActive(true);
        }

        private void CloseGardenTrail()
        {
            _trailWalking = false;
            _trailPaused = false;
            if (_trailPausePanel != null) _trailPausePanel.gameObject.SetActive(false);
            _gardenTrail.gameObject.SetActive(false);
        }

        private void ResetGardenTrail()
        {
            _trailDay = UtcDay();
            _trailLayout = TrailLayouts[TrailLayoutIndex(_trailDay)];
            _trailPosition = _trailLayout.IndexOf('S');
            _trailDestination = _trailPosition;
            _trailMoves = _trailCollected = _trailCollectedMask = 0;
            _trailFinished = _trailWalking = _trailPaused = false;
            _trailActor.rectTransform.anchoredPosition = TrailCell(_trailPosition) + Vector2.up * 22f;
            _trailActor.rectTransform.localScale = Vector3.one;
            FrameStripLibrary.ApplyFrame(_trailActor, _stripLib.Get("mascot_walk"), 0);
            RefreshGardenTrail();
        }

        private bool CanWalkGardenTrail(int cell)
        {
            if (_trailFinished || _trailWalking || _trailPaused || cell < 0 || cell >= _trailTiles.Length || _trailLayout[cell] == '#')
                return false;
            int dx = Mathf.Abs(cell % TrailWidth - _trailPosition % TrailWidth);
            int dy = Mathf.Abs(cell / TrailWidth - _trailPosition / TrailWidth);
            return dx + dy == 1;
        }

        private void WalkGardenTrail(int cell)
        {
            if (!_gardenTrail.gameObject.activeInHierarchy || !CanWalkGardenTrail(cell)) return;
            _trailDestination = cell;
            _trailWalkStarted = Time.unscaledTime;
            _trailWalking = true;
            float horizontalStep = TrailCell(cell).x - TrailCell(_trailPosition).x;
            if (horizontalStep != 0)
                _trailActor.rectTransform.localScale = new Vector3(Mathf.Sign(horizontalStep), 1, 1);
            RefreshGardenTrail();
        }

        private void AnimateGardenTrail(float now)
        {
            if (!_gardenTrail.gameObject.activeInHierarchy || !_trailWalking || _trailPaused) return;
            float t = Mathf.Clamp01((now - _trailWalkStarted) / TrailWalkSeconds);
            _trailActor.rectTransform.anchoredPosition = Vector2.Lerp(TrailCell(_trailPosition), TrailCell(_trailDestination), t) + Vector2.up * 22f;
            FrameStripLibrary.ApplyNormalized(_trailActor, _stripLib.Get("mascot_walk"), t);
            if (t < 1f) return;

            _trailWalking = false;
            _trailPosition = _trailDestination;
            _trailMoves++;
            if (HasTrailFruit(_trailPosition))
            {
                _trailCollectedMask |= 1 << _trailPosition;
                _trailCollected++;
                _audioManager?.PlaySfx("sfx_fruit_link");
            }

            bool won = _trailCollected == 3 && _trailLayout[_trailPosition] == 'S';
            _trailFinished = won || _trailMoves >= TrailSteps;
            if (won)
            {
                int stars = _trailMoves <= 7 ? 3 : _trailMoves <= 9 ? 2 : 1;
                if (_profile?.commercial != null && stars > _profile.commercial.trailBestStars)
                    _profile.commercial.trailBestStars = stars;
                RecordMissionMinigameWin(4);
            }
            bool reward = won && _trailDay == UtcDay() && _profile.gardenTrailRewardDay < _trailDay;
            if (reward)
            {
                _profile.gardenTrailRewardDay = _trailDay;
                _profile.journey.food += TrailFruitReward;
                _profile.journey.tickets++;
                LocalContentRules.Record(_profile.localContent, $"Paseo de huellas · +{TrailFruitReward} frutas, +1 semilla");
                SaveProfile();
                RefreshHud();
                _audioManager?.PlaySfx("sfx_recipe_done");
            }
            else if (won) SaveProfile();
            FrameStripLibrary.ApplyFrame(_trailActor, _stripLib.Get("mascot_walk"), 0);
            RefreshGardenTrail();
            if (reward) _trailReward.text = $"+{TrailFruitReward} frutas y +1 semilla al inventario";
        }

        private bool HasTrailFruit(int cell) => _trailLayout[cell] == 'F' && (_trailCollectedMask & (1 << cell)) == 0;

        private void RefreshGardenTrail()
        {
            for (int i = 0; i < _trailTiles.Length; i++)
            {
                bool adjacent = CanWalkGardenTrail(i);
                bool fruit = HasTrailFruit(i);
                var tile = _trailTiles[i];
                tile.interactable = adjacent;
                Color color = adjacent ? HubButtonColor(Moss) : HubSlate;
                if (i == _trailPosition) color = new Color32(140, 87, 57, 255);
                if (_trailLayout[i] == '#') color = HubCoal;
                tile.targetGraphic.color = color;
                _trailLabels[i].text = _trailLayout[i] switch
                {
                    '#' => "Roca",
                    'S' => "Casa",
                    _ when fruit => "Fruta",
                    _ when adjacent => "Caminar",
                    _ => ""
                };
                _trailFruit[i].gameObject.SetActive(fruit);
            }

            _trailStatus.text = _trailFinished
                ? _trailCollected == 3 && _trailLayout[_trailPosition] == 'S'
                    ? "¡De vuelta en casa!"
                    : $"Se acabaron los pasos · {_trailCollected}/3 frutas"
                : $"{_trailCollected}/3 frutas  ·  {TrailSteps - _trailMoves} pasos disponibles";
            _trailReward.text = _trailDay != UtcDay()
                ? "Ya hay un recorrido nuevo. Reinicia para jugarlo."
                : _profile.gardenTrailRewardDay >= _trailDay
                    ? "Premio diario cobrado · Puedes volver a jugar"
                    : $"Primera victoria de hoy · {TrailFruitReward} frutas y 1 semilla";
            _trailRestartLabel.text = _trailFinished ? "Volver a jugar" : "Reiniciar paseo";
        }
    }
}
