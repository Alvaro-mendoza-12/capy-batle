using System;
using System.Collections.Generic;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _recharge;
        private Text _rechargeBalance;
        private readonly List<(RawImage Image, Animation.FrameStripLibrary.Strip Strip)> _animatedGemPacks = new();
        private readonly List<RawImage> _gemGlints = new(4);
        private Animation.FrameStripLibrary.Strip _gemGlintFrames;
        private readonly List<(PlayStoreProduct Product, Button Button, Text Label, Text BonusLabel, Text Price)> _gemPackageActions = new();
        private readonly Dictionary<string, PlayStoreProduct> _shopProductsBySku = new(StringComparer.Ordinal);
        private GooglePlayBillingService _billing;
        private Button _buyFragment;
        private Text _fragmentCost;
        private Text _checkoutStatus;
        private string _selectedRechargeSku;
        private const int FragmentGold = 200;

        private void CreateGemsRecharge()
        {
            _billing = GetComponent<GooglePlayBillingService>();
            if (_billing == null) _billing = gameObject.AddComponent<GooglePlayBillingService>();
            _billing.OnCatalogUpdated += RefreshBillingPricesUi;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
            _billing.DeliverTestPurchase = HandlePlayBillingPurchaseGranted;
#endif
            _billing.DeliverServerVerifiedPurchase = HandleServerAuthorizedPurchaseGranted;
            _billing.ServerReceiptVerifierAsync = VerifyPurchaseAuthoritativelyBeforeDeliveryAsync;
            _billing.OnPurchaseError += HandlePlayBillingPurchaseError;
            _billing.OnPurchasePending += HandlePlayBillingPurchasePending;
            _billing.OnPurchaseCanceled += HandlePlayBillingPurchaseCanceled;
            _billing.OnRestoreCompleted += HandlePlayBillingRestoreCompleted;

            _recharge = FullHubPage("Recarga de gemas");
            var panel = _recharge;
            AddHeaderRibbon(panel, "Recargas de gemas", new Vector2(-34, 818), new Vector2(760, 124), 51);
            AddClose("Cerrar recarga", panel, 452, 818, () => _recharge.gameObject.SetActive(false));
            var balance = HubCard("Saldo", panel, new Vector2(0, 638), new Vector2(935, 148), HubSlate, HubAmber);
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
            skins.text = "Skins y Armas";

            var catalog = Resources.Load<TextAsset>("CapyData/shop_and_gacha");
            var products = catalog == null ? null : JsonUtility.FromJson<PlayStoreCatalog>(catalog.text)?.shop_products;
            _shopProductsBySku.Clear();
            var gemProducts = new List<PlayStoreProduct>(8);
            foreach (var p in products ?? Array.Empty<PlayStoreProduct>())
            {
                if (p == null || string.IsNullOrEmpty(p.sku)) continue;
                _shopProductsBySku[p.sku] = p;
                if (p.base_gems > 0 && !p.one_time_purchase) gemProducts.Add(p);
            }
            _billing.Initialize(products);
            _gemGlintFrames = _stripLib.Get("defeat_firefly");

            var guide = Label("Regla del bono", panel, "Primera recarga de cada tamaño ×2", new Vector2(0, 517),
                new Vector2(922, 63), 38, GoldStar, true);
            AddLabelOutline(guide, PlumInk, 2);
            const float rowStep = 337f;
            var list = VerticalHubList(panel, "Lista de recargas", new Vector2(0, -47), new Vector2(958, 1038),
                Mathf.Max(1038, ((gemProducts.Count + 1) / 2) * rowStep));
            for (int index = 0; index < gemProducts.Count; index++)
            {
                var product = gemProducts[index];
                bool featured = index == gemProducts.Count - 1;
                var location = new Vector2(index % 2 == 0 ? -237 : 237, -166 - rowStep * (index / 2));
                var row = HubCard(product.sku, list, location, new Vector2(453, 317),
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
                row.anchoredPosition = location;
                float iconSize = index < 2 ? 123f : 142f;
                var art = AddArt(Rect("Bolsa", row, new Vector2(-127, 67), Vector2.one * iconSize), OfferArtwork(product), Color.white);
                art.preserveAspect = true;
                var strip = _stripLib.Get(product.sku);
                if (strip != null)
                {
                    Animation.FrameStripLibrary.ApplyFrame(art, strip, 0);
                    _animatedGemPacks.Add((art, strip));
                }
                else if (_gemGlintFrames != null)
                {
                    var gleam = AddArt(Rect("Reflejo en la gema", art.rectTransform, new Vector2(8, 12), Vector2.one * 56f),
                        null, Color.white);
                    gleam.raycastTarget = false;
                    Animation.FrameStripLibrary.ApplyFrame(gleam, _gemGlintFrames, 0);
                    _gemGlints.Add(gleam);
                }
                var quantity = MarketLine("Cantidad", row, $"{product.base_gems:N0}", 69, 93, 219, 73, 62, featured ? GoldStar : Cream, true);
                AddLabelOutline(quantity, PlumInk, 2);
                MarketLine("Unidad", row, "gemas", 69, 41, 219, 42, 31, Parchment);
                var bonus = Label("Primera recarga", row, GemPackSubtitle(product, index), new Vector2(0, -14), new Vector2(405, 48), 30, NovvinAqua, true);
                var price = Label("Precio de Google Play", row, "", new Vector2(0, -58), new Vector2(403, 42), 30, Cream, true);
                var action = MakeButton("Recarga " + product.sku, row, new Vector2(0, -110), new Vector2(393, 76), Moss,
                    () => PurchaseGemPack(product), out var button);
                action.transition = Selectable.Transition.None;
                _gemPackageActions.Add((product, action, button, bonus, price));
                button.text = "No disponible";
            }
            var checkout = HubCard("Estado de Google Play", panel, new Vector2(0, -674), new Vector2(935, 166), HubSlate, HubAccent);
            _checkoutStatus = Label("Disponibilidad", checkout, _billing.LastStatusMessage, new Vector2(-190, 0), new Vector2(490, 118), 25, Parchment);
            _checkoutStatus.alignment = TextAnchor.MiddleLeft;
            MakeButton("Restaurar compras Google Play", checkout, new Vector2(180, 0), new Vector2(204, 82), Moss,
                TriggerManualPlayRestore, out var restoreBtnLbl);
            restoreBtnLbl.text = "Restaurar\ncompras";
            restoreBtnLbl.resizeTextMaxSize = 23;
            MakeButton("Política y reembolsos Google Play", checkout, new Vector2(364, 0), new Vector2(142, 82), DeepTeal,
                OpenPlayRefundPolicyDialog, out var refundBtnLbl);
            refundBtnLbl.text = "Ayuda";
            refundBtnLbl.resizeTextMaxSize = 23;
        }

        internal void TriggerManualPlayRestore()
        {
            if (_checkoutStatus != null) _checkoutStatus.text = "Verificando compras previas en Google Play...";
            _billing?.RestorePurchases();
        }

        private void OpenPlayRefundPolicyDialog()
        {
            OpenConfirmation(
                "Abrir Google Play",
                "Política de reembolsos y soporte\nTodas las compras se procesan con Google Play.\nPuedes pedir un reembolso desde tu historial de Google Play o escribiendo a soporte@novvinapp.com con tu ID de pedido (GPA).",
                true,
                () => Application.OpenURL("https://play.google.com/store/account/orderhistory"));
        }

        private string GemPackSubtitle(PlayStoreProduct product, int tierIndex)
        {
            bool claimed = _profile?.localContent != null && (_profile.localContent.firstRechargeMask & (1 << tierIndex)) != 0;
            if (!claimed && product.first_purchase_multiplier > 1f)
                return $"1.ª vez · {Mathf.RoundToInt(product.base_gems * product.first_purchase_multiplier):N0} en total";
            return claimed ? "Bono ya utilizado" : "Recarga habitual";
        }

        private void AnimateGemPacks(float time)
        {
            if (!_pageStack.IsVisible(_recharge)) return;
            bool reduced = IsReducedMotionPreferred || _effectsQuality == 0;
            for (int i = 0; i < _animatedGemPacks.Count; i++)
            {
                var (image, strip) = _animatedGemPacks[i];
                Animation.FrameStripLibrary.ApplyLoop(image, strip, reduced ? 0f : time + i * .24f, 5f);
            }
            for (int i = 0; i < _gemGlints.Count; i++)
            {
                var gleam = _gemGlints[i];
                float phase = Mathf.Repeat(time + i * 1.07f, 4.8f);
                gleam.enabled = !reduced && phase < .85f;
                if (gleam.enabled) Animation.FrameStripLibrary.ApplyNormalized(gleam, _gemGlintFrames, phase / .85f);
            }
        }

        private void PurchaseGemPack(PlayStoreProduct product)
        {
            if (product == null || _billing?.IsProductAvailable(product.sku) != true) return;
            if (!CanOpenPlayCheckout()) return;
            AnalyticsAndRetentionTracker.RecordProductConsulted(_profile, product.sku);
            _selectedRechargeSku = product.sku;
            RefreshRechargeSelection();
            int tierIdx = _gemPackageActions.FindIndex(x => x.Product.sku == product.sku);
            bool firstTime = tierIdx >= 0 && (_profile.localContent.firstRechargeMask & (1 << tierIdx)) == 0;
            int totalGems = firstTime && product.first_purchase_multiplier > 1f
                ? Mathf.RoundToInt(product.base_gems * product.first_purchase_multiplier)
                : product.base_gems;
            string price = _billing.GetDisplayPrice(product);
            string bonusTag = firstTime && product.first_purchase_multiplier > 1f ? " (incluye bono ×2)" : "";
            OpenConfirmation(
                "Sí, ir a pagar",
                $"¿Estás seguro de realizar esta compra?\n{product.name} · {totalGems:N0} gemas{bonusTag}\nPrecio: {price}\nSe abrirá Google Play para pagar.",
                true,
                () => ExecutePlayStorePurchase(product));
        }

        private bool HasPlayCheckoutSession()
        {
            var identity = _profile?.identity;
            if (identity?.IsNovvinLinked != true || identity.sessionState != "active") return false;
            var stored = _tokenVault?.Load();
            return stored != null && stored.novvinAccountId == identity.novvinAccountId &&
                !string.IsNullOrWhiteSpace(stored.accessToken);
        }

        private bool CanOpenPlayCheckout()
        {
            if (HasPlayCheckoutSession()) return true;
            OpenConfirmation("Conectar con NOVVIN",
                "Vincula tu cuenta para guardar el pedido y recuperar tus compras. Después podrás elegir el paquete y confirmar su precio en Google Play.",
                !_novvinAuthBusy, () => BeginNovvinSignIn(isLinkingFromGuest: _profile?.identity?.IsNovvinLinked != true));
            return false;
        }

        private void ExecutePlayStorePurchase(PlayStoreProduct product)
        {
            if (product == null || _billing?.IsProductAvailable(product.sku) != true) return;
            if (!CanOpenPlayCheckout()) return;
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, product.sku, "initiated");
            string price = _billing.GetDisplayPrice(product);
            string status = $"Abriendo Google Play · {product.name} ({price})...";
            if (_checkoutStatus != null) _checkoutStatus.text = status;
            if (_productStatus != null) _productStatus.text = status;
            _billing.Purchase(product.sku, _profile.playerId);
        }

        private void RefreshBillingPricesUi()
        {
            RefreshRechargeSelection();
            if (_checkoutStatus != null && _billing != null)
                _checkoutStatus.text = RechargeCatalogStatus();
            if (_productPanel != null && _productPanel.gameObject.activeSelf && _selectedOffer != null)
                ShowProduct(_selectedOffer);
        }

        private void RefreshRechargeSelection()
        {
            bool linked = HasPlayCheckoutSession();
            for (int i = 0; i < _gemPackageActions.Count; i++)
            {
                var (product, button, label, bonusLabel, price) = _gemPackageActions[i];
                bool selected = product.sku == _selectedRechargeSku;
                bool available = _billing?.IsProductAvailable(product.sku) == true;
                ApplyButtonSkin(button, !available ? "TabInactive" : selected ? "BtnGold" : "BtnJade",
                    available ? Color.white : new Color32(182, 185, 202, 255), darkText: available && selected);
                button.interactable = available;
                price.text = available ? _billing.GetDisplayPrice(product) : "";
                label.text = !available ? "No disponible" : linked ? "Elegir recarga" : "Vincular NOVVIN";
                if (bonusLabel != null) bonusLabel.text = GemPackSubtitle(product, i);
            }
        }

        private string RechargeCatalogStatus()
        {
            if (_billing == null || !_gemPackageActions.Exists(entry => _billing.IsProductAvailable(entry.Product.sku)))
                return _billing?.LastStatusMessage ?? "Esperando el catálogo de Google Play.";
            return HasPlayCheckoutSession() ? "Elige una recarga para confirmar en Google Play." :
                "Vincula NOVVIN para comprar con Google Play.";
        }

