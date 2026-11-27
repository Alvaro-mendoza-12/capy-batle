using System;
using System.Collections.Generic;
using CapyMergeDefense.Animation;
using CapyMergeDefense.Audio;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Gacha;
using CapyMergeDefense.Grid;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MergeGridManager), typeof(WaveSpawnerAndPath), typeof(EconomyAndOfflineManager))]
    [RequireComponent(typeof(GachaSystem), typeof(SaveAndBackendSyncService))]
    public sealed partial class PortraitMatch : MonoBehaviour
    {
        public const int WavesPerMatch = 10;
        private const string Art = "CapyArt/";
        private static readonly Vector3[] Trail =
        {
            new Vector3(-4.12f, 5.35f), new Vector3(3.98f, 5.35f), new Vector3(3.98f, -4.30f),
            new Vector3(-4.12f, -4.30f), new Vector3(-4.12f, 1.95f)
        };
        private static readonly Vector3[] StoryTrail =
        {
            new Vector3(-4.03f, 5.10f), new Vector3(3.98f, 5.10f), new Vector3(3.98f, -3.08f),
            new Vector3(-4.03f, -3.08f), new Vector3(-4.03f, 1.89f)
        };

        private static readonly Color Cream = new Color32(255, 240, 208, 255);
        private static readonly Color Mint = new Color32(190, 239, 194, 255);
        private static readonly Color Ink = new Color32(51, 37, 68, 255);
        private static readonly Color Copper = new Color32(255, 187, 127, 255);
        private static readonly Color Moss = new Color32(52, 116, 96, 255);

        private sealed class UnitView
        {
            public GridUnitInstance Unit;
            public UnitCombatController Combat;
            public RawImage Art;
            public RawImage Shadow;
            public Text Rank;
            public Image Tile;
            public Image DropHighlight;
            public Text DropBadge;
            public float Joined;
            public Texture2D Motion;
            public FrameStripLibrary.Strip AttackStrip;
            public FrameStripLibrary.Strip IdleStrip;
            public RectTransform RankStarsRoot;
            public RawImage[] StarIcons;
            public RawImage RarityRing;
            public RawImage SynergyBadge;
            public RectTransform LifeFill;
        }

        private sealed class EnemyView
        {
            public EnemyEntity Enemy;
            public RawImage Art;
            public RawImage Shadow;
            public RectTransform HealthBar;
            public RectTransform Health;
            public RawImage HealthImage;
            public Color Tint;
            public Texture2D[] Animation;
            public Texture2D Motion;
            public FrameStripLibrary.Strip WalkStrip;
            public FrameStripLibrary.Strip RoarStrip;
            public float WalkTime;
            public float RoarRecoveryRemaining;
            public float LastHp;
            public float HitFlashUntil;
            public float Facing;
            public EnemyKind Kind;
            public float NextCounterattack;
            public float ActionDelay;
            public bool Raged;
        }

        private sealed class Frames
        {
            public Texture2D[] Idle;
            public Texture2D[] Attack;
            public Texture2D[] Hit;
            public Texture2D[] Special;
        }

        private readonly UnitView[] _units = new UnitView[MergeGridManager.TotalSlots];
        private readonly List<EnemyEntity> _targets = new List<EnemyEntity>(64);
        private readonly List<EnemyView> _enemies = new List<EnemyView>(64);
        private readonly Stack<EnemyView> _pool = new Stack<EnemyView>(64);
        private readonly Dictionary<string, Frames> _frames = new Dictionary<string, Frames>();
        private readonly Dictionary<string, UnitCatalogEntry> _catalog = new Dictionary<string, UnitCatalogEntry>();
        private readonly List<UnitCatalogEntry> _catalogOrder = new List<UnitCatalogEntry>();
        private readonly Dictionary<string, int> _earnedFragments = new Dictionary<string, int>();
        private MergeGridManager _grid;
        private WaveSpawnerAndPath _wave;
        private EconomyAndOfflineManager _economy;
        private GachaSystem _gacha;
        private SaveAndBackendSyncService _save;
        private RuntimePerformanceProfiler _perfProfiler;
        private readonly PlayIntegrityClientBridge _playIntegrity = new PlayIntegrityClientBridge();
        private readonly AuthoritativeClockGuard _clockGuard = new AuthoritativeClockGuard();
        private readonly CloudSaveRetryCoordinator _cloudSync = new CloudSaveRetryCoordinator();
        private PlayerSavePayload _profile;
        internal PlayIntegrityClientBridge PlayIntegrity => _playIntegrity;
        internal AuthoritativeClockGuard ClockGuard => _clockGuard;
        internal CloudSaveRetryCoordinator CloudSync => _cloudSync;
        private static readonly Vector2 ArenaCenter = new Vector2(0, -73);
        private RectTransform _stage, _battle, _battleWorld, _enemyShadowLayer, _enemyLayer, _bossArtLayer, _enemyHealthLayer, _progress, _portal, _crystal;
        private Font _hubHeadingFont;
        private Font _font;
        private Font _displayFont;
        private Text _waveLabel, _lifeLabel, _manaLabel, _summonLabel, _upgradeLabel, _goldLabel, _status;
        private Button _summon, _upgrade, _earlyWaveBtn;
        private Text _earlyWaveLabel;
        private RectTransform _manaBarFill;
        private RawImage _manaBarImage;
        private int _lessonSummonCount;
        internal bool CanCallWaveEarly => _playing && !_matchPaused && !BattleLessonHoldsWaves
            && _remainingToSpawn == _plannedEnemies && _enemies.Count == 0 && _spawnDelay > 0.35f;
        private Button _offline;
        private Text _offlineLabel, _offlineAmount;
        private RectTransform _storePanel;
        private RectTransform _bossMeter, _bossFill;
        private Text _bossName;
        private EnemyEntity _activeBoss;
        private bool _playing;
        private bool _matchPaused;
        private bool _bossDefeated;
        private int _selectedSlot = -1;
        private string _openingUnit;
        private float _matchClock;
        private float _waveClearBounceUntil = -10f;
        private float _portalVortexUntil = -10f;
        private int _remainingToSpawn;
        private int _plannedEnemies;
        private float _spawnDelay;
        private float _nextHudRefresh;
        private long _earnedGold;
        private long _offlineClaimable;
        private const int BossRushGold = 160;
        private bool _paused;
        internal bool IsPlaying => _playing;
        internal bool LastMatchWon { get; private set; }

        private void Awake()
        {
            _grid = GetComponent<MergeGridManager>();
            _wave = GetComponent<WaveSpawnerAndPath>();
            _economy = GetComponent<EconomyAndOfflineManager>();
            _gacha = GetComponent<GachaSystem>();
            _save = GetComponent<SaveAndBackendSyncService>();
            _perfProfiler = GetComponent<RuntimePerformanceProfiler>() ?? gameObject.AddComponent<RuntimePerformanceProfiler>();
            _wave.waypoints = new List<Vector3>(StoryImage("Arena") != null ? StoryTrail : Trail);
            _hubHeadingFont = Resources.Load<Font>(Art + "NunitoHeavy");
            _font = Resources.Load<Font>(Art + "Nunito") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _displayFont = Resources.Load<Font>(Story + "LilitaOne");
            LoadCatalog();
            LoadProfile();
            AnalyticsAndRetentionTracker.RecordSessionStart(_profile, UtcDay());
            CreateInterface();
            _grid.OnSlotUpdated += SetUnit;
            _grid.OnGridChanged += RecalculateSupport;
            _grid.OnGridChanged += RefreshDragGuide;
            _grid.OnUnitsMerged += ShowMerge;
            _wave.OnEnemyKilled += AwardMana;
            _wave.OnGameOver += LoseMatch;
            _wave.OnLivesChanged += CrystalHurt;
            RefreshHud();
        }

        private void OnDisable()
        {
            if (Mathf.Abs(Time.timeScale - 1f) > 0.001f) Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_units != null)
            {
                for (int i = 0; i < _units.Length; i++)
                {
                    if (_units[i]?.Combat == null) continue;
                    _units[i].Combat.OnRequestAllyHeal -= HandleRequestedAllyHeal;
                    _units[i].Combat.OnDamageAttributed -= HandleUnitDamageAttributed;
                }
            }
            if (_grid != null)
            {
                _grid.OnSlotUpdated -= SetUnit;
                _grid.OnGridChanged -= RecalculateSupport;
                _grid.OnGridChanged -= RefreshDragGuide;
                _grid.OnUnitsMerged -= ShowMerge;
            }
            if (_wave != null)
            {
                _wave.OnEnemyKilled -= AwardMana;
                _wave.OnGameOver -= LoseMatch;
                _wave.OnLivesChanged -= CrystalHurt;
            }
            if (_billing != null)
            {
                _billing.OnCatalogUpdated -= RefreshBillingPricesUi;
                _billing.DeliverServerVerifiedPurchase = null;
                _billing.ServerReceiptVerifierAsync = null;
#if UNITY_EDITOR || UNITY_INCLUDE_TESTS
                _billing.DeliverTestPurchase = null;
#endif
                _billing.OnPurchaseError -= HandlePlayBillingPurchaseError;
                _billing.OnPurchasePending -= HandlePlayBillingPurchasePending;
                _billing.OnPurchaseCanceled -= HandlePlayBillingPurchaseCanceled;
                _billing.OnRestoreCompleted -= HandlePlayBillingRestoreCompleted;
            }
            DisposeNovvinAuth();
            ReleasePresentationAssets();
        }

        private void OnApplicationPause(bool paused)
        {
            if (_profile == null || paused == _paused) return;
            _paused = paused;
            if (paused)
            {
                if (_playing && !_matchPaused) PauseMatch();
                SaveActivity();
            }
            else
            {
                AccrueOfflineGold();
                RefreshHud();
                if (_chestPanel.gameObject.activeSelf) RefreshChest();
                CheckPendingAndroidDeepLink();
                if (!_novvinAuthBusy && _profile.identity?.IsNovvinLinked == true) RestoreNovvinSessionAsync();
            }
        }

        private void OnApplicationQuit()
        {
            if (_profile != null)
            {
                if (_perfProfiler != null)
                    AnalyticsAndRetentionTracker.RecordSessionDuration(_profile, _perfProfiler.SessionSeconds);
                SaveActivity();
            }
        }

        private void LoadCatalog()
        {
            TextAsset asset = Resources.Load<TextAsset>("CapyData/units_catalog");
            if (asset == null) return;
            var catalog = JsonUtility.FromJson<UnitCatalog>(asset.text);
            foreach (UnitCatalogEntry item in catalog.units)
            {
                _catalog.Add(item.unit_id, item);
                _catalogOrder.Add(item);
            }
        }

        private void LoadProfile()
        {
            _profile = _save.LoadLocal();
            AnalyticsAndRetentionTracker.ActiveSink?.SetUserConsent(_profile?.commercial?.analyticsConsentGranted == true);
            _economy.currentChapter = Mathf.Max(1, _profile.chapter);
            _economy.permanentGold = _profile.gold;
            _economy.gems = _profile.gems;
            _gacha.pullsWithoutLegendary = _profile.pityCounter;
            _offlineClaimable = _profile.pendingOfflineGold;
            AccrueOfflineGold();
        }

        private void SaveActivity() => SaveProfile();

        private void AccrueOfflineGold()
        {
            long capacity = _economy.CalculateOfflineGold(EconomyAndOfflineManager.MaxOfflineSeconds);
            long limit = Math.Max(capacity, _offlineClaimable);
            _offlineClaimable = Math.Min(limit, Math.Max(0, _offlineClaimable) + OfflineGoldSinceLastSave());
            SaveProfile();
        }

        private void SaveProfile()
        {
            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;
            _profile.chapter = _economy.currentChapter;
            foreach (var unit in _catalogOrder)
                if (unit.unlock_chapter > 0 && !_profile.journey.adopted.Contains(unit.unit_id) && IsUnitUnlocked(unit))
                    _profile.journey.adopted.Add(unit.unit_id);
            _profile.pityCounter = _gacha.pullsWithoutLegendary;
            _profile.pendingOfflineGold = _offlineClaimable;
            _profile.lastLogoutUnixUtc = _clockGuard.GetTrustedUnixUtc(Time.realtimeSinceStartup);
            _save.SaveLocal(_profile);
            if (_profile.identity?.IsNovvinLinked == true)
                _cloudSync.MarkDirty();
        }

        private void CreateInterface()
        {
            var canvasObject = new GameObject("Lienzo vertical", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var canvasScaler = canvasObject.GetComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1080, 1920);
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            _stage = Rect("Aguas de Junco", canvasObject.transform, Vector2.zero, new Vector2(1080, 1920));
            _pageStack = _stage.gameObject.AddComponent<PortraitPageStack>();
            FitSafeArea();
            _battle = Rect("Defensa", _stage, Vector2.zero, _stage.sizeDelta);
            _pageStack.Track(_battle);
            _battle.gameObject.AddComponent<RectMask2D>();
            Texture2D storyArena = StoryImage("Arena");
            _campaignBackground = storyArena ?? Resources.Load<Texture2D>(Art + "thermal_grove_sun") ??
                                   Resources.Load<Texture2D>(Art + "thermal_grove");
            _battleBackdrop = AddArt(_battle, _campaignBackground, _campaignBackground == null ? Ink : Color.white);
            _portraitScenes.Add(_battleBackdrop);
            var arenaContrastVeil = AddArt(Rect("Velo contraste arena", _battle, Vector2.zero, _battle.sizeDelta),
                null, new Color(0.05f, 0.04f, 0.12f, 0.08f));
            arenaContrastVeil.raycastTarget = false;
            BuildModularArenaEnvironment();
            // Everything in world units shares the arena mask AND its own child Canvas,
            // isolating 60-FPS combat rebuilds from static backdrops and Hub UI.
            var viewport = Rect("Recorte de la arena", _battle, new Vector2(0, 73), new Vector2(1080, 1090));
            viewport.gameObject.AddComponent<Canvas>();
            viewport.gameObject.AddComponent<GraphicRaycaster>();
            viewport.gameObject.AddComponent<RectMask2D>();
            _battleWorld = Rect("Tablero", viewport, ArenaCenter, Vector2.zero);
            _portal = Ring("Pulso del portal", _wave.waypoints[0] * 100, NovvinAqua);
            _crystal = Ring("Pulso del cristal", _wave.waypoints[_wave.waypoints.Count - 1] * 100, GoldStar);
            _selectionRange = AddArt(Rect("Alcance del capi", _battleWorld, Vector2.zero, Vector2.zero), null,
                new Color(1f, .92f, .63f, .58f));
            _selectionRange.gameObject.SetActive(false);

            RectTransform seatsLayer = Rect("Piedras de colocación", _battleWorld, Vector2.zero, Vector2.zero);
            _enemyShadowLayer = Rect("Sombras de enemigos", _battleWorld, Vector2.zero, Vector2.zero);
            var creatures = Rect("Enemigos", _battleWorld, Vector2.zero, Vector2.zero);
            _enemyLayer = Rect("Invasores", creatures, Vector2.zero, Vector2.zero);
            _bossArtLayer = Rect("Jefes", creatures, Vector2.zero, Vector2.zero);
            _enemyHealthLayer = Rect("Salud de invasores", creatures, Vector2.zero, Vector2.zero);
            RectTransform dragLayer = Rect("Arrastre", _battleWorld, Vector2.zero, Vector2.zero);
            for (int i = 0; i < _units.Length; i++)
            {
                float height = storyArena != null ? 278 - (i / 3) * 146 : 244 - (i / 3) * 156;
                Vector2 pos = new Vector2((i % 3 - 1) * 186, height);
                if (storyArena != null)
                {
                    RectTransform stoneSeat = Rect("Piedra " + (i + 1), seatsLayer, pos, new Vector2(160, 132));
                    CreateRuneSeat(stoneSeat);
                }
                RectTransform slot = Rect("Casilla " + (i + 1), _battleWorld, pos, new Vector2(160, 132));
                var touch = slot.gameObject.AddComponent<Image>();
                touch.sprite = RoundedSurface();
                touch.type = Image.Type.Sliced;
                touch.color = Color.clear;
                Image selection = storyArena != null
                    ? Surface(Rect("Casilla enfocada", slot, Vector2.zero, new Vector2(150, 118)), Color.clear)
                    : touch;
                var drop = slot.gameObject.AddComponent<DragDropUnitController>();
                drop.slotIndex = i;
                drop.gridManager = _grid;
                drop.dragLayer = dragLayer;
                drop.CanDrag = () => _playing && !_matchPaused;
                drop.OnTap = TapSlot;
                drop.TryPlace = TryPlace;
                drop.BeginGuide = BeginDragGuide;
                drop.RefreshGuide = RefreshDragGuide;
                drop.EndGuide = EndDragGuide;
                var feedback = Surface(Rect("Destino válido", slot, Vector2.zero, new Vector2(154, 124)), Color.clear);
                feedback.gameObject.SetActive(false);
                var contactShadow = GroundShadow(slot, 128f);
                contactShadow.rectTransform.anchoredPosition = new Vector2(0, -34);
                contactShadow.color = new Color(0.12f, 0.08f, 0.20f, 0.52f);
                contactShadow.gameObject.SetActive(false);
                var portrait = AddArt(Rect("Unidad", slot, new Vector2(0, 18), new Vector2(168, 168)), null, Color.clear);
                drop.unitArt = portrait;
                var rank = Label("Rango", slot, "", new Vector2(56, -42), new Vector2(54, 34), 22, Color.clear, true);
                var dropBadge = Label("Acción al soltar", slot, "", new Vector2(-25, -42), new Vector2(103, 34),
                    22, Cream, true);
                AddLabelOutline(dropBadge, Ink, 2);
                dropBadge.gameObject.SetActive(false);
                var combatNode = new GameObject("Combate de la casilla " + (i + 1));
                combatNode.transform.SetParent(transform, false);
                combatNode.transform.localPosition = pos / 100;
                var combat = combatNode.AddComponent<UnitCombatController>();
                combat.AnimateBow = true;
                combat.OnArrowLaunched += LaunchArcherArrow;
                combat.OnAttack += FlashAttack;
                combat.OnHitDetail += OnUnitHitDetail;
                combat.OnChainBounce += SpawnChainLightning;
                combat.OnElementalCombo += HandleElementalCombo;
                combat.OnRequestAllyHeal += HandleRequestedAllyHeal;
                combat.OnDamageAttributed += HandleUnitDamageAttributed;
                _units[i] = new UnitView
                {
                    Art = portrait, Shadow = contactShadow, Rank = rank, Combat = combat, Tile = selection,
                    DropHighlight = feedback, DropBadge = dropBadge
                };
                AttachTerrainSlotVisual(i, slot);
                CreateDefenderLifeBar(_units[i], slot);
            }
            dragLayer.SetAsLastSibling();

            FramedPlate("Encabezado", _battle, new Vector2(0, 838), new Vector2(1008, 172), Ink, NovvinAqua);
            _battleTitle = Label("Lugar", _battle, "Aguas de Junco", new Vector2(-158, 868), new Vector2(576, 80), 62, Cream, true);
            AddLabelOutline(_battleTitle, PlumInk, 2);
            _waveLabel = Label("Oleada", _battle, "", new Vector2(-158, 800), new Vector2(576, 44), 34, NovvinAqua, true);
            _lifeLabel = ResourceChip("Cristal", _battle, new Vector2(-253, 668), 402, Sigil.Heart, Peach);
            _goldLabel = ResourceChip("Oro", _battle, new Vector2(253, 668), 402, Sigil.Coin, Saffron);
            _bossMeter = FramedPlate("Indicador del caimán", _battle, new Vector2(0, 605), new Vector2(610, 55), Ink, NovvinViolet);
            AddV2Icon(_bossMeter, "UI/IconBoss", new Vector2(-261, 0), new Vector2(39, 40));
            _bossName = Label("Nombre del jefe", _bossMeter, "", new Vector2(16, 8), new Vector2(475, 29), 27, GoldStar, true);
            _bossFill = Rect("Vida del jefe", _bossMeter, new Vector2(-202, -14), new Vector2(440, 8));
            _bossFill.pivot = new Vector2(0, .5f);
            AddArt(_bossFill, null, Clay);
            _bossMeter.gameObject.SetActive(false);

            AddCombatPanel("Bandeja de combate", _battle, new Vector2(0, -746), new Vector2(1026, 384));
            RectTransform rail = Rect("Riel de oleada", _battle, new Vector2(0, -562), new Vector2(886, 14));
            AddArt(rail, null, new Color32(42, 34, 68, 255));
            _progress = Rect("Progreso de oleada", rail, Vector2.zero, Vector2.zero);
            _progress.anchorMin = Vector2.zero;
            _progress.anchorMax = Vector2.up;
            _progress.pivot = new Vector2(0, 0.5f);
            AddArt(_progress, null, NovvinAqua);
            _manaLabel = ResourceChip("Maná", _battle, new Vector2(-264, -645), 372, Sigil.Spark, NovvinAqua);
            var manaTrack = Rect("Barra de maná", _manaLabel.transform.parent, new Vector2(8, -26), new Vector2(316, 8));
            AddArt(manaTrack, null, new Color32(16, 14, 34, 240));
            _manaBarFill = Rect("Progreso de maná", manaTrack, new Vector2(-158, 0), new Vector2(316, 6));
            _manaBarFill.pivot = new Vector2(0f, 0.5f);
            _manaBarImage = AddArt(_manaBarFill, null, NovvinAqua);
            _classicControlsRoot = Rect("Controles clásicos", _battle, Vector2.zero, Vector2.zero);
            _summon = MakeClassicSummonButton(_classicControlsRoot);
            _upgrade = MakeCombatButton("Mejorar", _classicControlsRoot, new Vector2(0, -762), new Vector2(270, 126), DeepTeal, Upgrade, out _upgradeLabel);
            _earlyWaveBtn = MakeCombatButton("Llamar oleada ya", _battle, new Vector2(0, -882), new Vector2(460, 70), Saffron, () => CallNextWaveEarly(), out _earlyWaveLabel);
            _earlyWaveLabel.fontSize = _earlyWaveLabel.resizeTextMaxSize = 27;
            _earlyWaveLabel.resizeTextMinSize = 16;
            _earlyWaveLabel.color = SummonReadyInk;
            var earlyOutline = _earlyWaveLabel.GetComponent<Outline>();
            if (earlyOutline != null) earlyOutline.enabled = false;
            _earlyWaveBtn.targetGraphic.color = SummonReadyFill;
            _earlyWaveBtn.gameObject.SetActive(false);
            _status = Label("Estado", _battle, "", new Vector2(0, -878), new Vector2(929, 56), 31, Cream);
            CreateDragGuideCaption();
            CreateHome();
            CreateStorePanel();
            CreateHubOverlays();
            CreateLodge();
            CreateRoomMemory();
            CreateGemsRecharge();
            CreateCampPanels();
            CreateJourneyScreens();
            CreateBoutique();
            CreateRetentionAndAlbumSystems();
            CreateBattleControls();
            CreateAimControls();
            CreateBattleLesson();
            CreateWaveCardsHud();
            CreateBattleCues();
            CreateBattleReadout();
            CreateCombatDepthHud();
            CreateBiomeInteractiveControls();
            CreateHeroOverdriveControl();
            CreateTowerHud();
            CreatePortalCels();
            CreatePurchaseCelebrationModal();
            AttachStudioV4BattleVisuals();
            ShowHome();
            CreateFirstPlayTutorial();
            CreateStudioIntro();
            CreateGuestAccess();
            InitializeNovvinAuth();

            if (EventSystem.current == null)
            {
                var input = new GameObject("Entrada táctil", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(transform, false);
            }
        }

        private void CreateStorePanel() => CreateLodgeMarket();

        private long OfflineGoldSinceLastSave()
        {
            if (_profile.lastLogoutUnixUtc <= 0) return 0L;
            return _economy.CalculateOfflineGold(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - _profile.lastLogoutUnixUtc);
        }

        private bool ClaimOffline()
        {
            if (_playing || _offlineClaimable <= 0) return false;
            _lastChestClaim = _offlineClaimable;
            _offlineClaimable = 0;
            _economy.AddPermanentGold(_lastChestClaim);
            SaveProfile();
            PlayCue(2);
            RefreshHud();
            return true;
        }

        private void BeginMatch() => StartDefense(DefenseMode.Campaign);

        private void StartDefense(DefenseMode mode, int stageNumber = 0)
        {
            if (_playing || _guestAccess.gameObject.activeSelf) return;
            FinishIntro();
            ShowHubPage(HubPage.Home);
            _hubNav.gameObject.SetActive(false);
            _home.gameObject.SetActive(false);
            _battle.gameObject.SetActive(true);
            _routeLevel = mode == DefenseMode.Campaign
                ? Mathf.Clamp(stageNumber == 0 ? _economy.currentChapter : stageNumber, 1, _economy.currentChapter)
                : 1;
            _battleLineup = mode == DefenseMode.Campaign && _routeLevel == 1
                ? new List<UnitCatalogEntry> { _catalog["capi_archer"] } : ActiveLineup();
            _grid.ConfigureSummons(_battleLineup.ConvertAll(unit => unit.unit_id), id => IsUnitAttacker(_catalog[id]));
            ConfigureMode(mode);
            _clearedWaves = 0;

            ClearBattleCues();
            ClearBattleVfx();
            ClearArcherArrows();
            _pendingSplitSpawns.Clear();
            _activeBoss = null;
            ResetPulse();
            _grid.ClearGrid();
            _economy.ResetMatchEconomy();
            if (IsWaveCardsMode)
                _economy.AddMana(10); // 40 starting mana for opening 4-card hand
            else if (mode is DefenseMode.Flood or DefenseMode.Towers or DefenseMode.Desert
                or DefenseMode.LocalCoop or DefenseMode.TimeTrial or DefenseMode.BossRush or DefenseMode.EclipseTower
                || (mode == DefenseMode.Campaign && TwoTowers))
                _economy.AddMana(15); // 45 starting mana for multi-lane/high-pressure openings (down from 100!)
            _trialKills = 0;
            _deployedFennec = false;
            _matchDefeated = 0;
            _lessonSummonCount = 0;
            ResetDefeatLights();
            _matchTimedOut = false;
            int masteryMana = MasteryStartingManaBonus();
            if (masteryMana > 0) _economy.AddMana(masteryMana);
            SetDailyChallengeRules();
            _earnedGold = 0;
            _earnedFragments.Clear();
            _wave.ResetCrystalLives(MasteryBonusCrystalLives());
            _wave.chapter = mode == DefenseMode.Campaign ? _routeLevel : 1;
            _matchClock = 0f;
            _openingUnit = null;
            _matchPaused = false;
            _bossDefeated = false;
            LastMatchWon = false;
            ClearSelection();
            _playing = true;
            ResetBattleSpeed();
            RecordTelemetryMatchStart();
            ResetRelicActiveSkill();
            ResetHeroSpecialsMatchState();
            InitializeMatchTerrainRunesAndHazards();
            if (mode == DefenseMode.Campaign)
                AnalyticsAndRetentionTracker.RecordStageOutcome(_profile, _routeLevel, startedOnly: true, won: false, abandoned: false);
            ResetCombatDepthMatchState();
            GiveFirstCampaignArcher(BeginBattleLesson()); // Zero auto-deployed units on any mode!
            var (music, ambience) = ActiveBiomeClimate() switch
            {
                DefenseMode.Desert when IsVolcanoBiomeActive => (MusicTrack.Basalt, AmbienceTrack.Caldera),
                DefenseMode.EclipseTower => (MusicTrack.Eclipse, AmbienceTrack.Astral),
                DefenseMode.Frost => (MusicTrack.Winter, AmbienceTrack.WinterWind),
                DefenseMode.Desert => (MusicTrack.Desert, AmbienceTrack.DesertWind),
                DefenseMode.Jungle => (MusicTrack.Jungle, AmbienceTrack.JungleNight),
                DefenseMode.Campaign => (MusicTrack.Battle, AmbienceTrack.ForestStream),
                DefenseMode.BossRush => (MusicTrack.Boss, AmbienceTrack.Marsh),
                _ => (MusicTrack.Battle, AmbienceTrack.Marsh)
            };
            _audioManager?.BeginBattle(music, ambience);
            _status.text = mode switch
            {
                DefenseMode.Horde => "Resiste las oleadas. Un jefe llega cada cinco.",
                DefenseMode.Towers => "Defiende ambas torres · Coloca tus primeros capis.",
                DefenseMode.LocalCoop => "J1 coloca capis · J2 da apoyo con el botón, R o A en el mando.",
                DefenseMode.TimeTrial => "Elimina a 16 invasores y protege el cristal hasta que acabe el tiempo.",
                DefenseMode.DailyChallenge => DailyChallengeRules[_dailyChallengeRule],
                DefenseMode.Campaign when TwoTowers => "Dos rutas · Protege las torres y administra tu maná.",
                DefenseMode.Flood => "Oleadas rápidas · Empiezas con 45 de maná.",
                DefenseMode.Jungle => "Selva · Coloca defensores en los tres carriles.",
                DefenseMode.Desert => "Cañón · Mantén las dos torres en pie.",
                DefenseMode.Frost => "Valle nevado · Las cartas cuestan 2 de maná extra.",
                DefenseMode.WaveCards => "Elige una carta abajo y toca una casilla, ¡o activa Comandante IA!",
                DefenseMode.LaneSiege => "Asedio Solar · Toca los orbes dorados para ganar maná y proteger las 3 barricadas.",
                DefenseMode.ArenaDuel => "Duelo local · Fusiona para debilitar a la IA o derrota a la reina.",
                DefenseMode.BossRush => "¡Asalto de 3 jefes! Interrumpe sus rugidos con el Pulso termal.",
                DefenseMode.EclipseTower => EclipseTowerMutatorLabel(_eclipseTowerCurrentFloor),
                _ => "Preparación · Invoca tus primeros capis antes de la oleada."
            };
            BeginWave(1, 4.2f);
            RefreshHud();
        }

        private void BeginWave(int wave, float delay)
        {
            _wave.currentWave = wave;
            _portalVortexUntil = _matchClock + 0.55f;
            if (IsBossRushMode) _bossDefeated = false;
            _plannedEnemies = _mode == DefenseMode.TimeTrial ? 7 + wave * 2 : IsBossRushMode
                ? 4 + wave * 2
                : _horde ? Mathf.Min(10 + (wave - 1) * 2, 46)
                : _mode == DefenseMode.Campaign && _routeLevel == 1 ? 4 + wave * 2
                : _mode == DefenseMode.Campaign && _routeLevel == 2 ? 6 + wave * 2
                : FirstTowerDefense ? 6 + wave + (FirstTowerFinale ? 3 : 0)
                : _mode == DefenseMode.Campaign && TwoTowers ? 7 + wave + JourneyRules.CampaignExtraEnemies(_routeLevel)
                : TwoTowers ? 8 + wave
                : IsWaveCardsMode ? 9 + wave * 2
                : _mode == DefenseMode.Campaign
                    ? 10 + (wave - 1) * 2 + JourneyRules.CampaignExtraEnemies(_routeLevel)
                    : 10 + (wave - 1) * 2;
            _remainingToSpawn = _plannedEnemies;
            _spawnDelay = delay;
            _audioManager?.SetWaveMusic(IsBossWave);
            if (IsBossWave)
            {
                _status.text = _mode == DefenseMode.Flood
                    ? "Guarda el Pulso termal para frenar al jefe."
                    : "Guarda el Pulso termal para interrumpir el rugido del jefe.";
                BattleCue(IsBossRushMode ? $"Jefe {wave} de {BossRushWaves}" : CampaignStageCatalog.BossDisplayName(ResolveBossArchetypeForMatch(), _routeLevel),
                    _mode == DefenseMode.Flood ? "Último enemigo de la oleada" : _mode == DefenseMode.Campaign
                        ? "Viene con escolta · Interrumpe su rugido" : "Prepárate para su rugido", null);
            }
            else if (wave > 1)
            {
                string threat = wave switch
                {
                    2 => "Las ranas cruzan el camino más rápido",
                    3 => "Llegan cangrejos con armadura y Esporas Divisibles",
                    4 => "Las polillas vuelan sobre trampas y resisten aturdimiento",
                    5 => "Los hondistas telegrafían ataques contra tus líderes",
                    7 => "Un guardián protector escuda a sus aliados",
                    _ => IsWaveCardsMode ? "Selecciona nuevas cartas o fusiona tus capis" : "Invoca y recoloca tus capis"
                };
                BattleCue($"Oleada {wave}", threat, null);
            }
            RefreshWaveThreatIntelUi();
        }

        private void Update()
        {
            if (_stage == null) return;
            FitSafeArea();
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
            if (_playing && !_matchPaused)
            {
                if (Input.GetKeyDown(KeyCode.Space)) TogglePulse();
                if (IsWaveCardsMode)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1)) SelectHandCard(0);
                    else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectHandCard(1);
                    else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectHandCard(2);
                    else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectHandCard(3);
                }
            }
            float now = Time.time;
            AnimatePresentation(Time.unscaledDeltaTime);
            AnimateBoutiqueAndCosmetics(Time.unscaledTime);
            AnimatePurchaseCelebration(Time.unscaledTime);
            TickJuncoJump(Time.unscaledDeltaTime);
            TickRiverCrossing(Time.unscaledDeltaTime);
            TickStealthManor(Time.unscaledDeltaTime);
            TickVikingRaid(Time.unscaledDeltaTime);
            SyncBattleTimeScale();
            if (_playing && !_matchPaused)
            {
                float pulse = 0.87f + 0.13f * Mathf.Sin(now * 3);
                if (_matchClock < _portalVortexUntil)
                {
                    float vortexT = 1f - (_portalVortexUntil - _matchClock) / 0.55f;
                    _portal.localScale = Vector3.one * (pulse + Mathf.Sin(vortexT * Mathf.PI) * 0.28f);
                    _portal.localRotation = Quaternion.Euler(0, 0, vortexT * 180f);
                }
                else
                {
                    _portal.localScale = Vector3.one * pulse;
                    _portal.localRotation = Quaternion.identity;
                }
                _crystal.localScale = Vector3.one * (0.94f + 0.07f * Mathf.Sin(now * 2));
                RefreshModes(pulse);
            }
            AnimateEffects(now);
            AnimateBattleVfx(now);
            AnimateBiomeWeather(now);
            TickStudioV4BattleVisuals(now, Time.unscaledTime);

            AdvanceMatch(Time.deltaTime);
            if (_playing && !_matchPaused)
                foreach (var slot in _units)
                    if (slot.Unit != null)
                    {
                        AnimateUnit(slot, now);
                        ApplyStudioV4UnitVisualState(slot, now);
                    }
            AnimateBattleCues();
            AnimatePortalCels();
            if (now >= _nextHudRefresh)
            {
                _nextHudRefresh = now + (_playing ? .1f : .5f);
                if (_playing) RefreshHud();
                else if (_pageStack.IsVisible(_home)) RefreshHomeBalance();
            }
        }

        internal bool CallNextWaveEarly()
        {
            if (!CanCallWaveEarly) return false;
            _spawnDelay = 0.05f;
            _economy.AddMana(5);
            RecordTelemetryManaGenerated(5);
            SpawnFloatingText(new Vector2(0, 120), "+5 Maná · ¡Oleada adelantada!", GoldStar, 32, 0.80f, 1.25f);
            _audioManager?.PlaySfx("sfx_card_select", 0.85f, 0.05f);
            _status.text = "¡Oleada convocada! +5 de maná táctico.";
            RefreshHud();
            return true;
        }

        private bool FirstTowerFinale => FirstTowerDefense && _wave.currentWave == WaveLimit;

        private float ComputeWaveDirectorSpawnDelay(int spawnedCount)
        {
            if (FirstTowerFinale)
                return spawnedCount % 3 == 0 ? 1.56f : .77f;
            if (FirstTowerDefense)
                return spawnedCount % 3 == 0 ? 2.10f : 1.15f;
            float waveT = Mathf.Clamp01((_wave.currentWave - 1) / (float)Mathf.Max(1, WavesPerMatch - 1));
            bool endOfSquad = spawnedCount > 0 && spawnedCount % 3 == 0;
            if (endOfSquad)
                return Mathf.Lerp(1.85f, 1.05f, waveT);
            return Mathf.Lerp(0.76f, 0.44f, waveT);
        }

        internal void AdvanceMatch(float delta)
        {
            if (!_playing || _matchPaused || _paused || BattleLessonHoldsWaves || delta <= 0f) return;
            _matchClock += delta;
            if (_matchClock >= MatchTimeLimit)
            {
                bool won = _mode == DefenseMode.TimeTrial && _trialKills >= TrialKillTarget;
                if (won)
                {
                    bool fullTrial = MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "time_trial", 2);
                    _earnedGold += fullTrial ? 120 : 30;
                }
                _matchTimedOut = true;
                EndMatch(won);
                return;
            }
            _pulseRemaining = Mathf.Max(0f, _pulseRemaining - delta);
            _aidTime = Mathf.Max(0f, _aidTime - delta);
            TickRelicActiveSkill(delta);
            TickTerrainAndHazards(delta);
            AddOverdriveCharge(delta * 2.0f);
            _spawnDelay -= delta;
            if (_remainingToSpawn > 0 && _spawnDelay <= 0f)
            {
                SpawnEnemy(BossEntersOnThisSpawn);
                _remainingToSpawn--;
                if (_battleLessonStep == LessonStep.Watch) SetBattleLessonStep(LessonStep.Pulse);
                int spawnedCount = _plannedEnemies - _remainingToSpawn;
                _spawnDelay += ComputeWaveDirectorSpawnDelay(spawnedCount);
            }
            for (int i = _enemies.Count - 1; i >= 0 && _playing; i--)
            {
                EnemyEntity enemy = _enemies[i].Enemy;
                enemy.IsProtectedByTether = false;
                if (enemy == _activeBoss && _bossTelegraphCountdown > 0 && enemy.stunTimer <= 0) continue;
                enemy.Advance(delta);
            }
            if (!_playing) return;
            AdvanceArcherArrows(delta);
            float streakSpd = TacticalMomentumSpeedBonus;
            foreach (var slot in _units)
                if (slot.Unit != null)
                {
                    slot.Combat.momentumSpeedBonus = streakSpd;
                    slot.Combat.TickCombat(delta, _targets, _economy.AddMana);
                }
            FlushPendingSplitterSpawns();
            TickWaveCardsAi(delta);
            TickCompetitiveMode(delta);
            if (_mode != DefenseMode.Flood) TickBossSpecialTelegraph(delta);

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                EnemyView view = _enemies[i];
                if (!view.Enemy.gameObject.activeSelf)
                {
                    RecycleAt(i);
                    continue;
                }
                AdvanceEnemyAction(view, delta);
                AdvanceMultiPhaseBoss(view, delta);
                TickEnemyCounterattack(view);
                if (view.Enemy.currentHp < view.LastHp - 0.1f)
                {
                    view.LastHp = view.Enemy.currentHp;
                    view.HitFlashUntil = _matchClock + 0.11f;
                }
                Vector2 next = (Vector2)view.Enemy.transform.localPosition * 100;
                float step = next.x - view.Art.rectTransform.anchoredPosition.x;
                if (Mathf.Abs(step) > .02f) view.Facing = step > 0 ? 1f : -1f;
                float hpRatio = Mathf.Clamp01(view.Enemy.currentHp / view.Enemy.maxHp);
                view.Health.localScale = new Vector3(hpRatio, 1, 1);
                if (view.HealthImage != null)
                    view.HealthImage.color = hpRatio > 0.55f ? Mint : hpRatio > 0.28f ? GoldStar : Clay;

                float hitSquash = Mathf.Clamp01((view.HitFlashUntil - _matchClock) / 0.11f);
                float emergeT = view.Enemy.IsTargetable ? 1f : Mathf.Clamp01(view.Enemy.SpawnAge / EnemyEntity.PortalGraceSeconds);
                float emergeScale = Mathf.Lerp(0.46f, 1f, emergeT);
                float sx = view.Facing * emergeScale * (1f + 0.12f * hitSquash);
                float sy = emergeScale * (1f - 0.11f * hitSquash);

                AdvanceEnemyPose(view, delta, i);
                view.Art.rectTransform.localScale = new Vector3(sx, sy, 1f);
                view.Art.rectTransform.localRotation = Quaternion.identity;

                // Clear portal-emerge, hit flash, slow frost, tether aura & stun feedback
                view.Art.color = !view.Enemy.IsTargetable
                    ? Color.Lerp(NovvinAqua, view.Tint, emergeT)
                    : _matchClock < view.HitFlashUntil
                        ? new Color(1f, 0.96f, 0.78f, 1f)
                        : view.Enemy.stunTimer > 0f
                            ? GoldStar
                            : view.Enemy.slowTimer > 0f
                                ? new Color32(142, 238, 255, 255)
                                : view.Enemy.IsProtectedByTether
                                    ? Color.Lerp(view.Tint, NovvinAqua, 0.35f)
                                    : view.Tint;
                Vector2 flyOffset = view.Enemy.isFlying
                    ? new Vector2(0f, 26f + Mathf.Sin(_matchClock * 6.5f + i) * 6f)
                    : Vector2.zero;
                PositionEnemyArt(view, next + flyOffset);
                if (view.Enemy.isBoss) UpdateStudioV4BossSpriteFx(view);
                if (view.Shadow != null)
                    view.Shadow.rectTransform.anchoredPosition = next + new Vector2(0, -view.Art.rectTransform.sizeDelta.y * (view.Enemy.isFlying ? 0.44f : 0.34f));
            }

            if (_remainingToSpawn == 0 && _enemies.Count == 0)
            {
                _clearedWaves = _wave.currentWave;
                _waveClearBounceUntil = _matchClock + 0.45f;
                _earnedGold += Mathf.FloorToInt(14f * Mathf.Pow(1.11f, Mathf.Min(_wave.currentWave - 1, 38)));
                _economy.AddMana(IsWaveCardsMode ? (6 + Mathf.Min(_wave.currentWave, 8)) : (8 + Mathf.Min(_wave.currentWave, 10)));
                if (_wave.currentWave % 3 == 0)
                {
                    var available = _catalogOrder.FindAll(IsUnitUnlocked);
                    if (available.Count > 0)
                        AddMatchFragments(available[UnityEngine.Random.Range(0, available.Count)].unit_id, 2);
                }
                if (!_horde && _mode != DefenseMode.TimeTrial && _wave.currentWave == WaveLimit) EndMatch(_bossDefeated);
                else BeginWave(_wave.currentWave + 1, 3.2f);
            }
        }

        private void SpawnEnemy(bool boss)
        {
            EnemyView view = _pool.Count > 0 ? _pool.Pop() : CreateEnemy();
            int threatWave = _wave.currentWave;
            if (_mode == DefenseMode.Campaign && _routeLevel > 1)
                threatWave += Mathf.Clamp(JourneyRules.LocalStage(_routeLevel) - 1, 0, 6);
            int beat = _plannedEnemies - _remainingToSpawn;
            EnemyKind kind = _mode == DefenseMode.Campaign
                ? SelectCampaignEnemy(_routeLevel, _wave.currentWave, threatWave, beat, boss)
                : SelectEnemy(threatWave, beat, boss);
            float speed = 1.52f * (1f + (_wave.currentWave - 1) * 0.015f);
            if (_mode == DefenseMode.Campaign && CampaignClimate == DefenseMode.Desert) speed *= 1.10f;
            float hp = _wave.ComputeEnemyHp(Mathf.Min(_wave.currentWave, 40), boss);
            (float toughness, float pace, float width) = EnemyStyle(kind);
            if (_mode == DefenseMode.Campaign && _routeLevel == 1 && _wave.currentWave <= 3) hp *= .80f;
            if (TwoTowers)
            {
                hp *= FirstTowerFinale ? .65f
                    : FirstTowerDefense ? (boss ? .36f : .42f)
                    : _mode == DefenseMode.Flood ? (boss ? .56f : .66f)
                    : (boss ? .60f : .66f);
                if (_mode == DefenseMode.Campaign) speed *= .88f;
            }
            if (_mode == DefenseMode.Campaign && _routeLevel > 2 && !FirstTowerDefense)
            {
                hp *= JourneyRules.CampaignWavePressure(_routeLevel, _wave.currentWave, boss);
                speed *= 1f + Mathf.Min(_routeLevel - 2, 24) * .005f;
            }
            if (_mode == DefenseMode.Campaign)
            {
                var stageSpec = CampaignStageCatalog.Get(_routeLevel);
                hp *= stageSpec.HpMult;
                speed *= stageSpec.SpeedMult;
            }
            hp *= toughness;
            speed *= pace;
            if (_mode == DefenseMode.Flood || (_mode == DefenseMode.DailyChallenge && _dailyChallengeRule == 1))
                speed *= 1.18f;
            if (_mode == DefenseMode.Jungle) speed *= 1.14f;
            if (_mode == DefenseMode.EclipseTower)
            {
                hp *= 1f + (_eclipseTowerCurrentFloor - 1) * 0.14f;
                int mut = (_eclipseTowerCurrentFloor - 1) % 5;
                if (mut == 1) speed *= 1.16f;
                if (!boss && mut == 3 && beat % 4 == 2) kind = beat % 8 == 2 ? EnemyKind.AshShaman : EnemyKind.VoidStalker;
            }
            int lane = SpawnLane(_wave.currentWave, _plannedEnemies - _remainingToSpawn);
            List<Vector3> route = RouteFor(lane);
            view.Enemy.Initialize(route, hp, speed, boss);
            view.Enemy.Lane = lane;
            view.Enemy.Element = AssignEnemyElement(kind);
            view.Enemy.manaReward = EnemyManaReward(kind);
            view.Enemy.isFlying = kind == EnemyKind.Flyer;
            view.Enemy.isSplitter = kind == EnemyKind.Splitter;
            view.Enemy.crystalDamage = boss ? 3 : kind == EnemyKind.Elite ? 2 : 1;
            view.Enemy.stunResistance = kind == EnemyKind.Flyer ? .63f : 0;
            // Specialized Enemy Behavior 3: Armored Tanks enter with a frontal Rock Shield from Stage 1-03+ / Wave 3+ (weak to Lightning/Stone!)
            if (!boss && kind == EnemyKind.Tank && ((_mode == DefenseMode.Campaign && _routeLevel >= 3) || _wave.currentWave >= 3 || _mode == DefenseMode.EclipseTower))
            {
                float shieldRatio = _mode == DefenseMode.EclipseTower && (_eclipseTowerCurrentFloor - 1) % 5 == 0 ? 0.34f : 0.22f;
                view.Enemy.SetShield(hp * shieldRatio);
                view.Enemy.damageReduction = 0.08f;
            }
            view.Kind = kind;
            view.NextCounterattack = _matchClock + 1.55f;
            view.ActionDelay = 3.2f;
            view.Raged = false;
            view.Animation = EnemyArt(kind);
            string regionArt = RegionalEnemyArt(kind);
            view.WalkStrip = regionArt == null ? null : _stripLib.Get($"enemy_{regionArt}_walk");
            view.WalkStrip ??= _stripLib.Get(boss ? "enemy_QueenStride_walk" : $"enemy_{EnemyArtName(kind)}_walk");
            view.WalkStrip ??= _stripLib.Get($"enemy_{EnemyArtName(kind)}_walk");
            view.RoarStrip = boss ? _stripLib.Get("enemy_QueenStride_roar") : null;
            view.WalkTime = 0;
            view.RoarRecoveryRemaining = 0;
            view.LastHp = hp;
            view.HitFlashUntil = -1f;
            view.Motion = StoryImage("Motion/Enemies/" + EnemyArtName(kind));
            if (boss)
            {
                _activeBoss = view.Enemy;
                _bossName.text = IsBossRushMode ? $"Reina del Fango · Fase {_wave.currentWave}" : "Reina del Fango";
                _bossSpecialTimer = 6.5f;
                string warning = _mode == DefenseMode.Flood ? "Se enfurece al perder la mitad de su vida" :
                    "Se enfurece al 50% · Interrumpe su rugido con el Pulso";
                BattleCue(_bossName.text, warning, view.Animation[0]);
                ConfigureSpawnedBossDepth(view);
                TriggerStudioV4BossHerald(_bossName.text, warning);
                TriggerScreenShake(0.18f, 8f);
                TriggerHaptic(2);
                _audioManager?.PlaySfx("sfx_boss_roar", 0.92f, 0.03f);
            }
            view.Tint = kind switch
            {
                EnemyKind.Elite => new Color32(233, 177, 252, 255),
                EnemyKind.Splitter => new Color32(158, 242, 186, 255),
                _ => Color.white
            };
            view.Art.color = view.Tint;
            view.Facing = 1;
            view.Art.rectTransform.localScale = Vector3.one;
            view.Art.texture = view.Animation[0];
            view.Art.uvRect = WholeImage;
            FrameStripLibrary.ApplyFrame(view.Art, view.WalkStrip, 0);
            if (view.Art.texture == null) view.Art.color = boss ? Copper : new Color32(204, 142, 113, 255);
            float artWidth = width * 1.06f;
            view.Art.rectTransform.sizeDelta = Vector2.one * artWidth;
            Vector2 startAt = (Vector2)route[0] * 100;
            ShowEnemyArt(view, startAt);
            if (view.Shadow != null)
            {
                view.Shadow.rectTransform.sizeDelta = new Vector2(artWidth * 0.68f, artWidth * 0.22f);
                view.Shadow.rectTransform.anchoredPosition = startAt + new Vector2(0, -artWidth * 0.34f);
                view.Shadow.gameObject.SetActive(true);
            }
            if (view.HealthImage != null) view.HealthImage.color = Mint;
            _enemies.Add(view);
            _targets.Add(view.Enemy);
        }

        private void ShowEnemyArt(EnemyView view, Vector2 position)
        {
            var layer = view.Enemy.isBoss ? _bossArtLayer : _enemyLayer;
            var sprite = view.Art.rectTransform;
            if (sprite.parent != layer) sprite.SetParent(layer, false);
            if (view.Enemy.isBoss) sprite.SetAsLastSibling();
            PositionEnemyArt(view, position);
            view.Health.localScale = Vector3.one;
            view.HealthBar.gameObject.SetActive(true);
            view.Art.gameObject.SetActive(true);
        }

        private static void PositionEnemyArt(EnemyView view, Vector2 position)
        {
            var sprite = view.Art.rectTransform;
            sprite.anchoredPosition = position;
            view.HealthBar.anchoredPosition = position + Vector2.down * (.45f * sprite.sizeDelta.y);
        }

        private EnemyView CreateEnemy()
        {
            var model = new GameObject("Mapache de las termas");
            model.transform.SetParent(transform, false);
            var enemy = model.AddComponent<EnemyEntity>();
            enemy.DrivenByMatch = true;
            enemy.OnDied += _wave.HandleEnemyKilled;
            enemy.OnReachedCrystal += EnemyReachedDefense;
            enemy.OnShieldBroken += HandleBossShieldBroken;
            var shadow = GroundShadow(_enemyShadowLayer, 108f);
            shadow.color = new Color(0.11f, 0.07f, 0.19f, 0.56f);
            shadow.gameObject.SetActive(false);
            var image = AddArt(Rect("Mapache", _enemyLayer, Vector2.zero, Vector2.one * 114), null, Cream);
            var hpBack = Rect("Marco salud", _enemyHealthLayer, Vector2.zero, new Vector2(68, 10));
            AddArt(hpBack, null, new Color32(22, 14, 34, 232));
            var health = Rect("Salud", hpBack, new Vector2(-31, 0), new Vector2(62, 6));
            health.pivot = new Vector2(0, 0.5f);
            var healthImg = AddArt(health, null, Mint);
            return new EnemyView { Enemy = enemy, Art = image, Shadow = shadow, HealthBar = hpBack, Health = health, HealthImage = healthImg };
        }

        private void RecycleAt(int index)
        {
            EnemyView view = _enemies[index];
            if (view.Enemy == _activeBoss) _activeBoss = null;
            view.Enemy.gameObject.SetActive(false);
            if (view.Art != null)
            {
                view.Art.material = null;
                view.Art.gameObject.SetActive(false);
            }
            if (view.Shadow != null) view.Shadow.gameObject.SetActive(false);
            view.HealthBar.gameObject.SetActive(false);
            _enemies.RemoveAt(index);
            _targets.RemoveAt(index);
            _pool.Push(view);
        }

        private void AwardMana(EnemyEntity enemy)
        {
            float stageManaMult = _mode == DefenseMode.Campaign ? CampaignStageCatalog.Get(_routeLevel).ManaKillMult
                : _mode == DefenseMode.EclipseTower && (_eclipseTowerCurrentFloor - 1) % 5 == 2 ? 0.85f : 1f;
            float modeManaMult = IsWaveCardsMode ? 0.62f : 1f;
            int manaGain = Mathf.Max(1, Mathf.RoundToInt(enemy.manaReward * _boardSynergyManaKillMult * _boardClassManaMult * RelicManaKillMultiplier() * stageManaMult * modeManaMult));
            _economy.AddMana(manaGain);
            RecordTelemetryManaGenerated(manaGain);
            AddOverdriveCharge(enemy.isBoss ? 18f : 3.5f);
            if (enemy.isSplitter && !enemy.isMiniSplit) EnqueueSplitterChildren(enemy);
            _matchDefeated++;
            RecordMissionKill(enemy.isBoss);
            if (enemy.isBoss && _activeSynergySummary.Contains("Armonía"))
            {
                _profile.commercial ??= new CommercialProgress();
                _profile.commercial.tacticalSynergyBossKills++;
            }
            Vector2 pos = (Vector2)enemy.transform.position * 100;
            RegisterStudioV4TacticalKill(pos, enemy.isBoss);
            FlashDefeatLight(pos, enemy.isBoss);
            StageBurst(pos, enemy.isBoss ? Saffron : NovvinAqua, enemy.isBoss ? 18 : 6);
            SpawnFloatingText(pos + Vector2.up * 26, $"+{manaGain} Maná", NovvinAqua, 25, 0.52f, 1.1f);
            _audioManager?.PlaySfx(enemy.isBoss ? "sfx_chest_open" : "sfx_enemy_die", enemy.isBoss ? 0.95f : 0.45f);
            if (_mode == DefenseMode.TimeTrial) _trialKills++;
            if (!enemy.isBoss) return;
            _bossDefeated = true;
            AddMatchFragments("capi_seismic_golem", 3);
        }

        private void LoseMatch() => EndMatch(false);

        private void EndMatch(bool won, bool abandoned = false)
        {
            if (!_playing) return;
            _playing = false;
            _guidedDrag?.CancelDrag();
            _matchPaused = false;
            _audioManager?.EndBattle();
            ResetBattleSpeed();
            ClearTerrainHazardsState();
            _pendingSplitSpawns.Clear();
            LastMatchWon = won;
            SetBattleLessonStep(LessonStep.Off);
            _pausePanel.gameObject.SetActive(false);
            ClearSelection();
            if (_status != null) _status.canvasRenderer.SetAlpha(1f);
            for (int i = _enemies.Count - 1; i >= 0; i--)
                RecycleAt(i);
            AwardFlood(won);

            int fragments = 0;
            foreach (var pair in _earnedFragments)
            {
                PlayerProgression.AddFragments(_profile, pair.Key, pair.Value);
                fragments += pair.Value;
            }
            bool record = (_horde && _clearedWaves > _profile.hordeRecord) ||
                          (_mode == DefenseMode.WaveCards && _clearedWaves > _profile.waveCardsRecord);
            if (_horde && _clearedWaves > _profile.hordeRecord) _profile.hordeRecord = _clearedWaves;
            if (_mode == DefenseMode.WaveCards && _clearedWaves > _profile.waveCardsRecord) _profile.waveCardsRecord = _clearedWaves;
            if (won && _mode == DefenseMode.Frost && _profile.frostEventDay < UtcDay())
            {
                _profile.frostEventDay = UtcDay();
                _earnedGold += FrostEventGold;
            }
            if (won && _mode == DefenseMode.Jungle && (_profile.commercial?.dailyJungleEventDay ?? 0) < UtcDay())
            {
                _profile.commercial ??= new CommercialProgress();
                _profile.commercial.dailyJungleEventDay = UtcDay();
                _earnedGold += 150;
                _profile.journey.food += 6;
                RecordTelemetryFruitsEarned(6);
            }
            if (won && _mode == DefenseMode.Desert && (_profile.commercial?.dailyDesertEventDay ?? 0) < UtcDay())
            {
                _profile.commercial ??= new CommercialProgress();
                _profile.commercial.dailyDesertEventDay = UtcDay();
                _earnedGold += 180;
                _profile.journey.food += 4;
                RecordTelemetryFruitsEarned(4);
            }
            RecordJourneyBattle(won, abandoned);
            AwardDailyChallenge(won);
            AwardEclipseTowerRewards(won);
            if (won && IsBossRushMode)
            {
                _profile.bossRushClears++;
                bool fullBossRush = MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "boss_rush", 2);
                _earnedGold += fullBossRush ? BossRushGold : Mathf.Max(40, BossRushGold / 4);
                if (fullBossRush && Mathf.Abs(JourneyRules.Week(UtcDay())) % 5 == 4)
                {
                    _profile.commercial ??= new CommercialProgress();
                    _profile.commercial.ascensionNectar++;
                }
            }
            if (!abandoned) AwardCompetitiveRewards(won);
            if (!abandoned) RecordMissionBattleFinished(won);
            if (_mode == DefenseMode.Campaign)
                AnalyticsAndRetentionTracker.RecordStageOutcome(_profile, _routeLevel, startedOnly: false, won: won, abandoned: abandoned);
            if (!abandoned)
                AnalyticsAndRetentionTracker.RecordMatchCompleted(_profile, ModeName, _matchClock, won);
            if (won && _earnedGold > 0 && Mathf.Abs(JourneyRules.Week(UtcDay())) % 5 == 0)
                _earnedGold = (long)Math.Ceiling(_earnedGold * 1.20);
            if (won && _earnedGold > 0 && MasteryLevel(3) > 0)
                _earnedGold = (long)Math.Ceiling(_earnedGold * MasteryGoldMultiplier());
            ClearBattleVfx();
            ClearArcherArrows();
            _economy.AddPermanentGold(_earnedGold);
            if (!abandoned)
                RecordTelemetryMatchEnd(won, _matchClock, _earnedGold, fragments, !won && _mode == DefenseMode.Campaign ? _routeLevel : 0);
            SaveProfile();
            ShowHome();
            ShowResults(won, abandoned, fragments, record);
            RefreshHud();
        }

        private void Summon()
        {
            if (!_playing || _matchPaused || IsWaveCardsMode || _grid.FindFirstEmptySlot() < 0) return;
            if (_economy.currentMana < _economy.GetNextSummonManaCost()) return;
            int summons = _economy.summonsInMatch;
            string preferred = summons == 0 && _wave.chapter == 1 ? "capi_archer" : summons == 1 ? _openingUnit : null;
            int rank = _battleLessonStep == LessonStep.Summon ? 1 : _economy.RollSummonRank();
            if (_grid.TrySpawnUnit(rank, out GridUnitInstance unit,
                    requireAttacker: summons == 0, preferredId: preferred))
            {
                int manaCost = Mathf.RoundToInt(_economy.GetNextSummonManaCost());
                _economy.TrySpendManaForSummon();
                RecordTelemetrySummon(manaCost);
                AnalyticsAndRetentionTracker.RecordHeroDeployed(_profile, unit.unitId);
                ApplyTerrainRuneModifiersToBoard();
                StageBurst(SlotCenter(unit.slotIndex), Mint, 6);
                TriggerHaptic(0);
                _audioManager?.PlaySfx("sfx_summon", 0.78f, 0.06f);
                if (summons == 0)
                {
                    _openingUnit = unit.unitId;
                    if (_wave.currentWave == 1 && _remainingToSpawn == _plannedEnemies && _spawnDelay > 1.8f)
                        _spawnDelay = 1.8f;
                }
                if (_battleLessonStep == LessonStep.Summon)
                {
                    _lessonSummonCount++;
                    if (_lessonSummonCount >= 2 || _grid.OccupiedCount >= 2)
                        SetBattleLessonStep(LessonStep.Merge);
                    else
                        _battleLessonMessage.text = "¡Bien! Toca Invocar una vez más para tener dos Arqueros.";
                }
                if (summons == 1) _status.text = "Fusiona el par para subir de rango o cubre dos caminos.";
                RefreshHud();
            }
        }

        private void Upgrade()
        {
            if (_playing && !_matchPaused && !IsWaveCardsMode && _economy.TryUpgradeSummonLevel())
            {
                _status.text = $"Escuadrón Nv. {_economy.matchSummonLevel} · Más vida y mejores invocaciones";
                StageBurst(new Vector2(8, -762), Saffron, 10);
                foreach (var defender in _units)
                {
                    if (defender.Unit == null) continue;
                    int oldAttack = Mathf.RoundToInt(defender.Combat.AttackPower);
                    ApplySquadStats(defender, grantAdditionalHealth: true);
                    int increased = Mathf.RoundToInt(defender.Combat.AttackPower) - oldAttack;
                    Vector2 point = SlotCenter(defender.Unit.slotIndex);
                    string text = increased > 0 ? $"+{increased} ataque · +8 vida" : "+8 vida";
                    SpawnFloatingText(point + Vector2.up * 48, text, Saffron, 22, .74f, 1.08f);
                    StageBurst(point, Saffron, 4);
                }
                RefreshBattleReadout(force: true);
                PlayCue(2);
                RefreshHud();
            }
        }

        private void SetUnit(int index, GridUnitInstance unit)
        {
            UnitView slot = _units[index];
            if (_guidedDrag != null && _guidedDrag.slotIndex == index && slot.Unit != unit)
                _guidedDrag.CancelDrag();
            slot.Unit = unit;
            if (unit == null)
            {
                slot.Art.color = Color.clear;
                if (slot.Shadow != null) slot.Shadow.gameObject.SetActive(false);
                slot.Rank.text = "";
                slot.AttackStrip = null;
                slot.IdleStrip = null;
                UpdateUnitRankVisual(slot, null, null);
                RefreshDefenderHealth(slot);
                return;
            }
            if (slot.Shadow != null) slot.Shadow.gameObject.SetActive(true);
            _catalog.TryGetValue(unit.unitId, out UnitCatalogEntry stats);
            if (_playing && unit.unitId == "fenec") _deployedFennec = true;
            int unitLv = PlayerProgression.Level(_profile, unit.unitId);
            int evoStage = PlayerProgression.EvolutionStage(_profile, unit.unitId);
            UnitProgress trained = PlayerProgression.Find(_profile, unit.unitId);
            if (unit.StaggerProtection < 0) unit.StaggerProtection = trained?.heartTraining ?? 0;
            float mergeMastery = unit.rank >= 2 ? 1f + MasteryMergeDamageBonus() : 1f;
            float totalDamageMult = PlayerProgression.TotalPowerMultiplier(unitLv, evoStage) * MasteryGlobalDamageMultiplier() * mergeMastery;
            slot.Combat.Configure(unit, stats, totalDamageMult, evoStage, 1f + .05f * (trained?.attackTraining ?? 0), unitLv);
            ApplySquadStats(slot, grantAdditionalHealth: false);
            if (stats != null && (IsUnitAttacker(stats) || stats.base_damage > 0f))
                slot.Combat.attackRange = Mathf.Max(slot.Combat.attackRange, LaneReach(slot.Combat.transform.localPosition));
            slot.AttackStrip = _stripLib.Get(unit.unitId + "_attack");
            slot.IdleStrip = _stripLib.Get(unit.unitId + "_idle");
            if (slot.IdleStrip != null)
                FrameStripLibrary.ApplyFrame(slot.Art, slot.IdleStrip, 0);
            else if (slot.AttackStrip != null)
                FrameStripLibrary.ApplyFrame(slot.Art, slot.AttackStrip, 0);
            else
            {
                slot.Art.texture = HeroPortrait(unit.unitId) ?? ArtFor(unit.unitId).Idle[0];
                slot.Art.uvRect = WholeImage;
            }
            slot.Motion = StoryImage("Motion/Heroes/" + unit.unitId);
            slot.Art.color = slot.Art.texture != null ? Color.white : Copper;
            slot.Rank.text = "R" + unit.rank;
            UpdateUnitRankVisual(slot, unit, stats);
            ApplyBattleUnitEvolutionVisual(slot, unit.unitId);
            ApplyOwnedCombatSkin(slot);
            slot.Joined = Time.time;
        }

        private void RecalculateSupport()
        {
            for (int i = 0; i < _units.Length; i++)
            {
                float bonus = 0f;
                foreach (int neighbor in _grid.GetOrthogonalNeighbors(i))
                {
                    GridUnitInstance adjacent = _units[neighbor].Unit;
                    if (adjacent != null && _catalog.TryGetValue(adjacent.unitId, out var stats))
                    {
                        var adjProg = PlayerProgression.Find(_profile, adjacent.unitId);
                        float auraMult = PlayerProgression.SupportAuraMultiplier(adjProg?.level ?? 1, adjProg?.evolutionStage ?? 0);
                        bonus += stats.adjacent_attack_speed_bonus * auraMult * (1f + .05f * (adjProg?.attackTraining ?? 0));
                    }
                }
                float newSpeed = bonus + MasteryGlobalSpeedBonus() + ActiveRelicSpeedSurgeBonus;
                float gainedSpeed = newSpeed - _units[i].Combat.attackSpeedBonusFromSynergy;
                _units[i].Combat.attackSpeedBonusFromSynergy = newSpeed;
                if (_playing && _units[i].Unit != null && gainedSpeed > .01f && bonus > .01f)
                {
                    Vector2 at = SlotCenter(i);
                    StageBurst(at, NovvinAqua, 5);
                    SpawnFloatingText(at + Vector2.up * 51, $"+{Mathf.RoundToInt(gainedSpeed * 100)}% ritmo", NovvinAqua, 23, .70f, 1.05f);
                }
                if (_units[i].SynergyBadge == null && _units[i].Art != null)
                {
                    _units[i].SynergyBadge = AddArt(Rect("AuraViento", _units[i].Art.transform.parent, new Vector2(-56, 48), new Vector2(34, 34)),
                        V2Tex("UI/IconMana"), NovvinAqua);
                    _units[i].SynergyBadge.gameObject.SetActive(false);
                }
                if (_units[i].SynergyBadge != null)
                    _units[i].SynergyBadge.gameObject.SetActive(_units[i].Unit != null && bonus > 0.01f);
            }
            ApplyTerrainRuneModifiersToBoard();
            RecalculateBoardSynergies();
        }

        private void AnimateUnit(UnitView view, float now)
        {
            // TRUE FRAME-BY-FRAME HERO ANIMATION (zero artificial pixel warping!)
            float age = now - view.Joined;
            float pop = age < 0.36f ? Mathf.Sin(age / 0.36f * Mathf.PI) * 0.20f : 0f;
            view.Art.rectTransform.localScale = view.Unit.unitId == "capi_archer" ? Vector3.one : Vector3.one * (1f + pop);
            view.Art.rectTransform.localRotation = Quaternion.identity;

            if (view.AttackStrip != null)
            {
                string uid = view.Unit.unitId;
                if (uid == "capi_archer")
                {
                    AnimateArcher(view);
                    return;
                }

                if (_catalog.TryGetValue(uid, out UnitCatalogEntry entry) && entry.adjacent_attack_speed_bonus > 0)
                {
                    // Wind Totem Bard continuously strums its leaf lute with swirling wind notes!
                    FrameStripLibrary.ApplyLoop(view.Art, view.AttackStrip, now + view.Unit.slotIndex * 0.25f, 4.6f);
                    return;
                }

                float attackElapsed = now - view.Combat.LastAttackTime;
                const float actionDuration = 0.52f;
                float cheer = _matchClock < _waveClearBounceUntil
                    ? Mathf.Sin((_waveClearBounceUntil - _matchClock) / 0.45f * Mathf.PI) * 0.08f
                    : 0f;
                if (attackElapsed >= 0f && attackElapsed < actionDuration)
                {
                    FrameStripLibrary.ApplyNormalized(view.Art, view.AttackStrip, attackElapsed / actionDuration);
                    if (attackElapsed < 0.18f)
                    {
                        float punch = Mathf.Sin(attackElapsed / 0.18f * Mathf.PI);
                        view.Art.rectTransform.localScale = new Vector3(1f + pop + punch * 0.07f, 1f + pop - punch * 0.05f + cheer, 1f);
                    }
                }
                else
                {
                    // Calm ready pose with very subtle breathing scale + wave-clear cheer
                    FrameStripLibrary.ApplyFrame(view.Art, view.AttackStrip, 0);
                    float breath = Mathf.Sin(now * 2.8f + view.Unit.slotIndex * 0.7f) * 0.018f;
                    view.Art.rectTransform.localScale = new Vector3(1f + pop - breath * 0.4f, 1f + pop + breath + cheer, 1f);
                }
                return;
            }

            Texture2D portrait = HeroPortrait(view.Unit.unitId);
            if (portrait != null)
            {
                view.Art.texture = portrait;
                view.Art.uvRect = WholeImage;
                return;
            }
            Frames art = ArtFor(view.Unit.unitId);
            if (art.Idle[0] == null) return;
            float atkEl = now - view.Combat.LastAttackTime;
            float hitEl = now - view.Joined;
            int idleFrame = (int)(now * 6 + view.Unit.slotIndex) % art.Idle.Length;
            Texture2D next = art.Idle[idleFrame] ?? art.Idle[0];
            if (hitEl < 0.25f) next = art.Hit[Mathf.Min((int)(hitEl * 8), art.Hit.Length - 1)] ?? next;
            else if (view.Unit.unitId == "capi_alchemist" && atkEl < 0.4f)
                next = art.Special[Mathf.Min((int)(atkEl * 10), art.Special.Length - 1)] ?? next;
            else if (atkEl < 0.50f) next = art.Attack[Mathf.Min((int)(atkEl * 12), art.Attack.Length - 1)] ?? next;
            if (view.Art.texture != next) view.Art.texture = next;
        }

        private Frames ArtFor(string id)
        {
            if (!_frames.TryGetValue(id, out Frames frames))
            {
                frames = new Frames { Idle = LoadFrames(id, "idle", 4), Attack = LoadFrames(id, "attack", 6),
                    Hit = LoadFrames(id, "hit", 2), Special = LoadFrames(id, "special", 4) };
                _frames.Add(id, frames);
            }
            return frames;
        }

        private static Texture2D[] LoadFrames(string id, string mode, int count)
        {
            var textures = new Texture2D[count];
            for (int i = 0; i < count; i++)
                textures[i] = Resources.Load<Texture2D>($"{Art}Units/{id}/{mode}_{i + 1:00}");
            return textures;
        }

        private void RefreshHud()
        {
            _lifeLabel.text = $"Cristal  {_wave.crystalLives}/{_wave.CrystalCapacity}";
            _waveLabel.text = _mode == DefenseMode.Campaign ? $"NIVEL {JourneyRules.StageName(_routeLevel)}  ·  OLEADA {_wave.currentWave} / {WaveLimit}" :
                $"{ModeName}  ·  OLEADA {_wave.currentWave}" + (ShowsWaveLimit ? $" / {WaveLimit}" : "");
            if (IsBossWave) _waveLabel.text += "  ·  JEFE";
            int currentMana = Mathf.FloorToInt(_economy.currentMana);
            int maxMana = Mathf.RoundToInt(EconomyAndOfflineManager.MaxMatchMana);
            _manaLabel.text = $"Maná  {currentMana}/{maxMana}";
            int cost = Mathf.RoundToInt(_economy.GetNextSummonManaCost());
            if (_manaBarFill != null)
            {
                float manaRatio = Mathf.Clamp01(_economy.currentMana / EconomyAndOfflineManager.MaxMatchMana);
                _manaBarFill.localScale = new Vector3(manaRatio, 1f, 1f);
                if (_manaBarImage != null)
                    _manaBarImage.color = manaRatio >= 0.90f ? GoldStar : currentMana < cost ? Peach : NovvinAqua;
            }
            if (_earlyWaveBtn != null)
            {
                bool blockedByLesson = (_lesson != null && _lesson.gameObject.activeSelf) || (_battleLesson != null && _battleLesson.gameObject.activeSelf);
                bool canCall = CanCallWaveEarly && !blockedByLesson;
                _earlyWaveBtn.gameObject.SetActive(canCall);
                if (canCall)
                {
                    var rt = _earlyWaveBtn.GetComponent<RectTransform>();
                    rt.anchoredPosition = IsWaveCardsMode ? new Vector2(-236, 602) : new Vector2(-236, -882);
                    rt.sizeDelta = IsWaveCardsMode ? new Vector2(420, 54) : new Vector2(420, 68);
                    _earlyWaveLabel.text = $"¡Oleada ya! (+5) · {Mathf.CeilToInt(_spawnDelay)} s";
                }
            }
            _goldLabel.text = $"Oro  {_economy.permanentGold}";
            RefreshClassicSummonButton(cost);
            int upgrade = _economy.NextUpgradeCost;
            _upgradeLabel.text = upgrade > 0 ? $"Escuadrón\nNv. {_economy.matchSummonLevel} · {upgrade}" : "Escuadrón\nNv. 4 · Máximo";
            RefreshBattleReadout();
            _upgrade.interactable = _playing && !_matchPaused && upgrade > 0 && _economy.currentMana >= upgrade;
            _offlineAmount.text = _offlineClaimable > 0 ? $"+{_offlineClaimable:N0} oro" : "Ver estado";
            _pauseButton.gameObject.SetActive(_playing);
            RefreshSpeedToggleUi();
            float progress = _plannedEnemies > 0 ? (_plannedEnemies - _remainingToSpawn - _enemies.Count) / (float)_plannedEnemies : 0;
            _progress.sizeDelta = new Vector2(886 * Mathf.Clamp01(progress), 0);
            _bossMeter.gameObject.SetActive(_activeBoss != null);
            if (_activeBoss != null) _bossFill.sizeDelta = new Vector2(440 * (_activeBoss.currentHp / _activeBoss.maxHp), 8);
            RefreshBossShieldHud();
            RefreshSynergyBannerVisibility();
            RefreshHomeAndPulse();
            RefreshHeroOverdriveUi();
            RefreshRelicActiveSkillUi();
            RefreshBiomeInteractiveNodeUi();
            RefreshWaveThreatIntelUi();
            RefreshModeHud();
            RefreshWaveCardsUi();
        }

        private RectTransform Ring(string name, Vector2 center, Color color)
        {
            var ring = Rect(name, _battleWorld, center, Vector2.one * 146);
            color.a = 0.65f;
            for (int i = 0; i < 12; i++)
            {
                float angle = (i - 0.4f) * Mathf.PI / 6;
                var tile = Rect("Destello", ring, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 66, new Vector2(16, 5));
                tile.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg + 90);
                AddArt(tile, null, color);
            }
            return ring;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 center, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = center;
            return rect;
        }

        private static PortraitArtwork AddArt(RectTransform target, Texture texture, Color color)
        {
            var image = target.gameObject.AddComponent<PortraitArtwork>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(string name, Transform parent, string value, Vector2 center, Vector2 size, int fontSize,
            Color color, bool bold = false)
        {
            var label = Rect(name, parent, center, size).gameObject.AddComponent<Text>();
            label.text = value;
            bool journal = UsesHubTheme(parent);
            label.font = bold ? (journal ? _hubHeadingFont : _displayFont) ?? _font : _font;
            label.fontSize = fontSize;
            label.fontStyle = bold && label.font == _font ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 17;
            label.resizeTextMaxSize = fontSize;
            label.raycastTarget = false;
            if (bold) label.lineSpacing = 0.91f;
            return label;
        }

        private Button MakeButton(string name, Transform parent, Vector2 center, Vector2 size, Color color,
            UnityEngine.Events.UnityAction click, out Text label)
        {
            RectTransform frame = Rect(name, parent, center, size);
            var rim = StyleButton(frame, color);
            rim.raycastTarget = true;
            Button button = frame.gameObject.AddComponent<Button>();
            frame.gameObject.AddComponent<EnhancedButtonMotion>().Initialize(button);
            button.targetGraphic = rim;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 1f, 0.94f);
            colors.pressedColor = new Color(0.84f, 0.86f, 0.92f);
            colors.disabledColor = new Color(0.54f, 0.52f, 0.64f, 0.78f);
            button.colors = colors;
            button.onClick.AddListener(() => { PlayCue(0); click(); });
            Color labelColor = color == Saffron ? PlumInk : Cream;
            label = Label("Texto", frame, "", new Vector2(0, 3), size - new Vector2(28, 12), 40, labelColor, true);
            if (labelColor == Cream) AddLabelOutline(label, PlumInk, 2);
            return button;
        }
    }
}
