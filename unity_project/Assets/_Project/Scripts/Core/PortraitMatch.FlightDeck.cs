using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private Font _flightFont;
        private static readonly Color FlightInk = new Color32(8, 32, 53, 245);
        private static readonly Color FlightSun = new Color32(255, 202, 70, 255);
        private RawImage _deckChest, _flightBird, _pilot, _mill, _vial, _islandMill;
        private FlightWeather _flightWeather;
        private Texture2D _rewardCels;
        private const string CrewPreference="CAPY_ALISIOS_ACTIVE_HERO";
        private AlisiosDeck _deckModel;
        private Text _deckName;
        private RawImage _captainArt;
        private static readonly int[] PilotSequence = { 0,0,1,2,2,3,4,5,5,0,1,2,2,4,5,0 };

        private static FlightWeather Weather(Transform parent, FlightWeather.Sky type)
        {
            var fx = Rect("Atmósfera",parent,Vector2.zero,new Vector2(1080,1920)).gameObject.AddComponent<FlightWeather>();
            fx.raycastTarget = false;
            fx.sky = type;
            return fx;
        }

        private void RewardCel(RawImage image, int row, int cel)
        {
            if (image == null) return;
            if (_rewardCels == null) _rewardCels = FlightArt("Rewards");
            if (image.texture != _rewardCels) image.texture = _rewardCels;
            image.uvRect = new Rect((cel%4)*.25f+.002f,(3-row)*.25f+.002f,.246f,.246f);
        }

        private void CreateSkyWeather()
        {
            // Keep the painted surroundings beyond the board clear of gameplay controls.
            Weather(_battle, FlightWeather.Sky.Archipelago);
        }

        private void CreateCrew()
        {
            Weather(_juncoScenery,FlightWeather.Sky.Deck);
            _mill = FlightIcon(_juncoScenery,9,new Vector2(-234,78),111);
            GroundShadow(_home,415).rectTransform.anchoredPosition = new Vector2(66,-437);
            _captainArt=AddArt(Rect("Aviador de Junco",_home,new Vector2(103,-80),Vector2.one*975),FlightArt("Pilot"),Color.white);
            _captainArt.uvRect=new Rect(0,.5f,1f/3f,.5f);
            _pilot = AddArt(Rect("Capitán",_home,new Vector2(66,-55),Vector2.one*920),null,Color.white);
            _deckModel=_pilot.gameObject.AddComponent<AlisiosDeck>();
            // Reuse the existing image bounds and leave the deck layout untouched.
            foreach (var art in new[] { _captainArt, _pilot })
            {
                art.raycastTarget=true;
                var select=art.gameObject.AddComponent<Button>();
                select.transition=Selectable.Transition.None;
                select.targetGraphic=art;
                select.onClick.AddListener(OpenCrewGallery);
            }
            _deckName=Label("Tripulante",_home,"",new Vector2(64,-494),new Vector2(468,56),39,Cream,true);
            AddLabelOutline(_deckName,FlightInk,3);
            _deckName.raycastTarget=false;
            _flightBird = FlightIcon(_juncoScenery,0,new Vector2(-333,-187),166);
            RewardCel(_flightBird,3,0);
        }
        private static Texture2D FlightArt(string name) => Resources.Load<Texture2D>("Flight/" + name);

        private RawImage FlightIcon(Transform root, int index, Vector2 pos, float side)
        {
            var icon = AddArt(Rect("Insignia de vuelo", root, pos, Vector2.one * side), FlightArt("Icons"), Color.white);
            icon.uvRect = new Rect((index % 4) * .25f + .002f, (3 - index / 4) * .25f + .002f, .246f, .246f);
            return icon;
        }

        private void DeckShortcut(Text caption, string title, int icon)
        {
            var node = (RectTransform)caption.transform.parent;
            bool dock = node.anchoredPosition.y < -500;
            Glaze(node.GetComponent<Image>(),dock ? Finish.Brass : Finish.Glass);
            if (dock)
            {
                FlightIcon(node, icon, new Vector2(0,22),92);
                caption.rectTransform.anchoredPosition = new Vector2(0,-34);
                caption.rectTransform.sizeDelta = new Vector2(160,45);
            }
            else
            {
                node.sizeDelta = new Vector2(228,102);
                node.anchoredPosition = new Vector2(-385,node.anchoredPosition.y);
                FlightIcon(node,icon,new Vector2(-69,0),79);
                caption.rectTransform.anchoredPosition = new Vector2(36,2);
                caption.rectTransform.sizeDelta = new Vector2(139,66);
                caption.alignment = TextAnchor.MiddleLeft;
            }
            caption.fontSize = caption.resizeTextMaxSize = 31;
            caption.text = title;
        }

        private void FlightLogo(Transform parent)
        {
            var type = Rect("Emblema de la tripulación", parent, new Vector2(0, 669), new Vector2(1000, 360));
            type.localRotation = Quaternion.Euler(0, 0, 5);
            var title = OutlinedTitle("Marca CAPY-BATTLE", type, "CAPY BATTLE", new Vector2(0,40), new Vector2(996,255), 208, Cream);
            title.font = _flightFont;
            title.GetComponent<Outline>().effectDistance = new Vector2(5,-5);
            var ribbon = Rect("Divisa", type, new Vector2(0,-96), new Vector2(562,62));
            Surface(ribbon, FlightSun);
            Label("Serie", ribbon, "A L A S   D E L   C I E L O", Vector2.zero, new Vector2(495,56), 34, FlightInk, true);
        }

        private void CreateFlightDeck()
        {
            _homeGold = MakeCurrencyButton("Oro", new Vector2(30, 877), Sigil.Coin, HubAmber, () => OpenWallet(false));
            _homeGems = MakeCurrencyButton("Gemas", new Vector2(251, 877), Sigil.Gem, HubAccent, () => OpenWallet(true));
            var gear = MakeButton("Ajustes", _home, new Vector2(443,877), new Vector2(108,90), DeepTeal, OpenSettings, out _);
            PinPortraitEdge((RectTransform)gear.transform, true);
            Glaze((Image)gear.targetGraphic, Finish.Glass);
            FlightIcon(gear.transform, 6, Vector2.zero, 82);
            CreateLobbyIdentityChip();

            _homeBrand = Rect("Marca del refugio", _home, Vector2.zero, Vector2.zero).gameObject.AddComponent<CanvasGroup>();
            var title = OutlinedTitle("Base", _homeBrand.transform, "CAPY BATTLE", new Vector2(-234,734),new Vector2(541,134),108,Cream);
            title.alignment = TextAnchor.MiddleLeft;
            _refugeTitle = Label("Puerto", _homeBrand.transform, "", new Vector2(-320,646), new Vector2(364,48),30,FlightInk,true);
            _refugeTitle.alignment = TextAnchor.MiddleLeft;
            Surface(Rect("Puerto de origen", _homeBrand.transform, new Vector2(-337,646), new Vector2(353,48)), FlightSun).transform.SetAsFirstSibling();

            MakeButton("Elegir paisaje", _home, new Vector2(-412,382), new Vector2(175,108), DeepTeal,
                OpenRefugeDestinations, out var change);
            DeckShortcut(change,"Paisajes",1);
            _offline = MakeButton("Cofre", _home, new Vector2(394,601), new Vector2(188,148), DeepTeal, OpenChest, out _offlineLabel);
            Glaze((Image)_offline.targetGraphic, Finish.Hull);
            _deckChest = FlightIcon(_offline.transform, 7, new Vector2(0,34), 97);
            _offlineLabel.text = "Cofre";
            _offlineLabel.rectTransform.anchoredPosition = new Vector2(0,-15);
            _offlineLabel.rectTransform.sizeDelta = new Vector2(165,42);
            _offlineLabel.resizeTextMaxSize = 30;
            _offlineAmount = Label("Recompensa", _offline.transform, "", new Vector2(0,-48),new Vector2(175,36),24,FlightSun,true);
            _homeNotice = Label("Aviso del refugio", _home, "", new Vector2(0, -575), new Vector2(940,58),34,Cream,true);
            PinPortraitEdge(_homeNotice.rectTransform, false);
            AddLabelOutline(_homeNotice, FlightInk, 3);
        }

        private void RefreshDeckHero()
        {
            if(_deckModel==null) return;
            bool chosen=PlayerPrefs.HasKey(CrewPreference);
            _captainArt.gameObject.SetActive(!chosen);
            _pilot.gameObject.SetActive(chosen);
            _deckName.gameObject.SetActive(chosen);
            if (!chosen) return;
            _deckModel.Equip(EquippedCrew);
            _deckName.text=AlisiosDeck.Heroes[_deckModel.Hero];
        }

        private void AnimateAirMail(float time)
        {
            if (_playing && !_matchPaused)
            {
                RewardCel(_vial,1,(int)(_matchClock*6));
                RewardCel(_islandMill,2,(int)(_matchClock*10));
            }
            if (!_home.gameObject.activeInHierarchy || _hubPage != HubPage.Home) return;
            float cycle = time % 4f;
            if (_wideDeck == null || !_wideDeck.gameObject.activeSelf)
                RewardCel(_deckChest,0,_deckRewardReady ? Mathf.Clamp((int)(cycle*6),0,3) : (cycle<.3f ? 1 : 0));
            if (_refugeDestination!=0) return;

            int pose=PilotSequence[(int)(time*6)%PilotSequence.Length];
            _captainArt.uvRect=new Rect((pose%3)/3f+.001f,(1-pose/3)*.5f+.001f,1f/3f-.002f,.498f);
            RewardCel(_flightBird,3,(int)(time*10));
            float arc = Mathf.Sin(time*1.7f);
            _flightBird.rectTransform.anchoredPosition = new Vector2(-340+37*Mathf.Cos(time*1.7f),-179+arc*47+8*Mathf.Sin(time*15.7f));
            RewardCel(_mill,2,(int)(time*8));
        }
    }
}