#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
        internal bool HandlePlayBillingPurchaseGranted(string sku, string receipt)
        {
            if (_profile == null || !_shopProductsBySku.TryGetValue(sku, out var product) ||
                (!product.one_time_purchase && product.base_gems <= 0)) return false;

            _profile.deliveredPlayReceipts ??= new List<string>();
            if (_profile.deliveredPlayReceipts.Contains(receipt))
            {
                AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "duplicate_blocked");
                SaveProfile();
                return true;
            }
            _profile.deliveredPlayReceipts.Add(receipt);
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "completed");

            string celebSubtitle = null;
            string celebTitle = null;
            string celebDetail = null;
            Texture2D celebArt = null;
            string celebBadge = "GOOGLE PLAY VERIFICADO";
            string celebSecondaryLabel = "Explorar Boutique";
            Action celebSecondaryAction = () =>
            {
                if (_recharge != null) _recharge.gameObject.SetActive(false);
                if (_productPanel != null) _productPanel.gameObject.SetActive(false);
                OpenBoutique();
            };

            if (product.one_time_purchase)
            {
                if (product.removes_optional_ads)
                {
                    if (!_profile.noAdsPassPurchased)
                    {
                        _profile.noAdsPassPurchased = true;
                        LocalContentRules.Record(_profile.localContent, "Google Play · Pase Sin Anuncios activado");
                        if (_productStatus != null) _productStatus.text = "¡Pase Sin Anuncios activado!";
                        celebSubtitle = "¡Beneficio permanente activado!";
                        celebTitle = product.name;
                        celebDetail = "Cofre duplicado, reanimación y recompensas opcionales sin anuncios.";
                        celebArt = OfferArtwork(product);
                        celebSecondaryLabel = "Ver inventario";
                        celebSecondaryAction = OpenInventory;
                    }
                }
                else if (!_profile.welcomePackPurchased)
                {
                    _profile.welcomePackPurchased = true;
                    _economy.AddGems(product.gems);
                    _economy.AddPermanentGold(product.gold);
                    if (!string.IsNullOrEmpty(product.guaranteed_unit_id))
                    {
                        if (!_profile.journey.adopted.Contains(product.guaranteed_unit_id))
                            _profile.journey.adopted.Add(product.guaranteed_unit_id);
                        PlayerProgression.AddFragments(_profile, product.guaranteed_unit_id, 5);
                    }
                    LocalContentRules.Record(_profile.localContent, $"Google Play · Paquete Bienvenida (+{product.gems} gemas, +{product.gold:N0} oro)");
                    if (_productStatus != null) _productStatus.text = $"¡Recibiste {product.gems} gemas, {product.gold:N0} oro y Caballero Rayo!";
                    celebSubtitle = "¡Paquete exclusivo desbloqueado!";
                    celebTitle = product.name;
                    celebDetail = $"+{product.gems:N0} gemas · +{product.gold:N0} oro · Caballero Rayo (Épico)";
                    celebArt = HeroPortrait(product.guaranteed_unit_id) ?? OfferArtwork(product);
                    celebSecondaryLabel = "Ver equipo";
                    celebSecondaryAction = () =>
                    {
                        if (_productPanel != null) _productPanel.gameObject.SetActive(false);
                        ShowHubPage(HubPage.Team);
                    };
                }
            }
            else if (product.base_gems > 0)
            {
                int tierIdx = _gemPackageActions.FindIndex(x => x.Product.sku == sku);
                bool firstTime = tierIdx >= 0 && (_profile.localContent.firstRechargeMask & (1 << tierIdx)) == 0;
                int granted = firstTime && product.first_purchase_multiplier > 1f
                    ? Mathf.RoundToInt(product.base_gems * product.first_purchase_multiplier)
                    : product.base_gems;
                if (tierIdx >= 0) _profile.localContent.firstRechargeMask |= 1 << tierIdx;

                _economy.AddGems(granted);
                LocalContentRules.Record(_profile.localContent, $"Recarga Google Play · +{granted:N0} gemas ({product.name})");
                if (_checkoutStatus != null)
                    _checkoutStatus.text = $"¡Recarga acreditada! +{granted:N0} gemas añadidas a tu cuenta.";
                celebSubtitle = firstTime && product.first_purchase_multiplier > 1f
                    ? "¡Bono de primera recarga ×2 aplicado!"
                    : "¡Recarga de gemas acreditada!";
                celebTitle = $"+{granted:N0} Gemas";
                celebDetail = $"{product.name} · Ya disponibles para Skins, Boutique y Santuario.";
                celebArt = OfferArtwork(product);
                celebBadge = firstTime && product.first_purchase_multiplier > 1f ? "BONO ×2 APLICADO" : "RECARGA CONFIRMADA";
            }

            SaveProfile();
            PlayCue(2);
            RefreshRechargeSelection();
            if (_rechargeBalance != null) _rechargeBalance.text = $"{_economy.gems:N0} gemas";
            if (_productPanel != null && _productPanel.gameObject.activeSelf && _selectedOffer != null)
                ShowProduct(_selectedOffer);
            RefreshWardrobe();
            RefreshMarket();
            RefreshHud();
            if (!string.IsNullOrEmpty(celebTitle))
            {
                ShowPurchaseCelebration(
                    subtitle: celebSubtitle,
                    itemTitle: celebTitle,
                    itemDetail: celebDetail,
                    artwork: celebArt,
                    badgeText: celebBadge,
                    accentColor: GoldStar,
                    primaryLabel: "¡Genial!",
                    primaryAction: null,
                    secondaryLabel: celebSecondaryLabel,
                    secondaryAction: celebSecondaryAction);
            }
            return true;
        }

