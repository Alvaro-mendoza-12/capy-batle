using System.Collections.Generic;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _offersGroup, _resourcesGroup;
        private Button _offersTab, _resourcesTab;
        private PortraitArtwork _productArtwork;
        private Text _productName, _productHeader, _productStatus, _productBuyLabel;
        private Button _productHeroButton, _productBuyButton;
        private PlayStoreProduct _selectedOffer;
        private readonly Text[] _productBenefits = new Text[3];
        private readonly Text[] _productDescriptions = new Text[3];
        private readonly PortraitArtwork[] _productIcons = new PortraitArtwork[3];
        private readonly List<(RawImage Art, Animation.FrameStripLibrary.Strip Frames)> _offerArtwork = new();
        private Animation.FrameStripLibrary.Strip _detailFrames;

        private RectTransform FullHubPage(string name)
        {
            var page = HubThemeRoot(name);
            _pageStack.Track(page);
            var bgTex = V2Tex("UI/HubBackdropV4") ?? V2Tex("UI/HubBackdrop");
            if (bgTex != null)
            {
                var bg = AddArt(Rect("Ilustración de sección", page, Vector2.zero, _stage.sizeDelta), bgTex, Color.white);
                FillPortraitViewport(bg.rectTransform, bg);
                bg.raycastTarget = true;
            }
            else
            {
                AddPortraitShade(page, HubCoal);
                var photo = ScenePreview(page, StoryImage("Refuge"), new Vector2(0, 633), new Vector2(1080, 655));
                photo.color = new Color(.22f, .34f, .29f, 1f);
            }
            page.gameObject.SetActive(false);
            return page;
        }

        private RawImage ScenePreview(Transform parent, Texture2D art, Vector2 at, Vector2 size)
        {
            var image = AddArt(Rect("Vista previa", parent, at, size), art, art != null ? Color.white : HubSlate);
            if (art == null) return image;
            float targetAspect = size.x / size.y;
            float sourceAspect = (float)art.width / art.height;
            if (targetAspect >= sourceAspect)
            {
                float height = Mathf.Clamp01(sourceAspect / targetAspect);
                image.uvRect = new UnityEngine.Rect(0, .52f - height * .5f, 1, height);
            }
            else
            {
                float width = targetAspect / sourceAspect;
                image.uvRect = new UnityEngine.Rect((1 - width) * .5f, 0, width, 1);
            }
            AddPreviewFrame(image);
            return image;
        }

        private void CreateLodgeMarket()
        {
            _storePanel = FullHubPage("Catálogo de la tienda");
            var panel = _storePanel;
            AddHeaderRibbon(panel, "Mercado", new Vector2(-34, 822), new Vector2(730, 128), 62);
            AddClose("Cerrar mercado", panel, 452, 822, () => ShowHubPage(HubPage.Home));
            _marketBalance = Label("Saldo en el mercado", panel, "", new Vector2(0, 734), new Vector2(935, 58), 35, GoldStar, true);
            AddLabelOutline(_marketBalance, PlumInk, 2);
            _offersTab = MakeButton("Ofertas del mercado", panel, new Vector2(-315, 634), new Vector2(295, 90), Moss,
                () => SelectMarketTab(true), out var offers);
            offers.text = "Paquetes";
            _resourcesTab = MakeButton("Canjes del mercado", panel, new Vector2(315, 634), new Vector2(295, 90), DeepTeal,
                () => SelectMarketTab(false), out var exchange);
            exchange.text = "Canjes";
            var rechargeBtn = MakeButton("Recargas del mercado", panel, new Vector2(0, 634), new Vector2(295, 90), Saffron,
                OpenGemsRecharge, out var recharge);
            recharge.text = "Recargas";
            ApplyTabStyle(rechargeBtn, false);

            _offersGroup = Rect("Paquetes", panel, Vector2.zero, Vector2.zero);
            _resourcesGroup = Rect("Canjes", panel, Vector2.zero, Vector2.zero);
            TextAsset source = Resources.Load<TextAsset>("CapyData/shop_and_gacha");
            var products = source != null ? JsonUtility.FromJson<PlayStoreCatalog>(source.text)?.shop_products : null;
            if (products != null)
            {
                foreach (var product in products)
                {
                    if (product?.one_time_purchase == true) CreateMarketOffer(product);
                }
            }

            var refills = HubCard("Recargar gemas", _offersGroup, new Vector2(0, -112), new Vector2(925, 229), HubSlate, HubAccent);
            var chest = AddArt(Rect("Cofre de gemas", refills, new Vector2(-339, 0), Vector2.one * 167),
                StoryImage("Lodge/JourneyGem3"), Color.white);
            chest.preserveAspect = true;
            AddMarketFrames(chest, "gems_chest_5500");
            MarketLine("Título", refills, "Gemas del manantial", 91, 63, 607, 60, 44, NovvinAqua, true);
            MarketLine("Contenido", refills, "El doble en la primera recarga de cada tamaño.", 91, 8, 607, 51, 27, Cream);
            MakeButton("Ver recargas del mercado", refills, new Vector2(88, -62), new Vector2(595, 78),
                Moss, OpenGemsRecharge, out var refillsLabel);
            refillsLabel.text = "Comparar recargas";

            var canje = HubCard("Canje de oro", _resourcesGroup, new Vector2(0, 446), new Vector2(931, 204), HubSlate, HubAmber);
            AddV2Icon(canje, "UI/IconCoin", new Vector2(-378, 10), new Vector2(92, 92));
            var canjeTitle = Label("Título", canje, $"{ExchangeGold:N0} de oro", new Vector2(-106, 48), new Vector2(416, 48), 41, GoldStar, true);
            canjeTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(canjeTitle, PlumInk, 2);
            var canjeSub = Label("Saldo", canje, "Para entrenar a tus defensores", new Vector2(-106, -4), new Vector2(416, 55), 28, Parchment);
            canjeSub.alignment = TextAnchor.MiddleLeft;
            _exchangeButton = MakeButton("Canjear gemas", canje, new Vector2(292, 24), new Vector2(284, 74), Moss,
                ExchangeForGold, out var buyGold);
            SetHubAction(buyGold, $"{ExchangeGems} gemas → {ExchangeGold} oro");
            buyGold.fontSize = buyGold.resizeTextMaxSize = 26;

            MakeButton("Ver eventos del mercado", canje, new Vector2(292, -56), new Vector2(284, 56), DeepTeal,
                () => ShowHubPage(HubPage.Events), out var eventLabel);
            eventLabel.text = "Premios de eventos";
            eventLabel.fontSize = eventLabel.resizeTextMaxSize = 22;

            BuildMarketSupplyBundleCards(_resourcesGroup);
            SelectMarketTab(true);
        }

        private void CreateMarketOffer(PlayStoreProduct product)
        {
            bool pass = product.removes_optional_ads;
            var card = HubCard(product.sku, _offersGroup, new Vector2(0, pass ? 141 : 402),
                new Vector2(925, pass ? 191 : 291), HubSlate, pass ? HubAccent : HubAmber);
            var art = AddArt(Rect("Ilustración", card, new Vector2(pass ? -359 : -310, 0), Vector2.one * (pass ? 145 : 250)),
                OfferArtwork(product), Color.white);
            art.preserveAspect = true;
            AddMarketFrames(art, pass ? "refuge_chest" : product.guaranteed_unit_id + "_idle");
            if (pass)
            {
                MarketLine("Nombre", card, "Pase sin anuncios", -40, 40, 403, 57, 43, Cream, true);
                MarketLine("Contenido", card, "Cofre doble y reanimación", -40, -28, 403, 62, 28, Parchment);
                MakeButton("Ver " + product.sku, card, new Vector2(296, 0), new Vector2(269, 101),
                    Moss, () => ShowProduct(product), out var benefit);
                benefit.text = "Ver beneficios";
                return;
            }
            MarketLine("Tipo", card, "BIENVENIDA", 106, 100, 574, 39, 26, NovvinAqua, true);
            MarketLine("Nombre", card, FeaturedMarketHeroName(product), 106, 44, 574, 75, 52, GoldStar, true);
            MarketLine("Contenido", card, $"{product.gems:N0} gemas   ·   {product.gold:N0} oro", 106, -24, 574, 60, 34, Cream);
            MakeButton("Ver " + product.sku, card, new Vector2(83, -91), new Vector2(532, 79), Saffron,
                () => ShowProduct(product), out var view);
            view.text = "Ver contenido";
        }

        private Text MarketLine(string name, Transform parent, string copy, float x, float y, float width,
            float height, int size, Color color, bool bold = false)
        {
            var label = Label(name, parent, copy, new Vector2(x, y), new Vector2(width, height), size, color, bold);
            label.alignment = TextAnchor.MiddleLeft;
            return label;
        }

        private void AddMarketFrames(RawImage artwork, string key)
        {
            var strip = _stripLib.Get(key);
            if (strip == null) return;
            Animation.FrameStripLibrary.ApplyFrame(artwork, strip, 0);
            _offerArtwork.Add((artwork, strip));
        }

        private string FeaturedMarketHeroName(PlayStoreProduct product) =>
            !string.IsNullOrEmpty(product.guaranteed_unit_id) && _catalog.TryGetValue(product.guaranteed_unit_id, out var hero)
                ? hero.name.Replace("Capi-", "") : product.name;

        private void CreateProductDetails()
        {
            _productPanel = FullHubPage("Detalle del paquete");
            var page = _productPanel;
            AddHeaderRibbon(page, "Paquetes del refugio", new Vector2(-35, 818), new Vector2(762, 124), 49);
            AddClose("Cerrar paquete", page, 452, 818, () => _productPanel.gameObject.SetActive(false));
            var hero = HubCard("Escaparate del paquete", page, new Vector2(0, 518), new Vector2(932, 393), HubSlate, HubAmber);
            _productArtwork = AddArt(Rect("Ilustración", hero, new Vector2(-268, 0), Vector2.one * 303), null, Color.white);
            _productArtwork.preserveAspect = true;
            _productName = MarketLine("Paquete", hero, "", 142, 37, 520, 139, 56, GoldStar, true);
            _productHeader = MarketLine("Tipo de paquete", hero, "", 142, -78, 520, 91, 31, Parchment);
            for (int i = 0; i < _productBenefits.Length; i++)
            {
                var row = HubCard("Beneficio " + (i + 1), page, new Vector2(0, 200 - i * 166),
                    new Vector2(918, 148), HubSlate, HubAccent);
                _productIcons[i] = AddArt(Rect("Icono", row, new Vector2(-368, 0), Vector2.one * 101), null, Color.white);
                _productIcons[i].preserveAspect = true;
                _productBenefits[i] = MarketLine("Título del beneficio", row, "", 46, 33, 650, 56, 39, Cream, true);
                _productDescriptions[i] = MarketLine("Cómo se usa", row, "", 46, -30, 650, 56, 31, Parchment);
            }
            _productHeroButton = MakeButton("Ver personaje del paquete", page, new Vector2(0, -325), new Vector2(765, 98), Moss,
                () =>
                {
                    string id = _selectedOffer?.guaranteed_unit_id;
                    if (string.IsNullOrEmpty(id) || !_catalog.ContainsKey(id)) return;
                    ShowHubPage(HubPage.Team);
                    SelectCampTabIndex(1);
                    SelectCollectionHero(id);
                }, out var heroLabel);
            heroLabel.text = "Ver al Caballero Rayo";
            _productBuyButton = MakeButton("Comprar paquete tienda", page, new Vector2(0, -574), new Vector2(824, 111),
                Saffron, ConfirmSelectedStoreBundlePurchase, out _productBuyLabel);
            _productStatus = Label("Estado de compra", page, "", new Vector2(0, -689), new Vector2(897, 83), 30, Cream);
            AddLabelOutline(_productStatus, PlumInk, 2);
        }

        private void ConfirmSelectedStoreBundlePurchase()
        {
            if (_selectedOffer == null || _billing?.IsProductAvailable(_selectedOffer.sku) != true) return;
            if (!CanOpenPlayCheckout()) return;
            string price = _billing.GetDisplayPrice(_selectedOffer);
            var offer = _selectedOffer;
            OpenConfirmation(
                "Sí, ir a pagar",
                $"¿Estás seguro de realizar esta compra?\n{offer.name}\nPrecio: {price}\nSe abrirá Google Play para pagar.",
                true,
                () => ExecutePlayStorePurchase(offer));
        }

        private void ShowProduct(PlayStoreProduct product)
        {
            _selectedOffer = product;
            _productName.text = product.removes_optional_ads ? "Pase sin anuncios" : "Bienvenida de Rayo";
            _productArtwork.texture = OfferArtwork(product);
            _detailFrames = _stripLib.Get(product.removes_optional_ads ? "refuge_chest" : product.guaranteed_unit_id + "_idle");
            _productArtwork.uvRect = new Rect(0, 0, 1, 1);
            Animation.FrameStripLibrary.ApplyFrame(_productArtwork, _detailFrames, 0);
            _productHeroButton.gameObject.SetActive(!product.removes_optional_ads);
            bool owned = product.removes_optional_ads ? _profile.noAdsPassPurchased : _profile.welcomePackPurchased;
            if (product.removes_optional_ads)
            {
                _productHeader.text = "Beneficios permanentes con una sola compra.";
                SetProductBenefit(0, "Cofre de ausencia", "Duplica el oro al recoger el cofre.", V2Tex("Props/PropChest"));
                SetProductBenefit(1, "Reanimación", "Vuelve al combate en los modos compatibles.", V2Tex("UI/IconHeart"));
                SetProductBenefit(2, "Sin anuncios opcionales", "Activa estos beneficios directamente.", V2Tex("UI/IconStar"));
            }
            else
            {
                _productHeader.text = "Un defensor y dos recursos. Una vez por cuenta.";
                SetProductBenefit(0, $"{product.gems:N0} gemas", "Elige aspectos en la boutique.", V2Tex("UI/IconGem"));
                SetProductBenefit(1, $"{product.gold:N0} de oro", "Entrena a tus defensores.", V2Tex("UI/IconCoin"));
                SetProductBenefit(2, FeaturedMarketHeroName(product) + " · Épico", "Añádelo a tu formación de combate.", HeroPortrait(product.guaranteed_unit_id));
            }
            bool available = _billing?.IsProductAvailable(product.sku) == true;
            bool linked = HasPlayCheckoutSession();
            _productBuyButton.interactable = !owned && available;
            _productBuyLabel.text = owned ? "Ya adquirido" : !available ? "No disponible" :
                linked ? "Comprar · " + _billing.GetDisplayPrice(product) : "Vincular NOVVIN";
            _productStatus.text = owned ? "Adquirido en tu cuenta." : !available ? "Google Play aún no ha confirmado el precio." :
                linked ? "Confirma el pedido en Google Play." : _billing.GetDisplayPrice(product) + " · Vincula tu cuenta para comprar.";
            _productPanel.SetAsLastSibling();
            _productPanel.gameObject.SetActive(true);
        }

        private void SetProductBenefit(int index, string title, string detail, Texture2D icon)
        {
            _productBenefits[index].text = title;
            _productDescriptions[index].text = detail;
            _productIcons[index].texture = icon;
        }

        private void SelectMarketTab(bool offers)
        {
            _offersGroup.gameObject.SetActive(offers);
            _resourcesGroup.gameObject.SetActive(!offers);
            _offersTab.interactable = !offers;
            _resourcesTab.interactable = offers;
            ApplyTabStyle(_offersTab, offers);
            ApplyTabStyle(_resourcesTab, !offers);
        }

        private Texture2D OfferArtwork(PlayStoreProduct product)
        {
            if (!string.IsNullOrEmpty(product.guaranteed_unit_id))
                return HeroPortrait(product.guaranteed_unit_id) ?? StoryImage("Lodge/Offer0");
            if (product.removes_optional_ads) return StoryImage("Lodge/Offer0") ?? V2Tex("Props/PropChest");
            int tier = product.base_gems switch
            {
                < 100 => 0,
                < 200 => 1,
                < 500 => 2,
                _ => 3
            };
            return StoryImage("Lodge/JourneyGem" + tier) ?? V2Tex("UI/IconGem");
        }

        private void AnimateMarketArtwork(float now)
        {
            if (IsReducedMotionPreferred || _effectsQuality == 0) now = 0f;
            if (_pageStack.IsVisible(_productPanel))
            {
                Animation.FrameStripLibrary.ApplyLoop(_productArtwork, _detailFrames, now, 6f);
                return;
            }
            if (!_pageStack.IsVisible(_storePanel) || !_offersGroup.gameObject.activeInHierarchy) return;
            foreach (var entry in _offerArtwork)
                Animation.FrameStripLibrary.ApplyLoop(entry.Art, entry.Frames, now, 6f);
        }
    }
}

