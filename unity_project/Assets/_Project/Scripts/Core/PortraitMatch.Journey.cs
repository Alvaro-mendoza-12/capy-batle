using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    public sealed partial class PortraitMatch
    {
        private RectTransform _journeyMap, _weeklyPanel;
        private Text _mapTitle, _mapInfo, _mapReward, _weeklyInfo, _weeklyClaimLabel;
        private Button _mapPlay, _mapPrev, _mapNext, _weeklyClaim;
        private readonly Button[] _mapNodes = new Button[JourneyRules.StagesPerRegion];
        private readonly Text[] _mapNodeLabels = new Text[JourneyRules.StagesPerRegion];
        private int _mapRegion, _selectedStage, _routeLevel = 1;
        private string _journeyResult = "";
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
                new Vector2(960, 1179), 1620);
            AddOrchardGame(0, "Saltos del Junco", "Plataformas · 3 niveles", "Jugar Saltos del Junco",
                OpenJuncoJump);
            AddOrchardGame(1, "Cruce de corrientes", "Esquiva cajas · 3 tramos", "Jugar cruce de corrientes",
                OpenRiverCrossing);
            AddOrchardGame(2, "Taller frutal", "Enlaza frutas del mismo tipo", "Jugar taller frutal",
                () => OpenOrchardArcade(false));
            AddOrchardGame(3, "Tómbola del huerto", "Cambia semillas por premios", "Jugar tómbola",
                () => OpenOrchardArcade(true));
            AddOrchardGame(5, "Memoria del refugio", "Encuentra 4 parejas", "Jugar memoria desde Modos",
                OpenMemory);
            AddOrchardGame(6, "Sigilo en la Mansión", "Esquiva luces · 3 pisos", "Jugar sigilo en la mansión",
                OpenStealthManor);
            AddOrchardGame(7, "Incursión Vikinga", "Acción fiordo · Hachas y runas", "Jugar incursión vikinga",
                OpenVikingRaid);
            AddOrchardGame(8, "Cosecha de temporada", "Atrapa frutas · Premio diario", "Jugar cosecha desde Huerto",
                OpenHarvest);
            AddOrchardGame(9, "Paseo de huellas", "Recoge 3 frutas y vuelve a casa", "Jugar paseo desde Huerto",
                OpenGardenTrail);
            _orchardModes.gameObject.SetActive(false);
            MakeButton("Ver ruta de campaña", _routesPanel, new Vector2(0, -727), new Vector2(890, 100), Saffron,
                OpenCampaignMap, out var trail);
            trail.text = "Mapa de campaña";

            MakeButton("Ver evento semanal", _seasonEvents, new Vector2(-233, -700), new Vector2(423, 92), Saffron,
                OpenWeeklyFestival, out var weekly);
            weekly.text = "Expedición semanal";

            MakeButton("Abrir huerto de juegos", _home, new Vector2(-409, -684), new Vector2(175, 126), Moss,
                OpenPetPark, out var arcade);
            DeckShortcut(arcade, "Jardín", 10);
            arcade.resizeTextMaxSize = 31;
            MakeButton("Ver niveles desde inicio", _home, new Vector2(29, -684), new Vector2(273, 126), Saffron,
                OpenCampaignMap, out _homeLevel);
            _homeLevel.font = _flightFont;
            _homeLevel.fontSize = _homeLevel.resizeTextMaxSize = 39;
            _homeLevel.rectTransform.anchoredPosition = new Vector2(0,-14);
            Label("Acceso a la ruta",_homeLevel.transform.parent,"C A M P A Ñ A",new Vector2(0,28),new Vector2(244,36),22,PlumInk,true);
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
            UnityEngine.Events.UnityAction open)
        {
            var parent = _orchardList != null ? _orchardList : _orchardModes;
            var at = new Vector2(position % 2 == 0 ? -243 : 243, -158 - position / 2 * 316);
            var card = ArcadeKey(name, parent, "", at, new Vector2(454, 294), ArcadeInk, open, out var empty);
            var rt = (RectTransform)card.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = at;
            empty.gameObject.SetActive(false);
            int scene = position switch { 3 => 4, 4 => 3, _ => position };
            Glaze((Image)card.targetGraphic, Finish.Tile);
            Postcard(rt, "Arcadia", 2, 5, scene, new Vector2(0, 54), new Vector2(413, 147));
            var titleLbl = Label("Nombre del juego", rt, title, new Vector2(0, -53), new Vector2(413, 61), 37, Cream, true);
            titleLbl.resizeTextMinSize = 20;
            AddLabelOutline(titleLbl, PlumInk, 2);
            var subLbl = Label("Objetivo", rt, instructions, new Vector2(0, -103), new Vector2(407, 45), 26, NovvinAqua, true);
            subLbl.resizeTextMinSize = 18;
            foreach (var reward in RouteRewards)
                if (reward.Arcade == position) _modeKeys.Add((card, subLbl, reward.Clear, position, instructions));
        }

        private void RecordJourneyBattle(bool won, bool abandoned)
        {
            _journeyResult = "";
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
            _journeyResult = $"\n{stars}/3 estrellas" + _journeyResult;
            if (_routeLevel != _economy.currentChapter) return;

            _economy.currentChapter++;
            foreach (var reward in RouteRewards)
                if (_routeLevel == reward.Clear) _journeyResult += $"\nNuevo modo · {reward.Title}";
            _earnedGold += JourneyRules.FirstClearGold(_routeLevel);
            var clearedSpec = CampaignStageCatalog.Get(_routeLevel);
            if (clearedSpec.FirstClearGems > 0)
            {
                _economy.AddGems(clearedSpec.FirstClearGems);
                _journeyResult += $" · +{clearedSpec.FirstClearGems} gemas";
            }
            if (clearedSpec.FirstClearShards > 0 && !string.IsNullOrEmpty(clearedSpec.FeaturedShardUnitId))
            {
                PlayerProgression.AddFragments(_profile, clearedSpec.FeaturedShardUnitId, clearedSpec.FirstClearShards);
                _journeyResult += $" · +{clearedSpec.FirstClearShards} frag.";
            }
            if (_routeLevel >= 2 && (_wave.crystalLives >= 6 || _matchElementalCombos >= 1))
            {
                progress.food += 2;
                RecordTelemetryFruitsEarned(2);
                _journeyResult += " · Obj. 2.º ✓ (+2 frutas)";
            }
            if (clearedSpec.GrantsPantryChest)
            {
                _profile.localContent.pantryChests++;
                _journeyResult += " · +1 cofre hito 10";
            }
            if (_routeLevel == 1 && !_profile.journey.adopted.Contains("capi_pyro"))
            {
                PlayerProgression.AddFragments(_profile, "capi_pyro", 2);
                _journeyResult += "\nPiromante de Yuzu · Desbloqueado";
            }
            if (JourneyRules.LocalStage(_routeLevel) == JourneyRules.StagesPerRegion)
            {
                progress.food += 18;
                progress.tickets += 3;
                _profile.evolutionEssence += 2;
                _earnedGold += 350;
                _journeyResult = $"\n{stars}/3 estrellas · Región completada\n+22 frutas · +3 semillas · +2 esencias";
            }
            else
                _journeyResult += $" · Abierto {JourneyRules.StageName(_economy.currentChapter)}";
            int portrait = System.Array.IndexOf(JuncoMilestones, _routeLevel);
            if (portrait > 0) _journeyResult += $"\nNuevo retrato · {JuncoTitles[portrait]}";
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
            _mapLandscape = AddArt(Rect("Archipiélago",page,Vector2.zero,_stage.sizeDelta),FlightArt("Estuary"),Color.white);
            _mapWeather = Weather(page, FlightWeather.Sky.Archipelago);
            Plaque(Rect("Cabecera de ruta",page,new Vector2(0,771),new Vector2(1010,219)),Finish.Hull);
            _mapTitle = Label("Región", page, "", new Vector2(-43, 807), new Vector2(803, 92), 60, GoldStar, true);
            AddLabelOutline(_mapTitle, PlumInk, 3);
            AddClose("Cerrar mapa", page, 431, 811, () => { ChooseContract(false); _journeyMap.gameObject.SetActive(false); });
            _mapReward = Label("Premio de región", page, "", new Vector2(0, 706), new Vector2(920, 74), 29, Cream, true);
            AddLabelOutline(_mapReward, PlumInk, 2);

            CreateChartStops(page);
            _contract = MakeButton("Contrato de vuelo",page,new Vector2(0,-521),new Vector2(963,90),DeepTeal,
                () => ChooseContract(!_stormSelected), out _contractLabel);
            _contractLabel.resizeTextMaxSize = 28;
            ChooseContract(false);
            var controls = HubCard("Ficha de nivel", page, new Vector2(0, -730), new Vector2(966, 276), HubSlate, HubAmber);
            _mapInfo = Label("Desempeño", controls, "", new Vector2(0, 48), new Vector2(884, 112), 28, Cream, true);
            AddLabelOutline(_mapInfo, PlumInk, 2);
            _mapPrev = MakeButton("Región anterior", controls, new Vector2(-346, -64), new Vector2(168, 88),
                DeepTeal, () => SetMapRegion(_mapRegion - 1), out var prev);
            prev.text = "Anterior";
            _mapNext = MakeButton("Región siguiente", controls, new Vector2(346, -64), new Vector2(168, 88),
                DeepTeal, () => SetMapRegion(_mapRegion + 1), out var next);
            next.text = "Siguiente";
            _mapPlay = MakeButton("Jugar nivel del mapa", controls, new Vector2(0, -64), new Vector2(476, 88),
                Clay, () =>
                {
                    if (_selectedStage <= _economy.currentChapter)
                    {
                        StartDefense(DefenseMode.Campaign, _selectedStage);
                        ChooseContract(false);
                    }
                }, out _mapPlayLabel);
        }

        private int StageFromNode(int i) => (_mapRegion - 1) * JourneyRules.StagesPerRegion + i + 1;

        private void OpenCampaignMap()
        {
            ChooseContract(false);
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
            int biome = (_mapRegion - 1) % 5;
            _mapLandscape.texture = FlightArt(biome == 0 ? "Estuary" : "Realms");
            _mapLandscape.uvRect = biome == 0 ? WholeImage : new Rect(.064f + (biome-1)%2*.5f,
                .005f + (1-(biome-1)/2)*.5f, .372f, .49f);
            _mapLandscape.color = _mapRegion > unlockedRegion ? new Color(.79f,.82f,.90f) : Color.white;
            _mapWeather.sky = biome switch
            {
                1 => FlightWeather.Sky.Alpine, 2 => FlightWeather.Sky.Canopy,
                3 => FlightWeather.Sky.Cinders, 4 => FlightWeather.Sky.Meadow, _ => FlightWeather.Sky.Archipelago
            };
            _chart.SetCourse(biome,Mathf.Clamp(_economy.currentChapter - StageFromNode(0),0,7));
            _mapTitle.text = JourneyRules.RegionName(StageFromNode(0));
            string regionStatus = _mapRegion > unlockedRegion ? $"Completa la región {_mapRegion - 1} para entrar"
                : _mapRegion < unlockedRegion ? "Región completada" : "450 oro · 22 frutas · 3 semillas · 2 esencias";
            _mapReward.text = $"REGIÓN {_mapRegion}/{regionCount} · {regionStatus}";
            SelectMapStage(Mathf.Clamp(_economy.currentChapter, StageFromNode(0), StageFromNode(7)));
        }

        private void SelectMapStage(int stage)
        {
            _selectedStage = stage;
            _mapPlay.interactable = stage <= _economy.currentChapter;
            _contract.interactable = _mapPlay.interactable;
            if (!_mapPlay.interactable) ChooseContract(false);
            _mapPlay.transition = Selectable.Transition.None;
            ApplyButtonSkin(_mapPlay, _mapPlay.interactable ? "BtnCoral" : "TabInactive", Color.white);
            _mapPlayLabel.text = _mapPlay.interactable ? $"Jugar {JourneyRules.StageName(stage)}" :
                _mapRegion > JourneyRules.Region(_economy.currentChapter) ? "Región bloqueada" : "Nivel bloqueado";
            for (int i = 0; i < _mapNodes.Length; i++)
            {
                int number = StageFromNode(i);
                var score = JourneyRules.Score(_profile.journey, number);
                bool unlocked = number <= _economy.currentChapter;
                bool selected = number == stage;
                PaintStop(i,selected,unlocked,score?.stars ?? 0,number);
            }
            var best = JourneyRules.Score(_profile.journey, stage);
            int waves = JourneyRules.StageWaves(stage);
            int cleared = Mathf.Min(best?.waves ?? 0, waves);
            string timing = best?.bestSeconds > 0 && best.waves <= waves
                ? $" · {best.bestSeconds / 60}:{best.bestSeconds % 60:00}" : "";
            var spec = CampaignStageCatalog.Get(stage);
            string bossTag = spec.Boss == CampaignBossArchetype.ObsidianColossus ? " · JEFE: Coloso Obsidiana" : "";
            string modText = JourneyRules.UsesTwoTowers(stage) ? "Dos rutas · Defiende ambas torres" : spec.Modifier;
            bool firstClear = stage >= _economy.currentChapter;
            string gemReward = firstClear && spec.FirstClearGems > 0 ? $" +{spec.FirstClearGems} gemas" : "";
            int squadPwr = PlayerProgression.CalculateSquadPower(_profile, ActiveLineup());
            string pwrHint = squadPwr >= spec.RecommendedPower
                ? $"Poder {squadPwr}/{spec.RecommendedPower}"
                : $"Poder {squadPwr}/{spec.RecommendedPower} · Mejora el equipo";
            string prize = firstClear ? $"+{JourneyRules.FirstClearGold(stage)} oro{gemReward}" : "Repetición";
            foreach (var reward in RouteRewards)
                if (stage == reward.Clear && firstClear) modText += $" · Abre {reward.Title}";
            _mapInfo.text = $"{spec.Code} {spec.Title} · {cleared}/{waves} oleadas · {best?.stars ?? 0}/3 estrellas{timing}{bossTag}\n{modText}\n{prize} · {pwrHint}";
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
