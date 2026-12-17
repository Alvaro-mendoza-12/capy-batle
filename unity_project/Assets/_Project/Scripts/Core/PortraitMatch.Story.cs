using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private const string Story = "CapyStory/";
        private static readonly Color PlumTrim = new Color32(130, 94, 146, 255);
        private static readonly Color Peach = new Color32(255, 174, 161, 255);
        private static readonly Color Lilac = new Color32(213, 190, 251, 255);
        private static readonly Color Night = new Color32(32, 25, 49, 255);
        private readonly Dictionary<string, Texture2D> _storyImages = new Dictionary<string, Texture2D>();
        private readonly Dictionary<Sigil, Texture2D> _sigils = new Dictionary<Sigil, Texture2D>();
        private RectTransform _settingsPanel;
        private Texture2D _groundShadow, _runeStone;

        private enum Sigil { Coin, Gem, Heart, Spark, Shield, Map, Chest }

        private Texture2D StoryImage(string key)
        {
            if (!_storyImages.TryGetValue(key, out Texture2D image))
                _storyImages.Add(key, image = Resources.Load<Texture2D>(Story + key));
            return image;
        }

        private Texture2D HeroPortrait(string id) => StoryImage("Heroes/" + id);

        private RectTransform FramedPlate(string name, Transform parent, Vector2 at, Vector2 size, Color fill, Color trim)
        {
            var frame = Rect(name, parent, at, size);
            bool useWood = fill == Parchment;
            if (IllustratedPanel(frame, useWood) != null)
            {
                var shadow = frame.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.08f, 0.04f, 0.14f, 0.58f);
                shadow.effectDistance = new Vector2(0, -8);
                return frame;
            }
            var fallback = Plate(name, parent, at, size, Night);
            Destroy(frame.gameObject);
            Surface(Rect("Borde", fallback, Vector2.zero, size - Vector2.one * 8), trim);
            Surface(Rect("Interior", fallback, Vector2.zero, size - Vector2.one * 19), fill);
            return fallback;
        }

        private Text OutlinedTitle(string name, Transform parent, string message, Vector2 position, Vector2 size, int font, Color color)
        {
            Text text = Label(name, parent, message, position, size, font, color, true);
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Night;
            shadow.effectDistance = new Vector2(2, -10);
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Night;
            outline.effectDistance = new Vector2(4, -4);
            return text;
        }

        private Text ResourceChip(string name, Transform parent, Vector2 position, float width, Sigil sigil, Color accent)
        {
            var chip = FramedPlate(name, parent, position, new Vector2(width, 82), Ink, NovvinAqua);
            if (sigil == Sigil.Spark) _vial = FlightIcon(chip,15,new Vector2(-width * .5f + 46,0),64);
            else AddSigil(chip, sigil, new Vector2(-width * .5f + 46, 0), 58, accent);
            var lbl = Label(name, chip, "", new Vector2(24, 1), new Vector2(width - 96, 68), 40, Cream, true);
            AddLabelOutline(lbl, PlumInk, 2);
            return lbl;
        }

        private Button NavButton(string name, string message, RectTransform nav, float x, Sigil symbol, UnityEngine.Events.UnityAction action)
        {
            Button button = MakeButton(name, nav, new Vector2(x, 2), new Vector2(226, 110), DeepTeal, action, out var title);
            title.text = message;
            title.rectTransform.anchoredPosition = new Vector2(0, -32);
            title.rectTransform.sizeDelta = new Vector2(204, 42);
            title.fontSize = title.resizeTextMaxSize = 31;
            if (symbol == Sigil.Spark)
                AddV2Icon(button.transform, "UI/IconFestival", new Vector2(0, 18), new Vector2(56, 56));
            else if (symbol == Sigil.Chest)
                AddV2Icon(button.transform, "UI/IconShop", new Vector2(0, 18), new Vector2(60, 54));
            else
                AddSigil(button.transform, symbol, new Vector2(0, 18), 58, Saffron);
            return button;
        }

        private void AddSigil(Transform parent, Sigil shape, Vector2 at, float size, Color color)
        {
            Texture2D v2Icon = IconTextureFor(shape);
            if (v2Icon != null)
            {
                var img = AddArt(Rect(shape.ToString(), parent, at, Vector2.one * size), v2Icon,
                    new Color(1f, 1f, 1f, color.a));
                FitAspect(img);
                return;
            }
            if (!_sigils.TryGetValue(shape, out Texture2D texture))
            {
                const int pixels = 40;
                var data = new Color32[pixels * pixels];
                for (int y = 0; y < pixels; y++)
                {
                    for (int x = 0; x < pixels; x++)
                    {
                        float u = (x + .5f) / (pixels * .5f) - 1;
                        float v = (y + .5f) / (pixels * .5f) - 1;
                        float a = Mathf.Abs(u), b = Mathf.Abs(v);
                        bool draw = shape switch
                        {
                            Sigil.Coin => u * u + v * v < .77f && (u * u + v * v > .46f || a + b < .37f),
                            Sigil.Gem => a / .86f + b < 1 && (b > .11f || a < .07f || u < -.25f),
                            Sigil.Heart => v > 0
                                ? (a - .40f) * (a - .40f) + (v - .29f) * (v - .29f) < .18f
                                : a < .81f * (1 + v / .86f),
                            Sigil.Spark => (a + b < .86f && a * b < .10f) || (u > .49f && v > .39f && u + v < 1.34f),
                            Sigil.Shield => b < .78f && a < .68f * Mathf.Min(1, (v + .88f) * 1.35f) &&
                                (a + b > .47f || a < .06f || b < .065f),
                            Sigil.Map => a < .80f && Mathf.Abs(v + Mathf.Sin(u * 5.5f) * .17f) < .56f &&
                                Mathf.Abs(a - .25f) > .064f,
                            Sigil.Chest => a < .82f && b < .56f && (v > .14f || v < -.03f || a < .14f) &&
                                (v > -.2f || a > .09f),
                            _ => false
                        };
                        data[y * pixels + x] = draw
                            ? new Color32(255, 255, 255, 255)
                            : new Color32(255, 255, 255, 0);
                    }
                }
                texture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                texture.SetPixels32(data);
                texture.Apply(false, true);
                _sigils.Add(shape, texture);
            }
            AddArt(Rect(shape.ToString(), parent, at, Vector2.one * size), texture, color);
        }

        private void CreateRuneSeat(RectTransform slot)
        {
            if (_runeStone == null)
            {
                const int size = 100;
                var paint = new Color32[size * size];
                Color32 border = new Color32(11, 56, 70, 255);
                Color32 shade = new Color32(19, 74, 83, 255);
                Color32 rim = new Color32(148, 230, 203, 255);
                Color32 surface = new Color32(31, 97, 107, 255);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + .5f) / (size * .5f) - 1;
                        float dy = (y + .5f) / (size * .5f) - 1;
                        float radius = Mathf.Sqrt(dx*dx + dy*dy);
                        bool rune = Mathf.Cos(Mathf.Atan2(dy,dx)*12) > .78f;
                        paint[y * size + x] = radius switch
                        {
                            > .98f => new Color32(0,0,0,0),
                            > .93f => border,
                            > .86f => dy>-.38f ? new Color32(248,211,128,255) : shade,
                            > .72f => rune ? rim : surface,
                            > .68f => rim,
                            _ => new Color32(15,57,74,189)
                        };
                    }
                }
                _runeStone = new Texture2D(size, size, TextureFormat.RGBA32, false);
                _runeStone.SetPixels32(paint);
                _runeStone.Apply(false, true);
            }
            var stoneImg = AddArt(Rect("Piedra de colocación", slot, new Vector2(0, -8), new Vector2(142, 105)), _runeStone, new Color(1f, 1f, 1f, 0.92f));
            _seatStones.Add(stoneImg);
            Label("Puesto",slot,"+", new Vector2(0,-10), new Vector2(54,58),38,new Color(1,1,1,.52f),true);
        }

        private RawImage GroundShadow(Transform parent, float width)
        {
            if (_groundShadow == null)
            {
                const int size = 48;
                var alpha = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float edge = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * (size / 2f)) / (size / 2f);
                        alpha[y * size + x] = new Color32(255, 255, 255, (byte)(255 * (1 - Mathf.SmoothStep(.17f, 1, edge))));
                    }
                }
                _groundShadow = new Texture2D(size, size, TextureFormat.RGBA32, false);
                _groundShadow.SetPixels32(alpha);
                _groundShadow.Apply(false, true);
            }
            return AddArt(Rect("Sombra suave", parent, Vector2.zero, new Vector2(width * .83f, width * .22f)),
                _groundShadow, new Color(.24f, .13f, .20f, .62f));
        }

        private void CreateSettings()
        {
            CreateEnhancedSettings();
        }

        private void OpenSettings()
        {
            RefreshAccountSettingsView();
            _settingsPanel.SetAsLastSibling();
            _settingsPanel.gameObject.SetActive(true);
        }
    }

    internal sealed class ButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button _button;
        private float _scale = 1;
        private bool _pressed;

        internal void Initialize(Button button) => _button = button;

        private void Update()
        {
            float target = _pressed ? .955f : 1;
            if (Mathf.Abs(_scale - target) < .001f) return;
            _scale = Mathf.MoveTowards(_scale, target, Time.unscaledDeltaTime * .60f);
            transform.localScale = Vector3.one * _scale;
        }

        private void OnDisable()
        {
            _pressed = false;
            _scale = 1;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = _button.interactable;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;
        public void OnPointerExit(PointerEventData eventData) => _pressed = false;
    }

    internal sealed class ModalMotion : MonoBehaviour
    {
        private CanvasGroup _fade;
        private RectTransform _panel;
        private float _age;

        internal void Initialize(RectTransform panel)
        {
            _panel = panel;
            _fade = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            _age = 0;
            if (_fade != null) _fade.alpha = 0;
        }

        private void Update()
        {
            if (_fade == null || _age >= .22f) return;
            _age = Mathf.Min(.22f, _age + Time.unscaledDeltaTime);
            float eased = Mathf.SmoothStep(0, 1, _age / .22f);
            _fade.alpha = eased;
            _panel.localScale = Vector3.one * Mathf.Lerp(.96f, 1, eased);
        }
    }
}
