using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        internal enum DefenseMode { Campaign, Horde, Towers, LocalCoop, Flood, WaveCards, BossRush, Frost, Jungle, Desert, TimeTrial, ArenaDuel, LaneSiege, DailyChallenge, EclipseTower }
        private const int TowerWaves = 6;
        private const int TowerHealth = 5;
        private const float AidInterval = 19f;
        private static readonly List<Vector3>[] TowerTrails =
        {
            new List<Vector3> { new Vector3(-3.76f, 5.3f), new Vector3(-3.76f, -3.48f) },
            new List<Vector3> { new Vector3(3.76f, 5.3f), new Vector3(3.76f, -3.48f) }
        };
        private DefenseMode _mode;
        private bool TwoTowers => _mode is DefenseMode.Towers or DefenseMode.LocalCoop or DefenseMode.Flood or DefenseMode.Desert ||
            (_mode == DefenseMode.Campaign && Data.JourneyRules.UsesTwoTowers(_routeLevel));
        private int WaveLimit => _mode switch
        {
            DefenseMode.Campaign => Data.JourneyRules.StageWaves(_routeLevel),
            DefenseMode.EclipseTower => EclipseTowerWavesForFloor(_eclipseTowerCurrentFloor),
            DefenseMode.Flood or DefenseMode.DailyChallenge => 4,
            DefenseMode.Frost or DefenseMode.Jungle or DefenseMode.Desert => 5,
            DefenseMode.ArenaDuel => ArenaDuelWaves,
            DefenseMode.LaneSiege => LaneSiegeWaves,
            DefenseMode.BossRush => BossRushWaves,
            DefenseMode.WaveCards => WaveCardsLimit,
            _ when TwoTowers => TowerWaves,
            _ => WavesPerMatch
        };
        private bool ShowsWaveLimit => _mode is not (DefenseMode.Horde or DefenseMode.TimeTrial);
        private const int FloodGold = 220;
        private int _floodDay;
        private int _floodReward;
        private string ModeName => _mode switch
        {
            DefenseMode.Horde => "HORDA",
            DefenseMode.Towers => "DOS TORRES",
            DefenseMode.LocalCoop => "COOP. LOCAL",
            DefenseMode.Flood => "CRECIDA",
            DefenseMode.DailyChallenge => "DESAFÍO DIARIO",
            DefenseMode.Frost => "VALLE NEVADO",
            DefenseMode.Jungle => "SELVA",
            DefenseMode.Desert => "CAÑÓN",
            DefenseMode.WaveCards => "OLEADA · CARTAS",
            DefenseMode.BossRush => "ASALTO DE JEFES",
            DefenseMode.TimeTrial => "CONTRARRELOJ",
            DefenseMode.ArenaDuel => "DUELO VS. IA",
            DefenseMode.LaneSiege => "ASEDIO SOLAR",
            DefenseMode.EclipseTower => $"TORRE ECLIPSE · P{_eclipseTowerCurrentFloor}",
            _ => "CAMPAÑA"
        };
        private readonly int[] _towerHealth = new int[2];
        private readonly RectTransform[] _gatePortals = new RectTransform[2];
        private readonly RectTransform[] _gateShrines = new RectTransform[2];
        private readonly RectTransform[] _frontlinePortals = new RectTransform[3];
        private RawImage _battleBackdrop;
        private ArenaTerrainFill _arenaTerrainFill;
        private PortraitArtwork _arenaCrystalArt;
        private Texture2D _campaignBackground;
        private Text _battleTitle, _leftTower, _rightTower, _aidLabel;
        private Button _aidButton;
        private RectTransform _towerHud;
        private float _aidTime;

        private void CreateTowerHud()
        {
            for (int lane = 0; lane < 2; lane++)
            {
                _gatePortals[lane] = Ring("Portal de torre", TowerTrails[lane][0] * 100, NovvinAqua);
                _gateShrines[lane] = Ring("Torre", TowerTrails[lane][1] * 100, Saffron);
            }
            for (int lane = 0; lane < 3; lane++)
            {
                _frontlinePortals[lane] = Ring("Portal frontal " + lane, FrontlineTrails[lane][0] * 100,
                    lane == 1 ? NovvinViolet : NovvinAqua);
                _frontlinePortals[lane].gameObject.SetActive(false);
            }
            _matchTimerLabel = Label("Tiempo restante", _battle, "", new Vector2(0, 730), new Vector2(950, 36), 30, Cream, true);
            AddLabelOutline(_matchTimerLabel, Ink, 3);
            _towerHud = Rect("Estado de las torres", _battle, Vector2.zero, Vector2.zero);
            _leftTower = ResourceChip("Torre izquierda", _towerHud, new Vector2(-254, 671), 433, Sigil.Shield, Peach);
            _rightTower = ResourceChip("Torre derecha", _towerHud, new Vector2(254, 671), 433, Sigil.Shield, Mint);
            _aidButton = MakeButton("Apoyo aliado", _battle, new Vector2(259, -643), new Vector2(434, 78), Moss,
                () => RequestCoopAid(), out _aidLabel);
            _aidLabel.resizeTextMaxSize = 32;
            ConfigureMode(DefenseMode.Campaign);
        }

        private void ApplyArenaRouteEnding()
        {
            var arena = _battleBackdrop.texture;
            (Rect removal, float terrainX) = arena?.name switch
            {
                "Arena" => (UnityEngine.Rect.MinMaxRect(.087f, .252f, .169f, .347f), .238f),
                "ArenaFrost" => (UnityEngine.Rect.MinMaxRect(.095f, .257f, .174f, .355f), .238f),
                "ArenaJungle" => (UnityEngine.Rect.MinMaxRect(.091f, .257f, .187f, .371f), .238f),
                "ArenaDesert" => (UnityEngine.Rect.MinMaxRect(.085f, .251f, .195f, .363f), .238f),
                "ArenaVolcano" => (UnityEngine.Rect.MinMaxRect(.030f, .255f, .224f, .407f), .260f),
                "ArenaRuinsV4" => (UnityEngine.Rect.MinMaxRect(.079f, .248f, .257f, .401f), .263f),
                "ArenaAstralV4" => (UnityEngine.Rect.MinMaxRect(.050f, .251f, .243f, .402f), .231f),
                _ => default
            };
            if (removal.width == 0f)
            {
                if (_arenaTerrainFill != null) _arenaTerrainFill.gameObject.SetActive(false);
                return;
            }
            if (_arenaTerrainFill == null)
            {
                var layer = Rect("Terreno entre el portal y el cristal", _battle, Vector2.zero, Vector2.zero);
                layer.SetAsFirstSibling();
                _arenaTerrainFill = layer.gameObject.AddComponent<ArenaTerrainFill>();
                _arenaTerrainFill.raycastTarget = false;
            }

            Vector2 size = _battle.sizeDelta;
            _arenaTerrainFill.texture = arena;
            _arenaTerrainFill.color = _battleBackdrop.color;
            _arenaTerrainFill.rectTransform.sizeDelta = Vector2.Scale(removal.size, size);
            _arenaTerrainFill.rectTransform.anchoredPosition = Vector2.Scale(
                new Vector2(removal.center.x - .5f, .5f - removal.center.y), size);
            Rect backdrop = _battleBackdrop.uvRect;
            _arenaTerrainFill.uvRect = new Rect(backdrop.x + terrainX * backdrop.width,
                backdrop.y + (1f - removal.yMax) * backdrop.height, removal.width * backdrop.width, removal.height * backdrop.height);
            _arenaTerrainFill.gameObject.SetActive(true);
        }

        private void ApplyArenaCrystalArtwork()
        {
            bool showCrystal = _crystal.gameObject.activeSelf &&
                (_battleBackdrop.texture?.name is "ArenaRuinsV4" or "ArenaAstralV4" or "ArenaVolcano");
            if (showCrystal && _arenaCrystalArt == null)
            {
                Texture2D crystal = V2Tex("Props/PropNovvinCrystal");
                if (crystal != null)
                {
                    var art = Rect("Cristal de defensa", _battleWorld,
                        _crystal.anchoredPosition + Vector2.up * 46f, new Vector2(108f, 138f));
                    art.SetSiblingIndex(_crystal.GetSiblingIndex() + 1);
                    _arenaCrystalArt = AddArt(art, crystal, Color.white);
                    _arenaCrystalArt.preserveAspect = true;
                    _arenaCrystalArt.raycastTarget = false;
                }
            }
            if (_arenaCrystalArt != null) _arenaCrystalArt.gameObject.SetActive(showCrystal);
        }

        private void ConfigureMode(DefenseMode mode)
        {
            _mode = mode;
            _horde = mode == DefenseMode.Horde;
            _towerHealth[0] = _towerHealth[1] = TowerHealth;
            _aidTime = 0;
            _floodDay = mode == DefenseMode.Flood ? UtcDay() : 0;
            _floodReward = 0;

            bool frontline = IsWaveCardsMode;
            DefenseMode climate = mode == DefenseMode.Campaign ? CampaignClimate : mode;
            int regionTheme = (JourneyRules.Region(_routeLevel) - 1) % 5;
            Texture2D themed = mode switch
            {
                DefenseMode.Campaign when regionTheme == 4 && !TwoTowers => StoryImage("Lodge/ArenaAstralV4") ?? StoryImage("Lodge/ArenaEclipse") ?? StoryImage("Lodge/ArenaFrost"),
                DefenseMode.Campaign when regionTheme == 3 && !TwoTowers => StoryImage("Lodge/ArenaVolcano") ?? StoryImage("Lodge/ArenaDesert"),
                DefenseMode.Campaign when regionTheme == 2 && JourneyRules.LocalStage(_routeLevel) >= 5 && !TwoTowers => StoryImage("Lodge/ArenaRuinsV4") ?? StoryImage("Lodge/ArenaJungle"),
                DefenseMode.Campaign => climate switch
                {
                    DefenseMode.Frost => StoryImage(TwoTowers ? "Lodge/TowersFrost" : "Lodge/ArenaFrost"),
                    DefenseMode.Jungle => StoryImage(TwoTowers ? "Lodge/TowersJungle" : "Lodge/ArenaJungle"),
                    DefenseMode.Desert => StoryImage(TwoTowers ? "Lodge/Desert" : "Lodge/ArenaDesert"),
                    _ => null
                },
                DefenseMode.EclipseTower => _eclipseTowerCurrentFloor >= 8
                    ? (StoryImage("Lodge/ArenaAstralV4") ?? StoryImage("Lodge/ArenaEclipse") ?? StoryImage("Lodge/ArenaFrost"))
                    : (StoryImage("Lodge/ArenaEclipse") ?? StoryImage("Lodge/ArenaFrost")),
                DefenseMode.BossRush => StoryImage("Lodge/ArenaAstralV4") ?? StoryImage("Lodge/ArenaEclipse"),
                DefenseMode.TimeTrial => StoryImage("Lodge/ArenaRuinsV4"),
                DefenseMode.Frost => StoryImage("Lodge/FrostArena"),
                DefenseMode.Jungle => StoryImage("Lodge/Jungle"),
                DefenseMode.Desert => StoryImage("Lodge/Desert"),
                _ => null
            };
            _battleBackdrop.texture = themed ?? (frontline ? V2Tex("Arenas/ArenaOleada") :
                TwoTowers ? StoryImage("Towers") : _campaignBackground) ?? _campaignBackground;
            // The basalt causeway was painted inside a wider cliff. Align its centreline to StoryTrail.
            _battleBackdrop.uvRect = _battleBackdrop.texture?.name == "ArenaVolcano"
                ? new Rect(.08f, -.036f, .844f, .991f) : WholeImage;
            ApplyArenaRouteEnding();
            _battleTitle.text = mode switch
            {
                DefenseMode.Campaign => Data.JourneyRules.RegionName(_routeLevel),
                DefenseMode.Frost => "Valle nevado",
                DefenseMode.Jungle => "Selva del manantial",
                DefenseMode.Desert => "Torres del cañón",
                DefenseMode.WaveCards => "Muralla de los Juncos",
                DefenseMode.LaneSiege => "Asedio Solar",
                DefenseMode.ArenaDuel => "Arena de Liga",
                DefenseMode.BossRush => "Trono de Amatista",
                DefenseMode.TimeTrial => "Reloj del manantial",
                DefenseMode.EclipseTower => $"Torre del Eclipse · Piso {_eclipseTowerCurrentFloor}/15",
                _ => TwoTowers ? "Paso de los sauces" : "Aguas de Junco"
            };

            _portal.gameObject.SetActive(!TwoTowers && !frontline);
            _crystal.gameObject.SetActive(!TwoTowers && !frontline);
            ApplyArenaCrystalArtwork();
            _lifeLabel.transform.parent.gameObject.SetActive(!TwoTowers);
            _goldLabel.transform.parent.gameObject.SetActive(!TwoTowers);
            _towerHud.gameObject.SetActive(TwoTowers);
            _aidButton.gameObject.SetActive(mode == DefenseMode.LocalCoop);
            for (int i = 0; i < 2; i++)
            {
                _gatePortals[i].gameObject.SetActive(TwoTowers);
                _gateShrines[i].gameObject.SetActive(TwoTowers);
            }
            for (int i = 0; i < 3; i++)
                if (_frontlinePortals[i] != null) _frontlinePortals[i].gameObject.SetActive(frontline);

            // Reposition Thermal Pulse button cleanly when WaveCards deck is open
            if (_pulseButton != null)
            {
                var prt = _pulseButton.GetComponent<RectTransform>();
                if (frontline)
                {
                    prt.anchoredPosition = new Vector2(260, -616);
                    prt.sizeDelta = new Vector2(390, 74);
                    _pulseLabel.rectTransform.sizeDelta = new Vector2(360, 62);
                    _pulseLabel.resizeTextMaxSize = 32;
                }
                else
                {
                    prt.anchoredPosition = new Vector2(304, -762);
                    prt.sizeDelta = new Vector2(316, 126);
                    _pulseLabel.rectTransform.sizeDelta = new Vector2(288, 104);
                    _pulseLabel.resizeTextMaxSize = 42;
                }
            }
            if (_manaLabel != null && _manaLabel.transform.parent != null)
            {
                var mrt = (RectTransform)_manaLabel.transform.parent;
                mrt.anchoredPosition = frontline ? new Vector2(-258, -616) : new Vector2(-264, -645);
            }

            _status.rectTransform.anchoredPosition = new Vector2(0, -514);
            ApplyBiomeAtmosphere(climate);
            _battleBackdrop.color = mode == DefenseMode.Campaign && themed == null ? CampaignPalette(climate) : Color.white;
            if (_arenaTerrainFill != null && _arenaTerrainFill.gameObject.activeSelf)
                _arenaTerrainFill.color = _battleBackdrop.color;
            ConfigureCompetitiveMode(mode);
            if (frontline) ResetWaveCardsHand();
            RefreshWaveCardsUi();
        }

        private void AwardFlood(bool won)
        {
            if (!won || _mode != DefenseMode.Flood || _profile.floodRewardDay >= _floodDay) return;
            _profile.floodRewardDay = _floodDay;
            _floodReward = FloodGold;
            _earnedGold += FloodGold;
        }

        private void RefreshModes(float pulse)
        {
            if (TwoTowers)
            {
                for (int i = 0; i < 2; i++)
                {
                    _gatePortals[i].localScale = Vector3.one * pulse;
                    _gateShrines[i].localScale = Vector3.one * (1.1f - pulse * .10f);
                }
                if (_mode == DefenseMode.LocalCoop &&
                    (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton0)))
                    RequestCoopAid();
            }
            if (IsWaveCardsMode)
            {
                for (int i = 0; i < 3; i++)
                    if (_frontlinePortals[i] != null) _frontlinePortals[i].localScale = Vector3.one * pulse;
            }
        }

        private void RefreshModeHud()
        {
            RefreshMatchTimer();
            if (!TwoTowers) return;
            _leftTower.text = $"Izq.  {_towerHealth[0]}/{TowerHealth}";
            _rightTower.text = $"Der.  {_towerHealth[1]}/{TowerHealth}";
            _leftTower.color = _towerHealth[0] <= 2 ? Peach : Cream;
            _rightTower.color = _towerHealth[1] <= 2 ? Peach : Cream;
            _aidLabel.text = _aidTime > 0 ? $"J2 · Apoyo en {Mathf.CeilToInt(_aidTime)} s" : "J2 · Dar apoyo";
            _aidButton.interactable = _playing && !_matchPaused && _aidTime <= 0;
        }

        internal bool RequestCoopAid()
        {
            if (_mode != DefenseMode.LocalCoop || !_playing || _matchPaused || _aidTime > 0) return false;
            _aidTime = AidInterval;
            int weak = _towerHealth[0] < _towerHealth[1] ? 0 : 1;
            if (_towerHealth[weak] < TowerHealth) _towerHealth[weak]++;
            int slowed = 0;
            foreach (EnemyEntity enemy in _targets)
            {
                if (!enemy.gameObject.activeSelf) continue;
                enemy.ApplySlow(.42f, 3.2f);
                slowed++;
            }
            _economy.AddMana(13);
            _status.text = slowed == 0 ? "Apoyo J2 · +13 maná" : $"Apoyo J2 · +13 maná · {slowed} ralentizados";
            StageBurst(TowerTrails[weak][1] * 100, Mint, 15);
            PlayCue(2);
            RefreshHud();
            return true;
        }

        internal int TowerLife(int lane) => _towerHealth[lane];

        private List<Vector3> RouteFor(int lane)
        {
            if (IsWaveCardsMode && lane >= 0 && lane < FrontlineTrails.Length) return FrontlineTrails[lane];
            return lane >= 0 && TwoTowers ? TowerTrails[lane] : _wave.waypoints;
        }

        internal int SpawnLane(int wave, int ordinal)
        {
            if (IsWaveCardsMode) return (wave - 1 + ordinal) % 3;
            return TwoTowers ? (wave - 1 + ordinal) % 2 : -1;
        }

        private void EnemyReachedDefense(EnemyEntity enemy)
        {
            if (HandleLaneSiegeBreach(enemy)) return;
            if (!TwoTowers)
            {
                _wave.HandleEnemyReachedCrystal(enemy);
                return;
            }
            if (!_playing || (uint)enemy.Lane >= (uint)_towerHealth.Length) return;
            int lane = enemy.Lane;
            _towerHealth[lane] = Mathf.Max(0, _towerHealth[lane] - enemy.crystalDamage);
            if (_mode == DefenseMode.Campaign) _wave.crystalLives = _towerHealth[0] + _towerHealth[1];
            StageBurst(TowerTrails[lane][1] * 100, Peach, 16);
            TriggerScreenShake(0.18f, 10f);
            PlayCue(4);
            if (_towerHealth[lane] == 0)
            {
                _wave.crystalLives = 0;
                LoseMatch();
            }
        }

        private Text AddModeCard(RectTransform panel, string title, string desc, float y, Color tint,
            UnityEngine.Events.UnityAction onClick, string icon, string buttonName)
        {
            RectTransform card = HubCard(title, panel, new Vector2(0, y), new Vector2(946, 218), HubSlate,
                tint == Clay || tint == Saffron ? HubAmber : HubAccent);
            bool jumpCourse = buttonName == "Jugar Saltos del Junco";
            Texture2D art = jumpCourse ? LoadJumpArt("Background")
                : title == "Asedio solar" || icon == "UI/IconCards" ? V2Tex("Arenas/ArenaOleada") : icon switch
            {
                "UI/IconFestival" or "UI/IconCoin" => StoryImage("JourneyMap"),
                "UI/IconMap" or "UI/IconHeart" => StoryImage("Towers"),
                _ => StoryImage("Arena")
            };
            var preview = ScenePreview(card, art, new Vector2(-338, 0), new Vector2(211, 177));
            if (jumpCourse)
            {
                preview.uvRect = new UnityEngine.Rect(0, 0, 2.35f, 2);
                AddJumpLedge(preview.rectTransform, new UnityEngine.Rect(-60, -52, 153, 24), LoadJumpArt("Terrain"));
                var frog = AddArt(Rect("Rana", preview.transform, new Vector2(-28, 3), Vector2.one * 100),
                    LoadJumpArt("Jump"), Color.white);
                DrawJumpFrames(frog, frog.texture as Texture2D, 0);
                var fruit = AddArt(Rect("Fruta", preview.transform, new Vector2(53, 26), Vector2.one * 49),
                    LoadJumpArt("Bananas"), Color.white);
                DrawJumpFrames(fruit, fruit.texture as Texture2D, 0);
            }
            AddV2Icon(card, icon, new Vector2(-384, -51), new Vector2(67, 64));
            Surface(Rect("Color del modo", card, new Vector2(-457, 0), new Vector2(8, 148)), tint);
            var heading = Label("Modo", card, title, new Vector2(-40, 48), new Vector2(360, 65), 40, Cream, true);
            heading.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(heading, PlumInk, 2);
            var description = Label("Reglas", card, desc, new Vector2(-40, -39), new Vector2(360, 92), 31, Parchment);
            description.alignment = TextAnchor.MiddleLeft;
            MakeButton(buttonName, card, new Vector2(312, 0), new Vector2(218, 98), Saffron, onClick, out Text play);
            SetHubAction(play, "Jugar");
            return description;
        }
    }
}
