using System.Collections.Generic;
using CapyMergeDefense.Combat;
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
            _matchTimerLabel = Label("Tiempo restante", _battle, "", new Vector2(300, 785), new Vector2(386, 46), 29, Cream, true);
            AddLabelOutline(_matchTimerLabel, Ink, 3);
            _towerHud = Rect("Estado de las torres", _battle, Vector2.zero, Vector2.zero);
            _leftTower = ResourceChip("Torre izquierda", _towerHud, new Vector2(-254, 671), 433, Sigil.Shield, Peach);
            _rightTower = ResourceChip("Torre derecha", _towerHud, new Vector2(254, 671), 433, Sigil.Shield, Mint);
            _aidButton = MakeButton("Apoyo aliado", _battle, new Vector2(259, -643), new Vector2(434, 78), Moss,
                () => RequestCoopAid(), out _aidLabel);
            _aidLabel.resizeTextMaxSize = 32;
            ConfigureMode(DefenseMode.Campaign);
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
                    prt.anchoredPosition = new Vector2(339, -766);
                    prt.sizeDelta = new Vector2(294, 119);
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
            ConfigureFlight(mode, climate);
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

        // Each milestone belongs to a first clear. Replaying a stage never moves the frontier.
        private static readonly (int Clear, DefenseMode? Mode, int Arcade, string Title)[] RouteRewards =
        {
            (1, DefenseMode.Towers, -1, "Dos torres"),
            (2, DefenseMode.LaneSiege, -1, "Asedio solar"),
            (3, DefenseMode.TimeTrial, -1, "Contrarreloj"),
            (4, DefenseMode.BossRush, -1, "Asalto de jefes"),
            (5, null, 6, "Sigilo en la Mansión"),
            (6, null, 7, "Incursión Vikinga")
        };

        private readonly List<(Button Button, Text Label, int Clear, int Arcade, string Caption)> _modeKeys = new();

        private static int RequiredClear(DefenseMode mode)
        {
            foreach (var reward in RouteRewards)
                if (reward.Mode == mode) return reward.Clear;
            return 0;
        }

        private bool CanPlayArcade(int position)
        {
            // Retain access for profiles with records predating the route.
            if (position == 6 && _profile.commercial?.stealthBestFloor > 0 ||
                position == 7 && _profile.commercial?.vikingBestWave > 0) return true;
            foreach (var reward in RouteRewards)
                if (reward.Arcade == position) return _economy.currentChapter > reward.Clear;
            return true;
        }

        private void RefreshModeKeys()
        {
            foreach (var key in _modeKeys)
            {
                bool open = key.Arcade >= 0 ? CanPlayArcade(key.Arcade) : _economy.currentChapter > key.Clear;
                key.Button.interactable = open;
                key.Label.text = open ? key.Caption : $"Supera {Data.JourneyRules.StageName(key.Clear)}";
                key.Label.color = open ? (key.Arcade >= 0 ? NovvinAqua : Cream) : FlightSun;
                if (key.Arcade < 0) Glaze((Image)key.Button.targetGraphic, open ? Finish.Lagoon : Finish.Hull);
            }
        }

        private void RegisterDefenseKey(Button button, Text label, DefenseMode mode)
        {
            SetHubAction(label, "Jugar");
            int clear = RequiredClear(mode);
            if (clear > 0) _modeKeys.Add((button, label, clear, -1, "Jugar"));
        }

        private Text AddModeCard(RectTransform panel, string title, string desc, float y, Color tint,
            DefenseMode mode, string buttonName)
        {
            UnityEngine.Events.UnityAction onClick = () => StartDefense(mode);
            if (panel == _regularBattles)
            {
                int sequence = panel.childCount;
                var origin = new Vector2(0, 414 - sequence * 258);
                var tile = HubCard(title,panel,origin,new Vector2(948,246),HubSlate,sequence == 0 ? HubAmber : HubAccent);
                var artSize = new Vector2(929, 226);
                var sky = sequence switch
                {
                    1 => FlightWeather.Sky.Alpine, 2 => FlightWeather.Sky.Gale,
                    3 => FlightWeather.Sky.Cinders, _ => FlightWeather.Sky.Meadow
                };
                Postcard(tile,"Horizon",1,6,sequence,Vector2.zero,artSize,sky);
                ShadeBanner(tile,artSize);
                var name = FlightDispatchLabel(tile,title,new Vector2(-170,60),new Vector2(523,79),58,sequence==0?FlightSun:Cream);
                name.font = _flightFont;
                AddLabelOutline(name, PlumInk, 2);
                var rules = Label("Reglas",tile,desc,new Vector2(-15,-39),new Vector2(285,116),28,Cream,true);
                rules.alignment = TextAnchor.MiddleLeft;
                AddLabelOutline(rules, PlumInk, 2);
                var start = MakeButton(buttonName,tile,new Vector2(-311,-44),new Vector2(239,97),sequence==0?Saffron:Moss,onClick,out var action);
                RegisterDefenseKey(start, action, mode);
                return rules;
            }
            RectTransform card = HubCard(title, panel, new Vector2(0, y), new Vector2(946, 218), HubSlate,
                tint == Clay || tint == Saffron ? HubAmber : HubAccent);
            Postcard(card,"Quests",3,3,3 + panel.childCount,new Vector2(-338,0),new Vector2(230,172));
            var heading = Label("Modo", card, title, new Vector2(-7, 45), new Vector2(399, 74), 51, Cream, true);
            heading.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(heading, PlumInk, 2);
            var description = Label("Reglas", card, desc, new Vector2(-7, -39), new Vector2(399, 88), 29, Parchment);
            description.alignment = TextAnchor.MiddleLeft;
            var challenge = MakeButton(buttonName, card, new Vector2(312, 0), new Vector2(218, 98), Saffron, onClick, out Text play);
            RegisterDefenseKey(challenge, play, mode);
            return description;
        }
    }
}
