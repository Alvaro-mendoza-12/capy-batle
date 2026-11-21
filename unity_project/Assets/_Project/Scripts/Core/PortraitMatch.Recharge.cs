using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _recharge;
        private Text _rechargeBalance;
        private readonly System.Collections.Generic.List<(RawImage Image, Animation.FrameStripLibrary.Strip Strip)> _animatedGemPacks
            = new System.Collections.Generic.List<(RawImage, Animation.FrameStripLibrary.Strip)>();
        private Button _buyFragment;
        private Text _fragmentCost;
        private const int FragmentGold = 250;

        private void CreateGemsRecharge()
        {
            _recharge = FullHubPage("Recarga de gemas");
            var panel = _recharge;
            AddHeaderRibbon(panel, "Recarga de gemas", new Vector2(-34, 788), new Vector2(760, 124), 52);
            AddClose("Cerrar recarga", panel, 452, 788, () => _recharge.gameObject.SetActive(false));
            var balance = HubCard("Saldo", panel, new Vector2(0, 608), new Vector2(935, 163), HubSlate, HubAmber);
            AddV2Icon(balance, "UI/IconGem", new Vector2(-358, 0), new Vector2(93, 92));
            var balanceTitle = Label("Etiqueta", balance, "Tu saldo", new Vector2(-115, 37), new Vector2(351, 48), 32, NovvinAqua, true);
            balanceTitle.alignment = TextAnchor.MiddleLeft;
            _rechargeBalance = Label("Cantidad", balance, "", new Vector2(-71, -26), new Vector2(440, 67), 54, Cream, true);
            _rechargeBalance.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_rechargeBalance, PlumInk, 2);
            MakeButton("Abrir Santuario desde gemas", balance, new Vector2(299, 46), new Vector2(252, 64),
                Moss, () => { ShowHubPage(HubPage.Team); SelectCampTabIndex(2); }, out var sanctuary);
            sanctuary.text = "Santuario";
            MakeButton("Ver skins desde Recarga", balance, new Vector2(299, -42), new Vector2(252, 64), DeepTeal,
                () => { _recharge.gameObject.SetActive(false); OpenWardrobe(); }, out var skins);
            skins.text = "Ver skins";

            var catalog = Resources.Load<TextAsset>("CapyData/shop_and_gacha");
            var products = catalog == null ? null : JsonUtility.FromJson<PlayStoreCatalog>(catalog.text)?.shop_products;
            var gemProducts = new System.Collections.Generic.List<PlayStoreProduct>(8);
            foreach (var p in products ?? Array.Empty<PlayStoreProduct>())
                if (p.base_gems > 0 && !p.one_time_purchase) gemProducts.Add(p);

            var list = VerticalHubList(panel, "Lista de recargas", new Vector2(0, 4), new Vector2(960, 996),
                Mathf.Max(996, gemProducts.Count * 165 + 3));
            for (int index = 0; index < gemProducts.Count; index++)
            {
                var product = gemProducts[index];
                bool featured = index == gemProducts.Count - 1;
                var row = HubCard(product.sku, list, new Vector2(0, -84 - 165 * index), new Vector2(935, 154),
                    HubSlate, featured ? HubAmber : HubAccent);
                if (featured)
                {
                    var img = row.GetComponent<Image>();
                    var featSp = V2NineSlice("PanelFeatured", new Vector4(58, 58, 58, 58));
                    if (img != null && featSp != null)
                    {
                        img.sprite = featSp;
                        img.pixelsPerUnitMultiplier = 1.75f;
                    }
                }
                row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
                row.anchoredPosition = new Vector2(0, -84 - 165 * index);
                float iconSize = product.base_gems < 100 ? 100f : product.base_gems < 200 ? 118f : 128f;
                var art = AddArt(Rect("Bolsa", row, new Vector2(-324, 0), Vector2.one * iconSize), OfferArtwork(product), Color.white);
                art.preserveAspect = true;
                var strip = _stripLib.Get(product.sku);
                if (strip != null)
                {
                    art.preserveAspect = false;
                    Animation.FrameStripLibrary.ApplyFrame(art, strip, 0);
                    _animatedGemPacks.Add((art, strip));
                }
                var quantity = Label("Cantidad", row, $"{product.base_gems:N0} gemas", new Vector2(-36, 31), new Vector2(390, 59), 44, featured ? GoldStar : Cream, true);
                quantity.alignment = TextAnchor.MiddleLeft;
                AddLabelOutline(quantity, PlumInk, 2);
                var bonus = Label("Primera recarga", row, OfferContents(product), new Vector2(-11, -34), new Vector2(435, 58), 28, featured ? NovvinAqua : HubAmber);
                bonus.alignment = TextAnchor.MiddleLeft;
                var action = MakeButton("Recarga " + product.sku, row, new Vector2(309, 0), new Vector2(239, 88), Moss,
                    () => ShowCheckoutAvailability(product), out var button);
                action.transition = Selectable.Transition.None;
                _gemPackageActions.Add((product.sku, action, button));
                button.text = "Ver";
            }
            var checkout = HubCard("Estado de Google Play", panel, new Vector2(0, -589), new Vector2(935, 142), HubSlate, HubAccent);
            _checkoutStatus = Label("Disponibilidad", checkout, "", Vector2.zero, new Vector2(862, 101), 33, Parchment);
            _checkoutStatus.text = StoreUnavailable;
        }

        private readonly System.Collections.Generic.List<(string Sku, Button Button, Text Label)> _gemPackageActions = new();
        private string _selectedRechargeSku;

        private const string StoreUnavailable = "Google Play · Las compras están desactivadas en esta versión.";
        private Text _checkoutStatus;

        private void AnimateGemPacks(float time)
        {
            if (!_recharge.gameObject.activeInHierarchy) return;
            for (int i = 0; i < _animatedGemPacks.Count; i++)
            {
                var (image, strip) = _animatedGemPacks[i];
                Animation.FrameStripLibrary.ApplyLoop(image, strip, time + i * .24f, 5f);
            }
        }

        private void ShowCheckoutAvailability(PlayStoreProduct product)
        {
            _selectedRechargeSku = product.sku;
            RefreshRechargeSelection();
            _checkoutStatus.text = $"{OfferContents(product)}\n{StoreUnavailable}";
        }

        private void RefreshRechargeSelection()
        {
            foreach (var (sku, button, label) in _gemPackageActions)
            {
                bool selected = sku == _selectedRechargeSku;
                ApplyButtonSkin(button, selected ? "BtnGold" : "BtnJade", Color.white, darkText: selected);
                label.text = selected ? "Seleccionado" : "Ver";
            }
        }

        private void OpenGemsRecharge()
        {
            _selectedRechargeSku = null;
            RefreshRechargeSelection();
            _walletPanel.gameObject.SetActive(false);
            _productPanel.gameObject.SetActive(false);
            _checkoutStatus.text = StoreUnavailable;
            _rechargeBalance.text = $"{_economy.gems:N0} gemas";
            _recharge.SetAsLastSibling();
            _recharge.gameObject.SetActive(true);
        }

        private void AddClose(string name, Transform panel, float x, float y, UnityEngine.Events.UnityAction close)
        {
            if (!UsesHubTheme(panel))
            {
                CedarButton(name, panel, new Vector2(x, y), new Vector2(85, 77), Cedar, close, out var woodMark);
                woodMark.text = "×";
                woodMark.fontSize = woodMark.resizeTextMaxSize = 52;
                return;
            }
            Texture2D closeTex = V2Tex("UI/BtnClose");
            if (closeTex != null)
            {
                var frame = Rect(name, panel, new Vector2(x, y), new Vector2(88, 88));
                var img = frame.gameObject.AddComponent<Image>();
                img.sprite = Sprite.Create(closeTex, new Rect(0, 0, closeTex.width, closeTex.height), Vector2.one * 0.5f, 100f);
                img.preserveAspect = true;
                img.raycastTarget = true;
                var sh = frame.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.08f, 0.04f, 0.14f, 0.58f);
                sh.effectDistance = new Vector2(0, -5);
                var btn = frame.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                frame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(btn);
                btn.onClick.AddListener(() => { PlayCue(0); close(); });
                return;
            }
            MakeButton(name, panel, new Vector2(x, y), new Vector2(94, 94), Clay, close, out var mark);
            mark.text = "×";
            mark.fontSize = mark.resizeTextMaxSize = 52;
        }

        private void CreateAltarFragment(Transform altar)
        {
            _buyFragment = MakeButton("Canjear fragmento", altar, new Vector2(0, -634), new Vector2(780, 92), Moss,
                BuyAltarFragment, out _fragmentCost);
            SetHubAction(_fragmentCost, $"Fragmento de Arquero · {FragmentGold} oro");
        }

        private void BuyAltarFragment()
        {
            if (_playing || _economy.permanentGold < FragmentGold) return;
            _economy.permanentGold -= FragmentGold;
            PlayerProgression.AddFragments(_profile, "capi_archer", 1);
            SaveProfile();
            _drawStatus.text = "Recibiste 1 fragmento del Arquero de Bambú.";
            PlayCue(2);
            RefreshCamp();
            RefreshHud();
        }
    }
}

