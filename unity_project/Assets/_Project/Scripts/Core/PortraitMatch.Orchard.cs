using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static readonly string[] OrchardPlants = { "Yuzu", "Pera", "Arándano", "Hoja" };
        private static readonly Color[] OrchardPlantColors =
        {
            new Color32(250, 193, 110, 255), new Color32(190, 223, 139, 255),
            new Color32(205, 187, 248, 255), new Color32(150, 208, 193, 255)
        };
        private static readonly string[] WheelPrizes = OrchardWheelReceipt.Prizes;

        private const int OrchardRecipes = 3;
        private RectTransform _journeyArcade, _puzzleZone, _wheelZone, _arcadeOrigin, _orchardPausePanel;
        private RectTransform _puzzleBottomGroup, _wheelBottomGroup;
        private Text _puzzleStatus, _wheelStatus, _wheelButtonLabel;
        private Button _wheelButton, _dailyWheelButton, _recipeTabBtn, _wheelTabBtn, _clearRecipeButton, _startRecipeButton;
        private readonly Button[] _recipeTiles = new Button[16];
        private readonly Text[] _recipeLabels = new Text[16];
        private readonly RawImage[] _recipeImages = new RawImage[16];
        private readonly Image[] _recipeStarBadges = new Image[OrchardRecipes];
        private readonly RectTransform[] _recipeLinks = new RectTransform[3];
        private readonly int[] _orchardBoard = new int[16];
        private readonly int[] _fruitChain = new int[16];
        private int _chainLength, _recipesMade, _recipeKind;
        private float _recipeEnd, _orchardPausedAt;
        private bool _puzzlePlaying, _recipeReady, _orchardPaused, _orchardOnWheel;
        private RawImage _recipeTarget;
        private ArcadeRecipeStroke _recipeStroke;
        private ArcadeRoundResult _recipeResult;

        private void CreateOrchardArcade()
        {
            _journeyArcade = CreateMinigameChrome(
                "Huerto de juegos",
                "Huerto de juegos",
                GoldStar,
                "Cerrar huerto de juegos",
                "Pausar taller",
                CloseArcade,
                ToggleOrchardPause,
                out var topHud,
                out var bottomDock,
                out _,
                topHeight: 212f,
                bottomHeight: 242f);

            // Clean Tab Switcher integrated into the Top Safe-Area HUD
            _recipeTabBtn = MakeButton("Pestaña recetas", topHud, new Vector2(-248f, -44f), new Vector2(468f, 82f), Moss,
                () => SwitchArcade(false), out var recipes);
            recipes.text = "Taller frutal";
            recipes.resizeTextMaxSize = 33;
            _wheelTabBtn = MakeButton("Pestaña tómbola", topHud, new Vector2(248f, -44f), new Vector2(468f, 82f), DeepTeal,
                () => SwitchArcade(true), out var wheel);
            wheel.text = "Tómbola";
            wheel.resizeTextMaxSize = 33;

            // Stretched Center Playfield zones
            _puzzleZone = CreateFramedPlayfield(_journeyArcade, "Recetas", 1044f, 1390f,
                new Color32(146, 174, 152, 255), StoryImage("PetPark") ?? StoryImage("Refuge"));
            var puzzleInner = Rect("Mesa del taller", _puzzleZone, Vector2.zero, new Vector2(1010f, 1260f));
            StretchPortraitBand(_puzzleZone, topReserved: 242f, bottomReserved: 270f, minHeight: 960f, maxHeight: 1700f,
                scaledChild: puzzleInner, designChildSize: new Vector2(1010f, 1260f));

            _wheelZone = CreateFramedPlayfield(_journeyArcade, "Tómbola del huerto", 1044f, 1390f,
                new Color32(28, 30, 56, 255));
            var wheelInner = Rect("Escenario tómbola", _wheelZone, Vector2.zero, new Vector2(1010f, 1240f));
            StretchPortraitBand(_wheelZone, topReserved: 242f, bottomReserved: 270f, minHeight: 960f, maxHeight: 1700f,
                scaledChild: wheelInner, designChildSize: new Vector2(1010f, 1240f));

            // Bottom Thumb-Zone Control groups (swapped cleanly per tab)
            _puzzleBottomGroup = Rect("Controles taller", bottomDock, Vector2.zero, bottomDock.sizeDelta);
            _wheelBottomGroup = Rect("Controles tómbola", bottomDock, Vector2.zero, bottomDock.sizeDelta);

            CreateRecipeGrid(puzzleInner, _puzzleBottomGroup);
            CreateWheel(wheelInner, _wheelBottomGroup);

            _orchardPausePanel = CreateMinigamePauseOverlay(
                _journeyArcade,
                "Huerto",
                "Continuar taller",
                "Reiniciar taller",
                "Salir taller",
                ResumeOrchardPause,
                () => { _orchardPaused = false; SwitchArcade(_orchardOnWheel); if (!_orchardOnWheel) StartRecipePuzzle(); },
                CloseArcade);
        }

        private void ToggleOrchardPause()
        {
            if (_journeyArcade == null || !_journeyArcade.gameObject.activeSelf) return;
            if (_orchardPaused)
            {
                ResumeOrchardPause();
                return;
            }
            _orchardPaused = true;
            _recipeStroke.Cancel();
            _orchardPausedAt = Time.unscaledTime;
            if (_orchardPausePanel != null)
            {
                _orchardPausePanel.SetAsLastSibling();
                _orchardPausePanel.gameObject.SetActive(true);
            }
        }

        private void ResumeOrchardPause()
        {
            if (!_orchardPaused) return;
            float pausedDuration = Mathf.Max(0f, Time.unscaledTime - _orchardPausedAt);
            if (_puzzlePlaying && !float.IsInfinity(_recipeEnd))
                _recipeEnd += pausedDuration;
            _orchardPaused = false;
            if (_orchardPausePanel != null) _orchardPausePanel.gameObject.SetActive(false);
        }

        private void OpenOrchardArcade(bool wheel, RectTransform origin = null)
        {
            _arcadeOrigin = origin;
            if (_arcadeOrigin != null) _arcadeOrigin.gameObject.SetActive(false);
            _orchardPaused = false;
            if (_orchardPausePanel != null) _orchardPausePanel.gameObject.SetActive(false);
            _journeyArcade.SetAsLastSibling();
            _journeyArcade.gameObject.SetActive(true);
            SwitchArcade(wheel);
        }

        private void CloseArcade() => CloseArcade(restoreOrigin: true);

        private void CloseArcade(bool restoreOrigin)
        {
            _puzzlePlaying = false;
            _orchardPaused = false;
            if (_orchardPausePanel != null) _orchardPausePanel.gameObject.SetActive(false);
            ResetWheel();
            _journeyArcade.gameObject.SetActive(false);
            if (restoreOrigin && _arcadeOrigin != null) _arcadeOrigin.gameObject.SetActive(true);
            _arcadeOrigin = null;
        }

        private void SwitchArcade(bool wheel)
        {
            _recipeStroke.Cancel();
            _recipeResult?.Hide();
            _orchardOnWheel = wheel;
            _puzzlePlaying = false;
            _recipeReady = !wheel;
            _orchardPaused = false;
            if (_orchardPausePanel != null) _orchardPausePanel.gameObject.SetActive(false);
            ResetWheel();
            _puzzleZone.gameObject.SetActive(!wheel);
            _wheelZone.gameObject.SetActive(wheel);
            if (_puzzleBottomGroup != null) _puzzleBottomGroup.gameObject.SetActive(!wheel);
            if (_wheelBottomGroup != null) _wheelBottomGroup.gameObject.SetActive(wheel);
            ApplyTabStyle(_recipeTabBtn, !wheel);
            ApplyTabStyle(_wheelTabBtn, wheel);
            if (wheel) RestoreWheelReceipt();
            if (!wheel)
            {
                _recipesMade = 0;
                PrepareRecipe();
                _puzzleStatus.text = "Une los cuatro yuzus de la segunda fila.\nDesliza el dedo o tócalos uno a uno.";
            }
        }

        private void CreateRecipeGrid(RectTransform puzzleInner, RectTransform bottomDock)
        {
            // Framed Objective Header inside playfield top
            var objectiveBar = HubCard("Objetivo receta", puzzleInner, new Vector2(0f, 524f), new Vector2(968f, 178f), HubSlate, HubAmber);
            var targetBadge = Rect("Fondo objetivo", objectiveBar, new Vector2(-384f, 0f), new Vector2(128f, 128f));
            StyleBeveledSurface(targetBadge, new Color32(24, 28, 56, 240), GoldStar, shadowY: -4);
            _recipeTarget = AddArt(Rect("Ingrediente objetivo", targetBadge, Vector2.zero, Vector2.one * 102f), null, Color.white);

            _puzzleStatus = Label("Receta", objectiveBar, "", new Vector2(46f, 16f), new Vector2(688f, 114f), 34, Cream, true);
            _puzzleStatus.alignment = TextAnchor.MiddleLeft;
            _puzzleStatus.resizeTextMinSize = 20;
            _puzzleStatus.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_puzzleStatus, PlumInk, 2);

            // 3 visual recipe progress pips
            for (int r = 0; r < OrchardRecipes; r++)
            {
                var pip = Rect("Receta pip " + r, objectiveBar, new Vector2(-190f + r * 92f, -60f), new Vector2(74f, 22f));
                _recipeStarBadges[r] = Surface(pip, new Color32(34, 42, 68, 220));
            }

            // Spacious 4x4 Fruit Board occupying full center playfield! (228x220 tiles -> huge & crisp!)
            var boardPlate = Rect("Tablero frutal", puzzleInner, new Vector2(0f, -86f), new Vector2(972f, 980f));
            StyleBeveledSurface(boardPlate, new Color32(18, 30, 38, 212), new Color32(166, 212, 168, 200), shadowY: -6);
            _recipeStroke = boardPlate.gameObject.AddComponent<ArcadeRecipeStroke>();
            _recipeStroke.Initialize(_recipeTiles, StrokeRecipeFruit);

            for (int i = 0; i < _recipeLinks.Length; i++)
            {
                var link = Rect("Enlace frutal " + (i + 1), boardPlate, Vector2.zero, new Vector2(120f, 22f));
                Surface(link, GoldStar).raycastTarget = false;
                link.gameObject.SetActive(false);
                _recipeLinks[i] = link;
            }

            for (int i = 0; i < _recipeTiles.Length; i++)
            {
                int index = i;
                var pos = new Vector2(-354f + (i % 4) * 236f, 345f - (i / 4) * 230f);
                var tileFrame = Rect("Fruta del taller " + (i + 1), boardPlate, pos, new Vector2(218f, 210f));
                var tileBg = Surface(tileFrame, new Color32(48, 44, 78, 255));
                tileBg.raycastTarget = true;
                var tileRim = tileFrame.gameObject.AddComponent<Outline>();
                tileRim.effectColor = PlumInk;
                tileRim.effectDistance = new Vector2(3, -3);
                var tileShadow = tileFrame.gameObject.AddComponent<Shadow>();
                tileShadow.effectColor = new Color(0.06f, 0.04f, 0.14f, 0.56f);
                tileShadow.effectDistance = new Vector2(0, -6);
                var tileBtn = tileFrame.gameObject.AddComponent<Button>();
                tileBtn.targetGraphic = tileBg;
                tileFrame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(tileBtn);
                tileBtn.onClick.AddListener(() => { PlayCue(0); PickRecipeFruit(index); });
                _recipeTiles[i] = tileBtn;
                _recipeLabels[i] = Label("Texto", tileFrame, "—", new Vector2(0f, -68f), new Vector2(198f, 44f), 31, PlumInk, true);
                _recipeImages[i] = AddArt(Rect("Ingrediente", tileFrame, new Vector2(0f, 18f), Vector2.one * 124f),
                    null, Color.clear);
            }

            // Bottom Thumb-Zone Controls: Reward reminder + Start & Clear buttons!
            var rewardLbl = Label("Premio del taller", bottomDock, "Premio al completar 3 recetas · +9 frutas · +60 oro · +25 EXP",
                new Vector2(0f, 70f), new Vector2(960f, 52f), 28, GoldStar, true);
            rewardLbl.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(rewardLbl, PlumInk, 2);

            _startRecipeButton = MakeButton("Empezar receta", bottomDock, new Vector2(-246f, -34f), new Vector2(468f, 108f), Saffron,
                StartRecipePuzzle, out var play);
            play.text = "Empezar receta";
            play.resizeTextMaxSize = 36;

            _clearRecipeButton = MakeButton("Deshacer enlace del taller", bottomDock, new Vector2(246f, -34f), new Vector2(468f, 108f),
                DeepTeal, ClearRecipeChain, out var reset);
            reset.text = "Limpiar enlace";
            reset.resizeTextMaxSize = 36;
        }

        private void StartRecipePuzzle()
        {
            if (_puzzlePlaying) return;
            _recipeReady = false;
            _recipeResult?.Hide();
            _puzzlePlaying = true;
            _orchardPaused = false;
            _recipesMade = 0;
            _recipeEnd = float.PositiveInfinity;
            PrepareRecipe();
            UpdateRecipeLabels(Time.unscaledTime);
        }

        private void PrepareRecipe()
        {
            _chainLength = 0;
            foreach (var link in _recipeLinks) link.gameObject.SetActive(false);
            _recipeKind = _recipesMade == 0 ? 0 : _visualRandom.Next(OrchardPlants.Length);
            _recipeTarget.texture = StoryImage("Lodge/OrchardFruit" + _recipeKind);
            _recipeTarget.gameObject.SetActive(true);
            for (int r = 0; r < _recipeStarBadges.Length; r++)
                if (_recipeStarBadges[r] != null)
                    _recipeStarBadges[r].color = r < _recipesMade ? GoldStar : new Color32(40, 48, 76, 220);

            for (int i = 0; i < _orchardBoard.Length; i++) _orchardBoard[i] = _visualRandom.Next(OrchardPlants.Length);
            // Seed one connected path so every recipe can be completed regardless of the draw.
            bool vertical = _recipesMade > 0 && _visualRandom.Next(2) == 0;
            int line = _recipesMade == 0 ? 1 : _visualRandom.Next(4);
            int variant = _recipesMade == 0 ? 0 : _visualRandom.Next(2);
            int shift = line == 3 ? -1 : 1;
            for (int i = 0; i < 4; i++)
            {
                int cross = variant == 1 && i >= 2 ? line + shift : line;
                _orchardBoard[vertical ? i * 4 + cross : cross * 4 + i] = _recipeKind;
            }
            if (variant == 1) _orchardBoard[vertical ? 4 + line + shift : (line + shift) * 4 + 1] = _recipeKind;
            for (int i = 0; i < _recipeTiles.Length; i++)
            {
                _recipeLabels[i].text = OrchardPlants[_orchardBoard[i]];
                _recipeImages[i].texture = StoryImage("Lodge/OrchardFruit" + _orchardBoard[i]);
                _recipeImages[i].color = _recipeImages[i].texture != null ? Color.white : Color.clear;
                _recipeTiles[i].targetGraphic.color = OrchardPlantColors[_orchardBoard[i]];
                _recipeTiles[i].transform.localScale = Vector3.one;
            }
            HighlightRecipeChoices();
        }

        private void HighlightRecipeChoices()
        {
            _startRecipeButton.interactable = !_puzzlePlaying;
            _clearRecipeButton.interactable = _puzzlePlaying && _chainLength > 0;
            for (int i = 0; i < _recipeTiles.Length; i++)
            {
                bool eligible = (_puzzlePlaying || _recipeReady) && _orchardBoard[i] == _recipeKind && Array.IndexOf(_fruitChain, i, 0, _chainLength) < 0;
                if (_recipesMade == 0)
                    eligible &= _chainLength == 0 ? i == 4 || i == 7 : i >= 4 && i <= 7;
                if (_chainLength > 0)
                {
                    int tail = _fruitChain[_chainLength - 1];
                    eligible &= Mathf.Abs(tail % 4 - i % 4) + Mathf.Abs(tail / 4 - i / 4) == 1;
                }
                _recipeTiles[i].interactable = eligible;
            }
        }

        private void PickRecipeFruit(int index)
        {
            if (_orchardPaused || !_recipeTiles[index].interactable) return;
            if (_recipeReady) StartRecipePuzzle();
            if (!_puzzlePlaying || Time.unscaledTime >= _recipeEnd) return;
            if (_chainLength > 0)
            {
                int tail = _fruitChain[_chainLength - 1];
                Vector2 a = ((RectTransform)_recipeTiles[tail].transform).anchoredPosition;
                Vector2 b = ((RectTransform)_recipeTiles[index].transform).anchoredPosition;
                var link = _recipeLinks[_chainLength - 1];
                link.anchoredPosition = (a + b) * .5f;
                link.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                link.SetAsLastSibling();
                link.gameObject.SetActive(true);
            }
            _fruitChain[_chainLength++] = index;
            _recipeLabels[index].text = _chainLength + " · " + OrchardPlants[_recipeKind];
            _recipeTiles[index].targetGraphic.color = Color.white;
            _recipeTiles[index].transform.localScale = Vector3.one * 1.05f;
            if (_chainLength < 4)
            {
                HighlightRecipeChoices();
                _audioManager?.PlaySfx("sfx_fruit_link", 0.82f, 0.08f);
                return;
            }
            _recipesMade++;
            _audioManager?.PlaySfx("sfx_recipe_done", 0.90f, 0.04f);
            if (_recipesMade < OrchardRecipes)
            {
                if (_recipesMade == 1) _recipeEnd = Time.unscaledTime + 45;
                PrepareRecipe();
                return;
            }
            CompleteRecipePuzzle();
        }

        private bool StrokeRecipeFruit(int index)
        {
            int previousRecipe = _recipesMade;
            PickRecipeFruit(index);
            return _puzzlePlaying && _recipesMade == previousRecipe;
        }

        private void ClearRecipeChain()
        {
            if (!_puzzlePlaying) return;
            for (int i = 0; i < _chainLength; i++)
            {
                _recipeTiles[_fruitChain[i]].targetGraphic.color = OrchardPlantColors[_recipeKind];
                _recipeTiles[_fruitChain[i]].transform.localScale = Vector3.one;
                _recipeLabels[_fruitChain[i]].text = OrchardPlants[_recipeKind];
            }
            foreach (var link in _recipeLinks) link.gameObject.SetActive(false);
            _chainLength = 0;
            HighlightRecipeChoices();
        }

        private void CompleteRecipePuzzle()
        {
            _puzzlePlaying = false;
            HighlightRecipeChoices();
            for (int r = 0; r < _recipeStarBadges.Length; r++)
                if (_recipeStarBadges[r] != null) _recipeStarBadges[r].color = GoldStar;
            var progress = _profile.journey;
            progress.puzzleWins++;
            bool fullReward = MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "orchard", 2);
            int fruitReward = fullReward ? 9 : 1;
            int goldReward = fullReward ? 60 : 15;
            progress.food += fruitReward;
            progress.experience += fullReward ? 25 : 10;
            _economy.AddPermanentGold(goldReward);
            AddWeeklyPoint();
            RegisterExpeditionActivity();
            int score = 100 + Mathf.Max(0, Mathf.CeilToInt(_recipeEnd - Time.unscaledTime)) * 10;
            bool best = _profile?.commercial != null && score > _profile.commercial.orchardBestScore;
            if (best) _profile.commercial.orchardBestScore = score;
            RecordMissionMinigameWin(2);
            SaveProfile();
            RefreshHud();
            _audioManager?.PlaySfx("sfx_victory", 0.90f, 0f);
            string tag = fullReward ? $"+{fruitReward} frutas · +{goldReward} oro · +25 EXP" : $"+{fruitReward} fruta · +{goldReward} oro · +10 EXP";
            _puzzleStatus.text = $"¡Serviste las tres recetas! · {score} pts{(best ? " ¡Récord!" : "")}\n{tag}";
            ShowRecipeResult(true, "¡Mesa servida!", $"3 recetas · {score} puntos{(best ? " · Récord" : "")}", tag);
        }

        private void ShowRecipeResult(bool won, string title, string progress, string reward)
        {
            _recipeResult ??= CreateArcadeRoundResult(_journeyArcade, "Taller", "Repetir taller", StartRecipePuzzle, CloseArcade);
            _recipeResult.Show(won, title, progress, reward);
        }

        private void UpdateRecipeLabels(float now)
        {
            if (_orchardPaused) return;
            if (now >= _recipeEnd)
            {
                _puzzlePlaying = false;
                HighlightRecipeChoices();
                _puzzleStatus.text = $"Tiempo agotado · {_recipesMade}/{OrchardRecipes} recetas";
                ShowRecipeResult(false, "Se acabó el tiempo", $"{_recipesMade} de {OrchardRecipes} recetas servidas", "Sin premio en este intento");
                return;
            }
            string time = _recipesMade == 0 ? "Práctica sin reloj" : $"{Mathf.CeilToInt(_recipeEnd - now)} s";
            _puzzleStatus.text = $"Une 4 de {OrchardPlants[_recipeKind]} · {_chainLength}/4\n{_recipesMade}/{OrchardRecipes} recetas · {time}";
        }

        private void AnimateJourneyGames(float now)
        {
            AnimateJourneyPet(now);
            if (!_journeyArcade.gameObject.activeSelf || _orchardPaused) return;
            if (_puzzlePlaying) UpdateRecipeLabels(now);
            AnimateOrchardWheel(now);
        }
    }
}
