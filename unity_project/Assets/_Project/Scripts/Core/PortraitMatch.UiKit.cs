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
        private static readonly Color NovvinAqua = new Color32(37, 241, 216, 255);
        private static readonly Color NovvinAzure = new Color32(55, 140, 230, 255);
        private static readonly Color NovvinViolet = new Color32(142, 65, 243, 255);
        private static readonly Color NovvinNavy = new Color32(5, 37, 91, 255);
        private static readonly Color Parchment = new Color32(253, 241, 214, 255);
        private static readonly Color PlumInk = new Color32(44, 28, 58, 255);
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
            "Legendary" => RarityLegendary,
            _ => RarityCommon
        };

        private static string RarityEs(string rarity) => rarity switch
        {
            "Rare" => "RARO",
            "Epic" => "ÉPICO",
            "Legendary" => "LEGENDARIO",
            _ => "COMÚN"
        };

        private Image IllustratedPanel(RectTransform frame, bool wooden)
        {
            Sprite sp = V2NineSlice(wooden ? "PanelWood" : "PanelIndigo", new Vector4(52, 52, 52, 52));
            if (sp == null) return null;
            var img = frame.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            float minDim = Mathf.Min(frame.sizeDelta.x, frame.sizeDelta.y);
            img.pixelsPerUnitMultiplier = minDim < 72f ? 2.85f
                : minDim < 105f ? 2.25f
                : minDim < 165f ? 1.75f
                : minDim < 280f ? 1.38f
                : 1.12f;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        private Image IllustratedCardSurface(RectTransform frame, bool featured, bool indigoModal = false)
        {
            string key = indigoModal ? "PanelIndigo" : featured ? "PanelFeatured" : "PanelCard";
            Vector4 border = indigoModal ? new Vector4(52, 52, 52, 52)
                : featured ? new Vector4(58, 58, 58, 58)
                : new Vector4(42, 42, 42, 42);
            Sprite sp = V2NineSlice(key, border);
            if (sp == null) sp = V2NineSlice("PanelIndigo", new Vector4(52, 52, 52, 52));
            if (sp == null) return null;

            var img = frame.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            float minDim = Mathf.Min(frame.sizeDelta.x, frame.sizeDelta.y);
            if (indigoModal)
            {
                img.pixelsPerUnitMultiplier = minDim < 72f ? 2.85f
                    : minDim < 105f ? 2.25f
                    : minDim < 165f ? 1.75f
                    : minDim < 280f ? 1.38f
                    : 1.08f;
            }
            else if (featured)
            {
                img.pixelsPerUnitMultiplier = minDim < 110f ? 2.35f
                    : minDim < 175f ? 1.75f
                    : minDim < 280f ? 1.38f
                    : 1.12f;
            }
            else
            {
                img.pixelsPerUnitMultiplier = minDim < 92f ? 2.15f
                    : minDim < 155f ? 1.65f
                    : minDim < 250f ? 1.32f
                    : 1.10f;
            }
            img.color = Color.white;
            img.raycastTarget = false;
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.03f, 0.11f, 0.54f);
            shadow.effectDistance = new Vector2(0, indigoModal ? -10 : -6);
            return img;
        }

        private string ButtonSkinFor(Color tint)
        {
            if (tint == Clay) return "BtnCoral";
            if (tint == Moss) return "BtnJade";
            if (tint == Saffron) return "BtnGold";
            return "BtnMagic";
        }

        private Image IllustratedButtonSurface(RectTransform frame, Color tint)
        {
            string key = ButtonSkinFor(tint);
            Sprite sp = V2NineSlice(key, new Vector4(48, 34, 48, 34));
            if (sp == null) return null;
            var img = frame.gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            float minDim = Mathf.Min(frame.sizeDelta.x, frame.sizeDelta.y);
            img.pixelsPerUnitMultiplier = minDim < 78f ? 1.80f
                : minDim < 102f ? 1.38f
                : 1.12f;
            img.color = Color.white;
            img.raycastTarget = true;
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.11f, 0.06f, 0.18f, 0.55f);
            shadow.effectDistance = new Vector2(0, -6);
            return img;
        }

        private void ApplyButtonSkin(Button button, string uiKey, Color? tint = null, bool darkText = false)
        {
            if (button == null) return;
            button.transition = Selectable.Transition.None;
            var img = button.targetGraphic as Image;
            if (img != null)
            {
                Vector4 border = uiKey == "TabInactive"
                    ? new Vector4(44, 28, 44, 28)
                    : new Vector4(48, 34, 48, 34);
                Sprite sp = V2NineSlice(uiKey, border);
                if (sp != null)
                {
                    img.sprite = sp;
                    img.type = Image.Type.Sliced;
                    var rt = button.GetComponent<RectTransform>();
                    float minDim = rt != null ? Mathf.Min(rt.sizeDelta.x, rt.sizeDelta.y) : 90f;
                    img.pixelsPerUnitMultiplier = minDim < 78f ? 1.80f
                        : minDim < 102f ? 1.38f
                        : 1.12f;
                }
                img.color = tint ?? Color.white;
                img.CrossFadeColor(Color.white, 0f, true, true);
            }
            Text lbl = button.GetComponentInChildren<Text>(true);
            if (lbl != null) SetButtonLabelContrast(lbl, darkText);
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
            Texture2D ribbonTex = V2Tex("UI/HeaderRibbon");
            if (ribbonTex != null)
            {
                var bg = AddArt(holder, ribbonTex, Color.white);
                bg.raycastTarget = false;
                var sh = holder.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.04f, 0.02f, 0.10f, 0.62f);
                sh.effectDistance = new Vector2(0, -7);
            }
            else
            {
                IllustratedCardSurface(holder, true, false);
            }
            var lbl = Label("Título", holder, title, new Vector2(0, 6), new Vector2(size.x * 0.72f, size.y * 0.68f),
                fontSize, Cream, true);
            AddLabelOutline(lbl, PlumInk, 3);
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
                "Legendary" => "CardFrameLegendary",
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

        internal static string ClassBadgeKey(string heroClass)
        {
            if (string.IsNullOrEmpty(heroClass)) return "Tirador";
            string lower = heroClass.Trim().ToLowerInvariant();
            if (lower.Contains("artillero")) return "Artillero";
            if (lower.Contains("conjurador")) return "Conjurador";
            if (lower.Contains("guard")) return "Guardian";
            if (lower.Contains("bardo")) return "Bardo";
            if (lower.Contains("alquim")) return "Alquimista";
            return "Tirador";
        }

        private Texture2D ClassBadgeTex(string heroClass) => V2Tex("UI/ClassBadge_" + ClassBadgeKey(heroClass));

        private Material CreateUiSheenMaterial(Color sheenColor, float speed = 0.42f, float width = 0.16f, float intensity = 0.45f)
        {
            Shader shader = Shader.Find("Capy/UiSheen");
            if (shader == null) return null;
            Material mat = new Material(shader);
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.SetColor("_SheenColor", sheenColor);
            mat.SetFloat("_SheenSpeed", speed);
            mat.SetFloat("_SheenWidth", width);
            mat.SetFloat("_SheenIntensity", intensity);
            mat.SetFloat("_ReducedMotion", IsReducedMotionPreferred ? 1f : 0f);
            return mat;
        }
    }

    /// <summary>
    /// Responsive 7-state tactile button controller (Normal, Hover, Pressed, Selected, Disabled, Charging, Confirmed)
    /// honoring Reducir movimiento without altering external layout or plate base colors.
    /// </summary>
    internal sealed class EnhancedButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private Button _button;
        private RawImage _stateOverlay;
        private float _scale = 1f;
        private bool _pressed;
        private bool _hovered;
        private bool _selected;
        private bool _charging;
        private float _confirmTimer;
        private Color _lastOverlayColor = Color.clear;

        internal void Initialize(Button button)
        {
            _button = button;
            if (_button != null)
            {
                _button.onClick.RemoveListener(TriggerConfirmedFlash);
                _button.onClick.AddListener(TriggerConfirmedFlash);
            }
            EnsureStateOverlay();
        }

        internal void SetSelected(bool selected) => _selected = selected;

        internal void SetCharging(bool charging) => _charging = charging;

        internal void TriggerConfirmedFlash() => _confirmTimer = PortraitMatch.IsReducedMotionPreferred ? 0.14f : 0.28f;

        private void EnsureStateOverlay()
        {
            if (_stateOverlay != null) return;
            Transform existing = transform.Find("BrilloEstado");
            if (existing != null)
                _stateOverlay = existing.GetComponent<RawImage>();
            if (_stateOverlay == null)
            {
                var go = new GameObject("BrilloEstado", typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(transform, false);
                go.transform.SetAsFirstSibling();
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(4f, 4f);
                rt.offsetMax = new Vector2(-4f, -4f);
                _stateOverlay = go.GetComponent<RawImage>();
                _stateOverlay.raycastTarget = false;
                _stateOverlay.texture = Texture2D.whiteTexture;
            }
            _stateOverlay.color = Color.clear;
        }

        private void Update()
        {
            bool interactable = _button != null && _button.interactable;
            bool reduced = PortraitMatch.IsReducedMotionPreferred;
            if (_confirmTimer > 0f)
                _confirmTimer = Mathf.Max(0f, _confirmTimer - Time.unscaledDeltaTime);

            float pulse = _charging && interactable && !reduced
                ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.2f)
                : (_charging && interactable ? 0.5f : 0f);

            float targetScale;
            Color targetOverlay;

            if (!interactable)
            {
                targetScale = 0.978f;
                targetOverlay = new Color(0.08f, 0.06f, 0.12f, 0.24f);
            }
            else if (_confirmTimer > 0f)
            {
                float t = _confirmTimer / (reduced ? 0.14f : 0.28f);
                targetScale = reduced ? 1.015f : Mathf.Lerp(1f, 1.045f, t);
                targetOverlay = new Color(1f, 0.90f, 0.45f, t * 0.36f);
            }
            else if (_pressed)
            {
                targetScale = reduced ? 0.985f : 0.942f;
                targetOverlay = new Color(0.03f, 0.02f, 0.06f, 0.18f);
            }
            else if (_hovered)
            {
                targetScale = reduced ? 1.01f : 1.032f;
                targetOverlay = new Color(1f, 0.98f, 0.90f, 0.10f);
            }
            else if (_selected)
            {
                targetScale = reduced ? 1.01f : 1.022f;
                targetOverlay = new Color(0.98f, 0.84f, 0.40f, 0.14f);
            }
            else if (_charging)
            {
                targetScale = reduced ? 1.012f : 1f + 0.022f * pulse;
                targetOverlay = new Color(0.32f, 0.92f, 0.78f, 0.06f + 0.12f * pulse);
            }
            else
            {
                targetScale = 1f;
                targetOverlay = Color.clear;
            }

            if (Mathf.Abs(_scale - targetScale) >= 0.0008f)
            {
                _scale = Mathf.MoveTowards(_scale, targetScale, Time.unscaledDeltaTime * 2.4f);
                transform.localScale = Vector3.one * _scale;
            }
            else if (_scale != targetScale)
            {
                _scale = targetScale;
                transform.localScale = Vector3.one * _scale;
            }

            if (_stateOverlay != null && _lastOverlayColor != targetOverlay)
            {
                _lastOverlayColor = Color.Lerp(_lastOverlayColor, targetOverlay, Mathf.Clamp01(Time.unscaledDeltaTime * 14f));
                if (Vector4.Distance(_lastOverlayColor, targetOverlay) < 0.01f)
                    _lastOverlayColor = targetOverlay;
                _stateOverlay.color = _lastOverlayColor;
            }
        }

        private void OnDisable()
        {
            _pressed = false;
            _hovered = false;
            _confirmTimer = 0f;
            _scale = 1f;
            _lastOverlayColor = Color.clear;
            transform.localScale = Vector3.one;
            if (_stateOverlay != null) _stateOverlay.color = Color.clear;
        }

        public void OnPointerDown(PointerEventData eventData) => _pressed = _button != null && _button.interactable;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;
        public void OnPointerEnter(PointerEventData eventData) => _hovered = _button != null && _button.interactable;
        public void OnPointerExit(PointerEventData eventData) { _pressed = false; _hovered = false; }
    }
}
