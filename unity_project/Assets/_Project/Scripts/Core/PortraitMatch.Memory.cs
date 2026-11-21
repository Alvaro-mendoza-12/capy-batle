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
        private RectTransform _memoryPanel;
        private Text _memoryStatus;
        private int _memoryFirst = -1, _memorySecond = -1, _memoryPairs, _memoryMoves;
        private float _memoryHideAt;

        private void CreateRoomMemory()
        {
            _memoryPanel = HubPanel("Memoria del refugio", out var panel, 1350);
            Label("Título", panel, "Memoria del refugio", new Vector2(0, 540), new Vector2(920, 100), 62, Cream, true);
            _memoryStatus = Label("Avance", panel, "", new Vector2(0, 421), new Vector2(900, 123), 37, Cream);

            for (int i = 0; i < 8; i++)
            {
                int index = i;
                var at = new Vector2(-348 + (i % 4) * 232, 175 - i / 4 * 271);
                _memoryButtons[i] = CedarButton("Carta de memoria " + (i + 1), panel, at, new Vector2(216, 229), Fern,
                    () => RevealMemory(index), out _memoryMarks[i]);
                _memoryMarks[i].text = "?";
                _memoryMarks[i].fontSize = _memoryMarks[i].resizeTextMaxSize = 63;
                var animal = AddArt(Rect("Mascota", _memoryButtons[i].transform, Vector2.zero, new Vector2(154, 162)), null, Color.white);
                animal.preserveAspect = true;
                _memoryFaces[i] = animal;
            }

            CedarButton("Reiniciar memoria", panel, new Vector2(-213, -397), new Vector2(391, 93), Fern, ResetMemory, out var reset);
            reset.text = "Otra partida";
            CedarButton("Cerrar memoria", panel, new Vector2(213, -397), new Vector2(391, 93), Cedar,
                () => _memoryPanel.gameObject.SetActive(false), out var back);
            back.text = "Cerrar";
        }

        private void OpenMemory()
        {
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
                ShowMemoryFace(i, false);
            }
            _memoryStatus.text = "Encuentra las cuatro parejas.";
        }

        private void ShowMemoryFace(int index, bool face)
        {
            _memoryFaces[index].gameObject.SetActive(face);
            _memoryMarks[index].enabled = !face;
        }

        private void RevealMemory(int index)
        {
            if (!_memoryPanel.gameObject.activeSelf || !_memoryButtons[index].interactable ||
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
            _memoryFirst = -1;
            _memoryPairs++;
            _audioManager?.PlaySfx("sfx_memory_match", 0.92f, 0.04f);
            if (_memoryPairs != 4)
            {
                _memoryStatus.text = $"{_memoryPairs}/4 parejas · {_memoryMoves} intentos";
                return;
            }
            if (_profile.memoryRewardDay < UtcDay())
            {
                _profile.memoryRewardDay = UtcDay();
                _economy.AddPermanentGold(60);
                SaveProfile();
                _memoryStatus.text = $"¡Cuatro parejas en {_memoryMoves} intentos! Ganaste 60 de oro.";
                RefreshHud();
            }
            else
            {
                _memoryStatus.text = $"¡Cuatro parejas en {_memoryMoves} intentos!";
            }
        }

        private void AnimateRoomMemory(float now)
        {
            if (!_memoryPanel.gameObject.activeSelf || _memorySecond < 0 || now < _memoryHideAt) return;
            ShowMemoryFace(_memoryFirst, false);
            ShowMemoryFace(_memorySecond, false);
            _memoryFirst = _memorySecond = -1;
        }
    }
}

