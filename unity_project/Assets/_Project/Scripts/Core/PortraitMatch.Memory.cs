using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static readonly string[] MemoryAnimals = { "mascot", "capi_frost", "capi_alchemist", "capi_archer" };
        private readonly int[] _memoryDeck = new int[8];
        private readonly Button[] _memoryButtons = new Button[8];
        private readonly RawImage[] _memoryFaces = new RawImage[8];
        private readonly Text[] _memoryMarks = new Text[8];
        private readonly Image[] _memoryCardFrames = new Image[8];
        private RectTransform _memoryPanel, _memoryPausePanel;
        private Text _memoryStatus, _memoryPrizeLabel;
        private int _memoryFirst = -1, _memorySecond = -1, _memoryPairs, _memoryMoves;
        private float _memoryHideAt;
        private bool _memoryPaused;

        private void CreateRoomMemory()
        {
            _memoryPanel = CreateMinigameChrome(
                "Memoria del refugio",
                "Memoria del refugio",
                GoldStar,
                "Cerrar memoria",
                "Pausar memoria",
                CloseMemory,
                ToggleMemoryPause,
                out var topHud,
                out var bottomDock,
                out _,
                topHeight: 204f,
                bottomHeight: 224f);

            // Top HUD live pairs & moves pill
            CreateHudPill(topHud, "Avance", new Vector2(0f, -44f), new Vector2(968f, 74f),
                "UI/IconCards", GoldStar, out _memoryStatus);
            _memoryStatus.resizeTextMaxSize = 33;

            // Stretched full-screen illustrated Sanctuary card table!
            var table = CreateFramedPlayfield(_memoryPanel, "Mesa de memoria", 1044f, 1412f,
                new Color32(138, 128, 166, 255), StoryImage("Lodge/Interior") ?? StoryImage("Refuge"));
            var tableInner = Rect("Tablero memoria", table, Vector2.zero, new Vector2(980f, 1140f));
            StretchPortraitBand(table, topReserved: 234f, bottomReserved: 252f, minHeight: 960f, maxHeight: 1700f,
                scaledChild: tableInner, designChildSize: new Vector2(980f, 1140f));

            var tableBanner = Rect("Guía memoria", tableInner, new Vector2(0f, 496f), new Vector2(936f, 82f));
            StyleBeveledSurface(tableBanner, new Color32(22, 24, 52, 224), new Color32(214, 174, 88, 220), shadowY: -4);
            var bannerLbl = Label("Instrucciones memoria", tableBanner, "Voltea dos cartas y reúne las 4 parejas de guardianes",
                Vector2.zero, new Vector2(896f, 66f), 30, Cream, true);
            AddLabelOutline(bannerLbl, PlumInk, 2);

            // 4x2 generous portrait trading-card grid (224 x 386 cards with illustrated crest backs!)
            for (int i = 0; i < 8; i++)
            {
                int index = i;
                var at = new Vector2(-360f + (i % 4) * 240f, 172f - (i / 4) * 416f);
                var cardBtn = ArcadeKey("Carta de memoria " + (i + 1), tableInner, "?", at, new Vector2(224f, 386f),
                    new Color32(34, 86, 78, 255), () => RevealMemory(index), out _memoryMarks[i]);
                _memoryButtons[i] = cardBtn;
                _memoryCardFrames[i] = cardBtn.targetGraphic as Image;
                var innerFrame = Rect("Marco carta", cardBtn.transform, Vector2.zero, new Vector2(194f, 352f));
                var innerOutline = innerFrame.gameObject.AddComponent<Outline>();
                innerOutline.effectColor = new Color32(236, 194, 96, 165);
                innerOutline.effectDistance = new Vector2(2, -2);
                var innerBg = Surface(innerFrame, new Color(0.08f, 0.14f, 0.22f, 0.28f));
                innerBg.raycastTarget = false;
                AddV2Icon(innerFrame, "UI/IconStar", new Vector2(0f, 120f), Vector2.one * 38f);
                AddV2Icon(innerFrame, "UI/IconStar", new Vector2(0f, -120f), Vector2.one * 38f);
                _memoryMarks[i].transform.SetAsLastSibling();
                _memoryMarks[i].fontSize = _memoryMarks[i].resizeTextMaxSize = 92;
                _memoryMarks[i].color = GoldStar;
                AddLabelOutline(_memoryMarks[i], PlumInk, 3);

                var animal = AddArt(Rect("Mascota", cardBtn.transform, Vector2.zero, new Vector2(182f, 210f)), null, Color.white);
                animal.preserveAspect = true;
                _memoryFaces[i] = animal;
            }

            // Bottom Thumb-Zone Dock: daily reward badge + large Shuffle CTA
            _memoryPrizeLabel = Label("Premio memoria", bottomDock, "", new Vector2(0f, 62f), new Vector2(960f, 52f), 29, GoldStar, true);
            _memoryPrizeLabel.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(_memoryPrizeLabel, PlumInk, 2);

            MakeButton("Reiniciar memoria", bottomDock, new Vector2(0f, -34f), new Vector2(880f, 106f), Moss,
                ResetMemory, out var resetLbl);
            resetLbl.text = "Barajar de nuevo";
            resetLbl.resizeTextMaxSize = 36;

            _memoryPausePanel = CreateMinigamePauseOverlay(
                _memoryPanel,
                "Memoria",
                "Continuar memoria",
                "Reiniciar memoria pausa",
                "Salir memoria",
                () => _memoryPaused = false,
                () => { _memoryPaused = false; ResetMemory(); },
                CloseMemory);
        }

        private void ToggleMemoryPause()
        {
            if (_memoryPanel == null || !_memoryPanel.gameObject.activeSelf) return;
            _memoryPaused = !_memoryPaused;
            if (_memoryPausePanel != null)
            {
                _memoryPausePanel.SetAsLastSibling();
                _memoryPausePanel.gameObject.SetActive(_memoryPaused);
            }
        }

        private void CloseMemory()
        {
            _memoryPaused = false;
            if (_memoryPausePanel != null) _memoryPausePanel.gameObject.SetActive(false);
            _memoryPanel.gameObject.SetActive(false);
        }

        private void OpenMemory()
        {
            _memoryPaused = false;
            if (_memoryPausePanel != null) _memoryPausePanel.gameObject.SetActive(false);
            ResetMemory();
            _memoryPanel.SetAsLastSibling();
            _memoryPanel.gameObject.SetActive(true);
        }

        private void ResetMemory()
        {
            _memoryFirst = _memorySecond = -1;
            _memoryPairs = _memoryMoves = 0;
            for (int i = 0; i < 8; i++) _memoryDeck[i] = i % 4;
            for (int i = _memoryDeck.Length - 1; i > 0; i--)
            {
                int j = _visualRandom.Next(i + 1);
                (_memoryDeck[i], _memoryDeck[j]) = (_memoryDeck[j], _memoryDeck[i]);
            }
            for (int i = 0; i < 8; i++)
            {
                _memoryButtons[i].interactable = true;
                _memoryFaces[i].texture = HeroPortrait(MemoryAnimals[_memoryDeck[i]]);
                ShowMemoryFace(i, false, matched: false);
            }
            _memoryStatus.text = "0/4 parejas · Encuentra las cuatro parejas";
            if (_memoryPrizeLabel != null)
                _memoryPrizeLabel.text = _profile.memoryRewardDay >= UtcDay()
                    ? "Premio diario de 60 oro ya cobrado · Sigue practicando"
                    : "Primera victoria del día · +60 de oro al inventario";
        }

        private void ShowMemoryFace(int index, bool face, bool matched = false)
        {
            _memoryFaces[index].gameObject.SetActive(face);
            _memoryMarks[index].enabled = !face;
            if (_memoryCardFrames[index] != null)
                _memoryCardFrames[index].color = matched
                    ? new Color32(198, 152, 54, 255)
                    : face
                        ? new Color32(52, 48, 108, 255)
                        : new Color32(34, 86, 78, 255);
        }

        private void RevealMemory(int index)
        {
            if (!_memoryPanel.gameObject.activeSelf || _memoryPaused || !_memoryButtons[index].interactable ||
                _memorySecond >= 0 || index == _memoryFirst) return;
            ShowMemoryFace(index, true);
            _audioManager?.PlaySfx("sfx_memory_flip", 0.85f, 0.07f);
            if (_memoryFirst < 0)
            {
                _memoryFirst = index;
                return;
            }
            _memoryMoves++;
            if (_memoryDeck[index] != _memoryDeck[_memoryFirst])
            {
                _memorySecond = index;
                _memoryHideAt = Time.unscaledTime + .82f;
                _memoryStatus.text = $"{_memoryPairs}/4 parejas · {_memoryMoves} intentos";
                return;
            }
            _memoryButtons[index].interactable = false;
            _memoryButtons[_memoryFirst].interactable = false;
            ShowMemoryFace(index, true, matched: true);
            ShowMemoryFace(_memoryFirst, true, matched: true);
            _memoryFirst = -1;
            _memoryPairs++;
            _audioManager?.PlaySfx("sfx_memory_match", 0.92f, 0.04f);
            if (_memoryPairs != 4)
            {
                _memoryStatus.text = $"{_memoryPairs}/4 parejas · {_memoryMoves} intentos";
                return;
            }
            int stars = _memoryMoves <= 6 ? 3 : _memoryMoves <= 9 ? 2 : 1;
            bool bestRecord = _profile?.commercial != null && (_profile.commercial.memoryBestMoves == 0 || _memoryMoves < _profile.commercial.memoryBestMoves);
            if (bestRecord) _profile.commercial.memoryBestMoves = _memoryMoves;
            RecordMissionMinigameWin(1);
            string starStr = $"{stars}★" + (bestRecord ? " · ¡Récord!" : "");
            if (_profile.memoryRewardDay < UtcDay())
            {
                _profile.memoryRewardDay = UtcDay();
                _economy.AddPermanentGold(60);
                SaveProfile();
                _audioManager?.PlaySfx("sfx_victory", 0.90f, 0f);
                _memoryStatus.text = $"¡4 parejas en {_memoryMoves} intentos! ({starStr}) · +60 oro";
                if (_memoryPrizeLabel != null) _memoryPrizeLabel.text = $"+60 oro añadidos · Mejor marca: {_profile.commercial.memoryBestMoves} intentos";
                RefreshHud();
            }
            else
            {
                SaveProfile();
                _memoryStatus.text = $"¡4 parejas en {_memoryMoves} intentos! ({starStr})";
                if (_memoryPrizeLabel != null) _memoryPrizeLabel.text = $"Mejor marca personal: {_profile.commercial.memoryBestMoves} intentos";
            }
        }

        private void AnimateRoomMemory(float now)
        {
            if (!_memoryPanel.gameObject.activeSelf || _memoryPaused || _memorySecond < 0 || now < _memoryHideAt) return;
            ShowMemoryFace(_memoryFirst, false);
            ShowMemoryFace(_memorySecond, false);
            _memoryFirst = _memorySecond = -1;
        }
    }
}
