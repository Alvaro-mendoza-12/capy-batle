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
        private RectTransform _gardenTrail;
        private RawImage _trailActor;
        private Text _trailStatus, _trailReward, _trailRestartLabel;
        private string _trailLayout;
        private int _trailDay, _trailPosition, _trailDestination, _trailCollectedMask, _trailCollected, _trailMoves;
        private float _trailWalkStarted;
        private bool _trailWalking, _trailFinished;

        private void CreateGardenTrail()
        {
            _gardenTrail = HubDestination("Paseo de huellas", out var page);
            AddClose("Cerrar paseo", page, 428, 659, CloseGardenTrail);
            var trailTitle = Label("Título", page, "Paseo de huellas", new Vector2(-30, 653), new Vector2(810, 83), 57, GoldStar, true);
            AddLabelOutline(trailTitle, PlumInk, 3);
            Label("Cómo jugar", page, "Recoge 3 frutas y vuelve a casa.\nToca una piedra vecina para mover a Capi.",
                new Vector2(0, 526), new Vector2(889, 121), 38, Cream);

            var board = Rect("Sendero", page, new Vector2(0, 52), new Vector2(917, 804));
            var art = ScenePreview(board, StoryImage("PetPark"), Vector2.zero, new Vector2(917, 804));
            art.color = new Color(.67f, .81f, .65f);
            for (int i = 0; i < _trailTiles.Length; i++)
            {
                int index = i;
                var tile = _trailTiles[i] = MakeButton("Piedra del paseo " + i, board,
                    TrailCell(i), new Vector2(198, 166), DeepTeal, () => WalkGardenTrail(index), out _trailLabels[i]);
                _trailLabels[i].rectTransform.anchoredPosition = new Vector2(0, -45);
                _trailLabels[i].resizeTextMaxSize = 27;
                _trailFruit[i] = AddArt(Rect("Fruta", tile.transform, new Vector2(0, 12), new Vector2(75, 75)),
                    StoryImage("Lodge/OrchardFruit" + i % 3), Color.white);
                _trailFruit[i].raycastTarget = false;
            }

            _trailActor = AddArt(Rect("Capi", board, TrailCell(0), new Vector2(125, 125)), null, Color.white);
            _trailActor.raycastTarget = false;
            _trailStatus = Label("Progreso del paseo", page, "", new Vector2(0, -435),
                new Vector2(891, 113), 40, Cream, true);
            _trailReward = Label("Premio del paseo", page, "", new Vector2(0, -546),
                new Vector2(887, 83), 31, HubAmber, true);
            MakeButton("Reiniciar paseo", page, new Vector2(0, -657), new Vector2(754, 99), Saffron,
                ResetGardenTrail, out _trailRestartLabel);
        }

        private static Vector2 TrailCell(int cell) =>
            new Vector2(216 * (cell % TrailWidth - 1.5f), 185 * (1.5f - cell / TrailWidth));

        internal static int TrailLayoutIndex(int day) => (day % TrailLayouts.Length + TrailLayouts.Length) % TrailLayouts.Length;

        private void OpenGardenTrail()
        {
            ResetGardenTrail();
            _gardenTrail.SetAsLastSibling();
            _gardenTrail.gameObject.SetActive(true);
        }

        private void CloseGardenTrail()
        {
            _trailWalking = false;
            _gardenTrail.gameObject.SetActive(false);
        }

        private void ResetGardenTrail()
        {
            _trailDay = UtcDay();
            _trailLayout = TrailLayouts[TrailLayoutIndex(_trailDay)];
            _trailPosition = _trailLayout.IndexOf('S');
            _trailDestination = _trailPosition;
            _trailMoves = _trailCollected = _trailCollectedMask = 0;
            _trailFinished = _trailWalking = false;
            _trailActor.rectTransform.anchoredPosition = TrailCell(_trailPosition) + Vector2.up * 19;
            _trailActor.rectTransform.localScale = Vector3.one;
            FrameStripLibrary.ApplyFrame(_trailActor, _stripLib.Get("mascot_walk"), 0);
            RefreshGardenTrail();
        }

        private bool CanWalkGardenTrail(int cell)
        {
            if (_trailFinished || _trailWalking || cell < 0 || cell >= _trailTiles.Length || _trailLayout[cell] == '#')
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
            if (!_gardenTrail.gameObject.activeInHierarchy || !_trailWalking) return;
            float t = Mathf.Clamp01((now - _trailWalkStarted) / TrailWalkSeconds);
            _trailActor.rectTransform.anchoredPosition = Vector2.Lerp(TrailCell(_trailPosition), TrailCell(_trailDestination), t) + Vector2.up * 19;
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

