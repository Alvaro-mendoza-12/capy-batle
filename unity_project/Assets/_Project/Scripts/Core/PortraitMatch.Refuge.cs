using System;
using CapyMergeDefense.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static readonly Color DeepTeal = new Color32(78, 70, 200, 255); // Harmonized Novvin Indigo-Violet
        private static readonly Color Clay = new Color32(236, 110, 76, 255);    // Terracotta Coral CTA
        private static readonly Color Saffron = new Color32(242, 174, 46, 255); // Yuzu Gold
        private const int FestivalGoal = 3;
        private const int FestivalGold = 180;
        private Sprite _surface;
        private Texture2D _surfaceTexture;
        private PortraitPageStack _pageStack;
        private RectTransform _home, _routesPanel, _festivalPanel, _intro, _introMark;
        private CanvasGroup _introFade, _introLogoFade;
        private Button _festivalReward;
        private CanvasGroup _homeBrand;
        private float _homeBrandAge;
        private Text _homeGold, _homeGems, _homeNotice, _campaignProgress, _challengeRecord;
        private RectTransform _regularBattles, _specialBattles;
        private Button _regularBattleTab, _specialBattleTab;
        private Text _festivalStatus, _festivalRewardLabel, _audioLabel;
        private Text _floodLabel;
        private CapyAudioManager _audioManager;
        private float _introAge;
        private int _clearedWaves;
        private bool _horde;
        private bool IsBossWave => _mode == DefenseMode.BossRush ||
            (_mode != DefenseMode.TimeTrial && _wave.currentWave > 0 && _wave.currentWave % (_horde ? 5 : WaveLimit) == 0);

        private Sprite RoundedSurface()
        {
            if (_surface != null) return _surface;
            const int size = 96;
            const float radius = 22;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius), 0);
                    float dy = Mathf.Max(Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius), 0);
                    byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            _surfaceTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Junco · esquinas" };
            _surfaceTexture.SetPixels32(pixels);
            _surfaceTexture.Apply(false, true);
            _surface = Sprite.Create(_surfaceTexture, new Rect(0, 0, size, size), Vector2.one * .5f, 100,
                0, SpriteMeshType.FullRect, Vector4.one * (radius + 1));
            return _surface;
        }

        private Image Surface(RectTransform frame, Color tint)
        {
            var image = frame.gameObject.AddComponent<Image>();
            image.sprite = RoundedSurface();
            image.type = Image.Type.Sliced;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private RectTransform Plate(string name, Transform parent, Vector2 position, Vector2 size, Color tint)
        {
            RectTransform frame = Rect(name, parent, position, size);
            Surface(frame, tint);
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.12f, .075f, .19f, .62f);
            shadow.effectDistance = new Vector2(0, -9);
            return frame;
        }

        private Image StyleButton(RectTransform frame, Color tint)
        {
            Image illustrated = IllustratedButtonSurface(frame, tint);
            if (illustrated != null) return illustrated;

            Image image = Surface(frame, tint);
            image.raycastTarget = true;
            var shadow = frame.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.16f, .09f, .20f, .90f);
            shadow.effectDistance = new Vector2(0, -12);
            var border = frame.gameObject.AddComponent<Outline>();
            border.effectColor = Ink;
            border.effectDistance = new Vector2(3, -4);
            Vector2 size = frame.sizeDelta;
            Surface(Rect("Brillo", frame, new Vector2(0, size.y * .36f), new Vector2(size.x - 44, 5)),
                new Color(1, .91f, .77f, .51f));
            return image;
        }

        private void CreateHome()
        {
            _home = Rect("Campamento de las termas", _stage, Vector2.zero, _stage.sizeDelta);
            _pageStack.Track(_home);
            Texture2D background = StoryImage("Refuge") ?? Resources.Load<Texture2D>(Art + "junco_refuge");
            RawImage landscape = AddArt(_home, background, background == null ? DeepTeal : Color.white);
            _portraitScenes.Add(landscape);
            AddWaterAndWind(landscape);
            CreateRefugeScenery();
            CreateRefugeMotes();

            // Modular living sanctuary props (GPU wind willows, swaying grass, flowers, animated water & lanterns!)
            BuildModularLobbyEnvironment(_juncoScenery);
            CreateCreek();

            // Living autonomous capybaras (true frame-by-frame Walk, Sleep, Play & Tap interaction!)
            CreateLodgeDoor();
            BuildLivingLobbyCampers(_home);
            CreateBeachPlay();

            _homeGold = MakeCurrencyButton("Oro", new Vector2(-311, 874), Sigil.Coin, HubAmber, () => OpenWallet(false));
            _homeGems = MakeCurrencyButton("Gemas", new Vector2(40, 874), Sigil.Gem, HubAccent, () => OpenWallet(true));
            Button settingsBtn = MakeButton("Ajustes", _home, new Vector2(379, 874), new Vector2(224, 89), DeepTeal, OpenSettings, out var settings);
            PinPortraitEdge((RectTransform)settingsBtn.transform, upper: true);
            AddV2Icon(settingsBtn.transform, "UI/IconSettings", new Vector2(-68, 1), new Vector2(48, 48));
            settings.text = "Ajustes";
            settings.rectTransform.anchoredPosition = new Vector2(25, 2);
            settings.rectTransform.sizeDelta = new Vector2(128, 63);
            settings.resizeTextMaxSize = 32;

            _homeBrand = Rect("Marca del refugio", _home, Vector2.zero, Vector2.zero).gameObject.AddComponent<CanvasGroup>();
            // Commercial Illustrated Game Logo Emblem (with Novvin Aqua crystal accents!)
            Texture2D logoTex = V2Tex("UI/GameLogo");
            if (logoTex != null)
            {
                var logo = AddArt(Rect("Logotipo CAPY-BATTLE", _homeBrand.transform, new Vector2(0, 626), new Vector2(760, 442)), logoTex, Color.white);
                logo.preserveAspect = true;
            }
            else
            {
                OutlinedTitle("Marca", _homeBrand.transform, "CAPY-BATTLE", new Vector2(0, 680), new Vector2(1010, 170), 116, Cream);
            }
            var banner = FramedPlate("Lugar", _home, new Vector2(0, 412), new Vector2(490, 60), Ink, NovvinAqua);
            _refugeTitle = Label("Lugar", banner, "AGUAS DE JUNCO", Vector2.zero, new Vector2(450, 48), 31, Cream, true);
            AddLabelOutline(_refugeTitle, PlumInk, 2);
            MakeButton("Elegir paisaje", _home, new Vector2(376, 218), new Vector2(225, 88), Moss,
                OpenRefugeDestinations, out var destinations);
            destinations.text = "Paisajes";

            var chestSeat = HubCard("Acceso al cofre", _home, new Vector2(-392, 218), new Vector2(222, 114), HubCoal, HubAmber);
            _offline = MakeButton("Cofre", chestSeat, Vector2.zero, new Vector2(211, 98), DeepTeal, OpenChest, out _offlineLabel);
            AddV2Icon(_offline.transform, "Props/PropChest", new Vector2(-69, 0), new Vector2(52, 55));
            _offlineLabel.text = "Cofre";
            _offlineLabel.rectTransform.anchoredPosition = new Vector2(25, 19);
            _offlineLabel.rectTransform.sizeDelta = new Vector2(150, 44);
            _offlineLabel.resizeTextMaxSize = 37;
            _offlineAmount = Label("Recompensa del cofre", _offline.transform, "", new Vector2(25, -20), new Vector2(155, 34), 23, GoldStar, true);
            AddLabelOutline(_offlineAmount, PlumInk, 2);

            CreateLobbyIdentityChip();
            _homeNotice = Label("Aviso del refugio", _home, "", new Vector2(0, -514), new Vector2(930, 56), 34, Cream, true);
            PinPortraitEdge(_homeNotice.rectTransform, upper: false);
            AddLabelOutline(_homeNotice, PlumInk, 3);

            CreateHubNavigation();
            CreateRefugeDestinations();
            CreateRoutes();
            CreateFestival();
            CreateAudio();
            CreateSettings();
            AttachStudioV4LobbyVisuals();
            RefreshAudioLabel();
        }

        private void ShowHome()
        {
            _battle.gameObject.SetActive(false);
            _home.gameObject.SetActive(true);
            ApplyRefugeDestination();
            _homeNotice.text = "";
            _homeBrandAge = 0;
            _homeBrand.alpha = 1;
            ShowHubPage(HubPage.Home);
            ApplyEquippedSkinVisual();
            _audioManager?.SetMusic(MusicTrack.Refuge);
            _audioManager?.SetAmbience(AmbienceTrack.ForestStream);
        }

        private Text MakeCurrencyButton(string name, Vector2 at, Sigil icon, Color tint, UnityEngine.Events.UnityAction click)
        {
            var frame = HubCard(name + " disponible", _home, at, new Vector2(319, 89), HubCoal, tint);
            PinPortraitEdge(frame, upper: true);
            var hit = frame.GetComponent<Image>();
            hit.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            frame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            AddSigil(frame, icon, new Vector2(-109, 0), 56, tint);
            var lbl = Label("Saldo", frame, "", new Vector2(25, 1), new Vector2(225, 68), 42, Cream, true);
            AddLabelOutline(lbl, PlumInk, 2);
            return lbl;
        }

        private void CreateRoutes()
        {
            _routesPanel = FullHubPage("Caminos del Junco");
            var panel = _routesPanel;
            AddHeaderRibbon(panel, "Modos de juego", new Vector2(-34, 786), new Vector2(760, 128), 54);
            AddClose("Cerrar modos", panel, 452, 786, () => ShowHubPage(HubPage.Home));

            _regularBattleTab = MakeButton("Elegir defensa", panel, new Vector2(-308, 620), new Vector2(291, 96), Moss,
                () => SwitchBattleList(false), out var regularLabel);
            regularLabel.text = "Defensa";
            _specialBattleTab = MakeButton("Elegir desafíos", panel, new Vector2(0, 620), new Vector2(291, 96), DeepTeal,
                () => SwitchBattleList(true), out var specialLabel);
            specialLabel.text = "Desafíos";

            _regularBattles = Rect("Defensa", panel, Vector2.zero, Vector2.zero);
            _campaignProgress = AddModeCard(_regularBattles, "Campaña", "", 410, Clay, BeginMatch, "UI/IconTeam", "Empezar defensa");
            AddModeCard(_regularBattles, "Oleada de cartas", "4 cartas para cubrir 3 carriles · 5 min", 153,
                Moss, () => StartDefense(DefenseMode.WaveCards), "UI/IconCards", "Jugar oleada");
            AddModeCard(_regularBattles, "Dos torres", "Mantén ambas torres en pie · 6 oleadas / 5 min", -104,
                DeepTeal, () => StartDefense(DefenseMode.Towers), "UI/IconMap", "Jugar dos torres");
            AddModeCard(_regularBattles, "Asedio solar", "3 barricadas · Recoge orbes solares en vivo · 5 oleadas", -361,
                Saffron, () => StartDefense(DefenseMode.LaneSiege), "UI/IconMana", "Jugar asedio solar");

            _specialBattles = Rect("Desafíos", panel, Vector2.zero, Vector2.zero);
            var specialList = VerticalHubList(_specialBattles, "Lista de desafíos", new Vector2(0, -55),
                new Vector2(948, 1179), 1240);
            _challengeRecord = AddModeCard(specialList, "Horda", "", -120, Moss,
                () => StartDefense(DefenseMode.Horde), "UI/IconMana", "Jugar horda");
            AddModeCard(specialList, "Asalto de jefes", "Interrumpe a 3 jefes con Pulso termal · 4 min", -358, Clay,
                () => StartDefense(DefenseMode.BossRush), "UI/IconBoss", "Jugar jefes");
            AddModeCard(specialList, "Coop. local", "Mismo dispositivo · J1 defiende y J2 apoya · 5 min", -596,
                DeepTeal, () => StartDefense(DefenseMode.LocalCoop), "UI/IconHeart", "Jugar coop. local");
            AddModeCard(specialList, "Contrarreloj", "90 s · Vence a 16 invasores y conserva tu cristal.", -834,
                Saffron, () => StartDefense(DefenseMode.TimeTrial), "UI/IconFestival", "Jugar contrarreloj");
            AddModeCard(specialList, "Duelo de liga vs. IA", "Partida local · Fusiona para enviar presión · +Trofeos", -1072,
                Clay, () => StartDefense(DefenseMode.ArenaDuel), "UI/IconBoss", "Jugar duelo de liga");
            for (int c = 0; c < specialList.childCount; c++)
            {
                var rt = (RectTransform)specialList.GetChild(c);
                Vector2 p = rt.anchoredPosition;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.anchoredPosition = p;
            }
            SwitchBattleList(false);
        }

        private void SwitchBattleList(bool challenges)
        {
            if (_orchardModes != null) _orchardModes.gameObject.SetActive(false);
            if (_orchardTab != null)
            {
                _orchardTab.interactable = true;
                ApplyTabStyle(_orchardTab, false);
            }
            _regularBattles.gameObject.SetActive(!challenges);
            _specialBattles.gameObject.SetActive(challenges);
            _regularBattleTab.interactable = challenges;
            _specialBattleTab.interactable = !challenges;
            ApplyTabStyle(_regularBattleTab, !challenges);
            ApplyTabStyle(_specialBattleTab, challenges);
        }

        private void RefreshBattleMenu()
        {
            _campaignProgress.text = $"Nivel {Data.JourneyRules.StageName(_economy.currentChapter)} · {Data.JourneyRules.StageWaves(_economy.currentChapter)} oleadas\n{Data.JourneyRules.Stars(_profile.journey)} estrellas en la ruta";
            _challengeRecord.text = $"Récord en 6 min · Jefe cada 5 oleadas\nRécord personal: {_profile.hordeRecord}";
        }

        private void CreateFestival()
        {
            _festivalPanel = FullHubPage("Festival de los juncos");
            var panel = _festivalPanel;
            AddHeaderRibbon(panel, "Eventos", new Vector2(-34, 796), new Vector2(740, 128), 62);
            AddClose("Cerrar eventos", panel, 452, 796, () => ShowHubPage(HubPage.Home));

            CreateEventTabs(panel);
            CreateHarvestEvent(_seasonEvents);
            CreateHarvestGame();
            var winter = HubCard("Valle nevado", _seasonEvents, new Vector2(0, 214), new Vector2(925, 246), HubSlate, HubAccent);
            ScenePreview(winter, StoryImage("Lodge/FrostArena"), new Vector2(-259, 0), new Vector2(359, 204));
            var winterTitle = Label("Nombre", winter, "Valle nevado", new Vector2(180, 75), new Vector2(463, 52), 46, Cream, true);
            AddLabelOutline(winterTitle, PlumInk, 2);
            _winterEventDetail = Label("Reglas", winter, "", new Vector2(180, 12), new Vector2(431, 68), 30, Parchment);
            MakeButton("Jugar valle nevado", winter, new Vector2(180, -69), new Vector2(403, 68), Moss,
                () => StartDefense(DefenseMode.Frost), out var winterPlay);
            winterPlay.text = "Jugar";

            var daily = HubCard("Misión diaria", _seasonEvents, new Vector2(0, -45), new Vector2(925, 236), HubSlate, HubAmber);
            AddV2Icon(daily, "UI/IconFestival", new Vector2(-358, 56), new Vector2(76, 76));
            var festTitle = Label("Título", daily, "Festival de los juncos", new Vector2(45, 65), new Vector2(638, 55), 45, GoldStar, true);
            AddLabelOutline(festTitle, PlumInk, 2);
            _festivalStatus = Label("Progreso", daily, "", new Vector2(44, 5), new Vector2(660, 52), 34, NovvinAqua, true);
            _festivalReward = MakeButton("Cobrar festival", daily, new Vector2(0, -66), new Vector2(748, 71),
                Saffron, ClaimFestival, out _festivalRewardLabel);
            _festivalRewardLabel.resizeTextMaxSize = 34;

            var flood = HubCard("Crecida", _seasonEvents, new Vector2(0, -320), new Vector2(925, 282), HubSlate, HubAccent);
            ScenePreview(flood, StoryImage("Towers"), new Vector2(-259, 0), new Vector2(359, 233));
            var floodTitle = Label("Nombre", flood, "Reto de la crecida", new Vector2(178, 80), new Vector2(455, 62), 42, Cream, true);
            AddLabelOutline(floodTitle, PlumInk, 2);
            _floodLabel = Label("Premio del reto", flood, "", new Vector2(180, 5), new Vector2(438, 83), 29, Parchment);
            MakeButton("Jugar crecida", flood, new Vector2(180, -86), new Vector2(403, 73), Moss,
                () => StartDefense(DefenseMode.Flood), out var start);
            start.text = "Jugar";
            CreateBiomeEvent(_biomeEvents, "Selva del manantial", "5 oleadas · Tres carriles\nLos enemigos avanzan más deprisa.", "Jungle",
                309, DefenseMode.Jungle);
            CreateBiomeEvent(_biomeEvents, "Torres del cañón", "Dos torres · 5 oleadas\nCada torre tiene 5 vidas.", "Desert",
                -122, DefenseMode.Desert);
            CreateLeagueAndSeasonTab(panel);
            SelectEventTab(false);
        }

        private Text _winterEventDetail;
        private RectTransform _seasonEvents, _biomeEvents;
        private Button _seasonTab, _biomeTab;

        private void CreateEventTabs(Transform parent)
        {
            _seasonTab = MakeButton("Eventos de temporada", parent, new Vector2(-310, 614), new Vector2(292, 86), Moss,
                () => SelectEventTabIndex(0), out var seasonText);
            seasonText.text = "Temporada";
            seasonText.resizeTextMaxSize = 31;
            _biomeTab = MakeButton("Elegir biomas", parent, new Vector2(0, 614), new Vector2(292, 86), DeepTeal,
                () => SelectEventTabIndex(1), out var biomeText);
            biomeText.text = "Biomas";
            biomeText.resizeTextMaxSize = 31;
            _leagueTab = MakeButton("Elegir liga", parent, new Vector2(310, 614), new Vector2(292, 86), DeepTeal,
                () => SelectEventTabIndex(2), out var leagueText);
            leagueText.text = "Liga y Skins";
            leagueText.resizeTextMaxSize = 30;
            _seasonEvents = Rect("Temporada", parent, Vector2.zero, Vector2.zero);
            _biomeEvents = Rect("Biomas", parent, Vector2.zero, Vector2.zero);
        }

        private void SelectEventTab(bool biomes) => SelectEventTabIndex(biomes ? 1 : 0);

        private void SelectEventTabIndex(int index)
        {
            _seasonEvents.gameObject.SetActive(index == 0);
            _biomeEvents.gameObject.SetActive(index == 1);
            if (_leagueEvents != null) _leagueEvents.gameObject.SetActive(index == 2);
            _seasonTab.interactable = index != 0;
            _biomeTab.interactable = index != 1;
            if (_leagueTab != null) _leagueTab.interactable = index != 2;
            ApplyTabStyle(_seasonTab, index == 0);
            ApplyTabStyle(_biomeTab, index == 1);
            ApplyTabStyle(_leagueTab, index == 2);
            if (index == 2) RefreshLeagueAndSeason();
        }

        private void CreateBiomeEvent(RectTransform parent, string title, string rules, string image, float y, DefenseMode mode)
        {
            var card = HubCard(title, parent, new Vector2(0, y), new Vector2(923, 385), HubSlate, HubAccent);
            ScenePreview(card, StoryImage("Lodge/" + image), new Vector2(-249, 0), new Vector2(371, 337));
            Label("Título", card, title, new Vector2(184, 106), new Vector2(445, 79), 46, Cream, true);
            Label("Reglas", card, rules, new Vector2(179, 2), new Vector2(442, 119), 33, Cream);
            MakeButton("Jugar " + image, card, new Vector2(179, -116), new Vector2(407, 86), Moss,
                () => StartDefense(mode), out var play);
            play.text = "Jugar";
        }

        private int UtcDay() => _clockGuard != null && _clockGuard.HasAuthoritativeServerTime
            ? _clockGuard.GetTrustedUtcDay(Time.realtimeSinceStartup)
            : (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400);

        private void RollFestivalDay()
        {
            int day = UtcDay();
            if (day <= _profile.festivalDay) return;
            _profile.festivalDay = day;
            _profile.festivalMerges = 0;
            _profile.festivalClaimed = false;
        }

        private void RefreshFestival()
        {
            RefreshHarvestEvent();
            _festivalStatus.text = $"Fusiona {FestivalGoal} pares · {_profile.festivalMerges}/{FestivalGoal}";
            _winterEventDetail.text = "5 oleadas · Tres carriles\nCartas: +2 de maná\n" +
                (_profile.frostEventDay >= UtcDay() ? "Premio diario recogido" : $"+{FrostEventGold} oro al ganar");
            _festivalRewardLabel.text = _profile.festivalClaimed ? "Premio recogido" : $"Recoger {FestivalGold} oro";
            _festivalReward.interactable = !_profile.festivalClaimed && _profile.festivalMerges >= FestivalGoal;
            _floodLabel.text = _profile.floodRewardDay >= UtcDay()
                ? "4 oleadas rápidas · Premio de hoy recogido"
                : $"4 oleadas rápidas · {FloodGold} oro en la primera victoria del día";
        }

        private void ClaimFestival()
        {
            RollFestivalDay();
            if (!_profile.festivalClaimed && _profile.festivalMerges >= FestivalGoal)
            {
                _profile.festivalClaimed = true;
                _economy.AddPermanentGold(FestivalGold);
                SaveProfile();
                PlayCue(2);
                RefreshHud();
            }
            RefreshFestival();
        }

        private void CreateStudioIntro()
        {
            CreateLoadingScreen();
            _intro = Rect("Presentación del estudio", _stage, Vector2.zero, _stage.sizeDelta);
            AddPortraitShade(_intro, new Color32(247, 251, 255, 255));
            _introFade = _intro.gameObject.AddComponent<CanvasGroup>();
            var logo = Rect("Logotipo animado", _intro, Vector2.zero, Vector2.zero);
            _introLogoFade = logo.gameObject.AddComponent<CanvasGroup>();
            Texture2D brand = StoryImage("Brand/Novvin");
            Texture2D mark = StoryImage("Brand/NovvinMark");
            _introMark = Rect("Símbolo NOVVIN", logo, new Vector2(0, 128),
                mark == null ? new Vector2(480, 321) : Vector2.one * 443);
            var markArt = AddArt(_introMark, mark ?? brand, Color.white);
            if (mark == null) markArt.uvRect = new Rect(.172f, .393f, .658f, .405f);
            _novvinCrop = Rect("Máscara del nombre", logo, new Vector2(-235, -135), new Vector2(470, 136));
            _novvinCrop.pivot = new Vector2(0, .5f);
            _novvinCrop.gameObject.AddComponent<RectMask2D>();
            _novvinWordmark = Rect("Nombre NOVVIN", _novvinCrop, Vector2.zero, new Vector2(470, 136));
            _novvinWordmark.anchorMin = _novvinWordmark.anchorMax = new Vector2(0, .5f);
            _novvinWordmark.pivot = new Vector2(0, .5f);
            if (brand != null)
                AddArt(_novvinWordmark, brand, Color.white).uvRect = new Rect(.178f, .203f, .643f, .164f);
            else
                Label("Estudio", _novvinWordmark, "NOVVIN", Vector2.zero, new Vector2(470, 110), 88, NovvinNavy, true);
            Label("Subtitulo estudio", logo, "NOVVIN GAMES  ·  PRESENTA", new Vector2(0, -252), new Vector2(720, 56), 34, NovvinAzure, true);
            _introLogoFade.alpha = 0;
        }

        private void FinishIntro()
        {
            _intro.gameObject.SetActive(false);
            _loading.gameObject.SetActive(false);
            if (!_playing)
            {
                _audioManager?.SetMusic(MusicTrack.Refuge);
                _audioManager?.SetAmbience(AmbienceTrack.ForestStream);
            }
        }

        private void AnimatePresentation(float delta)
        {
            float now = Time.unscaledTime;
            TickStudioV4LobbyVisuals(now);
            if (_pageStack.IsVisible(_home))
            {
                AnimateRefugeMotes(now);
                AnimateLivingLobby(delta, now);
                AnimateRefugeDestination(now);
                _homeBrandAge += delta;
                _homeBrand.alpha = 1 - Mathf.InverseLerp(6f, 7f, _homeBrandAge);
                if (now >= _noticeUntil && _homeNotice.text.Length != 0) _homeNotice.text = "";
            }
            AnimateCollectionPreview(now);
            AnimateHeroWorkshop(now);
            AnimateLodge(delta, now);
            AnimateRoomMemory(now);
            AnimateTutorial(now);
            AnimateGuestAccess(now);
            AnimateAvatarGallery(now);
            AnimateBattleLesson(now);
            AnimateMarketArtwork(now);
            AnimateGemPacks(now);
            AnimateJourneyGames(now);
            AnimateHarvest(delta);
            AnimateLocalContent(now);
            AnimateChestReveal(now);
            AnimateFireflyRescue(now);
            AnimateDefeatLights();
            AnimateCreek(now);
            AnimatePresentationNovvinHook();
            AdvanceIntro(delta);
            AnimatePulse(delta);
        }

        private void AnimatePresentationNovvinHook() => PumpNovvinAuth();

        internal void AdvanceIntro(float delta)
        {
            if (!_intro.gameObject.activeSelf && !_loading.gameObject.activeSelf) return;
            _introAge += Mathf.Clamp(delta, 0, .10f);
            float reveal = Mathf.Clamp01((_introAge - .32f) / .63f);
            _introLogoFade.alpha = Mathf.SmoothStep(0, 1, _introAge / .29f);
            _introMark.localScale = Vector3.one * (Mathf.SmoothStep(.52f, 1, _introAge / .42f) +
                Mathf.Sin(Mathf.PI * Mathf.Clamp01((_introAge - .25f) / .42f)) * .055f);
            _novvinCrop.sizeDelta = new Vector2(Mathf.SmoothStep(0, 470, reveal), 136);
            _introFade.alpha = 1 - Mathf.SmoothStep(0, 1, (_introAge - 1.28f) / .34f);
            if (_introAge > .23f && !_studioSoundPlayed)
            {
                _studioSoundPlayed = true;
                PlayCue(5);
            }
            if (_introAge >= 1.30f)
            {
                _loading.gameObject.SetActive(true);
                PreloadAnimationAtlases();
                float progress = Mathf.Min((_introAge - 1.30f) / 1.3f,
                    (_loadedActors + 1f) / (_catalogOrder.Count + 1));
                _loadingProgress.sizeDelta = new Vector2(711 * Mathf.Clamp01(progress), 13);
                _loadingFade.alpha = 1 - Mathf.SmoothStep(0, 1, (_introAge - 2.61f) / .37f);
            }
            if (_introAge >= 1.63f) _intro.gameObject.SetActive(false);
            if (_introAge >= 2.99f)
            {
                FinishIntro();
                ShowGuestAccess(requireChoice: false);
            }
        }

        private void RefreshHomeAndPulse()
        {
            if (_pageStack.IsVisible(_home)) RefreshHomeBalance();
            RefreshPulse();
        }

        private void RefreshHomeBalance()
        {
            _homeGold.text = $"{_economy.permanentGold:N0}";
            _homeGems.text = $"{_economy.gems:N0}";
            if (_homeLevel != null) _homeLevel.text = $"¡JUGAR!  ·  Nivel {Data.JourneyRules.StageName(_economy.currentChapter)}";
            RefreshLobbyIdentityChip();
        }

        private void CreateAudio()
        {
            _audioManager = GetComponent<CapyAudioManager>();
            if (_audioManager == null) _audioManager = gameObject.AddComponent<CapyAudioManager>();
        }

        private void ToggleAudio()
        {
            if (_audioManager == null) return;
            _audioManager.SetMuted(!_audioManager.Muted);
            RefreshAudioLabel();
        }

        private void RefreshAudioLabel() => RefreshSettingsLabels();

        private void PlayCue(int index)
        {
            if (_audioManager == null) return;
            switch (index)
            {
                case 0: _audioManager.PlayUi("sfx_btn_click", 0.72f); break;
                case 1: _audioManager.PlaySfx("sfx_pulse", 0.90f); break;
                case 2: _audioManager.PlaySfx("sfx_chest_open", 0.88f); break;
                case 3: _audioManager.PlaySfx("sfx_merge", 0.92f); break;
                case 4: _audioManager.PlaySfx("sfx_crystal_hit", 0.95f); break;
                case 5: _audioManager.PlaySfx("sfx_novvin_jingle", 0.85f, 0f); break;
            }
        }

        private void ReleasePresentationAssets()
        {
            Destroy(_surface);
            Destroy(_surfaceTexture);
            Destroy(_pulseTexture);
            Destroy(_groundShadow);
            Destroy(_runeStone);
            Destroy(_spotlightConeTexture);
            ReleaseMotion();
            ReleaseLivingEnvironment();
            ReleaseStudioV4Visuals();
            foreach (Texture2D sigil in _sigils.Values) Destroy(sigil);
        }
    }
}
