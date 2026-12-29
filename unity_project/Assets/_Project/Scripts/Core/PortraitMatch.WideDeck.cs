using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        // The reference frame is 1536 x 864. Extra width belongs between the two rails.
        private const float DeckWidth = 1536, DeckHeight = 864;
        private RectTransform _wideDeck, _wideHorizon;
        private readonly List<DeckPlace> _deckPlaces = new();
        private Vector2 _lastDeckArea;
        private Texture2D _deckBadges;
        private GameObject _dailyDot;
        private struct DeckPlace
        {
            public RectTransform Item, Parent, Socket;
            public int Index;
            public Vector2 Home;
        }

        private void Dock(RectTransform rect, float x, float y, float rail)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(rail, .5f);
            rect.anchoredPosition = new Vector2(x - DeckWidth * rail, DeckHeight / 2 - y);
        }

        // The button and its listeners always travel together. Press animations affect the child only.
        private void PlaceOnDeck(RectTransform item, float x, float y, float rail, float scale = .8f)
        {
            var mount = Rect("Anclaje " + item.name, _wideDeck, Vector2.zero, Vector2.zero);
            Dock(mount, x, y, rail);
            mount.localScale = Vector3.one * scale;
            _deckPlaces.Add(new DeckPlace {
                Item=item, Parent=(RectTransform)item.parent, Home=item.anchoredPosition,
                Index=item.GetSiblingIndex(), Socket=mount
            });
        }

        private void BuildWideDeck()
        {
            _deckBadges = FlightArt("DeckBadges");
            _wideDeck = Rect("Cubierta panorámica", _home, Vector2.zero, new Vector2(DeckWidth,DeckHeight));
            _wideHorizon = Rect("Horizonte de Junco", _wideDeck, Vector2.zero, _wideDeck.sizeDelta);
            AddArt(_wideHorizon, FlightArt("PortWide"), Color.white).raycastTarget = true;
            GroundShadow(_wideDeck,368).rectTransform.anchoredPosition = new Vector2(5,-274);
            PlaceOnDeck(_captainArt.rectTransform, 805,440,.5f,.667f);
            PlaceOnDeck(_pilot.rectTransform, 773,430,.5f,.784f);
            PlaceOnDeck(_deckName.rectTransform, 768,730,.5f);
            PlaceOnDeck(_flightBird.rectTransform, 688,242,.5f,.56f);
            PlaceOnDeck((RectTransform)_home.Find("Capibaras vivas del refugio"), 582,646,.5f,.70f);
            PlaceOnDeck((RectTransform)_home.Find("Identidad del jugador"), 174,54,0,.795f);
            PlaceOnDeck((RectTransform)_homeGold.transform.parent, 609,59,.5f);
            PlaceOnDeck((RectTransform)_homeGems.transform.parent, 786,59,.5f);
            PlaceOnDeck((RectTransform)_home.Find("Ajustes"), 1461,60,1);
            PlaceOnDeck((RectTransform)_home.Find("Misiones desde inicio"), 168,301,0);
            PlaceOnDeck((RectTransform)_home.Find("Elegir paisaje"), 168,390,0);
            PlaceOnDeck((RectTransform)_home.Find("Galería de Alisios"), 168,568,0);
            PlaceOnDeck((RectTransform)_offline.transform, 198,779,0);
            PlaceOnDeck((RectTransform)_homeLevel.transform.parent, 1082,778,1);
            PlaceOnDeck((RectTransform)_home.Find("Iniciar partida"), 1353,778,1);
            PlaceOnDeck(_homeNotice.rectTransform, 724,836,.5f,.56f);

            var title = OutlinedTitle("Marca de cubierta", _wideDeck, "CAPY BATTLE", Vector2.zero,
                new Vector2(307,76), 62, Cream);
            Dock(title.rectTransform,1358,162,1);
            title.font = _flightFont;
            title.GetComponent<Outline>().effectDistance = new Vector2(3,-3);
            var ribbon = Rect("Destino",_wideDeck,Vector2.zero,new Vector2(183,31));
            Dock(ribbon,1408,210,1);
            Surface(ribbon,FlightSun);
            Label("Destino actual",ribbon,"CUBIERTA",Vector2.zero,ribbon.sizeDelta,20,PlumInk,true);

            WideAction("Jardín",10,168,479,0,()=>OpenPetPark());
            WideAction("Eventos",3,1373,293,1,()=>ShowHubPage(HubPage.Events));
            WideAction("Mercado",4,1373,381,1,()=>ShowHubPage(HubPage.Market));
            WideAction("Modos",0,1373,470,1,()=>ShowHubPage(HubPage.Battles));
            WideIcon("Equipo",2,1286,60,1,()=>ShowHubPage(HubPage.Team),0);
            WideIcon("Perfil",5,1374,60,1,()=>ShowHubPage(HubPage.Profile),1);
            WideIcon("Cabaña",9,1287,562,1,()=>BeginLodgeVisit());
            WideIcon("Boutique",11,1374,562,1,OpenBoutique);
            WideIcon("Saludar",14,1460,562,1,TriggerLobbyEmote);
            var daily=WideIcon("Reto diario",8,80,779,0,OpenDailyChallenge,2);
            var dot=Rect("Aviso del día",daily,new Vector2(31,31),new Vector2(19,19));
            Plaque(dot,Finish.Coral);
            _dailyDot=dot.gameObject;
            _dailyDot.SetActive(_deckRewardReady);
            _deckPlaces.Sort((a,b)=>a.Index.CompareTo(b.Index));
            _wideDeck.gameObject.SetActive(false);
        }

        private void SetDeckBadge(RawImage icon, int slot)
        {
            if (_deckBadges==null) return;
            icon.texture=_deckBadges;
            icon.uvRect=new Rect((slot*58+.5f)/232f,.5f/58f,57f/232f,57f/58f);
        }

        private RectTransform WideIcon(string title,int icon,float x,float y,float rail,
            UnityEngine.Events.UnityAction action, int badge=-1)
        {
            var button=MakeButton("Cubierta · "+title,_wideDeck,Vector2.zero,Vector2.one*76,DeepTeal,action,out _);
            var root=(RectTransform)button.transform;
            Dock(root,x,y,rail);
            Glaze((Image)button.targetGraphic,Finish.Hull);
            var art=FlightIcon(root,icon,Vector2.zero,badge>=0 ? 58 : 64);
            if (badge>=0) SetDeckBadge(art,badge);
            return root;
        }

        private void WideAction(string title,int icon,float x,float y,float rail,UnityEngine.Events.UnityAction action)
        {
            var button=MakeButton("Cubierta · "+title,_wideDeck,Vector2.zero,
                new Vector2(rail==0 ? 261 : 250,74),DeepTeal,action,out var label);
            Dock((RectTransform)button.transform,x,y,rail);
            Glaze((Image)button.targetGraphic,Finish.Hull);
            FlightIcon(button.transform,icon,new Vector2(rail==0 ? -91 : -86,0),63);
            label.rectTransform.anchoredPosition=new Vector2(32,1);
            label.rectTransform.sizeDelta=new Vector2(rail==0 ? 168 : 156,57);
            label.text=title;
            label.alignment=TextAnchor.MiddleLeft;
            label.fontSize=label.resizeTextMaxSize=29;
        }

        private void SizeDeckShortcut(RectTransform root,bool wide)
        {
            if (root == _offline.transform)
            {
                root.sizeDelta=wide ? new Vector2(152.5f,102.5f) : new Vector2(188,148);
                _offlineLabel.gameObject.SetActive(!wide);
                _offlineAmount.rectTransform.anchoredPosition=new Vector2(0,wide ? -30 : -48);
                _offlineAmount.rectTransform.sizeDelta=new Vector2(wide ? 145 : 175,36);
                _deckChest.rectTransform.anchoredPosition=new Vector2(0,wide ? 15 : 34);
                _deckChest.rectTransform.sizeDelta=Vector2.one*(wide ? 69 : 97);
                if (wide) SetDeckBadge(_deckChest,3);
                else RewardCel(_deckChest,0,0);
                return;
            }
            if (root.name=="Ajustes")
            {
                root.sizeDelta=wide ? Vector2.one*94 : new Vector2(108,90);
                return;
            }
            if (root.name=="Iniciar partida")
            {
                root.sizeDelta=wide ? new Vector2(360,116) : new Vector2(310,126);
                var caption=root.Find("Texto").GetComponent<Text>();
                caption.rectTransform.sizeDelta=wide ? new Vector2(342,70) : new Vector2(282,114);
                caption.fontSize=caption.resizeTextMaxSize=wide ? 51 : 42;
                var mode=root.Find("Modalidad").GetComponent<Text>();
                mode.fontSize=mode.resizeTextMaxSize=wide ? 25 : 21;
                return;
            }
            if (root.name!="Galería de Alisios" && root.name!="Elegir paisaje" && root.name!="Misiones desde inicio") return;
            var label=(RectTransform)root.Find("Texto");
            var art=(RectTransform)root.Find("Insignia de vuelo");
            var badge=(RectTransform)root.Find("Premios pendientes");
            Glaze(root.GetComponent<Image>(),wide ? Finish.Hull : Finish.Glass);
            root.sizeDelta=wide ? new Vector2(326.25f,92.5f) : new Vector2(228,102);
            label.anchoredPosition=new Vector2(wide ? 40 : 36,2);
            label.sizeDelta=wide ? new Vector2(210,71) : new Vector2(139,66);
            var text=label.GetComponent<Text>();
            text.fontSize=text.resizeTextMaxSize=wide ? 36 : 31;
            art.anchoredPosition=new Vector2(wide ? -114 : -69,0);
            if (badge!=null) badge.anchoredPosition=new Vector2(wide ? 131 : 94,42);
        }

        private void FitWideDeck()
        {
            if (_wideDeck==null) return;
            var safe=CurrentPortraitSafeBounds().size;
            bool wide=safe.x>safe.y && _home.gameObject.activeSelf && _hubPage==HubPage.Home &&
                !_playing && _refugeDestination==0 && !RoyaleVisible && !_lodge.gameObject.activeSelf;
            bool changed=_wideDeck.gameObject.activeSelf!=wide;
            if (changed)
            {
                foreach (var place in _deckPlaces)
                {
                    place.Item.SetParent(wide ? place.Socket : place.Parent,false);
                    SizeDeckShortcut(place.Item,wide);
                    place.Item.anchoredPosition=wide ? Vector2.zero : place.Home;
                }
                if (!wide)
                {
                    foreach (var place in _deckPlaces) place.Item.SetSiblingIndex(place.Index);
                    foreach (var (element,designPosition,weight) in _portraitPins)
                        PositionAtPortraitEdge(element,designPosition,weight);
                }
                _wideDeck.gameObject.SetActive(wide);
                if (!_playing && !RoyaleVisible && !_lodge.gameObject.activeSelf)
                    _hubNav.gameObject.SetActive(!wide);
            }
            if (!wide || (!changed && _lastDeckArea==safe)) return;
            _lastDeckArea=safe;
            float scale=Mathf.Min(safe.x/DeckWidth,safe.y/DeckHeight);
            _wideDeck.sizeDelta=new Vector2(safe.x/scale,DeckHeight);
            _wideDeck.localScale=Vector3.one*scale;
            // Preserve the full painting vertically and extend behind any camera cutout.
            float factor=_stage.localScale.x*scale;
            _wideHorizon.anchoredPosition=-_stage.anchoredPosition/factor;
            _wideHorizon.sizeDelta=_lastCanvasSize/factor;
        }
    }
}
