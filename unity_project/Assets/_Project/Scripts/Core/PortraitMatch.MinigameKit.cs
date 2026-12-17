using System;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Shared commercial full-screen arcade chrome, responsive safe-area HUD/dock framing,
    /// unified Pause modal, and procedural spotlight VFX for all 10 CAPY-BATTLE minigames.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private Texture2D _spotlightConeTexture;

        private RectTransform CreateMinigameChrome(
            string pageName,
            string title,
            Color titleColor,
            string closeButtonName,
            string pauseButtonName,
            Action onClose,
            Action onPause,
            out RectTransform topHud,
            out RectTransform bottomDock,
            out Text titleLabel,
            float topHeight = 200f,
            float bottomHeight = 256f)
        {
            var page = ArcadePage(pageName);

            topHud = Rect("Cabecera " + pageName, page,
                new Vector2(0, 960f - topHeight * 0.5f - 18f),
                new Vector2(1044f, topHeight));
            PinPortraitEdge(topHud, upper: true);
            var topPlate = StyleBeveledSurface(topHud, new Color32(8, 32, 53, 245),
                new Color32(70, 189, 202, 220), shadowY: -6);
            topPlate.raycastTarget = false;
            var topSheen = topHud.Find("Reflejo superior") as RectTransform;
            if (topSheen != null) topSheen.anchoredPosition = new Vector2(0f, topHeight * 0.48f);

            titleLabel = Label("Título " + pageName, topHud, title,
                new Vector2(-114f, topHeight * 0.5f - 54f),
                new Vector2(730f, 72f), 58, Cream, true);
            titleLabel.alignment = TextAnchor.MiddleLeft;
            titleLabel.resizeTextMinSize = 24;
            titleLabel.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(titleLabel, PlumInk, 3);

            // Pause button cleanly separated from Close button with ergonomic 78x78 touch target
            var pauseBtn = MakeMinigameIconButton(pauseButtonName, topHud,
                new Vector2(342f, topHeight * 0.5f - 52f), new Vector2(78f, 78f),
                "UI/IconPause", "❚❚", new Color32(12, 114, 131, 250), onPause);

            // Close button inside safe margins (never glued to corner)
            AddClose(closeButtonName, topHud, 444f, topHeight * 0.5f - 52f, () => onClose?.Invoke());

            bottomDock = Rect("Mandos " + pageName, page,
                new Vector2(0, -960f + bottomHeight * 0.5f + 16f),
                new Vector2(1044f, bottomHeight));
            PinPortraitEdge(bottomDock, upper: false);
            var dockPlate = StyleBeveledSurface(bottomDock, new Color32(9, 40, 63, 245),
                new Color32(72, 186, 178, 195), shadowY: -4);
            dockPlate.raycastTarget = false;
            var dockSheen = bottomDock.Find("Reflejo superior") as RectTransform;
            if (dockSheen != null) dockSheen.anchoredPosition = new Vector2(0f, bottomHeight * 0.48f);

            return page;
        }

        private Button MakeMinigameIconButton(string name, Transform parent, Vector2 at, Vector2 size,
            string iconPath, string fallbackText, Color fill, Action onClick)
        {
            var frame = Rect(name, parent, at, size);
            var face = StyleBeveledSurface(frame, fill, new Color32(214, 174, 88, 235), shadowY: -4);
            face.raycastTarget = true;
            var btn = frame.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            frame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(btn);
            btn.onClick.AddListener(() => { PlayCue(0); onClick?.Invoke(); });

            var tex = V2Tex(iconPath);
            if (tex != null)
            {
                var icon = AddArt(Rect("Icono", frame, Vector2.zero, size * 0.58f), tex, Color.white);
                FitAspect(icon);
            }
            else
            {
                var lbl = Label("Símbolo", frame, fallbackText, Vector2.zero, size - Vector2.one * 12f, 34, Cream, true);
                AddLabelOutline(lbl, PlumInk, 2);
            }
            return btn;
        }

        private RectTransform CreateFramedPlayfield(Transform parent, string name, float width, float height,
            Color backdropTint, Texture2D backdropTex = null)
        {
            var playfield = Rect(name, parent, Vector2.zero, new Vector2(width, height));
            var rim = playfield.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color32(214, 170, 86, 235);
            rim.effectDistance = new Vector2(4, -4);
            var sh = playfield.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.03f, 0.02f, 0.09f, 0.65f);
            sh.effectDistance = new Vector2(0, -8);

            var maskBg = playfield.gameObject.AddComponent<Image>();
            maskBg.color = backdropTex != null ? new Color32(18, 28, 36, 255) : backdropTint;
            maskBg.raycastTarget = false;
            playfield.gameObject.AddComponent<RectMask2D>();

            if (backdropTex != null)
            {
                var art = AddArt(Rect("Escenario fondo", playfield, Vector2.zero, Vector2.zero), backdropTex, backdropTint);
                art.rectTransform.anchorMin = Vector2.zero;
                art.rectTransform.anchorMax = Vector2.one;
                art.rectTransform.offsetMin = Vector2.zero;
                art.rectTransform.offsetMax = Vector2.zero;
                art.raycastTarget = false;
            }
            return playfield;
        }

        private RectTransform CreateMinigamePauseOverlay(
            Transform parent,
            string title,
            string resumeName,
            string restartName,
            string exitName,
            Action onResume,
            Action onRestart,
            Action onExit)
        {
            var overlay = Rect("Pausa " + title, parent, Vector2.zero, new Vector2(1080, 1920));
            AddPortraitShade(overlay, new Color(0.04f, 0.03f, 0.10f, 0.84f));
            var card = HubCard("Panel pausa", overlay, Vector2.zero, new Vector2(880, 895), HubSlate, HubAmber);
            FlightPanorama(card, "Cabin", new Vector2(0, 307), new Vector2(833, 226), .72f, FlightWeather.Sky.Meadow);
            var mascot = AddArt(Rect("Descanso", card, new Vector2(-218, 305), Vector2.one * 216), null, Color.white);
            PostcardActor(mascot, "mascot_sleep");
            MakeButton("Opciones de " + title, card, new Vector2(156, 310), new Vector2(431, 93), DeepTeal,
                OpenPauseOptions, out var adjust);
            adjust.text = "Sonido y pantalla";
            adjust.resizeTextMaxSize = 35;
            var hdr = Label("Título pausa", card, title + " · Pausa", new Vector2(0, 131), new Vector2(780, 84), 48, GoldStar, true);
            AddLabelOutline(hdr, PlumInk, 3);
            var note = Label("Nota pausa", card, "El reloj y las acciones están detenidos.",
                new Vector2(0, 54), new Vector2(780, 52), 28, Parchment);

            MakeButton(resumeName, card, new Vector2(0, -56), new Vector2(734, 105), Saffron,
                () => { overlay.gameObject.SetActive(false); onResume?.Invoke(); }, out var resLbl);
            resLbl.text = "Continuar";

            MakeButton(restartName, card, new Vector2(0, -188), new Vector2(734, 100), DeepTeal,
                () => { overlay.gameObject.SetActive(false); onRestart?.Invoke(); }, out var rstLbl);
            rstLbl.text = "Reiniciar partida";

            MakeButton(exitName, card, new Vector2(0, -320), new Vector2(734, 100), Clay,
                () => { overlay.gameObject.SetActive(false); onExit?.Invoke(); }, out var extLbl);
            extLbl.text = "Salir de la partida";

            overlay.gameObject.SetActive(false);
            return overlay;
        }

        private RectTransform CreateHudPill(Transform parent, string name, Vector2 at, Vector2 size,
            string iconPath, Color accent, out Text valueLabel)
        {
            var pill = Rect(name + " caja", parent, at, size);
            var bg = StyleBeveledSurface(pill, new Color32(14, 18, 42, 232), accent, shadowY: -3);
            bg.raycastTarget = false;
            float leftInset = 18f;
            if (!string.IsNullOrEmpty(iconPath))
            {
                var ic = AddV2Icon(pill, iconPath, new Vector2(-size.x * 0.5f + 34f, 0f), new Vector2(40f, 40f));
                if (ic != null) leftInset = 62f;
            }
            valueLabel = Label(name, pill, "",
                new Vector2((leftInset - 18f) * 0.5f, 0f),
                new Vector2(size.x - leftInset - 16f, size.y - 10f),
                30, Cream, true);
            valueLabel.resizeTextMinSize = 18;
            valueLabel.verticalOverflow = VerticalWrapMode.Overflow;
            AddLabelOutline(valueLabel, PlumInk, 2);
            return pill;
        }

        /// <summary>
        /// Generates a genuine soft triangular lantern spotlight beam texture (apex at left center,
        /// feathered warm glow fanning rightward) for Stealth Manor patrols.
        /// </summary>
        private Texture2D GetSpotlightConeTexture()
        {
            if (_spotlightConeTexture != null) return _spotlightConeTexture;
            const int w = 128;
            const int h = 128;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h * 2f - 1f; // -1..+1
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w; // 0..1 along beam length
                    float halfSpread = Mathf.Lerp(0.08f, 0.96f, nx);
                    float distFromEdge = 1f - Mathf.Abs(ny) / Mathf.Max(0.01f, halfSpread);
                    if (distFromEdge <= 0f)
                    {
                        pixels[y * w + x] = new Color32(255, 224, 120, 0);
                        continue;
                    }
                    float edgeFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distFromEdge * 2.4f));
                    float lengthFade = Mathf.Pow(1f - nx, 0.72f) * Mathf.SmoothStep(0f, 0.08f, nx);
                    float coreBoost = Mathf.SmoothStep(0.35f, 1f, distFromEdge);
                    byte r = 255;
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(178f, 242f, coreBoost));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(54f, 152f, coreBoost));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(edgeFade * lengthFade * 0.78f) * 255f);
                    pixels[y * w + x] = new Color32(r, g, b, a);
                }
            }
            _spotlightConeTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ConoLinternaSuave",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _spotlightConeTexture.SetPixels32(pixels);
            _spotlightConeTexture.Apply(false, true);
            return _spotlightConeTexture;
        }
    }
}