#endif
        private void HandlePlayBillingPurchaseError(string sku, string message)
        {
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "failed");
            if (_checkoutStatus != null) _checkoutStatus.text = message;
            if (_productStatus != null) _productStatus.text = message;
        }

        private void HandlePlayBillingPurchasePending(string sku, string message)
        {
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "pending");
            if (_checkoutStatus != null) _checkoutStatus.text = message;
            if (_productStatus != null) _productStatus.text = message;
        }

        private void HandlePlayBillingPurchaseCanceled(string sku)
        {
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "canceled");
            string msg = "Compra cancelada. No se realizó ningún cobro.";
            if (_checkoutStatus != null) _checkoutStatus.text = msg;
            if (_productStatus != null) _productStatus.text = msg;
        }

        private void HandlePlayBillingRestoreCompleted(int restoredCount)
        {
            if (restoredCount > 0) AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, "restore", "restored");
            if (_checkoutStatus != null && _billing != null) _checkoutStatus.text = _billing.LastStatusMessage;
        }

        internal bool HandleServerAuthorizedPurchaseGranted(string sku, string receipt, CapyMergeDefense.Auth.NovvinPurchaseVerifyResponseDto serverResp)
        {
            if (_profile == null || serverResp == null) return false;
            if (serverResp.serverUnixUtc > 0) _clockGuard.SyncServerUtc(serverResp.serverUnixUtc, Time.realtimeSinceStartup);
            _profile.deliveredPlayReceipts ??= new List<string>();
            if (_profile.deliveredPlayReceipts.Contains(receipt))
            {
                AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "duplicate_blocked");
                SaveProfile();
                return true;
            }
            _profile.deliveredPlayReceipts.Add(receipt);
            if (serverResp.noAdsUnlocked)
            {
                _profile.noAdsPassPurchased = true;
                LocalContentRules.Record(_profile.localContent, "Google Play (Verificado Servidor) · Pase Sin Anuncios");
            }
            if (sku == "pack_welcome_099")
                _profile.welcomePackPurchased = true;
            // A settled permanent pack restores access on a new installation. Its
            // consumable contents were credited before Play acknowledged the order.
            bool restoring = serverResp.restoringAcknowledgedEntitlement;
            if (!restoring && serverResp.grantedGems > 0)
                _economy.AddGems(serverResp.grantedGems);
            if (!restoring && serverResp.grantedGold > 0)
                _economy.AddPermanentGold(serverResp.grantedGold);
            if (!string.IsNullOrEmpty(serverResp.grantedUnitId))
            {
                if (!_profile.journey.adopted.Contains(serverResp.grantedUnitId))
                    _profile.journey.adopted.Add(serverResp.grantedUnitId);
                if (!restoring) PlayerProgression.AddFragments(_profile, serverResp.grantedUnitId, 5);
            }
            if (serverResp.isFirstRecharge && _profile.localContent != null)
            {
                int tierIdx = _gemPackageActions.FindIndex(x => x.Product.sku == sku);
                if (tierIdx >= 0) _profile.localContent.firstRechargeMask |= 1 << tierIdx;
            }

            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, restoring ? "restored" : "completed");
            SaveProfile();
            if (restoring)
            {
                RefreshMarket();
                RefreshHud();
                return true;
            }
            PlayCue(2);
            RefreshRechargeSelection();
            if (_rechargeBalance != null) _rechargeBalance.text = $"{_economy.gems:N0} gemas";
            if (_checkoutStatus != null)
                _checkoutStatus.text = serverResp.grantedGems > 0
                    ? $"¡Compra verificada por servidor! +{serverResp.grantedGems:N0} gemas acreditadas."
                    : "¡Compra verificada por servidor y activada!";
            RefreshWardrobe();
            RefreshMarket();
            RefreshHud();

            _shopProductsBySku.TryGetValue(sku, out var verifiedProduct);
            string vTitle = serverResp.noAdsUnlocked ? (verifiedProduct?.name ?? "Pase Sin Anuncios")
                : sku == "pack_welcome_099" ? (verifiedProduct?.name ?? "Paquete Bienvenida")
                : $"+{serverResp.grantedGems:N0} Gemas";
            string vSub = serverResp.isFirstRecharge ? "¡Bono de primera recarga ×2 acreditado!"
                : serverResp.noAdsUnlocked ? "¡Beneficio permanente activado!"
                : "¡Compra verificada por el servidor!";
            string vDetail = serverResp.noAdsUnlocked
                ? "Beneficios sin anuncios activos y respaldados en tu cuenta."
                : sku == "pack_welcome_099"
                    ? $"+{serverResp.grantedGems:N0} gemas · +{serverResp.grantedGold:N0} oro · Caballero Rayo"
                    : "Tus gemas ya están listas para Skins, Boutique y Santuario.";
            Texture2D vArt = !string.IsNullOrEmpty(serverResp.grantedUnitId)
                ? HeroPortrait(serverResp.grantedUnitId)
                : verifiedProduct != null ? OfferArtwork(verifiedProduct) : V2Tex("UI/IconGem");
            ShowPurchaseCelebration(
                subtitle: vSub,
                itemTitle: vTitle,
                itemDetail: vDetail,
                artwork: vArt,
                badgeText: "SERVIDOR VERIFICADO",
                accentColor: NovvinAqua,
                primaryLabel: "¡Genial!",
                primaryAction: null,
                secondaryLabel: serverResp.grantedGems > 0 ? "Explorar Boutique" : "Ver inventario",
                secondaryAction: () =>
                {
                    if (_recharge != null) _recharge.gameObject.SetActive(false);
                    if (_productPanel != null) _productPanel.gameObject.SetActive(false);
                    if (serverResp.grantedGems > 0) OpenBoutique(); else OpenInventory();
                });
            return true;
        }

        internal void ApplyServerPurchaseEntitlements(CapyMergeDefense.Auth.NovvinPurchaseEntitlementsDto entitlements)
        {
            if (_profile == null || entitlements == null) return;
            bool changed = false;
            if (entitlements.welcomePackPurchased && !_profile.welcomePackPurchased)
            {
                _profile.welcomePackPurchased = true;
                changed = true;
            }
            if (entitlements.noAdsPassPurchased && !_profile.noAdsPassPurchased)
            {
                _profile.noAdsPassPurchased = true;
                changed = true;
            }
            if (entitlements.revokedSkus != null)
            {
                foreach (string revoked in entitlements.revokedSkus)
                {
                    if (revoked == "pass_noads_299" && !entitlements.noAdsPassPurchased && _profile.noAdsPassPurchased)
                    {
                        _profile.noAdsPassPurchased = false;
                        LocalContentRules.Record(_profile.localContent, "Google Play · Pase Sin Anuncios revocado por reembolso");
                        changed = true;
                    }
                    if (revoked == "pack_welcome_099" && !entitlements.welcomePackPurchased && _profile.welcomePackPurchased)
                    {
                        _profile.welcomePackPurchased = false;
                        LocalContentRules.Record(_profile.localContent, "Google Play · Paquete Bienvenida revocado por reembolso");
                        changed = true;
                    }
                }
            }
            // Only the wallet write records local delivery. The server can already
            // know a receipt when an interrupted device still owes its credit.
            if (entitlements.claimedFirstRechargeSkus != null && _profile.localContent != null)
            {
                foreach (string claimedSku in entitlements.claimedFirstRechargeSkus)
                {
                    if (string.IsNullOrWhiteSpace(claimedSku)) continue;
                    int tierIdx = _gemPackageActions.FindIndex(x => string.Equals(x.Product.sku, claimedSku, StringComparison.Ordinal));
                    if (tierIdx >= 0 && (_profile.localContent.firstRechargeMask & (1 << tierIdx)) == 0)
                    {
                        _profile.localContent.firstRechargeMask |= 1 << tierIdx;
                        changed = true;
                    }
                }
            }
            if (!changed) return;
            SaveProfile();
            RefreshRechargeSelection();
            if (_productPanel != null && _productPanel.gameObject.activeSelf && _selectedOffer != null)
                ShowProduct(_selectedOffer);
            RefreshMarket();
            RefreshHud();
        }

        private void OpenGemsRecharge()
        {
            _selectedRechargeSku = null;
            RefreshRechargeSelection();
            _walletPanel.gameObject.SetActive(false);
            _productPanel.gameObject.SetActive(false);
            _checkoutStatus.text = RechargeCatalogStatus();
            _rechargeBalance.text = $"{_economy.gems:N0} gemas";
            _recharge.SetAsLastSibling();
            _recharge.gameObject.SetActive(true);
            _billing?.RestorePurchases();
        }

        private void AddClose(string name, Transform panel, float x, float y, UnityEngine.Events.UnityAction close)
        {
            if (panel.TryGetComponent<JuncoScreen>(out var destination) && destination.AlignCloseToTop)
            {
                var body = (RectTransform)panel;
                body.anchoredPosition = new Vector2(0, 837f - y);
                PinPortraitEdge(body, upper: true);
            }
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
                btn.onClick.AddListener(() => { _audioManager?.PlayUi("sfx_btn_back", 0.72f); close(); });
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
