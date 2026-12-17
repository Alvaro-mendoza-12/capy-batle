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

        private RectTransform FullHubPage(string name)
        {
            var page = HubThemeRoot(name);
            var bgTex = FlightArt(name switch
            {
                "Refugio" or "Mi perfil" => "Crew",
                "Catálogo de la tienda" or "Boutique del Santuario" or "Recarga de gemas" => "Bazaar",
                "Caminos del Junco" => "Cover",
                _ => "Sky"
            });
            if (bgTex != null)
            {
                var bg = AddArt(Rect("Ilustración de sección", page, Vector2.zero, _stage.sizeDelta), bgTex, new Color32(136,162,188,255));
                FillPortraitViewport(bg.rectTransform, bg);
                bg.raycastTarget = true;
                var haze = AddArt(Rect("Sombra ambiental", page, Vector2.zero, _stage.sizeDelta),null,new Color32(3,18,41,86));
                FillPortraitViewport(haze.rectTransform, haze);
                if (name == "Catálogo de la tienda" || name == "Boutique del Santuario")
                    Weather(page,FlightWeather.Sky.Meadow);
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
            ApplyButtonSkin(rechargeBtn, "BtnJade", Color.white, darkText: false);

            _offersGroup = Rect("Paquetes", panel, Vector2.zero, Vector2.zero);
            _resourcesGroup = Rect("Canjes", panel, Vector2.zero, Vector2.zero);
            TextAsset source = Resources.Load<TextAsset>("CapyData/shop_and_gacha");
            var products = source != null ? JsonUtility.FromJson<PlayStoreCatalog>(source.text)?.shop_products : null;
            if (products != null)
            {
                for (int i = 0; i < products.Length; i++)
                {
                    var product = products[i];
                    if (!product.one_time_purchase) continue;
                    int column = i % 2;
                    int row = i / 2;
                    var card = HubCard(product.sku, _offersGroup, new Vector2(column == 0 ? -236 : 236, 356 - 412 * row),
                        new Vector2(449, 383), HubSlate, i == 0 ? HubAmber : HubAccent);
                    Postcard(card,"Tradewinds",2,3,column,new Vector2(0,99),new Vector2(407,148),FlightWeather.Sky.Deck);
                    var offerTitle = Label("Nombre", card, OfferTitle(product), new Vector2(0, -5), new Vector2(410, 57), 41, Cream, true);
                    AddLabelOutline(offerTitle, PlumInk, 2);
                    Label("Contenido", card, OfferContents(product), new Vector2(0, -64), new Vector2(390, 72), 26, Parchment);
                    MakeButton("Ver " + product.sku, card, new Vector2(0, -141), new Vector2(339, 73), i == 0 ? Saffron : Moss,
                        () => ShowProduct(product), out var view);
                    SetHubAction(view, "Ver paquete");
                }
            }

            var refills = HubCard("Recargar gemas", _offersGroup, new Vector2(0, -48), new Vector2(925, 344), HubSlate, HubAmber);
            Postcard(refills, "Vault", 2, 3, 5, new Vector2(-248, 0), new Vector2(387, 296), FlightWeather.Sky.Deck);
            var refillTitle = Label("Título", refills, "Tesoro de gemas", new Vector2(193, 96), new Vector2(471, 71), 46, GoldStar, true);
            AddLabelOutline(refillTitle, PlumInk, 2);
            Label("Contenido", refills, "Seis tamaños con Google Play.\nBono inicial por cada paquete.", new Vector2(193, 14), new Vector2(471, 94), 28, Parchment);
            MakeButton("Ver recargas del mercado", refills, new Vector2(193, -96), new Vector2(421, 91),
                Saffron, OpenGemsRecharge, out var refillsLabel);
            refillsLabel.text = "Ver recargas";

            var canje = HubCard("Canje de oro", _resourcesGroup, new Vector2(0, 446), new Vector2(931, 204), HubSlate, HubAmber);
            FlightIcon(canje, 12, new Vector2(-378,10), 108);
            var canjeTitle = Label("Título", canje, "Canje Rápido de Oro", new Vector2(-106, 48), new Vector2(416, 48), 36, GoldStar, true);
            canjeTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(canjeTitle, PlumInk, 2);
            var canjeSub = Label("Saldo", canje, "Convierte gemas en oro al instante para mejoras.", new Vector2(-106, -4), new Vector2(416, 46), 22, Parchment);
            canjeSub.alignment = TextAnchor.MiddleLeft;
            _exchangeButton = MakeButton("Canjear gemas", canje, new Vector2(292, 24), new Vector2(284, 74), Moss,
                () => OpenConfirmation("Canjear", $"Usar {ExchangeGems} gemas por {ExchangeGold} de oro.\nTe quedarán {_economy.gems - ExchangeGems:N0} gemas y {_economy.permanentGold + ExchangeGold:N0} de oro.",
                    _economy.gems >= ExchangeGems, ExchangeForGold), out var buyGold);
            SetHubAction(buyGold, $"{ExchangeGems} gemas → {ExchangeGold} oro");
            buyGold.fontSize = buyGold.resizeTextMaxSize = 26;

            MakeButton("Ver eventos del mercado", canje, new Vector2(292, -56), new Vector2(284, 56), DeepTeal,
                () => ShowHubPage(HubPage.Events), out var eventLabel);
            eventLabel.text = "Premios de eventos";
            eventLabel.fontSize = eventLabel.resizeTextMaxSize = 22;

            BuildMarketSupplyBundleCards(_resourcesGroup);
            SelectMarketTab(true);
        }

        private void CreateProductDetails()
        {
            _productPanel = HubDestination("Detalle del paquete", out var page);
            _productName = Label("Paquete", page, "", new Vector2(-38, 592), new Vector2(805, 88), 55, GoldStar, true);
            AddClose("Cerrar paquete", page, 428, 628, () => _productPanel.gameObject.SetActive(false));
            _productHeader = Label("Tipo de paquete", page, "", new Vector2(0, 490), new Vector2(840, 69), 30, Parchment);
            _productArtwork = AddArt(Rect("Ilustración", page, new Vector2(0, 315), new Vector2(335, 263)), null, Color.white);
            _productArtwork.preserveAspect = true;
            for (int i = 0; i < _productBenefits.Length; i++)
            {
                var row = HubCard("Beneficio " + (i + 1), page, new Vector2(0, 92 - i * 166),
                    new Vector2(856, 148), HubSlate, HubAccent);
                _productIcons[i] = AddArt(Rect("Icono", row, new Vector2(-337, 0), Vector2.one * 88), null, Color.white);
                _productIcons[i].preserveAspect = true;
                _productBenefits[i] = Label("Título del beneficio", row, "", new Vector2(54, 32), new Vector2(619, 49), 36, Cream, true);
                _productBenefits[i].alignment = TextAnchor.MiddleLeft;
                _productDescriptions[i] = Label("Cómo se usa", row, "", new Vector2(54, -28), new Vector2(619, 67), 28, Parchment);
                _productDescriptions[i].alignment = TextAnchor.MiddleLeft;
            }
            _productHeroButton = MakeButton("Ver personaje del paquete", page, new Vector2(0, -408), new Vector2(733, 92), Moss,
                () =>
                {
                    string id = _selectedOffer?.guaranteed_unit_id;
                    if (string.IsNullOrEmpty(id) || !_catalog.ContainsKey(id)) return;
                    ShowHubPage(HubPage.Team);
                    SelectCampTabIndex(1);
                    SelectCollectionHero(id);
                }, out var hero);
            hero.text = "Ver al Caballero Rayo";
            _productBuyButton = MakeButton("Comprar paquete tienda", page, new Vector2(0, -536), new Vector2(733, 96),
                Saffron, ConfirmSelectedStoreBundlePurchase, out _productBuyLabel);
            _productStatus = Label("Estado de compra", page, "", new Vector2(0, -636), new Vector2(840, 62), 27, Parchment);
        }

        private void ConfirmSelectedStoreBundlePurchase()
        {
            if (!CanUseStore || _selectedOffer == null || !_billing.IsProductAvailable(_selectedOffer.sku)) return;
            string price = _billing.GetDisplayPrice(_selectedOffer);
            var offer = _selectedOffer;
            OpenConfirmation(
                "Sí, ir a pagar",
                $"¿Estás seguro de realizar esta compra?\n{offer.name}\nPrecio: {price}\nSe abrirá Google Play para pagar.",
                true,
                () =>
                {
                    if (price != _billing.GetDisplayPrice(offer) || (offer.removes_optional_ads ? _profile.noAdsPassPurchased : _profile.welcomePackPurchased))
                    {
                        ShowProduct(offer);
                        _productStatus.text = "La oferta cambió. Revisa el paquete antes de confirmar.";
                        return;
                    }
                    ExecutePlayStorePurchase(offer);
                });
        }

        private void ShowProduct(PlayStoreProduct product)
        {
            _selectedOffer = product;
            _productName.text = product.name;
            _productArtwork.texture = OfferArtwork(product);
            _productHeroButton.gameObject.SetActive(!product.removes_optional_ads);
            bool owned = product.removes_optional_ads ? _profile.noAdsPassPurchased : _profile.welcomePackPurchased;
            string price = _billing != null ? _billing.GetDisplayPrice(product) : product.FormattedFallbackPrice;
            if (product.removes_optional_ads)
            {
                _productHeader.text = "Compra única permanente con Google Play";
                SetProductBenefit(0, "Cofre de ausencia", "Incluye el beneficio de duplicar el oro del cofre.", V2Tex("Props/PropChest"));
                SetProductBenefit(1, "Reanimación", "Incluye el beneficio de reanimar cuando el modo lo permita.", V2Tex("UI/IconHeart"));
                SetProductBenefit(2, "Recompensas opcionales", "Canjea beneficios adicionales sin ver anuncios.", V2Tex("UI/IconStar"));
                _productStatus.text = owned ? "Ya activo en tu cuenta." : "Compra segura vía Google Play Billing.";
            }
            else
            {
                _productHeader.text = "Contenido fijo · Un paquete por cuenta";
                SetProductBenefit(0, $"{product.gems:N0} gemas", "Úsalas en Skins, Armas o el Santuario.", V2Tex("UI/IconGem"));
                SetProductBenefit(1, $"{product.gold:N0} de oro", "Úsalo para subir de nivel a tus defensores.", V2Tex("UI/IconCoin"));
                SetProductBenefit(2, ShortHeroName(product.guaranteed_unit_id) + " · Épico", "Desbloquea al Caballero Rayo para tu formación.", HeroPortrait(product.guaranteed_unit_id));
                _productStatus.text = owned ? "Paquete ya reclamado en esta cuenta." : "Se entrega cuando NOVVIN verifica la compra.";
            }
            bool available = CanUseStore && _billing.IsProductAvailable(product.sku);
            _productBuyButton.interactable = !owned && available;
            _productBuyLabel.text = owned ? "Ya adquirido" : available ? $"Comprar · {price}" : "No disponible";
            if (!owned && !available) _productStatus.text = StoreStatus;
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

        private static string OfferTitle(PlayStoreProduct product) => product.removes_optional_ads ? "Pase sin anuncios" :
            product.one_time_purchase ? "Bienvenida" : $"{product.base_gems:N0} gemas";

        private static string OfferContents(PlayStoreProduct product) => product.removes_optional_ads ? "Beneficios de anuncios opcionales" :
            product.one_time_purchase ? $"{product.gems:N0} gemas · {product.gold:N0} oro\nCaballero Rayo" : $"{(int)(product.base_gems * product.first_purchase_multiplier):N0} en la primera compra";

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
            if (!_storePanel.gameObject.activeSelf) return;
            float amplitude = _effectsQuality == 0 ? 0 : 8;
            if (_productPanel.gameObject.activeSelf && _productArtwork != null)
                _productArtwork.rectTransform.anchoredPosition = new Vector2(0, 315 + Mathf.Sin(now * 2) * amplitude);
        }
    }
}

