using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Commercial illustrated UI kit, brand palette (Novvin x Aguas de Junco),
    /// 9-slice wood/indigo panels, glossy beveled buttons, rarity frames & rank stars.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private const string V2 = "CapyV2/";

        // Harmonized Novvin + Capy Brand Palette
        private static readonly Color NovvinAqua = new Color32(100, 242, 222, 255);
        private static readonly Color NovvinAzure = new Color32(55, 140, 230, 255);
        private static readonly Color NovvinViolet = new Color32(142, 65, 243, 255);
        private static readonly Color NovvinNavy = new Color32(5, 37, 91, 255);
        private static readonly Color Parchment = new Color32(253, 241, 214, 255);
        private static readonly Color PlumInk = new Color32(8, 30, 49, 255);
        private static readonly Color GoldStar = new Color32(255, 204, 68, 255);
        private static readonly Color RarityCommon = new Color32(111, 168, 114, 255);
        private static readonly Color RarityRare = new Color32(55, 140, 230, 255);
        private static readonly Color RarityEpic = new Color32(155, 77, 255, 255);
        private static readonly Color RarityLegendary = new Color32(255, 183, 43, 255);

        private readonly Dictionary<string, Texture2D> _v2Textures = new Dictionary<string, Texture2D>(48);
        private readonly Dictionary<string, Sprite> _v2Sprites = new Dictionary<string, Sprite>(16);

        private Texture2D V2Tex(string relPath)
        {
            if (!_v2Textures.TryGetValue(relPath, out Texture2D tex))
                _v2Textures[relPath] = tex = Resources.Load<Texture2D>(V2 + relPath);
            return tex;
        }

        private Sprite V2NineSlice(string uiKey, Vector4 border)
        {
            if (_v2Sprites.TryGetValue(uiKey, out Sprite sp)) return sp;
            sp = Resources.Load<Sprite>(V2 + "UI/" + uiKey);
            if (sp == null)
            {
                Texture2D tex = V2Tex("UI/" + uiKey);
                if (tex != null)
                {
                    Vector4 clamped = new Vector4(
                        Mathf.Min(border.x, tex.width * 0.42f),
                        Mathf.Min(border.y, tex.height * 0.42f),
                        Mathf.Min(border.z, tex.width * 0.42f),
                        Mathf.Min(border.w, tex.height * 0.42f));
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f,
                        100f, 0, SpriteMeshType.FullRect, clamped);
                }
            }
            _v2Sprites[uiKey] = sp;
            return sp;
        }

        private static Color RarityColor(string rarity) => rarity switch
        {
            "Rare" => RarityRare,
            "Epic" => RarityEpic,
            "Mythic" => NovvinAqua,
            "Legendary" => RarityLegendary,
            _ => RarityCommon
        };

        private static string RarityEs(string rarity) => rarity switch
        {
            "Rare" => "RARO",
            "Epic" => "ÉPICO",
            "Mythic" => "MÍTICO",
            "Legendary" => "LEGENDARIO",
            _ => "COMÚN"
        };

        private Image IllustratedPanel(RectTransform frame, bool wooden)
            => Surface(frame, wooden ? new Color32(34, 69, 86, 255) : FlightInk);

        private Image IllustratedCardSurface(RectTransform frame, bool featured, bool indigoModal = false)
        {
            var face = Surface(frame, indigoModal ? FlightInk : featured
                ? new Color32(23, 76, 96, 251) : new Color32(19, 53, 76, 246));
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(2,19,38,115);
            shadow.effectDistance = new Vector2(0,-5);
            return face;
        }

        private string ButtonSkinFor(Color tint)
        {
            if (tint == Clay) return "BtnCoral";
            if (tint == Moss) return "BtnJade";
            if (tint == Saffron) return "BtnGold";
            return "BtnMagic";
        }

        private static Color FlightTint(string key) => key switch
        {
            "BtnGold" => FlightSun,
            "BtnJade" => new Color32(0, 119, 120, 255),
            "BtnCoral" => new Color32(209, 66, 38, 255),
            "TabInactive" => new Color32(31, 59, 82, 255),
            _ => new Color32(23, 89, 128, 255)
        };

        private Image IllustratedButtonSurface(RectTransform frame, Color tint)
        {
            var face = Surface(frame, FlightTint(ButtonSkinFor(tint)));
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(3, 24, 39, 164);
            shadow.effectDistance = new Vector2(0, -5);
            face.raycastTarget = true;
            return face;
        }

        private void ApplyButtonSkin(Button button, string uiKey, Color? tint = null, bool darkText = false)
        {
            if (button == null) return;
            button.transition = Selectable.Transition.None;
            if (button.targetGraphic is Image img)
            {
                img.sprite = RoundedSurface();
                img.type = Image.Type.Sliced;
                img.color = FlightTint(uiKey) * (tint ?? Color.white);
                img.CrossFadeColor(Color.white, 0f, true, true);
            }
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null) SetButtonLabelContrast(label, darkText || uiKey == "BtnGold");
        }

        private void SetButtonLabelContrast(Text label, bool darkText)
        {
            if (label == null) return;
            label.color = darkText ? PlumInk : Cream;
            var outline = label.GetComponent<Outline>();
            if (darkText)
            {
                if (outline != null) outline.enabled = false;
            }
            else
            {
                if (outline == null) outline = label.gameObject.AddComponent<Outline>();
                outline.enabled = true;
                outline.effectColor = PlumInk;
                outline.effectDistance = new Vector2(2, -2);
            }
        }

        private void ApplyTabStyle(Button tab, bool active)
        {
            if (tab == null) return;
            tab.transition = Selectable.Transition.None;
            ApplyButtonSkin(tab, active ? "BtnGold" : "TabInactive", Color.white, darkText: active);
        }

        private RectTransform AddHeaderRibbon(Transform parent, string title, Vector2 at, Vector2 size, int fontSize = 52)
        {
            var holder = Rect("Cinta " + title, parent, at, size);
            Surface(Rect("Distintivo", holder, new Vector2(-size.x * .46f,0),new Vector2(12,size.y*.58f)), FlightSun);
            var lbl = Label("Título", holder, title.ToUpperInvariant(), new Vector2(size.x*.04f, 0),
                new Vector2(size.x * .9f, size.y), fontSize + 14, Cream, true);
            lbl.font = _flightFont;
            lbl.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(lbl, PlumInk, 2);
            return holder;
        }

        private void AddPreviewFrame(RawImage preview, Color? rimColor = null)
        {
            if (preview == null) return;
            var outline = preview.gameObject.GetComponent<Outline>() ?? preview.gameObject.AddComponent<Outline>();
            outline.effectColor = rimColor ?? new Color32(228, 178, 84, 240);
            outline.effectDistance = new Vector2(3, -3);
            var shadow = preview.gameObject.GetComponent<Shadow>() ?? preview.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.03f, 0.12f, 0.62f);
            shadow.effectDistance = new Vector2(0, -6);
        }

        private void AddRarityPortraitBadge(Transform parent, string rarity, Vector2 at, Vector2 size)
        {
            string key = rarity switch
            {
                "Legendary" or "Mythic" => "CardFrameLegendary",
                "Epic" => "CardFrameEpic",
                "Rare" => "CardFrameRare",
                _ => "CardFrameCommon"
            };
            Texture2D tex = V2Tex("UI/" + key);
            if (tex == null) return;
            var frame = Rect("MarcoRareza", parent, at, size);
            // Common & Epic frames are hollow overlays; Rare & Legendary have deep painted velvet interiors.
            if (rarity == "Common" || rarity == "Epic")
            {
                Vector2 bgSize = rarity == "Epic"
                    ? new Vector2(size.x * 0.70f, size.y * 0.66f)
                    : size * 0.80f;
                var bg = AddArt(Rect("FondoRareza", frame, Vector2.zero, bgSize), null,
                    rarity == "Epic" ? new Color32(42, 24, 68, 245) : new Color32(26, 36, 54, 245));
                bg.raycastTarget = false;
            }
            var art = AddArt(frame, tex, Color.white);
            art.raycastTarget = false;
        }

        private Texture2D IconTextureFor(Sigil shape) => shape switch
        {
            Sigil.Coin => V2Tex("UI/IconCoin"),
            Sigil.Gem => V2Tex("UI/IconGem"),
            Sigil.Heart => V2Tex("UI/IconHeart"),
            Sigil.Spark => V2Tex("UI/IconMana"),
            Sigil.Shield => V2Tex("UI/IconTeam"),
            Sigil.Map => V2Tex("UI/IconMap"),
            Sigil.Chest => V2Tex("Props/PropChest"),
            _ => null
        };

        private static void FitAspect(RawImage img)
        {
            if (img == null || img.texture == null || img.texture.height <= 0) return;
            Vector2 box = img.rectTransform.sizeDelta;
            float aspect = img.texture.width / (float)img.texture.height;
            if (box.x / Mathf.Max(1f, box.y) > aspect)
                img.rectTransform.sizeDelta = new Vector2(box.y * aspect, box.y);
            else
                img.rectTransform.sizeDelta = new Vector2(box.x, box.x / Mathf.Max(0.05f, aspect));
        }

        private RawImage AddV2Icon(Transform parent, string iconPath, Vector2 at, Vector2 size)
        {
            Texture2D tex = V2Tex(iconPath);
            if (tex == null) return null;
            var img = AddArt(Rect(iconPath, parent, at, size), tex, Color.white);
            FitAspect(img);
            return img;
        }

        private void AddLabelOutline(Text label, Color outlineColor, int dist = 2)
        {
            if (label == null) return;
            var outline = label.gameObject.GetComponent<Outline>() ?? label.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(dist, -dist);
        }

        /// <summary>
        /// Commercial 3-layer fantasy portrait medallion: dark PlumInk drop contour,
        /// dynamic metallic/rarity/NOVVIN rim, deep indigo velvet well, portrait slot,
        /// and optional corner level/evolution crest pill.
        /// </summary>
        private RectTransform CreateStudioMedallion(string name, Transform parent, Vector2 at, float size,
            Color rimColor, out Image rimRing, out RectTransform portraitSlot, out Text crestBadge,
            bool showCrest = false)
        {
            var outer = Rect(name, parent, at, Vector2.one * size);
            var outerInk = Surface(outer, PlumInk);
            outerInk.raycastTarget = false;
            var drop = outer.gameObject.AddComponent<Shadow>();
            drop.effectColor = new Color(0.04f, 0.02f, 0.10f, 0.68f);
            drop.effectDistance = new Vector2(0, -Mathf.Clamp(size * 0.04f, 3f, 8f));

            float rimThickness = Mathf.Clamp(size * 0.055f, 4f, 10f);
            var rimRect = Rect("Aro medallón", outer, Vector2.zero, Vector2.one * (size - rimThickness));
            rimRing = Surface(rimRect, rimColor);
            rimRing.raycastTarget = false;

            float wellSize = size - rimThickness * 2.35f;
            var wellRect = Rect("Fondo medallón", outer, Vector2.zero, Vector2.one * wellSize);
            var well = Surface(wellRect, new Color32(22, 19, 49, 255));
            well.raycastTarget = false;

            var innerGlow = Surface(Rect("Brillo superior medallón", wellRect,
                new Vector2(0, wellSize * 0.36f), new Vector2(wellSize * 0.68f, Mathf.Max(3f, size * 0.025f))),
                new Color(1f, 0.96f, 0.84f, 0.16f));
            innerGlow.raycastTarget = false;

            portraitSlot = Rect("Retrato medallón", wellRect, Vector2.zero, Vector2.one * (wellSize - Mathf.Clamp(size * 0.06f, 4f, 12f)));

            crestBadge = null;
            if (showCrest)
            {
                float bw = Mathf.Clamp(size * 0.44f, 52f, 102f);
                float bh = Mathf.Clamp(size * 0.19f, 24f, 40f);
                var badge = Rect("Insignia medallón", outer,
                    new Vector2(size * 0.25f, -size * 0.39f), new Vector2(bw, bh));
                var badgeBg = Surface(badge, new Color32(25, 22, 54, 248));
                badgeBg.raycastTarget = false;
                var badgeRim = badge.gameObject.AddComponent<Outline>();
                badgeRim.effectColor = GoldStar;
                badgeRim.effectDistance = new Vector2(2, -2);
                crestBadge = Label("Texto insignia", badge, "", Vector2.zero, new Vector2(bw - 8f, bh - 2f),
                    Mathf.RoundToInt(Mathf.Clamp(bh * 0.64f, 16f, 24f)), GoldStar, true);
                crestBadge.resizeTextMinSize = 13;
                crestBadge.verticalOverflow = VerticalWrapMode.Overflow;
                AddLabelOutline(crestBadge, PlumInk, 1);
            }
            return outer;
        }

        private Image StyleBeveledSurface(RectTransform frame, Color fill, Color border, int shadowY = -6)
        {
            var face = Surface(frame, fill);
            var outline = frame.gameObject.GetComponent<Outline>() ?? frame.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(3, -3);
            var shadow = frame.gameObject.GetComponent<Shadow>() ?? frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.03f, 0.12f, 0.60f);
            shadow.effectDistance = new Vector2(0, shadowY);
            Vector2 size = frame.sizeDelta;
            if (size.x > 64f && size.y > 44f)
            {
                var sheen = Surface(Rect("Reflejo superior", frame,
                    new Vector2(0, size.y * 0.40f), new Vector2(Mathf.Max(32f, size.x - 42f), 4f)),
                    new Color(1f, 0.94f, 0.80f, 0.22f));
                sheen.raycastTarget = false;
            }
            return face;
        }

        private void UpdateUnitRankVisual(UnitView slot, Grid.GridUnitInstance unit, Data.UnitCatalogEntry stats)
        {
            if (slot.RankStarsRoot == null)
            {
                slot.RankStarsRoot = Rect("Estrellas de rango", slot.Art.transform.parent, new Vector2(0, -50), new Vector2(154, 30));
                slot.StarIcons = new RawImage[6];
                Texture2D starTex = V2Tex("UI/IconStar");
                for (int s = 0; s < 6; s++)
                {
                    var st = AddArt(Rect("Estrella " + s, slot.RankStarsRoot, Vector2.zero, new Vector2(24, 24)), starTex, GoldStar);
                    st.gameObject.SetActive(false);
                    slot.StarIcons[s] = st;
                }
            }
            if (slot.RarityRing == null)
            {
                slot.RarityRing = AddArt(Rect("Aura rareza", slot.Art.transform.parent, new Vector2(0, -16), new Vector2(154, 96)),
                    _pulseTexture ?? CreateRingTexture(), Color.clear);
                slot.RarityRing.transform.SetSiblingIndex(1);
            }

            if (unit == null)
            {
                for (int s = 0; s < 6; s++) slot.StarIcons[s].gameObject.SetActive(false);
                slot.RarityRing.color = Color.clear;
                if (slot.SynergyBadge != null) slot.SynergyBadge.gameObject.SetActive(false);
                return;
            }

            Color rColor = RarityColor(stats?.rarity ?? "Common");
            rColor.a = 0.72f;
            slot.RarityRing.color = rColor;

            int count = Mathf.Clamp(unit.rank, 1, 6);
            float spacing = count <= 4 ? 24f : 21f;
            float startX = -0.5f * (count - 1) * spacing;
            for (int s = 0; s < 6; s++)
            {
                bool active = s < count;
                slot.StarIcons[s].gameObject.SetActive(active);
                if (active)
                    slot.StarIcons[s].rectTransform.anchoredPosition = new Vector2(startX + s * spacing, 0);
            }
        }
    }

    /// <summary>
    /// Responsive tactile button motion supporting Hover, Pressed, and Disabled states.
    /// </summary>
    internal sealed class EnhancedButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private Button _button;
        private float _scale = 1f, _velocity;
        private bool _pressed;
        private bool _hovered;

        internal void Initialize(Button button) => _button = button;

        private void Update()
        {
            bool interactable = _button != null && _button.interactable;
            float target = !interactable ? 0.985f : _pressed ? 0.935f : _hovered ? 1.035f : 1f;
            if (Mathf.Abs(_scale - target) < 0.001f && Mathf.Abs(_velocity)<.01f) return;
            float dt = Mathf.Min(.033f,Time.unscaledDeltaTime);
            _velocity += (target - _scale)*540*dt;
            _velocity *= Mathf.Exp(-19*dt);
            _scale += _velocity*dt;
            transform.localScale = Vector3.one * _scale;
        }

        private void OnDisable()
        {
            _pressed = false;
            _hovered = false;
            _velocity = 0;
            _scale = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = _button != null && _button.interactable;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;
        public void OnPointerEnter(PointerEventData eventData) => _hovered = _button != null && _button.interactable;
        public void OnPointerExit(PointerEventData eventData) { _pressed = false; _hovered = false; }
    }
}
