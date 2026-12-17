using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    internal sealed class LodgeFloorInput : MonoBehaviour, IPointerClickHandler
    {
        public System.Action<Vector2> OnWalk;
        public RectTransform Room;
        public void OnPointerClick(PointerEventData pointer)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Room, pointer.position, pointer.pressEventCamera, out var at))
                OnWalk?.Invoke(at);
        }
    }

    public sealed partial class PortraitMatch
    {
        private const string HouseArt = "Lodge/";
        private const int RoomOptionCount = 4;
        private static readonly Color Cedar = new Color32(12, 40, 60, 238);
        private static readonly Color Linen = new Color32(255, 228, 184, 255);
        private static readonly Color Fern = new Color32(16, 109, 123, 255);
        private static readonly Color Brass = new Color32(68, 147, 147, 255);
        private RawImage _fire, _springSteam, _springWater, _windowWater, _bird, _rug, _roomDecor, _windowTint;
        private Texture2D _portalAtlas;
        private RawImage[] _portalCels;
        private Vector2 _roomDestination;
        private float _roomWalkAge;
        private bool _movePet;
        private Text _rugOption, _windowOption, _decorOption;
        private RectTransform _petControls, _decorControls, _roomStory;
        private Image _petTabFace, _decorTabFace;
        private Button _petTab, _decorTab;

        private Button CedarButton(string name, Transform parent, Vector2 at, Vector2 size, Color color,
            UnityEngine.Events.UnityAction click, out Text title)
        {
            var rim = Rect(name, parent, at, size);
            var edge = Plaque(rim, Finish.Hull);
            edge.raycastTarget = true;
            var face = Plaque(Rect("Cara", rim, Vector2.zero, size - new Vector2(8, 8)), color == Fern ? Finish.Lagoon : Finish.Glass);
            var button = rim.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            rim.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            title = Label("Texto", rim, "", Vector2.zero, size - new Vector2(24, 10), 35, Linen, true);
            return button;
        }

        private RectTransform CedarCard(string name, Transform parent, Vector2 at, Vector2 size)
        {
            RectTransform panel = Rect(name, parent, at, size);
            Plaque(panel, Finish.Hull);
            return panel;
        }

        private RawImage RoomLayer(string name, string key, Vector2 at, Vector2 size)
        {
            Texture2D source = StoryImage(HouseArt + key);
            var image = AddArt(Rect(name, _lodge, at, size), source, source != null ? Color.white : Color.clear);
            if (source != null) DrawCel(image, 0);
            return image;
        }

        private void CreateRoomLife()
        {
            _fire = RoomLayer("Llamas dibujadas", "Fire", new Vector2(-397, 708), new Vector2(43, 56));
            _springWater = RoomLayer("Caída dibujada", "Water", new Vector2(-303, 334), new Vector2(22, 30));
            _springSteam = RoomLayer("Vapor dibujado", "Steam", new Vector2(-374, 240), new Vector2(113, 159));
            _springSteam.color = new Color(1, .98f, .93f, .53f);
            _windowTint = AddArt(Rect("Hora de la ventana", _lodge, new Vector2(0, 593), new Vector2(402, 405)),
                StoryImage(HouseArt + "WindowLight"), Color.clear);
            _windowWater = RoomLayer("Cascada junto a la ventana", "Water", new Vector2(-45, 451), new Vector2(121, 83));
            _windowWater.color = _windowWater.texture == null ? Color.clear : new Color(.75f, .9f, 1, .37f);
            _bird = RoomLayer("Pájaro al otro lado", "Birds", new Vector2(140, 537), new Vector2(47, 47));
            _rug = AddArt(Rect("Tapete elegido", _lodge, new Vector2(0, -179), new Vector2(575, 183)), null, Color.clear);
            _roomDecor = AddArt(Rect("Decoración elegida", _lodge, new Vector2(356, 251), new Vector2(87, 106)), null, Color.clear);
            var floor = Rect("Suelo transitable", _lodge, new Vector2(0, -95), new Vector2(960, 387));
            var surface = floor.gameObject.AddComponent<Image>();
            surface.color = Color.clear;
            var input = floor.gameObject.AddComponent<LodgeFloorInput>();
            input.Room = _lodge;
            input.OnWalk = SetRoomDestination;
        }

        private void SetRoomDestination(Vector2 at)
        {
            _roomDestination = new Vector2(Mathf.Clamp(at.x, -373, 368), Mathf.Clamp(at.y + 48, -225, 42));
            _movePet = true;
            _roomWalkAge = 0;
        }

        private void CreateRoomControls()
        {
            var panel = CedarCard("Controles de la casa", _lodge, new Vector2(0, -548), new Vector2(925, 417));
            _petTab = CedarButton("Pestaña mascotas", panel, new Vector2(-222, 145), new Vector2(411, 78), Fern,
                () => ShowRoomTab(false), out var petTabLabel);
            petTabLabel.text = "Mascotas";
            _decorTab = CedarButton("Pestaña decoración", panel, new Vector2(222, 145), new Vector2(411, 78), Cedar,
                () => ShowRoomTab(true), out var decorTabLabel);
            decorTabLabel.text = "Decorar";
            _petTabFace = (Image)_petTab.targetGraphic;
            _decorTabFace = (Image)_decorTab.targetGraphic;

            _petControls = Rect("Acciones de las mascotas", panel, Vector2.zero, Vector2.zero);
            _petStatus = Label("Progreso de mascotas", _petControls, "", new Vector2(0, 45), new Vector2(824, 92), 34, Linen);
            CedarButton("Llamar a Capi", _petControls, new Vector2(-210, -47), new Vector2(380, 76), Fern,
                () => SetRoomDestination(new Vector2(-48, -245)), out var call);
            call.text = "Llamar a Capi";
            _petPlay = CedarButton("Jugar con el panda", _petControls, new Vector2(210, -47), new Vector2(380, 76), Fern, PlayWithPanda, out var play);
            play.text = "Jugar con el panda";
            CedarButton("Memoria de mascotas", _petControls, new Vector2(-210, -143), new Vector2(380, 75), Cedar, OpenMemory, out var memory);
            memory.text = "Juego de memoria";
            CedarButton("Ver cofre de la casa", _petControls, new Vector2(210, -143), new Vector2(380, 75), Cedar, OpenChest, out _lodgeDailyLabel);

            _decorControls = Rect("Personalizar la casa", panel, Vector2.zero, Vector2.zero);
            CedarButton("Cambiar tapete", _decorControls, new Vector2(0, 38), new Vector2(789, 73), Fern,
                () => { _profile.lodgeRug = (_profile.lodgeRug + 1) % RoomOptionCount; SaveRoom(); }, out _rugOption);
            CedarButton("Cambiar ventana", _decorControls, new Vector2(0, -53), new Vector2(789, 73), Fern,
                () => { _profile.lodgeWindow = (_profile.lodgeWindow + 1) % 3; SaveRoom(); }, out _windowOption);
            CedarButton("Cambiar adorno", _decorControls, new Vector2(0, -145), new Vector2(789, 73), Fern,
                () => { _profile.lodgeDecor = (_profile.lodgeDecor + 1) % 3; SaveRoom(); }, out _decorOption);
            CedarButton("Jardín desde cabaña", _lodge, new Vector2(-237, -835), new Vector2(437, 86), Cedar,
                OpenPetPark, out var stories);
            stories.text = "Jardín de mascotas";
            CedarButton("Juguetes de la cabaña", _lodge, new Vector2(237, -835), new Vector2(437, 86), Fern,
                () => OpenOrchardArcade(false), out var toys);
            toys.text = "Huerto de juegos";

            _roomStory = HubDestination("Historia del refugio", out var lore);
            AddClose("Cerrar historia", lore, 424, 470, () => _roomStory.gameObject.SetActive(false));
            Label("Título", lore, "La tripulación del Junco", new Vector2(-38, 414), new Vector2(774, 102), 59, Linen, true);
            AddV2Icon(lore, "UI/IconTeam", new Vector2(0, 261), new Vector2(155, 143));
            Label("Historia", lore,
                "Capi transportaba cartas entre islas cuando descubrió que los cristales de las termas mantenían a flote el archipiélago. El Arquero de Bambú y la Maga de Hielo se sumaron a su primera guardia.\n\n"
                + "El panda rojo llegó desde los bosques de montaña. Se acerca a la casa cuando demuestras que puedes cuidar del refugio.",
                new Vector2(0, -89), new Vector2(778, 470), 37, Linen);
            ShowRoomTab(false);
        }

        private void OpenRoomStory()
        {
            _roomStory.SetAsLastSibling();
            _roomStory.gameObject.SetActive(true);
        }

        private void ShowRoomTab(bool decorate)
        {
            _petControls.gameObject.SetActive(!decorate);
            _decorControls.gameObject.SetActive(decorate);
            Glaze(_petTabFace, decorate ? Finish.Glass : Finish.Lagoon);
            Glaze(_decorTabFace, decorate ? Finish.Lagoon : Finish.Glass);
        }

        private void SaveRoom()
        {
            ApplyRoomLayout();
            SaveProfile();
        }

        private void ApplyRoomLayout()
        {
            int rug = Mathf.Clamp(_profile.lodgeRug, 0, 3);
            int window = Mathf.Clamp(_profile.lodgeWindow, 0, 2);
            int decor = Mathf.Clamp(_profile.lodgeDecor, 0, 2);
            _rug.texture = StoryImage(HouseArt + "Rug" + rug);
            _rug.color = rug == 0 || _rug.texture == null ? Color.clear : Color.white;
            _roomDecor.texture = decor == 0 ? null : V2Tex(decor == 1 ? "Props/PropCrystalRock" : "Props/PropLantern");
            _roomDecor.color = _roomDecor.texture == null ? Color.clear : Color.white;
            _windowTint.color = window == 0 || _windowTint.texture == null ? Color.clear :
                window == 1 ? new Color(.73f, .85f, 1f, .54f) : new Color(1f, .61f, .31f, .44f);
            _rugOption.text = "Tapete · " + (rug switch { 1 => "Helechos", 2 => "Nieve", 3 => "Rayas", _ => "Clásico" });
            _windowOption.text = "Ventana · " + (window == 1 ? "Luna" : window == 2 ? "Atardecer" : "Bosque");
            _decorOption.text = "Adorno · " + (decor == 1 ? "Cristal" : decor == 2 ? "Farol" : "Clásico");
        }

        private static void DrawCel(RawImage art, int index)
        {
            if (art == null || art.texture == null) return;
            index %= 12;
            const float cellW = .25f;
            const float cellH = 1f / 3f;
            float px = .5f / art.texture.width, py = .5f / art.texture.height;
            art.uvRect = new UnityEngine.Rect(index % 4 * cellW + px, (2 - index / 4) * cellH + py, cellW - 2 * px, cellH - 2 * py);
        }

        private void AnimateRoomLife(float now)
        {
            DrawCel(_fire, (int)(now * 12));
            DrawCel(_springWater, (int)(now * 14));
            DrawCel(_windowWater, (int)(now * 11) + 4);
            DrawCel(_springSteam, (int)(now * 7));
            float flight = Mathf.Repeat(now, 8.4f);
            _bird.gameObject.SetActive(flight < 2.1f && _bird.texture != null);
            if (flight < 2.1f)
            {
                _bird.rectTransform.anchoredPosition = new Vector2(-139 + flight * 129, 551 + 19 * Mathf.Sin(2.7f * flight));
                DrawCel(_bird, (int)(now * 15));
            }
        }

        private bool AdvanceRoomPet(float dt)
        {
            if (!_movePet) return false;
            var node = _lodgeMascot.rectTransform;
            Vector2 at = node.anchoredPosition;
            Vector2 next = Vector2.MoveTowards(at, _roomDestination, 310 * dt);
            if (Mathf.Abs(next.x - at.x) > .01f)
                node.localScale = new Vector3(next.x > at.x ? 1 : -1, 1, 1);
            node.anchoredPosition = next;
            _roomWalkAge += dt;
            var strip = _stripLib.Get("mascot_walk");
            if (strip != null)
                Animation.FrameStripLibrary.ApplyLoop(_lodgeMascot, strip, _roomWalkAge, 9);
            if (next == _roomDestination) _movePet = false;
            return true;
        }

        private void CreatePortalCels()
        {
            FlightIcon(_crystal, 13, Vector2.zero, 116);
            foreach (var shrine in _gateShrines) FlightIcon(shrine, 13, Vector2.zero, 112);
            _portalAtlas = StoryImage(HouseArt + "Portal");
            if (_portalAtlas == null) return;
            _portalCels = new RawImage[6];
            _portalCels[0] = AddArt(Rect("Vórtice del portal", _portal, Vector2.zero, Vector2.one * 106), _portalAtlas, Color.white);
            for (int i = 0; i < 2; i++)
                _portalCels[i + 1] = AddArt(Rect("Vórtice de torre", _gatePortals[i], Vector2.zero, Vector2.one * 114), _portalAtlas, Color.white);
            for (int i = 0; i < 3; i++)
                _portalCels[i + 3] = AddArt(Rect("Vórtice frontal", _frontlinePortals[i], Vector2.zero, Vector2.one * 100), _portalAtlas, Color.white);
        }

        private void AnimatePortalCels()
        {
            if (!_playing || _portalCels == null) return;
            for (int i = 0; i < _portalCels.Length; i++)
                DrawCel(_portalCels[i], (int)(_matchClock * 12) + i * 2);
        }
    }
}

