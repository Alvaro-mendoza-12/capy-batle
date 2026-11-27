using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Universal Commercial Purchase Celebration Modal ("¡FELICIDADES!"):
    /// Fires ONLY after a purchase is genuinely confirmed, granted, and persisted
    /// (Google Play Gems, Welcome Pack, No Ads Pass, Boutique Cosmetics, Wardrobe Skins/Weapons, Supply Bundles).
    /// Features animated rotating golden sunburst, radial confetti sparkles, spring card entrance,
    /// item showcase pedestal, verified account persistence badge, updated currency balance,
    /// and direct "Equipar ahora" / "Explorar Boutique" / "¡Genial!" actions.
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private RectTransform _celebrationOverlay;
        private RectTransform _celebrationCard;
        private RectTransform _celebrationSunburst;
        private RectTransform _celebrationPedestalRing;
        private PortraitArtwork _celebrationArt;
        private Text _celebrationBadge;
        private Text _celebrationHeadline;
        private Text _celebrationSubtitle;
        private Text _celebrationItemTitle;
        private Text _celebrationItemDetail;
        private Text _celebrationBalance;
        private Text _celebrationVerifiedNote;
        private Button _celebrationPrimaryBtn;
        private Text _celebrationPrimaryLabel;
        private Button _celebrationSecondaryBtn;
        private Text _celebrationSecondaryLabel;
        private Action _celebrationPrimaryAction;
        private Action _celebrationSecondaryAction;
        private float _celebrationOpenedAt = -100f;

        private sealed class ConfettiParticle
        {
            public RectTransform Rect;
            public RawImage Image;
            public Vector2 Direction;
            public float Speed;
            public float Phase;
            public float SpinSpeed;
        }

        private readonly ConfettiParticle[] _celebrationConfetti = new ConfettiParticle[24];

        internal bool IsPurchaseCelebrationVisible => _celebrationOverlay != null && _celebrationOverlay.gameObject.activeSelf;
        internal string PurchaseCelebrationHeadline => _celebrationHeadline != null ? _celebrationHeadline.text : "";
        internal string PurchaseCelebrationItemTitle => _celebrationItemTitle != null ? _celebrationItemTitle.text : "";

        private void CreatePurchaseCelebrationModal()
        {
            _celebrationOverlay = FullHubPage("Celebracion de compra");
            AddPortraitShade(_celebrationOverlay, new Color(0.03f, 0.02f, 0.09f, 0.90f));

            // Radial animated confetti layer behind card edges & across screen
            var confettiLayer = Rect("Confeti celebracion", _celebrationOverlay, Vector2.zero, Vector2.zero);
            Color[] confettiPalette = { GoldStar, NovvinAqua, Saffron, Mint, Peach, NovvinViolet };
            for (int i = 0; i < _celebrationConfetti.Length; i++)
            {
                float angle = (i / (float)_celebrationConfetti.Length) * Mathf.PI * 2f + (i % 3) * 0.14f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float w = (i % 2 == 0) ? 20f : 14f;
                float h = (i % 3 == 0) ? 20f : 32f;
                var rt = Rect("Confeti_" + i, confettiLayer, Vector2.zero, new Vector2(w, h));
                var img = AddArt(rt, null, confettiPalette[i % confettiPalette.Length]);
                _celebrationConfetti[i] = new ConfettiParticle
                {
                    Rect = rt,
                    Image = img,
                    Direction = dir,
                    Speed = 280f + (i % 5) * 68f,
                    Phase = i * 0.43f,
                    SpinSpeed = (i % 2 == 0 ? 1f : -1f) * (120f + (i % 4) * 55f)
                };
            }

            _celebrationCard = Rect("Panel celebracion", _celebrationOverlay, Vector2.zero, new Vector2(984, 1770));
            AddClose("Cerrar celebración", _celebrationOverlay, 448, 792, ClosePurchaseCelebration);

            // Top confirmation pill
            var pill = HubCard("Sello confirmacion", _celebrationCard, new Vector2(0, 732), new Vector2(550, 66),
                new Color32(34, 62, 58, 250), Mint);
            _celebrationBadge = Label("Texto sello", pill, "COMPRA CONFIRMADA", Vector2.zero, new Vector2(430, 44), 24, Mint, true);
            AddLabelOutline(_celebrationBadge, PlumInk, 2);

            _celebrationHeadline = Label("Titulo felicidades", _celebrationCard, "¡FELICIDADES!", new Vector2(0, 575),
                new Vector2(860, 102), 78, GoldStar, true);
            AddLabelOutline(_celebrationHeadline, PlumInk, 4);

            _celebrationSubtitle = Label("Subtitulo felicidades", _celebrationCard, "", new Vector2(0, 452),
                new Vector2(840, 58), 32, NovvinAqua, true);
            AddLabelOutline(_celebrationSubtitle, PlumInk, 2);

            // Centered glowing showcase pedestal + rotating golden sunburst rays
            var pedestal = Rect("Pedestal premio", _celebrationCard, new Vector2(0, 166), new Vector2(360, 360));
            pedestal.localScale = Vector3.one * 1.22f;
            _celebrationSunburst = Rect("Rayos solares", pedestal, Vector2.zero, new Vector2(360, 360));
            for (int i = 0; i < 12; i++)
            {
                float deg = i * 30f;
                var ray = Rect("Rayo_" + i, _celebrationSunburst, Vector2.zero, new Vector2(18, 356));
                ray.localRotation = Quaternion.Euler(0, 0, deg);
                AddArt(ray, null, new Color(1f, 0.85f, 0.34f, i % 2 == 0 ? 0.24f : 0.14f));
            }
            _celebrationPedestalRing = Rect("Aro premio", pedestal, Vector2.zero, new Vector2(354, 354));
            AddArt(_celebrationPedestalRing, V2Tex("UI/TacticalRingV4") ?? _pulseTexture ?? CreateRingTexture(), new Color(1f, 0.86f, 0.36f, 0.84f));

            var pedestalBack = HubCard("Fondo pedestal", pedestal, Vector2.zero, new Vector2(270, 270),
                new Color32(36, 30, 74, 245), GoldStar);
            Texture2D crownTop = V2Tex("UI/StarCrownGoldV4");
            if (crownTop != null)
            {
                var topCrown = AddArt(Rect("Corona premio V4", pedestal, new Vector2(0, 160), Vector2.one * 60f), crownTop, Color.white);
                topCrown.preserveAspect = true;
                topCrown.raycastTarget = false;
            }
            _celebrationArt = AddArt(Rect("Arte premio", pedestalBack, Vector2.zero, new Vector2(228, 228)),
                V2Tex("UI/IconGem"), Color.white);
            _celebrationArt.preserveAspect = true;

            _celebrationItemTitle = Label("Nombre premio", _celebrationCard, "", new Vector2(0, -137),
                new Vector2(856, 70), 46, Cream, true);
            AddLabelOutline(_celebrationItemTitle, PlumInk, 3);

            _celebrationItemDetail = Label("Detalle premio", _celebrationCard, "", new Vector2(0, -274),
                new Vector2(866, 154), 34, Parchment);

            // Verified persistence card + live balance
            var trustStrip = HubCard("Garantia cuenta", _celebrationCard, new Vector2(0, -460), new Vector2(904, 120),
                new Color32(22, 42, 54, 245), Mint);
            _celebrationVerifiedNote = Label("Nota guardada", trustStrip, "Guardado en este dispositivo",
                new Vector2(0, 22), new Vector2(796, 40), 25, Mint, true);
            AddLabelOutline(_celebrationVerifiedNote, PlumInk, 1);
            _celebrationBalance = Label("Saldo actualizado", trustStrip, "", new Vector2(0, -22),
                new Vector2(796, 42), 26, GoldStar, true);
            AddLabelOutline(_celebrationBalance, PlumInk, 1);

            // Primary + Secondary buttons (cleanly stacked with zero overlap)
            _celebrationPrimaryBtn = MakeButton("Accion principal celebracion", _celebrationCard, new Vector2(0, -655),
                new Vector2(904, 108), Saffron, TriggerPurchaseCelebrationPrimaryAction, out _celebrationPrimaryLabel);
            _celebrationPrimaryLabel.fontSize = _celebrationPrimaryLabel.resizeTextMaxSize = 36;

            _celebrationSecondaryBtn = MakeButton("Accion secundaria celebracion", _celebrationCard, new Vector2(0, -810),
                new Vector2(704, 86), DeepTeal, TriggerPurchaseCelebrationSecondaryAction, out _celebrationSecondaryLabel);
            _celebrationSecondaryLabel.fontSize = _celebrationSecondaryLabel.resizeTextMaxSize = 27;

            _celebrationOverlay.gameObject.SetActive(false);
        }

        internal void ShowPurchaseCelebration(
            string subtitle,
            string itemTitle,
            string itemDetail,
            Texture2D artwork,
            string badgeText = "COMPRA CONFIRMADA",
            Color? accentColor = null,
            string primaryLabel = "¡Genial!",
            Action primaryAction = null,
            string secondaryLabel = null,
            Action secondaryAction = null,
            bool sliceSingleFrameStrip = false)
        {
            if (_celebrationOverlay == null) return;
            _celebrationHeadline.text = "¡FELICIDADES!";
            _celebrationBadge.text = string.IsNullOrWhiteSpace(badgeText) ? "COMPRA CONFIRMADA" : badgeText.ToUpperInvariant();
            _celebrationSubtitle.text = subtitle ?? "¡Gracias por apoyar a CAPY-BATTLE!";
            _celebrationItemTitle.text = itemTitle ?? "Recompensa desbloqueada";
            _celebrationItemDetail.text = itemDetail ?? "";
            _celebrationVerifiedNote.text = _profile?.identity?.IsNovvinLinked == true
                ? "Guardado en la partida vinculada a NOVVIN"
                : "Guardado en este dispositivo";
            _celebrationBalance.text = $"Tu saldo actual: {_economy.permanentGold:N0} oro  ·  {_economy.gems:N0} gemas";

            Color accent = accentColor ?? GoldStar;
            _celebrationSubtitle.color = accent;
            _celebrationArt.texture = artwork ?? V2Tex("UI/IconGem");
            _celebrationArt.color = _celebrationArt.texture != null ? Color.white : GoldStar;
            if (sliceSingleFrameStrip && artwork != null && artwork.width > artwork.height)
            {
                int frames = Mathf.Max(1, Mathf.RoundToInt(artwork.width / (float)artwork.height));
                _celebrationArt.uvRect = new Rect(0f, 0f, 1f / frames, 1f);
            }
            else
            {
                _celebrationArt.uvRect = WholeImage;
            }

            _celebrationPrimaryAction = primaryAction;
            _celebrationPrimaryLabel.text = string.IsNullOrWhiteSpace(primaryLabel) ? "¡Genial!" : primaryLabel;
            ApplyButtonSkin(_celebrationPrimaryBtn, "BtnGold", Color.white, darkText: true);

            bool hasSecondary = !string.IsNullOrWhiteSpace(secondaryLabel);
            _celebrationSecondaryAction = secondaryAction;
            _celebrationSecondaryBtn.gameObject.SetActive(hasSecondary);
            if (hasSecondary)
            {
                _celebrationSecondaryLabel.text = secondaryLabel;
                ApplyButtonSkin(_celebrationSecondaryBtn, "BtnJade", Color.white, darkText: false);
            }

            foreach (var particle in _celebrationConfetti)
                particle.Rect.gameObject.SetActive(!IsReducedMotionPreferred);
            _celebrationOpenedAt = Time.unscaledTime;
            _celebrationCard.localScale = Vector3.one * (IsReducedMotionPreferred ? 1f : 0.92f);
            _celebrationOverlay.SetAsLastSibling();
            TriggerHaptic(2);
            _celebrationOverlay.gameObject.SetActive(true);
            _audioManager?.PlaySfx("sfx_victory", 0.92f, 0.04f);
        }

        internal void TriggerPurchaseCelebrationPrimaryAction()
        {
            if (!IsPurchaseCelebrationVisible) return;
            Action action = _celebrationPrimaryAction;
            ClosePurchaseCelebration();
            action?.Invoke();
        }

        internal void TriggerPurchaseCelebrationSecondaryAction()
        {
            if (!IsPurchaseCelebrationVisible) return;
            Action action = _celebrationSecondaryAction;
            ClosePurchaseCelebration();
            action?.Invoke();
        }

        internal void ClosePurchaseCelebration()
        {
            _celebrationPrimaryAction = null;
            _celebrationSecondaryAction = null;
            if (_celebrationOverlay != null) _celebrationOverlay.gameObject.SetActive(false);
        }

        private void AnimatePurchaseCelebration(float now)
        {
            if (!IsPurchaseCelebrationVisible) return;
            if (IsReducedMotionPreferred)
            {
                _celebrationCard.localScale = Vector3.one;
                _celebrationSunburst.localRotation = Quaternion.identity;
                _celebrationPedestalRing.localScale = Vector3.one;
                _celebrationArt.rectTransform.anchoredPosition = Vector2.zero;
                return;
            }
            float elapsed = Mathf.Max(0f, now - _celebrationOpenedAt);

            // Keep the close button stationary while the reward appears.
            float scale = elapsed < 0.24f
                ? Mathf.Lerp(0.92f, 1.025f, Mathf.SmoothStep(0f, 1f, elapsed / 0.24f))
                : elapsed < 0.40f
                    ? Mathf.Lerp(1.025f, 1.00f, Mathf.SmoothStep(0f, 1f, (elapsed - 0.24f) / 0.16f))
                    : 1f;
            _celebrationCard.localScale = Vector3.one * scale;

            // Gentle rotating sunburst & pulsing pedestal halo + floating reward art
            if (_celebrationSunburst != null)
                _celebrationSunburst.localRotation = Quaternion.Euler(0, 0, -elapsed * 24f);
            if (_celebrationPedestalRing != null)
                _celebrationPedestalRing.localScale = Vector3.one * (0.96f + 0.07f * Mathf.Sin(elapsed * 4.5f));
            if (_celebrationArt != null)
                _celebrationArt.rectTransform.anchoredPosition = new Vector2(0, Mathf.Sin(elapsed * 3.2f) * 8f);

            // Radiant confetti fountain loop (sparkling brightly around card perimeter & upper frame)
            float cycle = elapsed % 2.8f;
            for (int i = 0; i < _celebrationConfetti.Length; i++)
            {
                var p = _celebrationConfetti[i];
                if (p?.Rect == null) continue;
                float t = Mathf.Clamp01(cycle / 2.2f);
                float dist = 240f + p.Speed * (1f - Mathf.Pow(1f - t, 2.2f));
                Vector2 pos = p.Direction * dist + new Vector2(Mathf.Sin(elapsed * 4f + p.Phase) * 26f, -120f * t * t);
                p.Rect.anchoredPosition = pos + new Vector2(0, 120f);
                p.Rect.localRotation = Quaternion.Euler(0, 0, elapsed * p.SpinSpeed);
                Color c = p.Image.color;
                c.a = Mathf.Sin(t * Mathf.PI) * 0.92f;
                p.Image.color = c;
            }
        }
    }
}
