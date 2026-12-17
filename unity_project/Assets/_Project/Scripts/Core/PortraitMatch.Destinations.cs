using CapyMergeDefense.Animation;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static readonly string[] RefugeNames = { "Cubierta", "Aldea nevada", "Playa del Sol" };
        private static readonly string[] RefugeArt = { "Refuge", "Lodge/Winter", "RefugeBeach" };
        private RectTransform _refugeScenery, _juncoScenery, _destinationPanel, _beachPlayer;
        private RawImage _seasonalLandscape, _seasonalWeather, _beachMascot;
        private Text _refugeTitle, _destinationCaption;
        private readonly Button[] _destinationButtons = new Button[3];
        private int _refugeDestination;
        private Vector2 RefugeDoorStep => _refugeDestination switch
        {
            1 => new Vector2(-42, -68),
            2 => new Vector2(-243, 194),
            _ => LodgeDoor + new Vector2(0, -48)
        };
        private float _ballStarted = -10f;

        private void CreateRefugeScenery()
        {
            _refugeScenery = Rect("Paisaje de temporada", _home, Vector2.zero, _stage.sizeDelta);
            _seasonalLandscape = AddArt(_refugeScenery, null, Color.white);
            _portraitScenes.Add(_seasonalLandscape);
            _seasonalWeather = AddArt(Rect("Clima animado", _refugeScenery, new Vector2(280, 240),
                Vector2.one * 480), null, Color.white);
            _seasonalWeather.raycastTarget = false;
            _refugeScenery.gameObject.SetActive(false);
            _juncoScenery = Rect("Agua, plantas y faroles", _home, Vector2.zero, _stage.sizeDelta);
        }

        private void CreateRefugeDestinations()
        {
            _destinationPanel = HubDestination("Paisajes del refugio", out var panel);
            AddHeaderRibbon(panel, "Paisajes", new Vector2(-41, 736), new Vector2(827, 105), 62);
            AddClose("Cerrar paisajes", panel, 432, 736, () => _destinationPanel.gameObject.SetActive(false));
            var climates = new[]{FlightWeather.Sky.Deck,FlightWeather.Sky.Alpine,FlightWeather.Sky.Gale};
            for (int i = 0; i < RefugeNames.Length; i++)
            {
                int destination = i;
                var card = HubCard(RefugeNames[i], panel, new Vector2(0, 411 - i * 426), new Vector2(950, 396), HubSlate, HubAmber);
                Postcard(card,"Harbors",1,4,i,new Vector2(0,62),new Vector2(906,226),climates[i]);
                FlightDispatchLabel(card, RefugeNames[i],new Vector2(-153,-111),new Vector2(532,78),54,Cream);
                _destinationButtons[i] = MakeButton("Ir a " + RefugeNames[i], card, new Vector2(289, -111),
                    new Vector2(287, 99), Moss, () => SelectRefugeDestination(destination), out var entry);
                entry.text = "Visitar";
            }
            _destinationCaption = Label("Paisaje actual", panel, "", new Vector2(0, -738), new Vector2(901, 77), 34, NovvinAqua, true);
            int preference = _profile.journey.homeScene;
            _refugeDestination = Mathf.Clamp(preference >= 0 ? preference :
                PlayerPrefs.GetInt("CAPY_REFUGE_DESTINATION", 0), 0, RefugeNames.Length - 1);
            ApplyRefugeDestination();
        }

        private void OpenRefugeDestinations()
        {
            _destinationPanel.SetAsLastSibling();
            _destinationPanel.gameObject.SetActive(true);
        }

        private void SelectRefugeDestination(int destination)
        {
            _refugeDestination = destination;
            _profile.journey.homeScene = destination;
            SaveProfile();
            if (_journeyProfile != null && _journeyProfile.gameObject.activeSelf) RefreshJourneyProfile();
            ApplyRefugeDestination();
            PlayerPrefs.SetInt("CAPY_REFUGE_DESTINATION", _refugeDestination);
            PlayerPrefs.Save();
            _destinationPanel.gameObject.SetActive(false);
        }

        private void ApplyRefugeDestination()
        {
            bool junco = _refugeDestination == 0;
            bool beach = _refugeDestination == 2;
            _refugeScenery.gameObject.SetActive(!junco);
            _juncoScenery.gameObject.SetActive(junco);
            if (!junco) _seasonalLandscape.texture = StoryImage(RefugeArt[_refugeDestination]);
            _lodgeDoor.gameObject.SetActive(false);
            _enterHouse.GetComponent<RectTransform>().anchoredPosition = new Vector2(-385, 245);
            _refugeTitle.text = RefugeNames[_refugeDestination].ToUpperInvariant();
            _destinationCaption.text = $"Paisaje actual · {RefugeNames[_refugeDestination]}";
            _beachPlayer.gameObject.SetActive(beach);
            foreach (var camper in _livingCampers)
            {
                if (camper.Id != "mascot") continue;
                camper.Image.color = beach ? Color.clear : Color.white;
                camper.Image.raycastTarget = !beach;
                if (camper.Shadow != null) camper.Shadow.gameObject.SetActive(!beach);
            }
            for (int i = 0; i < _destinationButtons.Length; i++)
            {
                var button = _destinationButtons[i];
                bool here = i == _refugeDestination;
                button.interactable = !here;
                ApplyButtonSkin(button,here ? "BtnGold" : "BtnJade");
                button.GetComponentInChildren<Text>(true).text = here ? "Estás aquí" : "Visitar";
            }
            ApplyEquippedSkinVisual();
        }

        private void CreateBeachPlay()
        {
            _beachPlayer = Rect("Juego de pelota", _home, new Vector2(103, -339), new Vector2(396, 386));
            _beachMascot = AddArt(_beachPlayer, null, Color.white);
            _beachMascot.raycastTarget = true;
            _beachPlayer.gameObject.AddComponent<LobbyActorTap>().OnTapped = () =>
            {
                if (_enteringLodge) return;
                _ballStarted = Time.unscaledTime;
                PlayCue(0);
            };
            _beachPlayer.gameObject.SetActive(false);
        }

        private void AnimateRefugeDestination(float now)
        {
            if (_refugeDestination == 0) return;
            bool beach = _refugeDestination == 2;
            var weather = _stripLib.Get(beach ? "refuge_surf" : "refuge_snow");
            if (weather != null)
            {
                var rect = _seasonalWeather.rectTransform;
                rect.anchoredPosition = beach ? new Vector2(395, 234) : new Vector2(0, 380);
                rect.sizeDelta = Vector2.one * (beach ? 340 : 1110);
                _seasonalWeather.color = new Color(1, 1, 1, beach ? .62f : .68f);
                FrameStripLibrary.ApplyLoop(_seasonalWeather, weather, now, beach ? 7f : 4f);
            }
            if (beach)
            {
                if (_hubPage == HubPage.Home && !_enteringLodge && now - _ballStarted > 7f)
                    _ballStarted = now;
                var ball = _stripLib.Get("refuge_beach_ball");
                float action = now - _ballStarted;
                if (action >= 0 && action < 1.35f)
                    FrameStripLibrary.ApplyNormalized(_beachMascot, ball, action / 1.35f);
                else
                    FrameStripLibrary.ApplyFrame(_beachMascot, ball, 0);
            }
        }
    }
}
