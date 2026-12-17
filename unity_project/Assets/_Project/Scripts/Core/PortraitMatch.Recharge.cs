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
        private readonly List<(PlayStoreProduct Product, Button Button, Text Label, Text BonusLabel, Text Quantity)> _gemPackageActions = new();
        private readonly Dictionary<string, PlayStoreProduct> _shopProductsBySku = new(StringComparer.Ordinal);
        private GooglePlayBillingService _billing;
        private Button _buyFragment;
        private Text _fragmentCost;
        private Text _checkoutStatus;
        private string _selectedRechargeSku;
        private string _checkoutAccount;
        private bool CanUseStore => _billing != null && (!_billing.RequireAuthoritativeServerVerification ||
            (_billing.IsServerReceiptVerificationActive && _profile?.identity?.IsNovvinLinked == true &&
             _profile.identity.sessionState == "active" && _checkoutAccount == _profile.identity.novvinAccountId));

        private string StoreStatus => CanUseStore ? _billing.LastStatusMessage :
            _profile?.identity?.IsNovvinLinked != true ? "Vincula tu cuenta NOVVIN para comprar en Google Play." :
            "Compras en pausa hasta que el servidor pueda verificar los pedidos.";

        private void ApplyStoreSession(Auth.NovvinPurchasesListResponseDto list)
        {
            _checkoutAccount = list?.checkoutReady == true && list.entitlements != null ? _profile.identity.novvinAccountId : null;
            if (list?.entitlements != null) ApplyServerPurchaseEntitlements(list.entitlements);
            RefreshBillingPricesUi();
        }
        private const int FragmentGold = 200;

        private void CreateGemsRecharge()
        {
            _billing = GetComponent<GooglePlayBillingService>();
            if (_billing == null) _billing = gameObject.AddComponent<GooglePlayBillingService>();
            _billing.OnCatalogUpdated += RefreshBillingPricesUi;
            _billing.DeliverPurchase = HandlePlayBillingPurchaseGranted;
            _billing.DeliverServerVerifiedPurchase = HandleServerAuthorizedPurchaseGranted;
            _billing.ServerReceiptVerifierAsync = VerifyPurchaseAuthoritativelyBeforeDeliveryAsync;
            _billing.OnPurchaseTokenDelivered += HandlePlayBillingPurchaseTokenDelivered;
            _billing.OnPurchaseError += HandlePlayBillingPurchaseError;
            _billing.OnPurchasePending += HandlePlayBillingPurchasePending;
            _billing.OnPurchaseCanceled += HandlePlayBillingPurchaseCanceled;
            _billing.OnRestoreCompleted += HandlePlayBillingRestoreCompleted;

            _recharge = FullHubPage("Recarga de gemas");
            var panel = _recharge;
            AddHeaderRibbon(panel, "Tesoro de gemas", new Vector2(-34, 833), new Vector2(760, 124), 46);
            AddClose("Cerrar recarga", panel, 452, 833, () => _recharge.gameObject.SetActive(false));
            var balance = HubCard("Saldo", panel, new Vector2(0, 679), new Vector2(935, 163), HubSlate, HubAmber);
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

            const float step = 382;
            var list = VerticalHubList(panel, "Lista de recargas", new Vector2(0, 0), new Vector2(980, 1150),
                Mathf.Max(1150, ((gemProducts.Count + 1) / 2) * step));
            for (int index = 0; index < gemProducts.Count; index++)
            {
                var product = gemProducts[index];
                bool featured = index == gemProducts.Count - 1;
                var row = HubCard(product.sku, list, Vector2.zero, new Vector2(458, 364), HubSlate, featured ? HubAmber : HubAccent);
                row.anchorMin = row.anchorMax = new Vector2(.5f, 1f);
                row.anchoredPosition = new Vector2(index % 2 == 0 ? -239 : 239, -192 - step * (index / 2));
                Postcard(row, "Vault", 2, 3, Mathf.Min(index, 5), new Vector2(0, 86), new Vector2(417, 153), FlightWeather.Sky.Meadow);
                var art = AddArt(Rect("Bolsa", row, new Vector2(-158, -30), Vector2.one * 81), OfferArtwork(product), Color.white);
                art.preserveAspect = true;
                var strip = _stripLib.Get(product.sku);
                if (strip != null)
                {
                    art.preserveAspect = false;
                    Animation.FrameStripLibrary.ApplyFrame(art, strip, 0);
                    _animatedGemPacks.Add((art, strip));
                }
                var quantity = Label("Cantidad", row, "", new Vector2(43, -24), new Vector2(319, 61), 43, featured ? GoldStar : Cream, true);
                AddLabelOutline(quantity, PlumInk, 2);
                var bonus = Label("Primera recarga", row, "", new Vector2(0, -74), new Vector2(414, 41), 26, NovvinAqua, true);
                var action = MakeButton("Recarga " + product.sku, row, new Vector2(0, -132), new Vector2(395, 72), Moss,
                    () => PurchaseGemPack(product), out var button);
                action.transition = Selectable.Transition.None;
                _gemPackageActions.Add((product, action, button, bonus, quantity));
            }
            var checkout = HubCard("Estado de Google Play", panel, new Vector2(0, -731), new Vector2(935, 251), HubSlate, HubAccent);
            _checkoutStatus = Label("Disponibilidad", checkout, _billing.LastStatusMessage, new Vector2(0, 55), new Vector2(846, 96), 29, Parchment);
            var restore = MakeButton("Restaurar compras Google Play", checkout, new Vector2(-205, -53), new Vector2(439, 91), Moss,
                TriggerManualPlayRestore, out var restoreBtnLbl);
            restoreBtnLbl.text = "Restaurar compras";
            restoreBtnLbl.resizeTextMaxSize = 30;
            restore.interactable = Application.platform == RuntimePlatform.Android;
            MakeButton("Política y reembolsos Google Play", checkout, new Vector2(238, -53), new Vector2(364, 91), DeepTeal,
                OpenPlayRefundPolicyDialog, out var refundBtnLbl);
            refundBtnLbl.text = "Ayuda y reembolsos";
            refundBtnLbl.resizeTextMaxSize = 29;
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

        private int GemPackTotal(PlayStoreProduct product, int tier)
        {
            bool first = tier >= 0 && _profile?.localContent != null && (_profile.localContent.firstRechargeMask & (1 << tier)) == 0;
            return first && product.first_purchase_multiplier > 1f
                ? Mathf.RoundToInt(product.base_gems * product.first_purchase_multiplier) : product.base_gems;
        }

        private void AnimateGemPacks(float time)
        {
            if (!_recharge.gameObject.activeInHierarchy) return;
            for (int i = 0; i < _animatedGemPacks.Count; i++)
            {
                var (image, strip) = _animatedGemPacks[i];
                Animation.FrameStripLibrary.ApplyLoop(image, strip, time + i * .24f, 5f);
            }
        }

        private void PurchaseGemPack(PlayStoreProduct product)
        {
            if (!CanUseStore || product == null || !_billing.IsProductAvailable(product.sku)) return;
            AnalyticsAndRetentionTracker.RecordProductConsulted(_profile, product.sku);
            _selectedRechargeSku = product.sku;
            RefreshRechargeSelection();
            int tierIdx = _gemPackageActions.FindIndex(x => x.Product.sku == product.sku);
            int totalGems = GemPackTotal(product, tierIdx);
            string price = _billing.GetDisplayPrice(product);
            string bonusTag = totalGems > product.base_gems ? $" (incluye {totalGems - product.base_gems:N0} de regalo)" : "";
            OpenConfirmation(
                "Sí, ir a pagar",
                $"¿Estás seguro de realizar esta compra?\n{product.name} · {totalGems:N0} gemas{bonusTag}\nPrecio: {price}\nSe abrirá Google Play para pagar.",
                true,
                () =>
                {
                    if (GemPackTotal(product, tierIdx) != totalGems || price != _billing.GetDisplayPrice(product))
                    {
                        RefreshRechargeSelection();
                        _checkoutStatus.text = "La oferta cambió. Revisa el importe antes de volver a confirmar.";
                        return;
                    }
                    ExecutePlayStorePurchase(product);
                });
        }

        private void ExecutePlayStorePurchase(PlayStoreProduct product)
        {
            if (!CanUseStore || product == null || !_billing.IsProductAvailable(product.sku)) return;
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, product.sku, "initiated");
            string price = _billing.GetDisplayPrice(product);
            string status = $"Abriendo Google Play · {product.name} ({price})...";
            if (_checkoutStatus != null) _checkoutStatus.text = status;
            if (_productStatus != null) _productStatus.text = status;
            _billing.Purchase(product.sku, _profile.playerId, price);
        }

        private void RefreshBillingPricesUi()
        {
            RefreshRechargeSelection();
            if (_checkoutStatus != null && _billing != null)
                _checkoutStatus.text = StoreStatus;
            if (_productPanel != null && _productPanel.gameObject.activeSelf && _selectedOffer != null)
                ShowProduct(_selectedOffer);
        }

        private void RefreshRechargeSelection()
        {
            for (int i = 0; i < _gemPackageActions.Count; i++)
            {
                var (product, button, label, bonusLabel, quantity) = _gemPackageActions[i];
                bool selected = product.sku == _selectedRechargeSku;
                ApplyButtonSkin(button, selected ? "BtnGold" : "BtnJade", Color.white, darkText: selected);
                bool available = CanUseStore && _billing.IsProductAvailable(product.sku);
                button.interactable = available;
                label.text = available ? _billing.GetDisplayPrice(product) : "No disponible";
                int total = GemPackTotal(product, i);
                quantity.text = $"{total:N0} gemas";
                bonusLabel.text = total > product.base_gems
                    ? $"{product.base_gems:N0} + {total - product.base_gems:N0} en la 1.ª compra"
                    : "Recarga estándar";
                if (!available) Glaze((Image)button.targetGraphic, Finish.Hull);
            }
        }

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
            AnalyticsAndRetentionTracker.RecordRealIapLifecycle(_profile, sku, "completed");

            if (serverResp.noAdsUnlocked)
            {
                _profile.noAdsPassPurchased = true;
                LocalContentRules.Record(_profile.localContent, "Google Play (Verificado Servidor) · Pase Sin Anuncios");
            }
            if (sku == "pack_welcome_099")
                _profile.welcomePackPurchased = true;
            if (serverResp.grantedGems > 0)
                _economy.AddGems(serverResp.grantedGems);
            if (serverResp.grantedGold > 0)
                _economy.AddPermanentGold(serverResp.grantedGold);
            if (!string.IsNullOrEmpty(serverResp.grantedUnitId))
            {
                if (!_profile.journey.adopted.Contains(serverResp.grantedUnitId))
                    _profile.journey.adopted.Add(serverResp.grantedUnitId);
                PlayerProgression.AddFragments(_profile, serverResp.grantedUnitId, 5);
            }
            if (serverResp.isFirstRecharge && _profile.localContent != null)
            {
                int tierIdx = _gemPackageActions.FindIndex(x => x.Product.sku == sku);
                if (tierIdx >= 0) _profile.localContent.firstRechargeMask |= 1 << tierIdx;
            }

            SaveProfile();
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
            if (entitlements.activeReceiptHashes != null)
            {
                _profile.deliveredPlayReceipts ??= new List<string>();
                foreach (string hash in entitlements.activeReceiptHashes)
                {
                    if (!string.IsNullOrEmpty(hash) && !_profile.deliveredPlayReceipts.Contains(hash))
                    {
                        _profile.deliveredPlayReceipts.Add(hash);
                        changed = true;
                    }
                }
            }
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
            _checkoutStatus.text = StoreStatus;
            _rechargeBalance.text = $"{_economy.gems:N0} gemas";
            _recharge.SetAsLastSibling();
            _recharge.gameObject.SetActive(true);
        }

        private void AddClose(string name, Transform panel, float x, float y, UnityEngine.Events.UnityAction close)
        {
            if (panel.TryGetComponent<JuncoScreen>(out var destination) && destination.AlignCloseToTop)
            {
                var body = (RectTransform)panel;
                body.anchoredPosition = new Vector2(0, 837f - y);
                PinPortraitEdge(body, upper: true);
            }
            var back = MakeButton(name, panel, new Vector2(x,y), new Vector2(90,86), DeepTeal, close, out var mark);
            Glaze((Image)back.targetGraphic,Finish.Hull);
            mark.text = "×";
            mark.color = FlightSun;
            mark.font = _hubHeadingFont;
            mark.rectTransform.anchoredPosition = new Vector2(0,6);
            mark.fontSize = mark.resizeTextMaxSize = 57;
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
