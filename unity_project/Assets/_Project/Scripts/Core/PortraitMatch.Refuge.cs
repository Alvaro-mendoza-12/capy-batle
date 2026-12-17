using System;
using CapyMergeDefense.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private static readonly Color DeepTeal = new Color32(30, 91, 118, 255); // Harmonized Novvin Indigo-Violet
        private static readonly Color Clay = new Color32(234, 83, 40, 255);    // Terracotta Coral CTA
        private static readonly Color Saffron = new Color32(255, 198, 63, 255); // Yuzu Gold
        private const int FestivalGoal = 3;
        private const int FestivalGold = 180;
        private Sprite _surface;
        private Texture2D _surfaceTexture;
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

        private Image StyleButton(RectTransform frame, Color tint) => IllustratedButtonSurface(frame, tint);

        private void CreateHome()
        {
            _home = Rect("Campamento de las termas", _stage, Vector2.zero, _stage.sizeDelta);
            var landscape = AddArt(_home, FlightArt("Port"), Color.white);
            _portraitScenes.Add(landscape);
            CreateRefugeScenery();
            CreateRefugeMotes();
            CreateCrew();
            InitEnvironmentShaders();
            CreateLodgeDoor();
            BuildLivingLobbyCampers(_home);
            CreateBeachPlay();
            CreateFlightDeck();
            CreateHubNavigation();
            CreateRefugeDestinations();
            CreateRoutes();
            CreateFestival();
            CreateAudio();
            CreateSettings();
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
            var frame = HubCard(name + " disponible", _home, at, new Vector2(205, 72), HubCoal, tint);
            PinPortraitEdge(frame, upper: true);
            var hit = frame.GetComponent<Image>();
            hit.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            frame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            AddSigil(frame, icon, new Vector2(-70, 0), 48, tint);
            var lbl = Label("Saldo", frame, "", new Vector2(25, 1), new Vector2(135, 58), 32, Cream, true);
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
            AddHeaderRibbon(panel, "Eventos", new Vector2(-144, 801), new Vector2(641, 127), 72);
            FlightIcon(panel, 3, new Vector2(271, 801), 152);
            AddClose("Cerrar eventos", panel, 452, 796, () => ShowHubPage(HubPage.Home));

            CreateEventTabs(panel);
            CreateHarvestEvent(_seasonEvents);
            CreateHarvestGame();
            _winterEventDetail = SeasonalPostcard(_seasonEvents, true, "Valle nevado", "Jugar valle nevado", DefenseMode.Frost);
            _floodLabel = SeasonalPostcard(_seasonEvents, false, "Reto de la crecida", "Jugar crecida", DefenseMode.Flood);

            var daily = HubCard("Misión diaria", _seasonEvents, new Vector2(0, -405), new Vector2(944, 215), HubSlate, HubAmber);
            FlightIcon(daily, 7, new Vector2(-366, 2), 159);
            FlightDispatchLabel(daily, "Festival de los juncos", new Vector2(-68, 52), new Vector2(430, 62), 46, Cream);
            _festivalStatus = Label("Progreso", daily, "", new Vector2(-68, -4), new Vector2(430, 49), 28, NovvinAqua, true);
            _festivalStatus.alignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < FestivalGoal; ++i)
                _festivalSeals[i] = Surface(Rect("Fusión " + (i+1), daily, new Vector2(-222 + i*136, -54), new Vector2(121, 13)), FlightInk);
            _festivalReward = MakeButton("Cobrar festival", daily, new Vector2(293, 0), new Vector2(302, 104),
                Saffron, ClaimFestival, out _festivalRewardLabel);
            _festivalRewardLabel.resizeTextMaxSize = 31;

            CreateBiomeEvent(_biomeEvents, "Selva del manantial", "Tres carriles   ·   5 oleadas\nLos invasores avanzan más deprisa.", "Jungle",
                213, DefenseMode.Jungle);
            CreateBiomeEvent(_biomeEvents, "Torres del cañón", "Dos torres   ·   5 oleadas\nCada torre empieza con 5 vidas.", "Desert",
                -439, DefenseMode.Desert);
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
            leagueText.text = "Liga y pase";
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
            bool jungle = mode == DefenseMode.Jungle;
            var card = HubCard(title, parent, new Vector2(0, y), new Vector2(948, 604), HubSlate, HubAccent);
            var panorama = FlightPanorama(card, jungle ? "Meadow" : "Sky", new Vector2(0, 131), new Vector2(916, 304),
                jungle ? .8f : .72f, jungle ? FlightWeather.Sky.Canopy : FlightWeather.Sky.Cinders);
            if (!jungle) panorama.color = new Color(1f, .82f, .66f);
            var mascot = AddArt(Rect("Habitante", card, new Vector2(197, 139), Vector2.one * 278), null, Color.white);
            PostcardActor(mascot, jungle ? "enemy_FernGecko_walk" : "enemy_DuneArmadillo_walk");
            var prize = Rect("Primera victoria", card, new Vector2(-226, 208), new Vector2(421, 93));
            Surface(prize, FlightInk);
            FlightIcon(prize, 12, new Vector2(-159, 0), 67);
            Label("Botín diario", prize, jungle ? "150 oro + 6 frutas" : "180 oro + 4 frutas",
                new Vector2(37, 0), new Vector2(310, 69), 31, FlightSun, true);
            FlightDispatchLabel(card, title, new Vector2(-122, -91), new Vector2(602, 93), 63, Cream);
            var desc = Label("Reglas", card, rules, new Vector2(-122, -202), new Vector2(602, 121), 31, Mint);
            desc.alignment = TextAnchor.MiddleLeft;
            MakeButton("Jugar " + image, card, new Vector2(319, -160), new Vector2(233, 107), Saffron,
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
            for (int i = 0; i < _festivalSeals.Length; ++i)
                _festivalSeals[i].color = i < _profile.festivalMerges ? FlightSun : FlightInk;
            _festivalStatus.text = $"Fusiona {FestivalGoal} pares · {_profile.festivalMerges}/{FestivalGoal}";
            _winterEventDetail.text = "5 oleadas · Tres carriles\nCartas con +2 de maná\n" +
                (_profile.frostEventDay >= UtcDay() ? "Premio diario recogido" : $"+{FrostEventGold} oro al ganar");
            bool available = !_profile.festivalClaimed && _profile.festivalMerges >= FestivalGoal;
            _festivalReward.interactable = available;
            ApplyButtonSkin(_festivalReward, available ? "BtnGold" : "TabInactive");
            _festivalRewardLabel.text = _profile.festivalClaimed ? "Cobrado" :
                available ? $"Cobrar {FestivalGold} oro" : $"Premio · {FestivalGold} oro";
            _floodLabel.text = _profile.floodRewardDay >= UtcDay()
                ? "4 oleadas rápidas · Premio de hoy recogido"
                : $"4 oleadas rápidas\n+{FloodGold} oro en la primera victoria del día";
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
            if (_home.gameObject.activeSelf)
            {
                AnimateRefugeMotes(now);
                AnimateLivingLobby(delta, now);
                AnimateRefugeDestination(now);
                _homeBrandAge += delta;
                _homeBrand.alpha = Mathf.SmoothStep(0, 1, _homeBrandAge * 3f);
                if (now >= _noticeUntil && _homeNotice.text.Length != 0) _homeNotice.text = "";
            }
            AnimateFormation(now);
            AnimateCollectionPreview(now);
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
            AnimateChart(now);
            CheckDailyReset(now);
            AnimateAirMail(now);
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
            if (_home.gameObject.activeSelf)
            {
                _homeGold.text = $"{_economy.permanentGold:N0}";
                _homeGems.text = $"{_economy.gems:N0}";
                if (_homeLevel != null) _homeLevel.text = $"Mapa   {Data.JourneyRules.StageName(_economy.currentChapter)}";
                RefreshLobbyIdentityChip();
            }
            RefreshPulse();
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
            ReleaseEnamel();
            if (_sealSprite != null) { Destroy(_sealSprite.texture); Destroy(_sealSprite); }
            Destroy(_surface);
            Destroy(_surfaceTexture);
            Destroy(_pulseTexture);
            Destroy(_groundShadow);
            Destroy(_runeStone);
            Destroy(_spotlightConeTexture);
            ReleaseMotion();
            ReleaseLivingEnvironment();
            foreach (Texture2D sigil in _sigils.Values) Destroy(sigil);
        }
    }
}
