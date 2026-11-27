using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _journeyMap, _weeklyPanel;
        private Text _mapTitle, _mapInfo, _mapReward, _mapTactic, _weeklyInfo, _weeklyClaimLabel;
        private Button _mapPlay, _mapPrev, _mapNext, _weeklyClaim;
        private readonly Button[] _mapNodes = new Button[JourneyRules.StagesPerRegion];
        private readonly Text[] _mapNodeLabels = new Text[JourneyRules.StagesPerRegion];
        private int _mapRegion, _selectedStage, _routeLevel = 1;
        private string _journeyResult = "";
        private int _starsThisRun, _journeyBonusFragments;
        private RawImage _mapLandscape;
        private Text _homeLevel, _mapPlayLabel;
        private RectTransform _orchardModes, _orchardList;
        private Button _orchardTab;

        private DefenseMode CampaignClimate => ((JourneyRules.Region(_routeLevel) - 1) % 5) switch
        {
            1 => DefenseMode.Frost,
            2 => DefenseMode.Jungle,
            3 => DefenseMode.Desert,
            4 => DefenseMode.Frost,
            _ => DefenseMode.Campaign
        };
        private Color CampaignPalette(DefenseMode climate)
        {
            int reg = ((JourneyRules.Region(_routeLevel) - 1) % 5);
            if (reg == 3) return new Color(1.00f, 0.74f, 0.62f); // Cráter de Basalto (Volcánico)
            if (reg == 4) return new Color(0.72f, 0.62f, 0.96f); // Ciudadela del Eclipse (Astral)
            return climate switch
            {
                DefenseMode.Frost => new Color(.78f, .89f, 1f),
                DefenseMode.Jungle => new Color(.83f, .96f, .82f),
                DefenseMode.Desert => new Color(1f, .88f, .71f),
                _ => Color.white
            };
        }

        private void CreateJourneyScreens()
        {
            CreateJourneyProfile();
            CreateCampaignMap();
            CreateWeeklyFestival();
            CreateOrchardArcade();
            CreateJuncoJump();
            CreateRiverCrossing();
            CreateStealthManor();
            CreateVikingRaid();
            AddJourneyEntrances();
            CreateExpeditionTrack();
            CreateFireflyRescue();
            CreateLocalContent();
            CreateDefeatLights();
        }

        private void AddJourneyEntrances()
        {
            _orchardTab = MakeButton("Elegir juegos del huerto", _routesPanel, new Vector2(308, 620), new Vector2(291, 96),
                DeepTeal, ShowOrchardModes, out var orchard);
            orchard.text = "Huerto";
            ApplyTabStyle(_orchardTab, false);
            _orchardModes = Rect("Modos del huerto", _routesPanel, Vector2.zero, Vector2.zero);
            _orchardList = VerticalHubList(_orchardModes, "Lista del huerto", new Vector2(0, -55),
                new Vector2(960, 1179), 1925);
            AddOrchardGame(0, "Saltos del Junco", "Plataformas · 3 niveles", "Jugar Saltos del Junco",
                OpenJuncoJump, LoadJumpArt("Jump"));
            AddOrchardGame(1, "Cruce de corrientes", "Esquiva cajas · 3 tramos", "Jugar cruce de corrientes",
                OpenRiverCrossing, V2Tex("UI/IconMana"));
            AddOrchardGame(2, "Taller frutal", "Enlaza frutas del mismo tipo", "Jugar taller frutal",
                () => OpenOrchardArcade(false), StoryImage("Lodge/OrchardFruit0"));
            AddOrchardGame(3, "Tómbola del huerto", "Cambia semillas por premios", "Jugar tómbola",
                () => OpenOrchardArcade(true), V2Tex("UI/IconCoin"));
            AddOrchardGame(5, "Memoria del refugio", "Encuentra 4 parejas", "Jugar memoria desde Modos",
                OpenMemory, V2Tex("UI/IconCards"));
            AddOrchardGame(6, "Sigilo en la Mansión", "Esquiva luces · 3 pisos", "Jugar sigilo en la mansión",
                OpenStealthManor, StoryImage("Enemies/Moth") ?? V2Tex("UI/IconBoss"));
            AddOrchardGame(7, "Incursión Vikinga", "Acción fiordo · Hachas y runas", "Jugar incursión vikinga",
                OpenVikingRaid, HeroPortrait("capi_lightning") ?? V2Tex("UI/IconTeam"));
            AddOrchardGame(8, "Cosecha de temporada", "Atrapa frutas · Premio diario", "Jugar cosecha desde Huerto",
                OpenHarvest, StoryImage("Lodge/OrchardFruit2") ?? StoryImage("Lodge/OrchardFruit0"));
            AddOrchardGame(9, "Paseo de huellas", "Recoge 3 frutas y vuelve a casa", "Jugar paseo desde Huerto",
                OpenGardenTrail, StoryImage("Lodge/OrchardFruit1") ?? V2Tex("UI/IconMap"));
            AddOrchardGame(10, "Acequias del huerto", "Gira los cauces y riega el brote", "Jugar acequias", OpenCanal,
                V2Tex("UI/IconMana"));
            _orchardModes.gameObject.SetActive(false);
            MakeButton("Ver ruta de campaña", _routesPanel, new Vector2(0, -727), new Vector2(890, 100), Saffron,
                OpenCampaignMap, out var trail);
            trail.text = "Mapa de campaña";

            MakeButton("Ver evento semanal", _seasonEvents, new Vector2(-233, -700), new Vector2(423, 92), Saffron,
                OpenWeeklyFestival, out var weekly);
            weekly.text = "Expedición semanal";

            MakeButton("Abrir huerto de juegos", _home, new Vector2(-336, -716), new Vector2(278, 92), Moss,
                OpenPetPark, out var arcade);
            arcade.text = "Jardín";
            arcade.resizeTextMaxSize = 31;
            MakeButton("Ver niveles desde inicio", _home, new Vector2(146, -716), new Vector2(656, 104), Saffron,
                OpenCampaignMap, out _homeLevel);
            _homeLevel.fontSize = _homeLevel.resizeTextMaxSize = 39;
            PinPortraitEdge((RectTransform)arcade.transform.parent, upper: false);
            PinPortraitEdge((RectTransform)_homeLevel.transform.parent, upper: false);
        }

        private void ShowOrchardModes()
        {
            _regularBattles.gameObject.SetActive(false);
            _specialBattles.gameObject.SetActive(false);
            _orchardModes.gameObject.SetActive(true);
            _regularBattleTab.interactable = _specialBattleTab.interactable = true;
            _orchardTab.interactable = false;
            ApplyTabStyle(_regularBattleTab, false);
            ApplyTabStyle(_specialBattleTab, false);
            ApplyTabStyle(_orchardTab, true);
        }

        private void AddOrchardGame(int position, string title, string instructions, string name,
            UnityEngine.Events.UnityAction open, Texture2D icon)
        {
            var parent = _orchardList != null ? _orchardList : _orchardModes;
            var at = new Vector2(position % 2 == 0 ? -243 : 243, -158 - position / 2 * 316);
            var card = ArcadeKey(name, parent, "", at, new Vector2(454, 294), ArcadeInk, open, out var empty);
            var rt = (RectTransform)card.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = at;
            empty.gameObject.SetActive(false);
            var art = AddArt(Rect("Vista del juego", card.transform, new Vector2(0, 66), Vector2.one * 111),
                icon, Color.white);
            art.preserveAspect = true;
            var titleLbl = Label("Nombre del juego", card.transform, title, new Vector2(0, -22), new Vector2(396, 76), 34, Cream, true);
            titleLbl.resizeTextMinSize = 20;
            AddLabelOutline(titleLbl, PlumInk, 2);
            var subLbl = Label("Objetivo", card.transform, instructions, new Vector2(0, -96), new Vector2(404, 68), 27, HubAccent);
            subLbl.resizeTextMinSize = 18;
        }

        private void RecordJourneyBattle(bool won, bool abandoned)
        {
            _journeyResult = "";
            _starsThisRun = _journeyBonusFragments = 0;
            if (abandoned) return;
            var progress = _profile.journey;
            if (_clearedWaves > 0 || won)
                progress.experience += (won ? 40 : 8) + Mathf.Min(_clearedWaves, 18) * 4;
            if (won)
            {
                bool isCampaignReplay = _mode == DefenseMode.Campaign && _routeLevel < _economy.currentChapter;
                bool fullReplay = !isCampaignReplay || MissionsAndAlbumCatalog.TryConsumeDailyRepeatableAllowance(_profile, UtcDay(), "campaign_replay", 3);
                int fruitEarned = isCampaignReplay ? (fullReplay ? 3 : 1) : 4;
                if (isCampaignReplay && !fullReplay)
                    _earnedGold = (long)System.Math.Ceiling(_earnedGold * 0.35);
                progress.food += fruitEarned;
                RegisterExpeditionActivity();
                if (_deployedFennec) progress.fennecWins++;
                AddWeeklyPoint();
                _journeyResult = $"\n+{fruitEarned} frutas para alimentar";
            }
            if (_mode != DefenseMode.Campaign) return;

            int stars = JourneyRules.RecordStage(progress, _routeLevel, _clearedWaves, _wave.crystalLives,
                Mathf.CeilToInt(_matchClock), won);
            if (!won) return;
            _starsThisRun = stars;
            _journeyResult = $"\n{stars}/3 estrellas" + _journeyResult;
            var clearedSpec = CampaignStageCatalog.Get(_routeLevel);
            var score = JourneyRules.Score(progress, _routeLevel);
            if (!score.tacticRewardClaimed && _campaignTactics.Achieved(clearedSpec.Tactic, _wave.crystalLives, _bossDefeated))
            {
                score.tacticRewardClaimed = true;
                progress.food += 2;
                RecordTelemetryFruitsEarned(2);
                _journeyResult += "\nObjetivo táctico cumplido · +2 frutas";
            }
            if (_routeLevel != _economy.currentChapter) return;

            _economy.currentChapter++;
            _earnedGold += JourneyRules.FirstClearGold(_routeLevel);
            if (clearedSpec.FirstClearGems > 0)
            {
                _economy.AddGems(clearedSpec.FirstClearGems);
                _journeyResult += $" · +{clearedSpec.FirstClearGems} gemas";
            }
            if (clearedSpec.FirstClearShards > 0 && !string.IsNullOrEmpty(clearedSpec.FeaturedShardUnitId))
            {
                PlayerProgression.AddFragments(_profile, clearedSpec.FeaturedShardUnitId, clearedSpec.FirstClearShards);
                _journeyBonusFragments += clearedSpec.FirstClearShards;
            }
            if (clearedSpec.GrantsPantryChest)
            {
                _profile.localContent.pantryChests++;
                _journeyResult += " · +1 cofre de provisiones";
            }
            if (_routeLevel == 1 && !_profile.journey.adopted.Contains("capi_pyro"))
            {
                PlayerProgression.AddFragments(_profile, "capi_pyro", 2);
                _journeyBonusFragments += 2;
                _journeyResult += "\nPiromante de Yuzu · Desbloqueado";
            }
            if (JourneyRules.LocalStage(_routeLevel) == JourneyRules.StagesPerRegion)
            {
                progress.food += 18;
                progress.tickets += 3;
                _profile.evolutionEssence += 2;
                _earnedGold += 350;
                _journeyResult += "\nRegión completada · +18 frutas · +3 semillas · +2 esencias";
            }
            else
                _journeyResult += $" · Abierto {JourneyRules.StageName(_economy.currentChapter)}";
        }

        private void AddWeeklyPoint()
        {
            var progress = _profile.journey;
            JourneyRules.RollWeek(progress, UtcDay());
            progress.weeklyPoints = Mathf.Min(JourneyRules.WeeklyTarget, progress.weeklyPoints + 1);
        }

        private void CreateCampaignMap()
        {
            _journeyMap = HubDestination("Mapa de campaña", out var page);
            _mapLandscape = ScenePreview(page, null, new Vector2(0, 20), new Vector2(936, 1138));
            _mapLandscape.color = new Color(.78f, .86f, .80f, 1f);
            _mapTitle = Label("Región", page, "", new Vector2(-43, 699), new Vector2(803, 92), 60, GoldStar, true);
            AddLabelOutline(_mapTitle, PlumInk, 3);
            AddClose("Cerrar mapa", page, 431, 703, () => _journeyMap.gameObject.SetActive(false));
            _mapReward = Label("Premio de región", page, "", new Vector2(0, 608), new Vector2(920, 74), 29, Cream, true);
            AddLabelOutline(_mapReward, PlumInk, 2);

            Vector2[] points =
            {
                new Vector2(-245, -441), new Vector2(-100, -311), new Vector2(155, -181), new Vector2(203, -51),
                new Vector2(32, 79), new Vector2(-205, 209), new Vector2(-176, 339), new Vector2(80, 469)
            };
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 start = points[i - 1], end = points[i], line = end - start;
                var trail = Rect("Tramo", page, (start + end) * .5f, new Vector2(line.magnitude, 14));
                Surface(trail, new Color32(252, 212, 112, 235));
                var trailRim = trail.gameObject.AddComponent<Outline>();
                trailRim.effectColor = PlumInk;
                trailRim.effectDistance = new Vector2(2, -2);
                trail.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
            }
            for (int i = 0; i < points.Length; i++)
            {
                int index = i;
                _mapNodes[i] = MakeButton("Nivel de la ruta " + (i + 1), page, points[i], new Vector2(232, 101), Moss,
                    () => SelectMapStage(StageFromNode(index)), out _mapNodeLabels[i]);
                _mapNodes[i].transition = Selectable.Transition.None;
                _mapNodeLabels[i].fontSize = _mapNodeLabels[i].resizeTextMaxSize = 29;
            }

            var controls = HubCard("Ficha de nivel", page, new Vector2(0, -651), new Vector2(932, 304), HubSlate, HubAmber);
            _mapInfo = Label("Desempeño", controls, "", new Vector2(0, 88), new Vector2(884, 82), 28, Cream, true);
            AddLabelOutline(_mapInfo, PlumInk, 2);
            _mapTactic = Label("Objetivo táctico del nivel", controls, "", new Vector2(0, -3), new Vector2(880, 79), 28, Mint, false);
            _mapPrev = MakeButton("Región anterior", controls, new Vector2(-346, -96), new Vector2(168, 88),
                DeepTeal, () => SetMapRegion(_mapRegion - 1), out var prev);
            prev.text = "Anterior";
            _mapNext = MakeButton("Región siguiente", controls, new Vector2(346, -96), new Vector2(168, 88),
                DeepTeal, () => SetMapRegion(_mapRegion + 1), out var next);
            next.text = "Siguiente";
            _mapPlay = MakeButton("Jugar nivel del mapa", controls, new Vector2(0, -96), new Vector2(476, 88),
                Clay, () =>
                {
                    if (_selectedStage <= _economy.currentChapter) StartDefense(DefenseMode.Campaign, _selectedStage);
                }, out _mapPlayLabel);
        }

        private int StageFromNode(int i) => (_mapRegion - 1) * JourneyRules.StagesPerRegion + i + 1;

        private void OpenCampaignMap()
        {
            SetMapRegion(JourneyRules.Region(_economy.currentChapter));
            _journeyMap.SetAsLastSibling();
            _journeyMap.gameObject.SetActive(true);
        }

        private void SetMapRegion(int region)
        {
            int unlockedRegion = JourneyRules.Region(_economy.currentChapter);
            int regionCount = Mathf.Max(40, unlockedRegion);
            _mapRegion = Mathf.Clamp(region, 1, regionCount);
            _mapPrev.interactable = _mapRegion > 1;
            _mapNext.interactable = _mapRegion < regionCount;
            string landscape = ((_mapRegion - 1) % 5) switch
            {
                1 => "Lodge/Winter",
                2 => "Lodge/Jungle",
                3 => "Lodge/ArenaVolcano",
                4 => "Lodge/ArenaAstralV4",
                _ => "JourneyMap"
            };
            _mapLandscape.texture = StoryImage(landscape) ?? StoryImage("JourneyMap");
            _mapLandscape.color = _mapRegion > unlockedRegion ? new Color(.62f, .68f, .78f, 1f) : new Color(.78f, .86f, .80f, 1f);
            _mapTitle.text = JourneyRules.RegionName(StageFromNode(0));
            string regionStatus = _mapRegion > unlockedRegion ? $"Completa la región {_mapRegion - 1} para entrar"
                : _mapRegion < unlockedRegion ? "Región completada" : "Premio regional · 350 oro · 18 frutas · 3 semillas · 2 esencias";
            _mapReward.text = $"REGIÓN {_mapRegion}/{regionCount} · {regionStatus}";
            SelectMapStage(Mathf.Clamp(_economy.currentChapter, StageFromNode(0), StageFromNode(7)));
        }

        private void SelectMapStage(int stage)
        {
            _selectedStage = stage;
            _mapPlay.interactable = stage <= _economy.currentChapter;
            _mapPlay.transition = Selectable.Transition.None;
            ApplyButtonSkin(_mapPlay, _mapPlay.interactable ? "BtnCoral" : "TabInactive", Color.white);
            _mapPlayLabel.text = _mapPlay.interactable ? "Jugar nivel" :
                _mapRegion > JourneyRules.Region(_economy.currentChapter) ? "Región bloqueada" : "Nivel bloqueado";
            for (int i = 0; i < _mapNodes.Length; i++)
            {
                int number = StageFromNode(i);
                var score = JourneyRules.Score(_profile.journey, number);
                bool unlocked = number <= _economy.currentChapter;
                bool selected = number == stage;
                string mark = !unlocked ? "Bloqueado"
                    : score?.stars > 0 ? $"{score.stars}★"
                    : number < _economy.currentChapter ? "Superado" : "Disponible";
                _mapNodeLabels[i].text = $"{JourneyRules.StageName(number)}\n{mark}";
                _mapNodes[i].interactable = unlocked;
                ApplyButtonSkin(_mapNodes[i], !unlocked ? "TabInactive" : selected ? "BtnCoral" : "BtnJade",
                    unlocked ? Color.white : new Color32(205, 198, 224, 255), darkText: false);
            }
            var best = JourneyRules.Score(_profile.journey, stage);
            int waves = JourneyRules.StageWaves(stage);
            int cleared = Mathf.Min(best?.waves ?? 0, waves);
            string timing = best?.bestSeconds > 0 && best.waves <= waves
                ? $" · {best.bestSeconds / 60}:{best.bestSeconds % 60:00}" : "";
            var spec = CampaignStageCatalog.Get(stage);
            int squadPwr = PlayerProgression.CalculateSquadPower(_profile, ActiveLineup());
            string bestMark = (best?.stars ?? 0) > 0 ? $" · {best.stars}/3 estrellas{timing}" : "";
            string firstPrize = stage < _economy.currentChapter ? "Primera victoria cobrada" :
                $"Primera victoria · {JourneyRules.FirstClearGold(stage)} oro" + (spec.FirstClearGems > 0 ? $" + {spec.FirstClearGems} gemas" : "");
            string routes = JourneyRules.UsesTwoTowers(stage) ? " · Dos rutas" : "";
            _mapInfo.text = $"{spec.Code} · {spec.Title}{routes} · {cleared}/{waves} oleadas{bestMark}\n{firstPrize} · Poder {squadPwr}/{spec.RecommendedPower}";
            string prize = spec.Tactic == CampaignTactic.FirstDefense ? "" : best?.tacticRewardClaimed == true ? " · Premio cobrado" : " · +2 frutas";
            _mapTactic.text = spec.SecondaryObjective + prize;
        }

        private static string CampaignEncounterHint(int stage)
        {
            int local = JourneyRules.LocalStage(stage);
            if (stage == 1) return "Primera defensa · Derrota a la reina";
            if (JourneyRules.UsesTwoTowers(stage)) return "Dos rutas · Defiende ambas torres";
            return local switch
            {
                2 or 3 => "Exploradores rápidos",
                4 or 5 => "Voladores y blindados",
                6 or 7 => "Hondistas y guardianes",
                8 => "Jefe de región",
                _ => "Frontera · Oleadas variadas"
            };
        }

        private void CreateWeeklyFestival()
        {
            _weeklyPanel = HubDestination("Expedición semanal", out var page);
            AddClose("Cerrar expedición", page, 429, 513, () => _weeklyPanel.gameObject.SetActive(false));
            ScenePreview(page, StoryImage("Lodge/Jungle"), new Vector2(0, 219), new Vector2(906, 422));
            Label("Título", page, "Expedición semanal", new Vector2(0, 510), new Vector2(777, 96), 61, Cream, true);
            _weeklyInfo = Label("Progreso", page, "", new Vector2(0, -100), new Vector2(888, 180), 43, Cream, true);
            Label("Premio", page, "240 oro · 12 frutas · 2 semillas", new Vector2(0, -244), new Vector2(910, 85), 38, HubAmber, true);
            _weeklyClaim = MakeButton("Reclamar expedición", page, new Vector2(0, -375), new Vector2(805, 106),
                Saffron, ClaimWeeklyFestival, out _weeklyClaimLabel);
        }

        private void OpenWeeklyFestival()
        {
            RefreshWeeklyFestival();
            _weeklyPanel.SetAsLastSibling();
            _weeklyPanel.gameObject.SetActive(true);
        }

        private void RefreshWeeklyFestival()
        {
            var progress = _profile.journey;
            int day = UtcDay();
            JourneyRules.RollWeek(progress, day);
            int days = JourneyRules.DaysLeft(day);
            _weeklyInfo.text = $"Gana batallas o termina rondas del Taller\n{progress.weeklyPoints}/{JourneyRules.WeeklyTarget} completadas · Quedan {days} d";
            _weeklyClaim.interactable = progress.weeklyPoints >= JourneyRules.WeeklyTarget && !progress.weeklyClaimed;
            _weeklyClaimLabel.text = progress.weeklyClaimed ? "Premio recogido" : "Recoger premio";
        }

        private void ClaimWeeklyFestival()
        {
            var progress = _profile.journey;
            JourneyRules.RollWeek(progress, UtcDay());
            if (progress.weeklyClaimed || progress.weeklyPoints < JourneyRules.WeeklyTarget) return;
            progress.weeklyClaimed = true;
            progress.food += 12;
            progress.tickets += 2;
            _economy.AddPermanentGold(240);
            SaveProfile();
            RefreshWeeklyFestival();
            RefreshHud();
            PlayCue(2);
        }
    }
}
