using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Cycle 2 Commercial Cosmetic Boutique ("Boutique del Santuario"):
    /// - 18 original functional cosmetics across 6 categories (Skins, Hats, VFX, Emotes, Frames, Refuge Decor)
    /// - Live animated interactive Preview Modal BEFORE buying
    /// - Balanced Gold + Playable Gems pricing, 100% cosmetic (zero P2W, zero paid RNG)
    /// - Real runtime visual wiring into Lobby Mascot (Skins + Hats + Emotes), Lobby Decor, Profile/Lobby Medallion Frames, and Combat VFX
    /// </summary>
    public sealed partial class PortraitMatch
    {
        private RectTransform _boutiquePanel;
        private RectTransform _boutiqueGridContent;
        private Text _boutiqueBalanceLabel, _boutiqueCounterLabel;
        private readonly Button[] _boutiqueCategoryTabs = new Button[6];
        private CosmeticCategory _boutiqueActiveCategory = CosmeticCategory.Skin;
        private readonly List<GameObject> _boutiqueSpawnedCards = new List<GameObject>(12);

        // Live Preview Modal
        private RectTransform _boutiquePreviewModal;
        private RawImage _previewBackdrop, _previewRingArt;
        private PortraitArtwork _previewBaseArt, _previewOverlayArt;
        private Text _previewTitle, _previewMeta, _previewDesc, _previewEmoteText, _previewActionLabel;
        private Button _previewActionBtn;
        private string _previewItemId = "";

        // Live in-game cosmetic visuals (Lobby + Profile)
        private PortraitArtwork _lobbyMascotHat;
        private PortraitArtwork _lobbyDecorTorii;
        private PortraitArtwork _lobbyDecorLanterns;
        private PortraitArtwork _lobbyMedallionFrame;
        private PortraitArtwork _profileMedallionFrame;
        private RectTransform _lobbyEmoteBubble;
        private Text _lobbyEmoteLabel;
        private float _lobbyEmoteUntil = -10f;
        private float _lobbyEmoteRewardCooldown = -100f;
        private readonly Dictionary<string, Texture2D> _cosmeticTexCache = new Dictionary<string, Texture2D>(24);

        private Texture2D CosmeticTex(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_cosmeticTexCache.TryGetValue(resourcePath, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(resourcePath);
            _cosmeticTexCache[resourcePath] = tex;
            return tex;
        }

        private void CreateBoutique()
        {
            // Full-screen safe-area Boutique
            _boutiquePanel = FullHubPage("Boutique del Santuario");
            var topBar = CreateBoutiqueHeader(_boutiquePanel);

            // 6 Category Filter Pills (2 crisp rows of 3 pills inside safe top area!)
            var tabsRoot = Rect("Filtros boutique", _boutiquePanel, new Vector2(0, 622), new Vector2(1010, 154));
            PinPortraitEdge(tabsRoot, upper: true);
            for (int i = 0; i < 6; i++)
            {
                CosmeticCategory cat = (CosmeticCategory)i;
                int col = i % 3;
                int row = i / 3;
                float x = (col - 1) * 326f;
                float y = row == 0 ? 38f : -38f;
                _boutiqueCategoryTabs[i] = MakeButton("CatBoutique_" + i, tabsRoot, new Vector2(x, y), new Vector2(308, 66),
                    DeepTeal, () => SelectBoutiqueCategory(cat), out var tabLbl);
                tabLbl.text = CosmeticCatalog.CategoryTitle(cat);
                tabLbl.fontSize = tabLbl.resizeTextMaxSize = 27;
                tabLbl.resizeTextMinSize = 18;
            }

            // Scrollable 2-column rich item grid stretched cleanly in the middle band!
            var listHost = Rect("Contenedor boutique", _boutiquePanel, new Vector2(0, -104), new Vector2(1000, 1140));
            StretchPortraitBand(listHost, 404f, 152f);
            _boutiqueGridContent = VerticalHubList(listHost, "Lista boutique", Vector2.zero, new Vector2(990, 1120), 1200f);
            var scrollRt = (RectTransform)_boutiqueGridContent.parent.parent;
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;

            // Bottom ethical footer bar (non-P2W promise + quick Recharge CTA)
            var footer = HubCard("Pie boutique", _boutiquePanel, new Vector2(0, -860), new Vector2(1008, 114), HubCoal, HubAmber);
            PinPortraitEdge(footer, upper: false);
            _boutiqueCounterLabel = Label("Colección boutique", footer, "0/18 cosméticos · 100% visual (sin P2W)",
                new Vector2(-170, 0), new Vector2(610, 74), 25, Parchment, true);
            _boutiqueCounterLabel.alignment = TextAnchor.MiddleLeft;
            var rechargeBtn = MakeButton("Recargar desde boutique", footer, new Vector2(326, 0), new Vector2(306, 76),
                Saffron, () => { _boutiquePanel.gameObject.SetActive(false); OpenGemsRecharge(); }, out var rLbl);
            rLbl.text = "+ Gemas";
            rLbl.fontSize = rLbl.resizeTextMaxSize = 30;

            CreateBoutiquePreviewModal();
            CreateMarketBoutiqueEntryCard();
            AttachLiveCosmeticVisualNodes();
            SelectBoutiqueCategory(CosmeticCategory.Skin);
            _boutiquePanel.gameObject.SetActive(false);
        }

        private RectTransform CreateBoutiqueHeader(RectTransform panel)
        {
            var top = Rect("Cabecera boutique", panel, new Vector2(0, 818), new Vector2(1040, 162));
            PinPortraitEdge(top, upper: true);
            var title = Label("Título boutique", top, "Boutique del Santuario", new Vector2(-60, 28), new Vector2(820, 74), 52, GoldStar, true);
            title.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(title, PlumInk, 3);
            _boutiqueBalanceLabel = Label("Saldo boutique", top, "", new Vector2(-60, -34), new Vector2(820, 44), 28, NovvinAqua, true);
            _boutiqueBalanceLabel.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_boutiqueBalanceLabel, PlumInk, 2);
            AddClose("Cerrar boutique", top, 446, 12, () => _boutiquePanel.gameObject.SetActive(false));
            return top;
        }

        private void CreateBoutiquePreviewModal()
        {
            _boutiquePreviewModal = FullHubPage("Vista previa cosmético");
            var shell = _boutiquePreviewModal;
            AddPortraitShade(shell, new Color32(20, 18, 37, 214));
            AddClose("Cerrar vista previa", shell, 448, 791, () => _boutiquePreviewModal.gameObject.SetActive(false));
            _previewTitle = Label("Nombre vista previa", shell, "", new Vector2(-45, 781), new Vector2(820, 104), 55, GoldStar, true);
            _previewTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_previewTitle, PlumInk, 3);
            _previewMeta = Label("Meta vista previa", shell, "", new Vector2(0, 654), new Vector2(900, 56), 32, NovvinAqua, true);

            // Live interactive preview stage
            var stageFrame = HubCard("Escenario vista previa", shell, new Vector2(0, 185), new Vector2(950, 727), HubSlate, HubAmber);
            _previewBackdrop = ScenePreview(stageFrame, StoryImage("Refuge"), Vector2.zero, new Vector2(908, 681));
            _previewBackdrop.color = new Color(0.76f, 0.84f, 0.86f, 1f);
            _previewRingArt = AddArt(Rect("Onda vista previa", stageFrame, Vector2.zero, Vector2.one * 320f),
                _pulseTexture ?? CreateRingTexture(), Color.clear);
            _previewBaseArt = AddArt(Rect("Base vista previa", stageFrame, new Vector2(0, -28), Vector2.one * 320f),
                HeroPortrait("mascot"), Color.white);
            _previewBaseArt.preserveAspect = true;
            _previewOverlayArt = AddArt(Rect("Capa cosmético", stageFrame, new Vector2(0, 86), Vector2.one * 184f),
                null, Color.clear);
            _previewOverlayArt.preserveAspect = true;
            _previewEmoteText = Label("Texto emote previa", stageFrame, "", new Vector2(0, 168), new Vector2(680, 76), 38, GoldStar, true);
            AddLabelOutline(_previewEmoteText, PlumInk, 3);

            var description = HubCard("Detalle del cosmético", shell, new Vector2(0, -365), new Vector2(944, 260), HubSlate, HubAmber);
            _previewDesc = Label("Descripción vista previa", description, "", new Vector2(0, 36), new Vector2(864, 136), 35, Cream);
            Label("Nota ética", description, "Solo cambia la apariencia",
                new Vector2(0, -72), new Vector2(864, 52), 30, Mint, true);

            _previewActionBtn = MakeButton("Acción cosmético previa", shell, new Vector2(0, -656), new Vector2(916, 112),
                Saffron, OnBoutiquePreviewActionClick, out _previewActionLabel);
            _previewActionLabel.fontSize = _previewActionLabel.resizeTextMaxSize = 36;

            var backBtn = MakeButton("Seguir explorando boutique", shell, new Vector2(0, -818), new Vector2(720, 90),
                DeepTeal, () => _boutiquePreviewModal.gameObject.SetActive(false), out var backLbl);
            backLbl.text = "Seguir explorando";
            backLbl.fontSize = backLbl.resizeTextMaxSize = 28;
        }

        private void CreateMarketBoutiqueEntryCard()
        {
            if (_offersGroup == null) return;
            var card = HubCard("Boutique comercial destacada", _offersGroup, new Vector2(0, -462), new Vector2(925, 372), HubSlate, HubAmber);
            Texture2D treasuryTex = V2Tex("UI/BannerTreasuryV4");
            if (treasuryTex != null)
            {
                var bannerArt = AddArt(Rect("Fondo Tesoreria V4", card, Vector2.zero, new Vector2(906, 354)),
                    treasuryTex, new Color(1f, 0.96f, 0.88f, 0.24f));
                bannerArt.raycastTarget = false;
                bannerArt.transform.SetAsFirstSibling();
            }
            AddArt(Rect("Mini Samurái", card, new Vector2(-362, 54), Vector2.one * 134),
                CosmeticTex("CapyV2/Cosmetics/skin_samurai") ?? HeroPortrait("mascot"), Color.white).preserveAspect = true;
            AddArt(Rect("Mini Corona", card, new Vector2(-240, 54), Vector2.one * 102),
                CosmeticTex("CapyV2/Cosmetics/hat_yuzu_crown") ?? V2Tex("UI/IconShop"), Color.white).preserveAspect = true;
            var badge = Label("Etiqueta personalizacion", card, "PERSONALIZACIÓN Y ARMERÍA",
                new Vector2(124, 120), new Vector2(600, 34), 21, NovvinAqua, true);
            badge.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(badge, PlumInk, 2);
            var t = Label("Título boutique card", card, "Boutique y Vestidor del Santuario",
                new Vector2(124, 72), new Vector2(600, 56), 34, GoldStar, true);
            t.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(t, PlumInk, 2);
            var sub = Label("Sub boutique card", card, "18 cosméticos con vista previa en vivo + Skins del Santuario y 4 Armas de combate.",
                new Vector2(124, 2), new Vector2(600, 72), 24, Parchment);
            sub.alignment = TextAnchor.MiddleLeft;
            MakeButton("Abrir boutique comercial", card, new Vector2(-214, -108), new Vector2(408, 86),
                Saffron, OpenBoutique, out var btnLbl);
            btnLbl.text = "Boutique · 18";
            btnLbl.fontSize = btnLbl.resizeTextMaxSize = 30;
            MakeButton("Abrir vestidor del mercado", card, new Vector2(214, -108), new Vector2(408, 86),
                Moss, OpenWardrobe, out var wardLbl);
            wardLbl.text = "Skins y Armas";
            wardLbl.fontSize = wardLbl.resizeTextMaxSize = 30;
        }

        internal void OpenBoutique()
        {
            if (_playing || _boutiquePanel == null) return;
            RefreshBoutiqueUi();
            _boutiquePanel.SetAsLastSibling();
            _boutiquePanel.gameObject.SetActive(true);
        }

        internal void SelectBoutiqueCategory(CosmeticCategory cat)
        {
            _boutiqueActiveCategory = cat;
            for (int i = 0; i < _boutiqueCategoryTabs.Length; i++)
            {
                if (_boutiqueCategoryTabs[i] == null) continue;
                bool active = i == (int)cat;
                _boutiqueCategoryTabs[i].interactable = !active;
                ApplyTabStyle(_boutiqueCategoryTabs[i], active);
            }
            RebuildBoutiqueCategoryCards();
            RefreshBoutiqueBalance();
        }

        private void RefreshBoutiqueUi()
        {
            RefreshBoutiqueBalance();
            RebuildBoutiqueCategoryCards();
        }

        private void RefreshBoutiqueBalance()
        {
            if (_boutiqueBalanceLabel != null)
                _boutiqueBalanceLabel.text = $"Oro: {_economy.permanentGold:N0}   ·   Gemas: {_economy.gems:N0}";
            if (_boutiqueCounterLabel != null)
                _boutiqueCounterLabel.text = $"{CosmeticCatalog.OwnedCount(_profile)}/{CosmeticCatalog.Items.Length} cosméticos · 100% visual (sin P2W)";
        }

        private void RebuildBoutiqueCategoryCards()
        {
            for (int i = 0; i < _boutiqueSpawnedCards.Count; i++)
                if (_boutiqueSpawnedCards[i] != null) Destroy(_boutiqueSpawnedCards[i]);
            _boutiqueSpawnedCards.Clear();

            var items = CosmeticCatalog.ByCategory(_boutiqueActiveCategory);
            int rows = (items.Count + 1) / 2;
            float contentHeight = Mathf.Max(820f, rows * 412f + 40f);
            _boutiqueGridContent.sizeDelta = new Vector2(_boutiqueGridContent.sizeDelta.x, contentHeight);

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                int col = i % 2;
                int row = i / 2;
                Vector2 pos = new Vector2(col == 0 ? -242f : 242f, -206f - row * 408f);
                var card = HubCard("BoutiqueItem_" + item.Id, _boutiqueGridContent, pos, new Vector2(462f, 386f),
                    HubSlate, RarityColor(item.Rarity));
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
                card.anchoredPosition = pos;
                _boutiqueSpawnedCards.Add(card.gameObject);

                bool owned = CosmeticCatalog.Owns(_profile, item.Id);
                bool equipped = CosmeticCatalog.IsEquipped(_profile, item.Id);

                // Illustrated artwork thumbnail (special single-frame slice for Moon Archer strip)
                Texture2D artTex = CosmeticTex(item.ArtResource) ?? HeroPortrait("mascot");
                var art = AddArt(Rect("Arte", card, new Vector2(0, 74), new Vector2(182, 182)), artTex, Color.white);
                art.preserveAspect = true;
                if (item.Id == "skin_moon_archer" && artTex != null && artTex.width > artTex.height)
                    art.uvRect = new Rect(0f, 0f, 1f / Mathf.Max(1, Mathf.RoundToInt(artTex.width / (float)artTex.height)), 1f);

                var rarLbl = Label("Rareza", card, RarityEs(item.Rarity).ToUpperInvariant(),
                    new Vector2(-128, 152), new Vector2(174, 34), 20, RarityColor(item.Rarity), true);
                rarLbl.alignment = TextAnchor.MiddleLeft;
                AddLabelOutline(rarLbl, PlumInk, 2);

                string badgeTxt = equipped ? "EQUIPADO" : owned ? "EN INVENTARIO" : "";
                if (!string.IsNullOrEmpty(badgeTxt))
                {
                    var stLbl = Label("Estado", card, badgeTxt, new Vector2(102, 152), new Vector2(214, 34), 19,
                        equipped ? GoldStar : Mint, true);
                    stLbl.alignment = TextAnchor.MiddleRight;
                    AddLabelOutline(stLbl, PlumInk, 2);
                }

                var nameLbl = Label("Nombre", card, item.Name, new Vector2(0, -40), new Vector2(420, 48), 28, Cream, true);
                nameLbl.resizeTextMinSize = 18;
                AddLabelOutline(nameLbl, PlumInk, 2);

                string priceStr = owned
                    ? (equipped ? "Equipado · Tocar para ver" : "En tu inventario · Equipar")
                    : item.UsesGems ? $"{item.Price} gemas" : $"{item.Price:N0} oro";
                var priceLbl = Label("Precio", card, priceStr, new Vector2(0, -84), new Vector2(416, 36), 24,
                    owned ? Mint : item.UsesGems ? NovvinAqua : GoldStar, true);

                string capturedId = item.Id;
                var btn = MakeButton("VerCosmetico_" + item.Id, card, new Vector2(0, -142), new Vector2(382, 68),
                    equipped ? Saffron : owned ? Moss : DeepTeal,
                    () => OpenBoutiquePreview(capturedId), out var btnLbl);
                btnLbl.text = equipped ? "Vista previa / Quitar" : owned ? "Vista previa / Equipar" : "Vista previa y Comprar";
                btnLbl.fontSize = btnLbl.resizeTextMaxSize = 24;
                btnLbl.resizeTextMinSize = 16;
            }
        }

        internal void OpenBoutiquePreview(string itemId)
        {
            if (!CosmeticCatalog.TryGet(itemId, out var spec) || _boutiquePreviewModal == null) return;
            AnalyticsAndRetentionTracker.RecordProductConsulted(_profile, itemId);
            _previewItemId = itemId;
            _previewTitle.text = spec.Name;
            _previewMeta.text = $"{CosmeticCatalog.CategoryTitle(spec.Category)}  ·  {RarityEs(spec.Rarity)}";
            _previewMeta.color = RarityColor(spec.Rarity);
            _previewDesc.text = spec.Description;
            _previewEmoteText.text = "";
            _previewRingArt.color = Color.clear;
            _previewOverlayArt.color = Color.clear;
            _previewBaseArt.uvRect = WholeImage;
            _previewBaseArt.color = Color.white;

            Texture2D tex = CosmeticTex(spec.ArtResource);
            switch (spec.Category)
            {
                case CosmeticCategory.Skin:
                    _previewBaseArt.texture = tex ?? HeroPortrait("mascot");
                    _previewBaseArt.rectTransform.anchoredPosition = new Vector2(0, -16);
                    _previewBaseArt.rectTransform.sizeDelta = Vector2.one * 380f;
                    _previewRingArt.color = new Color(spec.AccentColor.r, spec.AccentColor.g, spec.AccentColor.b, 0.55f);
                    break;
                case CosmeticCategory.Hat:
                    _previewBaseArt.texture = HeroPortrait("mascot");
                    _previewBaseArt.rectTransform.anchoredPosition = new Vector2(0, -56);
                    _previewBaseArt.rectTransform.sizeDelta = Vector2.one * 300f;
                    _previewOverlayArt.texture = tex;
                    _previewOverlayArt.color = tex != null ? Color.white : Color.clear;
                    _previewOverlayArt.rectTransform.anchoredPosition = spec.Id == "hat_novvin_shades"
                        ? new Vector2(0, 12) : new Vector2(0, 96);
                    _previewOverlayArt.rectTransform.sizeDelta = spec.Id == "hat_novvin_shades"
                        ? new Vector2(180, 108) : new Vector2(190, 190);
                    break;
                case CosmeticCategory.Vfx:
                    _previewBaseArt.texture = HeroPortrait("capi_pyro");
                    _previewBaseArt.rectTransform.anchoredPosition = new Vector2(0, -24);
                    _previewBaseArt.rectTransform.sizeDelta = Vector2.one * 250f;
                    _previewOverlayArt.texture = tex;
                    _previewOverlayArt.color = tex != null ? Color.white : Color.clear;
                    _previewOverlayArt.rectTransform.anchoredPosition = new Vector2(0, -24);
                    _previewOverlayArt.rectTransform.sizeDelta = Vector2.one * 180f;
                    _previewRingArt.color = spec.AccentColor;
                    break;
                case CosmeticCategory.Emote:
                    _previewBaseArt.texture = HeroPortrait("mascot");
                    _previewBaseArt.rectTransform.anchoredPosition = new Vector2(0, -68);
                    _previewBaseArt.rectTransform.sizeDelta = Vector2.one * 280f;
                    _previewOverlayArt.texture = tex;
                    _previewOverlayArt.color = tex != null ? Color.white : Color.clear;
                    _previewOverlayArt.rectTransform.anchoredPosition = new Vector2(150, 96);
                    _previewOverlayArt.rectTransform.sizeDelta = Vector2.one * 124f;
                    _previewEmoteText.text = spec.EmoteText;
                    _previewEmoteText.color = spec.AccentColor;
                    break;
                case CosmeticCategory.Frame:
                    _previewBaseArt.texture = HeroPortrait(_profile?.avatarUnitId ?? "mascot");
                    _previewBaseArt.rectTransform.anchoredPosition = Vector2.zero;
                    _previewBaseArt.rectTransform.sizeDelta = Vector2.one * 250f;
                    _previewOverlayArt.texture = tex;
                    _previewOverlayArt.color = tex != null ? Color.white : Color.clear;
                    _previewOverlayArt.rectTransform.anchoredPosition = Vector2.zero;
                    _previewOverlayArt.rectTransform.sizeDelta = Vector2.one * 380f;
                    break;
                case CosmeticCategory.RefugeDecor:
                    _previewBaseArt.texture = tex ?? StoryImage("Refuge");
                    _previewBaseArt.rectTransform.anchoredPosition = new Vector2(0, -10);
                    _previewBaseArt.rectTransform.sizeDelta = Vector2.one * 380f;
                    _previewRingArt.color = new Color(spec.AccentColor.r, spec.AccentColor.g, spec.AccentColor.b, 0.42f);
                    break;
            }

            RefreshBoutiquePreviewButton();
            _boutiquePreviewModal.SetAsLastSibling();
            _boutiquePreviewModal.gameObject.SetActive(true);
        }

        private void RefreshBoutiquePreviewButton()
        {
            if (!CosmeticCatalog.TryGet(_previewItemId, out var spec) || _previewActionBtn == null) return;
            bool owned = CosmeticCatalog.Owns(_profile, spec.Id);
            bool equipped = CosmeticCatalog.IsEquipped(_profile, spec.Id);
            if (owned)
            {
                _previewActionBtn.interactable = true;
                ApplyButtonSkin(_previewActionBtn, equipped ? "BtnGold" : "BtnJade", Color.white, darkText: equipped);
                _previewActionLabel.text = equipped ? "Quitar cosmético" : "Equipar ahora";
            }
            else
            {
                bool canAfford = spec.UsesGems ? _economy.gems >= spec.Price : _economy.permanentGold >= spec.Price;
                string priceText = spec.UsesGems ? $"{spec.Price} gemas" : $"{spec.Price:N0} oro";
                _previewActionBtn.interactable = true;
                ApplyButtonSkin(_previewActionBtn, canAfford ? "BtnGold" : "TabInactive",
                    canAfford ? Color.white : new Color32(190, 194, 215, 225), darkText: canAfford);
                _previewActionLabel.text = canAfford ? $"Comprar · {priceText}" : $"Faltan fondos ({priceText})";
            }
        }

        private void OnBoutiquePreviewActionClick()
        {
            if (!CosmeticCatalog.TryGet(_previewItemId, out var spec)) return;
            if (CosmeticCatalog.Owns(_profile, spec.Id))
            {
                CosmeticCatalog.ToggleEquip(_profile, spec.Id);
                SaveProfile();
                ApplyAllEquippedCosmetics();
                RefreshBoutiqueUi();
                RefreshBoutiquePreviewButton();
                RefreshWardrobe();
                _audioManager?.PlaySfx("sfx_cosmetic_equip", 0.88f, 0.05f);
                return;
            }

            bool canAfford = spec.UsesGems ? _economy.gems >= spec.Price : _economy.permanentGold >= spec.Price;
            string priceStr = spec.UsesGems ? $"{spec.Price} gemas" : $"{spec.Price:N0} oro";
            string balanceStr = spec.UsesGems ? $"{_economy.gems:N0} gemas" : $"{_economy.permanentGold:N0} oro";
            OpenConfirmation("Confirmar compra",
                $"{spec.Name}\nPrecio: {priceStr} · Tu saldo: {balanceStr}\nCosmético permanente para tu cuenta.",
                canAfford, () =>
                {
                    _profile.gold = _economy.permanentGold;
                    _profile.gems = _economy.gems;
                    if (!CosmeticCatalog.TryPurchase(_profile, spec.Id)) return;
                    _economy.permanentGold = _profile.gold;
                    _economy.gems = _profile.gems;
                    AnalyticsAndRetentionTracker.RecordVirtualPurchase(_profile, spec.Id, isCosmetic: true);
                    SaveProfile();
                    ApplyAllEquippedCosmetics();
                    RefreshBoutiqueUi();
                    RefreshBoutiquePreviewButton();
                    RefreshWardrobe();
                    RefreshMarket();
                    RefreshHud();
                    _audioManager?.PlaySfx("sfx_cosmetic_equip", 0.95f, 0.04f);
                    if (_boutiquePreviewModal != null) _boutiquePreviewModal.gameObject.SetActive(false);
                    string celebSub = spec.Category == CosmeticCategory.Skin
                        ? "¡Has conseguido una nueva skin!"
                        : $"¡Nuevo cosmético de {CosmeticCatalog.CategoryTitle(spec.Category)} desbloqueado!";
                    ShowPurchaseCelebration(
                        subtitle: celebSub,
                        itemTitle: spec.Name,
                        itemDetail: spec.Description,
                        artwork: CosmeticTex(spec.ArtResource) ?? HeroPortrait("mascot"),
                        badgeText: RarityEs(spec.Rarity) + " · EQUIPADO",
                        accentColor: RarityColor(spec.Rarity),
                        primaryLabel: "Ver equipado en el Refugio",
                        primaryAction: () =>
                        {
                            if (_boutiquePanel != null) _boutiquePanel.gameObject.SetActive(false);
                            ShowHubPage(HubPage.Home);
                            ApplyAllEquippedCosmetics();
                        },
                        secondaryLabel: "Seguir en la Boutique",
                        secondaryAction: null,
                        sliceSingleFrameStrip: spec.Id == "skin_moon_archer");
                });
        }

        private void AttachLiveCosmeticVisualNodes()
        {
            // 1. Refuge Lobby Decorations (Torii Arch + Floating Lanterns) on _home behind campers so they shine in ALL 3 landscapes!
            if (_home != null)
            {
                Transform decorParent = _home;
                int camperSibling = _livingCampers.Count > 0 && _livingCampers[0].Image != null
                    ? _livingCampers[0].Image.transform.parent.GetSiblingIndex() : decorParent.childCount;
                _lobbyDecorTorii = AddArt(Rect("Decoración Torii", decorParent, new Vector2(-344, 24), new Vector2(268, 268)),
                    CosmeticTex("CapyV2/Cosmetics/decor_torii_arch"), Color.white);
                _lobbyDecorTorii.preserveAspect = true;
                _lobbyDecorTorii.rectTransform.SetSiblingIndex(Mathf.Max(1, camperSibling));
                _lobbyDecorTorii.gameObject.SetActive(false);

                _lobbyDecorLanterns = AddArt(Rect("Decoración Linternas", decorParent, new Vector2(308, -96), new Vector2(214, 214)),
                    CosmeticTex("CapyV2/Cosmetics/decor_lantern_pond"), Color.white);
                _lobbyDecorLanterns.preserveAspect = true;
                _lobbyDecorLanterns.rectTransform.SetSiblingIndex(Mathf.Max(1, camperSibling));
                _lobbyDecorLanterns.gameObject.SetActive(false);
            }

            // 2. Hat overlay attached to autonomous Lobby Mascot
            if (_livingCampers.Count > 0 && _livingCampers[0].Image != null)
            {
                var mascotRt = _livingCampers[0].Image.rectTransform;
                _lobbyMascotHat = AddArt(Rect("Sombrero de Capi", mascotRt, new Vector2(0, 92), new Vector2(138, 138)),
                    null, Color.white);
                _lobbyMascotHat.preserveAspect = true;
                _lobbyMascotHat.gameObject.SetActive(false);

                _lobbyEmoteBubble = HubCard("Burbuja Emote Lobby", _home, new Vector2(0, -100), new Vector2(360, 74), HubCoal, HubAmber);
                _lobbyEmoteLabel = Label("Texto Emote Lobby", _lobbyEmoteBubble, "", Vector2.zero, new Vector2(332, 58), 28, GoldStar, true);
                AddLabelOutline(_lobbyEmoteLabel, PlumInk, 2);
                _lobbyEmoteBubble.gameObject.SetActive(false);
            }

            // 3. Profile Frame overlays placed cleanly ABOVE the medallion rim in BOTH Lobby & Profile!
            if (_profileAvatarRim != null)
            {
                var rimRt = _profileAvatarRim.rectTransform;
                _profileMedallionFrame = AddArt(Rect("Marco cosmético perfil", rimRt.parent, rimRt.anchoredPosition, Vector2.one * 252f),
                    null, Color.white);
                _profileMedallionFrame.preserveAspect = true;
                _profileMedallionFrame.rectTransform.SetAsLastSibling();
                _profileMedallionFrame.gameObject.SetActive(false);
            }
            if (_lobbyAvatarRim != null)
            {
                var rimRt = _lobbyAvatarRim.rectTransform;
                _lobbyMedallionFrame = AddArt(Rect("Marco cosmético lobby", rimRt.parent, rimRt.anchoredPosition, Vector2.one * 102f),
                    null, Color.white);
                _lobbyMedallionFrame.preserveAspect = true;
                _lobbyMedallionFrame.rectTransform.SetAsLastSibling();
                _lobbyMedallionFrame.gameObject.SetActive(false);
            }

            ApplyAllEquippedCosmetics();
        }

        internal void ApplyAllEquippedCosmetics()
        {
            if (_profile?.commercial == null) return;

            // Refuge Decorations
            string decorId = _profile.commercial.equippedRefugeDecorId;
            if (_lobbyDecorTorii != null) _lobbyDecorTorii.gameObject.SetActive(decorId == "decor_torii_arch");
            if (_lobbyDecorLanterns != null) _lobbyDecorLanterns.gameObject.SetActive(decorId == "decor_lantern_pond");

            // Lobby Mascot Hat (perches cleanly above taller Boutique skins OR standard mascot head!)
            string hatId = _profile.commercial.equippedHatId;
            bool hasTallSkin = !string.IsNullOrEmpty(_profile.commercial.equippedBoutiqueSkinId);
            if (_lobbyMascotHat != null)
            {
                bool showHat = !string.IsNullOrEmpty(hatId) && CosmeticCatalog.TryGet(hatId, out var hatSpec);
                _lobbyMascotHat.gameObject.SetActive(showHat);
                if (showHat && CosmeticCatalog.TryGet(hatId, out var hs))
                {
                    _lobbyMascotHat.texture = CosmeticTex(hs.ArtResource);
                    _lobbyMascotHat.rectTransform.anchoredPosition = hatId == "hat_novvin_shades"
                        ? new Vector2(hasTallSkin ? -6 : 18, hasTallSkin ? 42 : 22)
                        : new Vector2(0, hasTallSkin ? 132 : 96);
                    _lobbyMascotHat.rectTransform.sizeDelta = hatId == "hat_novvin_shades"
                        ? new Vector2(106, 64)
                        : (hasTallSkin ? new Vector2(106, 106) : new Vector2(138, 138));
                }
            }

            // Profile Medallion Frames (Lobby + Profile screen)
            string frameId = _profile.commercial.equippedFrameId;
            Texture2D frameTex = !string.IsNullOrEmpty(frameId) && CosmeticCatalog.TryGet(frameId, out var frameSpec)
                ? CosmeticTex(frameSpec.ArtResource) : null;
            if (_profileMedallionFrame != null)
            {
                _profileMedallionFrame.texture = frameTex;
                _profileMedallionFrame.gameObject.SetActive(frameTex != null);
            }
            if (_lobbyMedallionFrame != null)
            {
                _lobbyMedallionFrame.texture = frameTex;
                _lobbyMedallionFrame.gameObject.SetActive(frameTex != null);
            }

            // Lobby Mascot Boutique Skin preview (Samurai / Astral / Pirate)
            string skinId = _profile.commercial.equippedBoutiqueSkinId;
            if (_livingCampers.Count > 0 && _livingCampers[0] != null)
            {
                var c = _livingCampers[0];
                if (!string.IsNullOrEmpty(skinId) && CosmeticCatalog.TryGet(skinId, out var skinSpec))
                {
                    var skinTex = CosmeticTex(skinSpec.ArtResource);
                    if (skinTex != null)
                    {
                        c.CustomSkinTexture = skinTex;
                        c.Image.texture = skinTex;
                        c.Image.uvRect = WholeImage;
                    }
                }
                else
                {
                    c.CustomSkinTexture = null;
                }
            }
        }

        internal void TriggerLobbyEmote()
        {
            if (_lobbyEmoteBubble == null || _livingCampers.Count == 0) return;
            string emoteId = _profile?.commercial?.equippedEmoteId;
            string text = "¡Hola, guardián! ★";
            Color tint = GoldStar;
            if (!string.IsNullOrEmpty(emoteId) && CosmeticCatalog.TryGet(emoteId, out var spec))
            {
                text = spec.EmoteText;
                tint = spec.AccentColor;
            }
            _lobbyEmoteLabel.text = text;
            _lobbyEmoteLabel.color = tint;
            _lobbyEmoteUntil = Time.unscaledTime + 2.6f;
            _lobbyEmoteBubble.gameObject.SetActive(true);
            _lobbyEmoteBubble.SetAsLastSibling();
            _audioManager?.PlaySfx("sfx_emote_pop", 0.90f, 0.08f);

            // Friendly periodic pet-care gift (+1 Fruit every 60s when greeting Capi!)
            if (Time.unscaledTime >= _lobbyEmoteRewardCooldown)
            {
                _lobbyEmoteRewardCooldown = Time.unscaledTime + 60f;
                _profile.journey.food += 1;
                SaveProfile();
                ShowHomeNotice($"{text} (+1 fruta de cariño)");
            }
            else
            {
                ShowHomeNotice(text);
            }
        }

        private void AnimateBoutiqueAndCosmetics(float now)
        {
            if (IsReducedMotionPreferred) now = 0f;
            if (_pageStack.IsVisible(_boutiquePreviewModal) &&
                CosmeticCatalog.TryGet(_previewItemId, out var spec))
            {
                if (spec.Id == "skin_moon_archer")
                    FrameStripLibrary.ApplyLoop(_previewBaseArt, _stripLib.Get(MoonSkin + "_attack"), now, 4.8f);
                else
                {
                    float bob = Mathf.Sin(now * 2.8f) * 6f;
                    _previewBaseArt.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(now * 2.4f) * 0.03f);
                    if (spec.Category == CosmeticCategory.Hat)
                        _previewOverlayArt.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * 2.2f) * 4f);
                    else if (spec.Category == CosmeticCategory.Vfx)
                    {
                        float pulse = Mathf.Repeat(now * 1.15f, 1f);
                        _previewRingArt.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(110f, 430f, pulse);
                        Color rc = spec.AccentColor;
                        rc.a = (1f - pulse) * 0.92f;
                        _previewRingArt.color = rc;
                        _previewOverlayArt.rectTransform.localRotation = Quaternion.Euler(0, 0, now * 90f);
                    }
                    else if (spec.Category == CosmeticCategory.Emote)
                    {
                        _previewEmoteText.rectTransform.anchoredPosition = new Vector2(0, 168f + bob);
                        _previewOverlayArt.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(now * 4f) * 0.08f);
                    }
                    else if (spec.Category == CosmeticCategory.Frame)
                    {
                        _previewOverlayArt.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(now * 2.5f) * 0.025f);
                    }
                }
            }

            // Animate Lobby Emote Bubble floating above Capi
            if (_pageStack.IsVisible(_home) && _lobbyEmoteBubble != null && _lobbyEmoteBubble.gameObject.activeSelf)
            {
                if (now >= _lobbyEmoteUntil || _livingCampers.Count == 0)
                {
                    _lobbyEmoteBubble.gameObject.SetActive(false);
                }
                else
                {
                    Vector2 cPos = _livingCampers[0].Position;
                    float floatUp = Mathf.Sin((_lobbyEmoteUntil - now) * 3.5f) * 5f;
                    _lobbyEmoteBubble.anchoredPosition = new Vector2(Mathf.Clamp(cPos.x, -300f, 300f), cPos.y + 178f + floatUp);
                }
            }

            // Gentle glow breath on Lobby Refuge Decorations
            if (_pageStack.IsVisible(_home) && _lobbyDecorLanterns != null && _lobbyDecorLanterns.gameObject.activeInHierarchy)
                _lobbyDecorLanterns.rectTransform.localScale = Vector3.one * (0.98f + 0.03f * Mathf.Sin(now * 2.2f));
        }
    }
}
