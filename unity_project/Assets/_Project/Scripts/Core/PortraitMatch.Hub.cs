using System;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private enum HubPage { Home, Battles, Team, Events, Market, Profile }

        private static readonly Color HubCoal = new Color32(23, 38, 36, 255);
        private static readonly Color HubSlate = new Color32(41, 62, 55, 255);
        private static readonly Color HubAccent = new Color32(174, 219, 189, 255);
        private static readonly Color HubAmber = new Color32(255, 211, 141, 255);
        private static readonly Color ArcadeGreen = new Color32(44, 111, 86, 255);
        private static readonly Color ArcadeInk = new Color32(14, 36, 36, 255);
        private const int ExchangeGems = 20;
        private const int ExchangeGold = 300;
        private readonly Button[] _hubButtons = new Button[6];
        private readonly Image[] _hubIndicators = new Image[6];
        private RectTransform _hubNav, _chestPanel, _walletPanel, _productPanel;
        private RawImage _walletIcon;
        private Text _chestTotal, _chestInfo, _chestClaimLabel, _walletTitle, _walletAmount, _walletInfo;
        private Text _walletPrimaryLabel, _walletSecondaryLabel, _marketBalance;
        private Button _chestClaim, _exchangeButton, _dailyClaim;
        private Text _dailyClaimLabel, _dailyInfo;
        private long _lastChestClaim;
        private RawImage _chestPreview;
        private float _chestOpenedAt;
        private HubPage _hubPage;

        private RectTransform HubPanel(string name, out RectTransform shell, float height)
        {
            var layer = HubThemeRoot(name);
            AddPortraitShade(layer, new Color(0.04f, 0.03f, 0.09f, 0.84f));
            shell = Rect("Panel", layer, new Vector2(0, 62), new Vector2(1002, height));
            if (IllustratedCardSurface(shell, featured: false, indigoModal: true) == null)
                Surface(shell, HubCoal);
            layer.gameObject.AddComponent<ModalMotion>().Initialize(shell);
            layer.gameObject.SetActive(false);
            return layer;
        }

        private RectTransform HubDestination(string name, out RectTransform content)
        {
            var page = FullHubPage(name);
            AddPortraitShade(page, new Color(.035f, .09f, .10f, .46f));
            content = Rect("Contenido de sección", page, Vector2.zero, new Vector2(1080, 1800));
            content.gameObject.AddComponent<JuncoScreen>().AlignCloseToTop = true;
            return page;
        }

        private RectTransform ArcadePage(string name)
        {
            var page = FullHubPage(name);
            AddPortraitShade(page, new Color32(13, 46, 45, 211));
            return page;
        }

        private Button ArcadeKey(string name, Transform parent, string caption, Vector2 at, Vector2 size,
            Color tint, UnityEngine.Events.UnityAction action, out Text label)
        {
            var key = Rect(name, parent, at, size);
            bool isLargeCard = size.x >= 320f && size.y >= 180f;
            Image face = null;
            if (isLargeCard)
                face = IllustratedCardSurface(key, featured: false, indigoModal: false);
            if (face == null)
            {
                Color surfaceColor = tint == ArcadeInk ? new Color32(31, 34, 68, 250) : tint;
                Color borderColor = tint == Saffron ? new Color32(124, 74, 22, 255) : new Color32(198, 156, 72, 235);
                face = StyleBeveledSurface(key, surfaceColor, borderColor, shadowY: -6);
            }
            face.raycastTarget = true;
            var button = key.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 0.96f, 1f);
            colors.pressedColor = new Color(.84f, .86f, .94f, 1f);
            colors.disabledColor = new Color(.56f, .58f, .66f, .78f);
            button.colors = colors;
            key.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            if (action != null) button.onClick.AddListener(() => { PlayCue(0); action(); });
            label = Label("Etiqueta", key, caption, Vector2.zero, size - new Vector2(24, 10), 37,
                tint == Saffron ? PlumInk : Cream, true);
            if (tint != Saffron) AddLabelOutline(label, PlumInk, 2);
            return button;
        }

        private RectTransform HubCard(string name, Transform parent, Vector2 at, Vector2 size, Color fill, Color border)
        {
            var card = Rect(name, parent, at, size);
            bool isCurrencyChip = fill == HubCoal && size.y <= 125f && size.x <= 400f;
            bool isWideCue = fill == HubCoal && size.y <= 90f && size.x > 600f;
            bool isFeatured = !isCurrencyChip && !isWideCue && (border == HubAmber || border == RarityLegendary) && size.y >= 165f;
            bool isRarity = border == RarityCommon || border == RarityRare || border == RarityEpic || border == RarityLegendary;

            if (IllustratedCardSurface(card, featured: isFeatured, indigoModal: isCurrencyChip || isWideCue) != null)
            {
                if (isRarity && border != RarityLegendary)
                {
                    var gemBar = Surface(Rect("AcentoRareza", card, new Vector2(0, size.y * 0.5f - 10f),
                        new Vector2(Mathf.Max(60f, size.x - 54f), 6f)), border);
                    gemBar.raycastTarget = false;
                }
                return card;
            }

            Surface(card, fill);
            Surface(Rect("Acento", card, new Vector2(0, size.y / 2f - 6), new Vector2(size.x - 49, 4)),
                Color.Lerp(fill, border, .55f));
            return card;
        }

        private void CreateHubNavigation()
        {
            _hubNav = FramedPlate("Navegación principal", _stage, new Vector2(0, -881),
                new Vector2(1032, 138), Ink, NovvinAqua);
            PinPortraitEdge(_hubNav, upper: false);
            AddHubTab(HubPage.Home, "Inicio", "UI/IconHeart");
            AddHubTab(HubPage.Battles, "Modos", "UI/IconMap");
            AddHubTab(HubPage.Team, "Equipo", "UI/IconTeam");
            AddHubTab(HubPage.Events, "Eventos", "UI/IconFestival");
            AddHubTab(HubPage.Market, "Mercado", "UI/IconShop");
            AddHubTab(HubPage.Profile, "Perfil", "UI/IconCards");
        }

        private void AddHubTab(HubPage page, string title, string icon)
        {
            int index = (int)page;
            float x = (index - 2.5f) * 164;
            var tab = Rect(page == HubPage.Battles ? "Batallas" : title, _hubNav, new Vector2(x, 2), new Vector2(159, 120));
            var face = Surface(tab, new Color32(46, 36, 84, 215));
            face.raycastTarget = true;
            _hubIndicators[index] = Surface(Rect("Sección seleccionada", tab, new Vector2(0, -49), new Vector2(114, 7)), NovvinAqua);
            AddV2Icon(tab, icon, new Vector2(0, 21), new Vector2(61, 61));
            var lbl = Label("Nombre", tab, title, new Vector2(0, -28), new Vector2(155, 40), 30, Cream, true);
            AddLabelOutline(lbl, PlumInk, 2);
            var button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.transition = Selectable.Transition.None;
            tab.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.onClick.AddListener(() => { PlayCue(0); ShowHubPage(page); });
            _hubButtons[index] = button;
        }

        private void ShowHubPage(HubPage page)
        {
            if (_playing) return;
            _hubPage = page;
            _routesPanel.gameObject.SetActive(page == HubPage.Battles);
            _campPanel.gameObject.SetActive(page == HubPage.Team);
            _festivalPanel.gameObject.SetActive(page == HubPage.Events);
            _storePanel.gameObject.SetActive(page == HubPage.Market);
            _journeyProfile.gameObject.SetActive(page == HubPage.Profile);
            CloseHubOverlays();
            switch (page)
            {
                case HubPage.Home: _audioManager?.SetMusic(Audio.MusicTrack.Refuge); break;
                case HubPage.Battles: SwitchBattleList(false); RefreshBattleMenu(); break;
                case HubPage.Team: SelectCampTabIndex(0); break;
                case HubPage.Events: SelectEventTab(false); RollFestivalDay(); RefreshFestival(); _audioManager?.SetMusic(Audio.MusicTrack.EventFestival); break;
                case HubPage.Market: SelectMarketTab(true); RefreshMarket(); break;
                case HubPage.Profile: ShowVisitorTab(false); RefreshJourneyProfile(); break;
            }
            for (int i = 0; i < _hubButtons.Length; i++)
            {
                var tab = _hubButtons[i];
                var active = i == (int)page;
                tab.targetGraphic.color = active ? new Color32(66, 56, 128, 240) : new Color(0.14f, 0.11f, 0.25f, 0.35f);
                _hubIndicators[i].enabled = active;
            }
            UpdateHubNavActiveArch((int)page, _hubButtons.Length);
            _hubNav.gameObject.SetActive(true);
            _hubNav.SetAsLastSibling();
        }

        private void CloseHubOverlays()
        {
            CloseAvatarGallery();
            _journeyMap.gameObject.SetActive(false);
            if (_journeyArcade.gameObject.activeSelf) CloseArcade(restoreOrigin: false);
            if (_harvestPanel.gameObject.activeSelf) CloseHarvest();
            _journeyPet.gameObject.SetActive(false);
            _weeklyPanel.gameObject.SetActive(false);
            CloseLocalOverlays();
            _expeditionTrack.gameObject.SetActive(false);
            _fireflyPanel.gameObject.SetActive(false);
            _destinationPanel.gameObject.SetActive(false);
            _chestPanel.gameObject.SetActive(false);
            _walletPanel.gameObject.SetActive(false);
            _productPanel.gameObject.SetActive(false);
            _settingsPanel.gameObject.SetActive(false);
            if (_linkConflictPanel != null) _linkConflictPanel.gameObject.SetActive(false);
            if (_logoutConfirmPanel != null) _logoutConfirmPanel.gameObject.SetActive(false);
            _recharge.gameObject.SetActive(false);
            if (_boutiquePreviewModal != null) _boutiquePreviewModal.gameObject.SetActive(false);
            if (_boutiquePanel != null) _boutiquePanel.gameObject.SetActive(false);
            if (_heroUpgradePreviewModal != null) _heroUpgradePreviewModal.gameObject.SetActive(false);
            if (_missionsPanel != null) _missionsPanel.gameObject.SetActive(false);
            if (_albumPanel != null) _albumPanel.gameObject.SetActive(false);
            if (_comparePanel != null) _comparePanel.gameObject.SetActive(false);
            _memoryPanel.gameObject.SetActive(false);
            _roomStory.gameObject.SetActive(false);
        }

        private bool BackFromHubOverlay()
        {
            if (_purchasePrompt.gameObject.activeSelf)
            {
                CloseConfirmationPrompt();
                return true;
            }
            if (_logoutConfirmPanel != null && _logoutConfirmPanel.gameObject.activeSelf)
            {
                _logoutConfirmPanel.gameObject.SetActive(false);
                return true;
            }
            if (_linkConflictPanel != null && _linkConflictPanel.gameObject.activeSelf)
            {
                CancelLinkConflict();
                return true;
            }
            if (_avatarGallery.gameObject.activeSelf)
            {
                CloseAvatarGallery();
                return true;
            }
            if (_boutiquePreviewModal != null && _boutiquePreviewModal.gameObject.activeSelf)
            {
                _boutiquePreviewModal.gameObject.SetActive(false);
                return true;
            }
            if (_qaDiagnosticsModal != null && _qaDiagnosticsModal.gameObject.activeSelf)
            {
                _qaDiagnosticsModal.gameObject.SetActive(false);
                return true;
            }
            if (_eclipseTowerPanel != null && _eclipseTowerPanel.gameObject.activeSelf)
            {
                _eclipseTowerPanel.gameObject.SetActive(false);
                return true;
            }
            if (_heroUpgradePreviewModal != null && _heroUpgradePreviewModal.gameObject.activeSelf)
            {
                _heroUpgradePreviewModal.gameObject.SetActive(false);
                return true;
            }
            if (_boutiquePanel != null && _boutiquePanel.gameObject.activeSelf)
            {
                _boutiquePanel.gameObject.SetActive(false);
                return true;
            }
            if (_comparePanel != null && _comparePanel.gameObject.activeSelf)
            {
                _comparePanel.gameObject.SetActive(false);
                return true;
            }
            if (_albumPanel != null && _albumPanel.gameObject.activeSelf)
            {
                _albumPanel.gameObject.SetActive(false);
                return true;
            }
            if (_missionsPanel != null && _missionsPanel.gameObject.activeSelf)
            {
                _missionsPanel.gameObject.SetActive(false);
                return true;
            }
            if (BackFromLocalContent()) return true;
            if (_harvestPanel.gameObject.activeSelf)
            {
                CloseHarvest();
                return true;
            }
            if (_fireflyPanel.gameObject.activeSelf) _fireflyPanel.gameObject.SetActive(false);
            else if (_expeditionTrack.gameObject.activeSelf) _expeditionTrack.gameObject.SetActive(false);
            else if (_wheelRewardPanel.gameObject.activeSelf) CloseWheelReward();
            else if (_journeyArcade.gameObject.activeSelf) CloseArcade();
            else if (_journeyPet.gameObject.activeSelf) _journeyPet.gameObject.SetActive(false);
            else if (_weeklyPanel.gameObject.activeSelf) _weeklyPanel.gameObject.SetActive(false);
            else if (_journeyMap.gameObject.activeSelf) _journeyMap.gameObject.SetActive(false);
            else if (_productPanel.gameObject.activeSelf) _productPanel.gameObject.SetActive(false);
            else if (_roomStory.gameObject.activeSelf) _roomStory.gameObject.SetActive(false);
            else if (_memoryPanel.gameObject.activeSelf) _memoryPanel.gameObject.SetActive(false);
            else if (_recharge.gameObject.activeSelf) _recharge.gameObject.SetActive(false);
            else if (_destinationPanel.gameObject.activeSelf) _destinationPanel.gameObject.SetActive(false);
            else if (_chestPanel.gameObject.activeSelf) _chestPanel.gameObject.SetActive(false);
            else if (_walletPanel.gameObject.activeSelf) _walletPanel.gameObject.SetActive(false);
            else if (_settingsPanel.gameObject.activeSelf) _settingsPanel.gameObject.SetActive(false);
            else return false;
            return true;
        }

        private void SetHubAction(Text text, string title)
        {
            text.text = title;
            text.fontSize = text.resizeTextMaxSize = 36;
        }

        private void CreateHubOverlays()
        {
            _chestPanel = HubDestination("Cofre del refugio", out var chest);
            _chestPreview = AddV2Icon(chest, "Props/PropChest", new Vector2(0, 446), Vector2.one * 214);
            var cTitle = Label("Título", chest, "Cofre del refugio", new Vector2(0, 315), new Vector2(880, 85), 61, GoldStar, true);
            AddLabelOutline(cTitle, PlumInk, 3);
            _chestTotal = Label("Saldo del cofre", chest, "", new Vector2(0, 212), new Vector2(868, 105), 73, NovvinAqua, true);
            AddLabelOutline(_chestTotal, PlumInk, 3);
            _chestInfo = Label("Estado del cofre", chest, "", new Vector2(0, 112), new Vector2(825, 97), 34, Parchment);
            _chestClaim = MakeButton("Recoger el cofre", chest, new Vector2(0, -9), new Vector2(754, 100), Moss,
                () =>
                {
                    if (!ClaimOffline()) return;
                    RevealChest();
                    RefreshChest();
                }, out _chestClaimLabel);
            SetHubAction(_chestClaimLabel, "Recoger");
            var daily = HubCard("Regalo diario", chest, new Vector2(0, -293), new Vector2(852, 377), HubSlate, HubAmber);
            AddV2Icon(daily, "UI/IconCoin", new Vector2(-285, 96), new Vector2(77, 78));
            var dTitle = Label("Título", daily, "Regalo diario", new Vector2(34, 101), new Vector2(602, 72), 48, GoldStar, true);
            AddLabelOutline(dTitle, PlumInk, 2);
            _dailyInfo = Label("Contenido", daily, "", new Vector2(0, 11), new Vector2(793, 83), 34, Parchment);
            _dailyClaim = MakeButton("Recoger regalo diario", daily, new Vector2(0, -106), new Vector2(727, 94), Saffron,
                ClaimDailyChest, out _dailyClaimLabel);
            AddClose("Cerrar cofre", chest, 426, 541, () => _chestPanel.gameObject.SetActive(false));

            _walletPanel = HubDestination("Monedas del refugio", out var wallet);
            _walletIcon = AddV2Icon(wallet, "UI/IconCoin", new Vector2(0, 393), new Vector2(125, 125));
            _walletTitle = Label("Título", wallet, "", new Vector2(0, 259), new Vector2(850, 88), 62, Cream, true);
            _walletAmount = Label("Saldo", wallet, "", new Vector2(0, 152), new Vector2(850, 96), 80, HubAmber, true);
            _walletInfo = Label("Cómo conseguir y usar", wallet, "", new Vector2(0, 23), new Vector2(817, 124), 35, Cream);
            MakeButton("Usar moneda", wallet, new Vector2(0, -124), new Vector2(784, 98), Moss,
                () => ShowHubPage(HubPage.Team), out _walletPrimaryLabel);
            SetHubAction(_walletPrimaryLabel, "");
            MakeButton("Conseguir moneda", wallet, new Vector2(0, -238), new Vector2(784, 98), DeepTeal,
                OpenChest, out _walletSecondaryLabel);
            SetHubAction(_walletSecondaryLabel, "");
            AddClose("Cerrar monedas", wallet, 426, 478, () => _walletPanel.gameObject.SetActive(false));

            CreateProductDetails();
        }

        private void OpenChest()
        {
            if (_playing) return;
            _walletPanel.gameObject.SetActive(false);
            _lastChestClaim = 0;
            _chestOpenedAt = -1;
            Animation.FrameStripLibrary.ApplyFrame(_chestPreview, _stripLib.Get("refuge_chest"), 0);
            RefreshChest();
            _chestPanel.SetAsLastSibling();
            _chestPanel.gameObject.SetActive(true);
        }

        private void RevealChest()
        {
            if (!_chestPanel.gameObject.activeInHierarchy) return;
            _chestOpenedAt = Time.unscaledTime;
            _audioManager?.PlaySfx("sfx_chest_open");
        }

        private void AnimateChestReveal(float now)
        {
            if (_chestOpenedAt < 0 || !_chestPanel.gameObject.activeInHierarchy) return;
            float reveal = (now - _chestOpenedAt) / .78f;
            Animation.FrameStripLibrary.ApplyNormalized(_chestPreview, _stripLib.Get("refuge_chest"), reveal);
            if (reveal >= 1f) _chestOpenedAt = -1f;
        }

        private void RefreshChest()
        {
            bool dailyReady = DailyChestAvailable;
            _dailyClaim.interactable = dailyReady;
            ApplyButtonSkin(_dailyClaim, dailyReady ? "BtnGold" : "TabInactive",
                dailyReady ? Color.white : new Color32(182, 184, 210, 220), darkText: dailyReady);
            _dailyClaimLabel.text = dailyReady ? $"Recoger {_economy.DailyRefugeGold} de oro" : "Ya recogido";
            _dailyInfo.text = dailyReady ? "Disponible hoy · 5 frutas y 1 semilla extra" : "Vuelve mañana para otro regalo.";
            long amount = _offlineClaimable;
            _chestTotal.text = $"{amount:N0} oro";
            string rate = $"{_economy.OfflineGoldPerHour:N0} oro por hora · Máximo de 8 h";
            _chestInfo.text = _lastChestClaim > 0 ? $"Recogiste {_lastChestClaim:N0} de oro.\n{rate}"
                : amount > 0 ? $"Acumulado en tu ausencia\n{rate}" : $"Se llena mientras estás fuera.\n{rate}";
            bool chestReady = amount > 0;
            _chestClaim.interactable = chestReady;
            ApplyButtonSkin(_chestClaim, chestReady ? "BtnJade" : "TabInactive",
                chestReady ? Color.white : new Color32(182, 184, 210, 220), darkText: false);
            _chestClaimLabel.text = chestReady ? $"Recoger {amount:N0} de oro" : "Cofre vacío";
        }

        private void OpenWallet(bool gems)
        {
            if (_playing) return;
            if (gems) { OpenGemsRecharge(); return; }
            if (_walletIcon != null)
            {
                _walletIcon.texture = V2Tex("UI/IconCoin");
                FitAspect(_walletIcon);
            }
            _walletTitle.text = "Oro";
            _walletAmount.text = _economy.permanentGold.ToString("N0");
            _walletInfo.text = "Gana oro en batallas, eventos y el cofre. Úsalo para subir de nivel a tu equipo.";
            _walletPrimaryLabel.text = "Mejorar equipo";
            _walletSecondaryLabel.text = "Abrir cofre del refugio";
            _walletPanel.SetAsLastSibling();
            _walletPanel.gameObject.SetActive(true);
        }

        private void RefreshMarket()
        {
            _marketBalance.text = $"Saldo  ·  {_economy.permanentGold:N0} oro     {_economy.gems:N0} gemas     {_profile.journey.food:N0} frutas";
            _exchangeButton.interactable = _economy.gems >= ExchangeGems;
            RefreshMarketSupplyBundlesUi();
        }

        private void ExchangeForGold()
        {
            if (_playing || _economy.gems < ExchangeGems) return;
            _economy.gems -= ExchangeGems;
            _economy.AddPermanentGold(ExchangeGold);
            SaveProfile();
            RefreshMarket();
            RefreshHud();
        }
    }
}

