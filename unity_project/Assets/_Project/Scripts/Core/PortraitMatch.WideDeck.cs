using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        // Keep one instance of each live control. The original portrait layout
        // remains available for the other destinations, campaign and menus.
        private RectTransform _wideDeck, _wideHorizon;
        private readonly List<DeckPlace> _deckPlaces = new List<DeckPlace>();
        private bool _deckLandscape;
        private Vector2 _lastDeckArea;
        private JuncoScreen[] _portraitPages;
        private struct DeckPlace
        {
            public RectTransform Item, Parent, Socket;
            public int Index;
            public Vector2 Home;
        }

        private void PlaceOnDeck(RectTransform item, float x, float y, float scale=1)
        {
            var mount = Rect("Anclaje " + item.name, _wideDeck, new Vector2(x,y), Vector2.zero);
            mount.localScale = Vector3.one * scale;
            _deckPlaces.Add(new DeckPlace {
                Item=item, Parent=(RectTransform)item.parent, Home=item.anchoredPosition,
                Index=item.GetSiblingIndex(), Socket=mount
            });
        }

        private void BuildWideDeck()
        {
            _portraitPages=_stage.GetComponentsInChildren<JuncoScreen>(true);
            _wideDeck=Rect("Cubierta panorámica",_home,Vector2.zero,new Vector2(1920,1080));
            _wideHorizon=Rect("Horizonte de Junco",_wideDeck,Vector2.zero,_wideDeck.sizeDelta);
            AddArt(_wideHorizon,FlightArt("PortWide"),Color.white).raycastTarget=true;
            GroundShadow(_wideDeck,460).rectTransform.anchoredPosition=new Vector2(0,-342);
            PlaceOnDeck(_captainArt.rectTransform,33,5,.94f);
            PlaceOnDeck(_pilot.rectTransform,6,2,.98f);
            PlaceOnDeck(_deckName.rectTransform,0,-373);
            PlaceOnDeck(_flightBird.rectTransform,12,268,.82f);
            PlaceOnDeck((RectTransform)_home.Find("Capibaras vivas del refugio"),-316,-277,.83f);
            PlaceOnDeck((RectTransform)_home.Find("Identidad del jugador"),-740,469,.96f);
            PlaceOnDeck((RectTransform)_homeGold.transform.parent,-192,464);
            PlaceOnDeck((RectTransform)_homeGems.transform.parent,32,464);
            PlaceOnDeck((RectTransform)_home.Find("Ajustes"),864,465,.94f);
            PlaceOnDeck((RectTransform)_home.Find("Misiones desde inicio"),-752,164);
            PlaceOnDeck((RectTransform)_home.Find("Elegir paisaje"),-752,53);
            PlaceOnDeck((RectTransform)_home.Find("Galería de Alisios"),-752,-169);
            PlaceOnDeck((RectTransform)_offline.transform,-695,-427,.82f);
            PlaceOnDeck((RectTransform)_homeLevel.transform.parent,388,-428);
            PlaceOnDeck((RectTransform)_home.Find("Iniciar partida"),725,-428,1.1f);
            PlaceOnDeck(_homeNotice.rectTransform,-50,-494,.70f);

            var title=OutlinedTitle("Marca de cubierta",_wideDeck,"CAPY BATTLE",new Vector2(736,329),
                new Vector2(392,98),77,Cream);
            title.font=_flightFont;
            title.GetComponent<Outline>().effectDistance=new Vector2(4,-4);
            var ribbon=Rect("Destino",_wideDeck,new Vector2(793,274),new Vector2(216,41));
            Plaque(ribbon,Finish.Sun);
            Label("Destino actual",ribbon,"CUBIERTA",Vector2.zero,ribbon.sizeDelta,27,PlumInk,true);

            // Reuse the handlers of the original navigation, including save state and badge logic.
            WideAction("Jardín",10,-752,-58,()=>OpenPetPark());
            WideAction("Eventos",3,751,170,()=>ShowHubPage(HubPage.Events));
            WideAction("Mercado",4,751,55,()=>ShowHubPage(HubPage.Market));
            WideAction("Modos",1,751,-60,()=>ShowHubPage(HubPage.Battles));
            WideIcon("Equipo",2,643,465,()=>ShowHubPage(HubPage.Team));
            WideIcon("Perfil",5,754,465,()=>ShowHubPage(HubPage.Profile));
            WideIcon("Cabaña",9,643,-169,()=>BeginLodgeVisit());
            WideIcon("Boutique",11,754,-169,OpenBoutique);
            WideIcon("Saludar",14,865,-169,TriggerLobbyEmote);
            WideIcon("Reto diario",8,-861,-428,OpenDailyChallenge);
            _deckPlaces.Sort((a,b)=>a.Index.CompareTo(b.Index));
            _wideDeck.gameObject.SetActive(false);
        }

        private void WideIcon(string title,int icon,float x,float y,UnityEngine.Events.UnityAction action)
        {
            var button=MakeButton("Cubierta · "+title,_wideDeck,new Vector2(x,y),Vector2.one*94,DeepTeal,action,out _);
            Glaze((Image)button.targetGraphic,Finish.Hull);
            FlightIcon(button.transform,icon,Vector2.zero,79);
        }

        private void WideAction(string title,int icon,float x,float y,UnityEngine.Events.UnityAction action)
        {
            var button=MakeButton("Cubierta · "+title,_wideDeck,new Vector2(x,y),new Vector2(307,98),DeepTeal,action,out var label);
            Glaze((Image)button.targetGraphic,Finish.Hull);
            FlightIcon(button.transform,icon,new Vector2(-101,0),79);
            label.rectTransform.anchoredPosition=new Vector2(50,2);
            label.rectTransform.sizeDelta=new Vector2(193,71);
            label.text=title;
            label.alignment=TextAnchor.MiddleLeft;
            label.fontSize=label.resizeTextMaxSize=36;
        }

        private void SizeDeckShortcut(RectTransform root,bool wide)
        {
            if (root.name!="Galería de Alisios" && root.name!="Elegir paisaje" && root.name!="Misiones desde inicio") return;
            var label=(RectTransform)root.Find("Texto");
            var art=(RectTransform)root.Find("Insignia de vuelo");
            var badge=(RectTransform)root.Find("Premios pendientes");
            Glaze(root.GetComponent<Image>(),wide ? Finish.Hull : Finish.Glass);
            root.sizeDelta=wide ? new Vector2(307,98) : new Vector2(228,102);
            label.anchoredPosition=new Vector2(wide ? 50 : 36,2);
            label.sizeDelta=wide ? new Vector2(193,71) : new Vector2(139,66);
            var text=label.GetComponent<Text>();
            text.fontSize=text.resizeTextMaxSize=wide ? 36 : 31;
            art.anchoredPosition=new Vector2(wide ? -101 : -69,0);
            if (badge!=null) badge.anchoredPosition=new Vector2(wide ? 131 : 94,42);
        }

        private void FitWideDeck()
        {
            if (_wideDeck==null) return;
            bool home=_home.gameObject.activeSelf && _hubPage==HubPage.Home && !_playing &&
                _refugeDestination==0 && !RoyaleVisible && !_lodge.gameObject.activeSelf;
            bool ready=home && !_guestAccess.gameObject.activeSelf && !_intro.gameObject.activeSelf &&
                !_loading.gameObject.activeSelf && !_lesson.gameObject.activeSelf;
            if (ready && !InspectingCrew && !_alisiosBusy)
                foreach (var page in _portraitPages)
                    if (page!=null && page.transform!=_alisiosCover && page.gameObject.activeInHierarchy)
                    { ready=false; break; }
            if (Application.isMobilePlatform && !_responsiveTestOverride && !_wideRequested &&
                _deckLandscape!=ready)
            {
                _deckLandscape=ready;
                Screen.orientation=ready ? ScreenOrientation.LandscapeLeft : ScreenOrientation.Portrait;
            }
            var safe=CurrentPortraitSafeBounds().size;
            bool wide=home && safe.x>safe.y;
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
            float scale=Mathf.Min(safe.x/1920f,safe.y/1080f);
            _wideDeck.localScale=Vector3.one*scale;
            // Cover camera cutouts with art, keeping every button inside the safe area.
            var margins=2f*new Vector2(Mathf.Abs(_stage.anchoredPosition.x),Mathf.Abs(_stage.anchoredPosition.y));
            _wideHorizon.sizeDelta=(_lastCanvasSize+margins)/(_stage.localScale.x*scale);
            var view=_wideHorizon.GetComponent<RawImage>();
            if (view.texture!=null)
            {
                float ratio=_wideHorizon.sizeDelta.x*view.texture.height/(_wideHorizon.sizeDelta.y*view.texture.width);
                float w=Mathf.Min(1,ratio), h=Mathf.Min(1,1/ratio);
                view.uvRect=new Rect((1-w)*.5f,(1-h)*.24f,w,h);
            }
            foreach (var place in _deckPlaces)
                if (place.Item!=_flightBird.rectTransform) place.Item.anchoredPosition=Vector2.zero;
        }
    }
}
