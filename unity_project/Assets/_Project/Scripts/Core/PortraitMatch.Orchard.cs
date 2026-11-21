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
        private static readonly string[] WheelPrizes = { "35 oro", "6 frutas", "2 fragmentos", "1 cofre", "1 esencia", "30 EXP" };

        private const int OrchardRecipes = 3;
        private RectTransform _journeyArcade, _puzzleZone, _wheelZone, _arcadeOrigin;
        private Text _puzzleStatus, _wheelStatus, _wheelButtonLabel;
        private Button _wheelButton, _dailyWheelButton, _recipeTabBtn, _wheelTabBtn, _clearRecipeButton;
        private readonly Button[] _recipeTiles = new Button[16];
        private readonly Text[] _recipeLabels = new Text[16];
        private readonly RawImage[] _recipeImages = new RawImage[16];
        private readonly int[] _orchardBoard = new int[16];
        private readonly int[] _fruitChain = new int[16];
        private int _chainLength, _recipesMade, _recipeKind;
        private float _recipeEnd;
        private bool _puzzlePlaying;
        private RawImage _recipeTarget;

        private void CreateOrchardArcade()
        {
            _journeyArcade = HubPanel("Huerto de juegos", out var panel, 1510);
            var hTitle = Label("Título", panel, "Huerto de juegos", new Vector2(-38, 662), new Vector2(835, 96), 60, GoldStar, true);
            AddLabelOutline(hTitle, PlumInk, 3);
            AddClose("Cerrar huerto de juegos", panel, 427, 662, CloseArcade);
            _recipeTabBtn = MakeButton("Pestaña recetas", panel, new Vector2(-231, 529), new Vector2(440, 92), Moss,
                () => SwitchArcade(false), out var recipes);
            recipes.text = "Taller frutal";
            _wheelTabBtn = MakeButton("Pestaña tómbola", panel, new Vector2(231, 529), new Vector2(440, 92), DeepTeal,
                () => SwitchArcade(true), out var wheel);
            wheel.text = "Tómbola";
            _puzzleZone = Rect("Recetas", panel, Vector2.zero, Vector2.zero);
            _wheelZone = Rect("Tómbola del huerto", panel, Vector2.zero, Vector2.zero);
            CreateRecipeGrid();
            CreateWheel();
        }

        private void OpenOrchardArcade(bool wheel, RectTransform origin = null)
        {
            _arcadeOrigin = origin;
            if (_arcadeOrigin != null) _arcadeOrigin.gameObject.SetActive(false);
            _journeyArcade.SetAsLastSibling();
            _journeyArcade.gameObject.SetActive(true);
            SwitchArcade(wheel);
        }

        private void CloseArcade() => CloseArcade(restoreOrigin: true);

        private void CloseArcade(bool restoreOrigin)
        {
            _puzzlePlaying = false;
            ResetWheel();
            _journeyArcade.gameObject.SetActive(false);
            if (restoreOrigin && _arcadeOrigin != null) _arcadeOrigin.gameObject.SetActive(true);
            _arcadeOrigin = null;
        }

        private void SwitchArcade(bool wheel)
        {
            _puzzlePlaying = false;
            ResetWheel();
            _puzzleZone.gameObject.SetActive(!wheel);
            _wheelZone.gameObject.SetActive(wheel);
            ApplyTabStyle(_recipeTabBtn, !wheel);
            ApplyTabStyle(_wheelTabBtn, wheel);
            if (!wheel)
            {
                _recipesMade = 0;
                PrepareRecipe();
                _puzzleStatus.text = "Une 4 frutas vecinas del mismo tipo.\nCompleta 3 recetas. La primera es sin reloj.";
            }
        }

        private void CreateRecipeGrid()
        {
            _clearRecipeButton = MakeButton("Deshacer enlace del taller", _puzzleZone, new Vector2(242, -505), new Vector2(404, 105),
                DeepTeal, ClearRecipeChain, out var reset);
            reset.text = "Limpiar enlace";
            _recipeTarget = AddArt(Rect("Ingrediente objetivo", _puzzleZone, new Vector2(-351, 361), Vector2.one * 103), null, Color.white);
            _puzzleStatus = Label("Receta", _puzzleZone, "", new Vector2(63, 355), new Vector2(728, 159), 36, Cream, true);
            AddLabelOutline(_puzzleStatus, PlumInk, 2);
            for (int i = 0; i < _recipeTiles.Length; i++)
            {
                int index = i;
                var pos = new Vector2(-333 + i % 4 * 222, 175 - i / 4 * 172);
                var tileFrame = Rect("Fruta del taller " + (i + 1), _puzzleZone, pos, new Vector2(194, 143));
                var tileBg = Surface(tileFrame, new Color32(48, 44, 78, 255));
                tileBg.raycastTarget = true;
                var tileRim = tileFrame.gameObject.AddComponent<Outline>();
                tileRim.effectColor = PlumInk;
                tileRim.effectDistance = new Vector2(3, -3);
                var tileShadow = tileFrame.gameObject.AddComponent<Shadow>();
                tileShadow.effectColor = new Color(0.06f, 0.04f, 0.14f, 0.52f);
                tileShadow.effectDistance = new Vector2(0, -6);
                var tileBtn = tileFrame.gameObject.AddComponent<Button>();
                tileBtn.targetGraphic = tileBg;
                tileFrame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(tileBtn);
                tileBtn.onClick.AddListener(() => { PlayCue(0); PickRecipeFruit(index); });
                _recipeTiles[i] = tileBtn;
                _recipeLabels[i] = Label("Texto", tileFrame, "—", new Vector2(0, -43), new Vector2(182, 46), 30, PlumInk, true);
                _recipeImages[i] = AddArt(Rect("Ingrediente", tileFrame, new Vector2(0, 16), Vector2.one * 94),
                    null, Color.clear);
            }
            MakeButton("Empezar receta", _puzzleZone, new Vector2(-242, -505), new Vector2(404, 105), Saffron,
                StartRecipePuzzle, out var play);
            play.text = "Empezar receta";
            var rewardLbl = Label("Premio del taller", _puzzleZone, "Premio · 9 frutas y 60 oro", new Vector2(0, -623),
                new Vector2(866, 76), 35, GoldStar, true);
            AddLabelOutline(rewardLbl, PlumInk, 2);
        }

        private void StartRecipePuzzle()
        {
            _puzzlePlaying = true;
            _recipesMade = 0;
            _recipeEnd = float.PositiveInfinity;
            PrepareRecipe();
            UpdateRecipeLabels(Time.unscaledTime);
        }

        private void PrepareRecipe()
        {
            _chainLength = 0;
            _recipeKind = _recipesMade == 0 ? 0 : _visualRandom.Next(OrchardPlants.Length);
            _recipeTarget.texture = StoryImage("Lodge/OrchardFruit" + _recipeKind);
            _recipeTarget.gameObject.SetActive(true);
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
            }
            HighlightRecipeChoices();
        }

        private void HighlightRecipeChoices()
        {
            _clearRecipeButton.interactable = _puzzlePlaying && _chainLength > 0;
            for (int i = 0; i < _recipeTiles.Length; i++)
            {
                bool eligible = _puzzlePlaying && _orchardBoard[i] == _recipeKind && Array.IndexOf(_fruitChain, i, 0, _chainLength) < 0;
                if (_recipesMade == 0) eligible &= i == 4 + _chainLength;
                else if (_chainLength > 0)
                {
                    int tail = _fruitChain[_chainLength - 1];
                    eligible &= Mathf.Abs(tail % 4 - i % 4) + Mathf.Abs(tail / 4 - i / 4) == 1;
                }
                _recipeTiles[i].interactable = eligible;
            }
        }

        private void PickRecipeFruit(int index)
        {
            if (!_puzzlePlaying || Time.unscaledTime >= _recipeEnd || !_recipeTiles[index].interactable) return;
            _fruitChain[_chainLength++] = index;
            _recipeTiles[index].targetGraphic.color = Color.white;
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

        private void ClearRecipeChain()
        {
            if (!_puzzlePlaying) return;
            for (int i = 0; i < _chainLength; i++)
                _recipeTiles[_fruitChain[i]].targetGraphic.color = OrchardPlantColors[_recipeKind];
            _chainLength = 0;
            HighlightRecipeChoices();
        }

        private void CompleteRecipePuzzle()
        {
            _puzzlePlaying = false;
            HighlightRecipeChoices();
            var progress = _profile.journey;
            progress.puzzleWins++;
            progress.food += 9;
            progress.experience += 25;
            _economy.AddPermanentGold(60);
            AddWeeklyPoint();
            RegisterExpeditionActivity();
            SaveProfile();
            RefreshHud();
            _puzzleStatus.text = "¡Serviste las tres recetas!\n+9 frutas · +60 oro · +25 EXP";
        }

        private void UpdateRecipeLabels(float now)
        {
            if (now >= _recipeEnd)
            {
                _puzzlePlaying = false;
                HighlightRecipeChoices();
                _puzzleStatus.text = $"Tiempo agotado · {_recipesMade}/{OrchardRecipes} recetas";
                return;
            }
            string time = _recipesMade == 0 ? "Práctica sin reloj" : $"{Mathf.CeilToInt(_recipeEnd - now)} s";
            _puzzleStatus.text = $"Toca {OrchardPlants[_recipeKind]} · {_chainLength}/4\n{_recipesMade}/{OrchardRecipes} recetas · {time}";
        }

        private void AnimateJourneyGames(float now)
        {
            AnimateJourneyPet(now);
            if (!_journeyArcade.gameObject.activeSelf) return;
            if (_puzzlePlaying) UpdateRecipeLabels(now);
            AnimateOrchardWheel(now);
        }
    }
}
