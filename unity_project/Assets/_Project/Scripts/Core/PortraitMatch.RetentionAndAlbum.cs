using System;
using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Data;
using UnityEngine;
using UnityEngine.UI;

namespace CapyMergeDefense.Core
{
    /// <summary>
    /// Cycle 3 Commercial Retention, Collection Depth & Living Lobby Polish:
    /// - Lobby Quick Sanctuary Bar (Saludar Emote / Misiones con contador vivo / Boutique 18) + 4th dynamic squad camper
    /// - Collection Album of 5 Collectible Sets with real Gem/Essence/Fruit/Chest rewards
    /// - Side-by-Side Hero Stat Comparator inside Collection (DPS, Speed, Range, Element, Role, Evolution)
    /// - Full-screen Missions & Achievements Board (3 Daily UTC + 3 Weekly UTC + 8 Permanent Achievements + Real UTC Rotating Event Banner)
    /// </summary>
    public sealed partial class PortraitMatch
    {
        // Lobby Quick Bar
        private Text _lobbyMissionsBtnLabel, _readyCount;
        private int _boardDay = -1, _boardMinute = -1;
        private float _nextBoardCheck;
        private bool _deckRewardReady;

        // Missions & Achievements Panel
        private RectTransform _missionsPanel;
        private RectTransform _missionsListContent;
        private Text _missionsEventTitle, _missionsEventSub, _missionsClockLabel;
        private readonly Button[] _missionsTabs = new Button[4];
        private int _missionsTabIndex;
        private readonly List<GameObject> _missionsSpawnedRows = new List<GameObject>(12);

        // Collection Album Modal
        private RectTransform _albumPanel;
        private RectTransform _albumListContent;
        private Text _albumSummaryLabel;
        private readonly List<GameObject> _albumSpawnedRows = new List<GameObject>(8);

        // Side-by-Side Hero Comparator Modal
        private RectTransform _comparePanel;
        private PortraitArtwork _compareArtA, _compareArtB;
        private Text _compareNameA, _compareNameB, _compareStatsA, _compareStatsB, _compareVerdict;
        private int _compareIndexB = 1;

        private void CreateRetentionAndAlbumSystems()
        {
            CreateLobbyQuickBar();
            SpawnDynamicFourthLobbyCamper();
            CreateMissionsAndAchievementsPanel();
            CreateCollectionAlbumAndComparator();
            CreateProgressionAndEconomySystems();
            RefreshLobbyMissionsBadge();
        }

        private void CreateLobbyQuickBar()
        {
            if (_home == null) return;
            MakeButton("Saludar en refugio", _home, new Vector2(-412, 112), new Vector2(175, 106),
                DeepTeal, TriggerLobbyEmote, out var greet);
            DeckShortcut(greet, "Saludar", 14);
            MakeButton("Misiones desde inicio", _home, new Vector2(-412, 516), new Vector2(175, 108),
                DeepTeal, () => OpenMissionsPanel(0), out _lobbyMissionsBtnLabel);
            DeckShortcut(_lobbyMissionsBtnLabel, "Misiones", 8);
            var badge = Rect("Premios pendientes",_lobbyMissionsBtnLabel.transform.parent,new Vector2(94,42),new Vector2(61,49));
            Plaque(badge, Finish.Coral);
            _readyCount = Label("Cantidad",badge,"",Vector2.zero,new Vector2(53,44),28,Cream,true);
            var shop = MakeButton("Boutique desde inicio", _home, new Vector2(-215, -684), new Vector2(175, 126),
                DeepTeal, OpenBoutique, out var boutLbl);
            PinPortraitEdge((RectTransform)shop.transform, false);
            DeckShortcut(boutLbl, "Boutique", 11);
        }

        private void SpawnDynamicFourthLobbyCamper()
        {
            if (_home == null || _livingCampers.Count == 0) return;
            Transform actorsLayer = _livingCampers[0].Image?.transform.parent;
            if (actorsLayer == null) return;
            string partnerId = "capi_pyro";
            if (_profile != null && _catalog.ContainsKey("capi_lightning") && IsUnitUnlocked(_catalog["capi_lightning"]))
                partnerId = "capi_lightning";
            else if (_profile != null && _catalog.ContainsKey("fenec") && IsUnitUnlocked(_catalog["fenec"]))
                partnerId = "fenec";

            AddLivingCamper(actorsLayer, partnerId, 168f, 62f, false, false,
                new[] { new Vector2(-190, -138), new Vector2(-60, -152), new Vector2(-280, -162) },
                LobbyBehavior.Idle, 3.4f);
        }

        private void CreateMissionsAndAchievementsPanel()
        {
            _missionsPanel = FullHubPage("Misiones y Logros");

            var header = Rect("Cabecera misiones", _missionsPanel, new Vector2(0, 818), new Vector2(1040, 154));
            PinPortraitEdge(header, upper: true);
            var hTitle = Label("Título misiones", header, "Misiones y Logros", new Vector2(-60, 26), new Vector2(820, 74), 52, GoldStar, true);
            hTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(hTitle, PlumInk, 3);
            _missionsClockLabel = Label("Reloj misiones", header, "", new Vector2(-60, -34), new Vector2(820, 42), 26, NovvinAqua, true);
            _missionsClockLabel.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_missionsClockLabel, PlumInk, 2);
            AddClose("Cerrar misiones", header, 446, 12, () => _missionsPanel.gameObject.SetActive(false));

            // Active Real UTC Rotating Special Event Card
            var evCard = HubCard("Evento activo misiones", _missionsPanel, new Vector2(0, 628), new Vector2(980, 164), HubSlate, HubAmber);
            PinPortraitEdge(evCard, upper: true);
            var view = new Vector2(957,146);
            Postcard(evCard,"Horizon",1,6,4,Vector2.zero,view,FlightWeather.Sky.Meadow);
            ShadeBanner(evCard,view);
            _missionsEventTitle = Label("Título evento", evCard, "", new Vector2(-156, 37), new Vector2(570, 54), 38, GoldStar, true);
            _missionsEventTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_missionsEventTitle, PlumInk, 2);
            _missionsEventSub = Label("Detalle evento", evCard, "", new Vector2(-156, -24), new Vector2(570, 81), 25, Cream);
            _missionsEventSub.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(_missionsEventSub, PlumInk, 2);

            // 4 Tabs: Diarias | Semanales | Logros (10) | Ruta (12)
            var tabsBar = Rect("Pestañas misiones", _missionsPanel, new Vector2(0, 492), new Vector2(984, 78));
            PinPortraitEdge(tabsBar, upper: true);
            string[] tabNames = { "Diarias (3)", "Semanales (3)", "Logros (10)", "Ruta (12)" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                _missionsTabs[i] = MakeButton("TabMisiones_" + i, tabsBar, new Vector2((i - 1.5f) * 244f, 0), new Vector2(232, 80),
                    DeepTeal, () => SelectMissionsTab(idx), out var lbl);
                lbl.text = tabNames[i];
                lbl.fontSize = lbl.resizeTextMaxSize = 29;
            }

            // Stretched Scrollable Content Band
            var listHost = Rect("Contenedor misiones", _missionsPanel, new Vector2(0, -180), new Vector2(990, 1080));
            StretchPortraitBand(listHost, 526f, 64f);
            _missionsListContent = VerticalHubList(listHost, "Lista misiones", Vector2.zero, new Vector2(980, 1060), 1200f);
            var scrollRt = (RectTransform)_missionsListContent.parent;
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = Vector2.zero;
            scrollRt.offsetMax = Vector2.zero;

            // Also place entry button inside Eventos -> Temporada symmetrically beside Desafío diario (y=-582, x=233)
            if (_seasonEvents != null)
            {
                MakeButton("Misiones desde eventos", _seasonEvents, new Vector2(233, -582), new Vector2(423, 88),
                    DeepTeal, () => OpenMissionsPanel(0), out var evMisLbl);
                evMisLbl.text = "Misiones y Logros";
            }

            _missionsPanel.gameObject.SetActive(false);
        }

        internal void OpenMissionsPanel(int tabIndex = 0)
        {
            if (_playing || _missionsPanel == null) return;
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            SelectMissionsTab(tabIndex);
            _missionsPanel.SetAsLastSibling();
            _missionsPanel.gameObject.SetActive(true);
        }

        internal void SelectMissionsTab(int tabIndex)
        {
            _missionsTabIndex = Mathf.Clamp(tabIndex, 0, 3);
            for (int i = 0; i < _missionsTabs.Length; i++)
            {
                if (_missionsTabs[i] == null) continue;
                bool active = i == _missionsTabIndex;
                _missionsTabs[i].interactable = !active;
                ApplyTabStyle(_missionsTabs[i], active);
            }
            var scroll = _missionsListContent.GetComponentInParent<ScrollRect>(true);
            scroll.StopMovement();
            _missionsListContent.anchoredPosition = Vector2.zero;
            RebuildMissionsList();
        }

        private void RefreshDeckReward()
        {
            if (_offlineAmount == null) return;
            _deckRewardReady = DailyChestAvailable || _offlineClaimable > 0;
            if (_dailyDot != null) _dailyDot.SetActive(_deckRewardReady);
            _offlineAmount.text = _offlineClaimable > 0 ? $"+{_offlineClaimable:N0} oro" :
                DailyChestAvailable ? "Regalo listo" : "Recogido";
            _offlineAmount.color = _deckRewardReady ? FlightSun : HubAccent;
        }

        private void UpdateMissionClock(DateTime utc)
        {
            _boardMinute = utc.Hour*60 + utc.Minute;
            _boardDay = UtcDay();
            int minutes = 1440 - _boardMinute;
            int days = JourneyRules.DaysLeft(_boardDay);
            _missionsClockLabel.text = $"Nuevo día en {minutes/60:00} h {minutes%60:00} min     /     Nueva semana en {days} d";
        }

        private void CheckDailyReset(float now)
        {
            if (now < _nextBoardCheck || _missionsPanel == null || _playing) return;
            _nextBoardCheck = now + 1;
            var utc = DateTime.UtcNow;
            if (_boardDay != UtcDay())
            {
                MissionsAndAlbumCatalog.RollCounters(_profile,UtcDay());
                UpdateMissionClock(utc);
                RefreshLobbyMissionsBadge();
                RefreshDeckReward();
                if (_missionsPanel.gameObject.activeInHierarchy) RebuildMissionsList();
                if (_festivalPanel.gameObject.activeInHierarchy) { RollFestivalDay(); RefreshFestival(); }
                if (_chestPanel.gameObject.activeInHierarchy) RefreshChest();
                if (_routesPanel.gameObject.activeInHierarchy) RefreshBattleMenu();
                if (_journeyMap.gameObject.activeInHierarchy) SelectMapStage(_selectedStage);
                if (_expeditionTrack.gameObject.activeInHierarchy) RefreshExpeditionTrack();
                if (_weeklyPanel.gameObject.activeInHierarchy) RefreshWeeklyFestival();
                if (_journeyPet.gameObject.activeInHierarchy) RefreshPetCard();
                if (_heroUpgradePreviewModal.gameObject.activeInHierarchy) RefreshHeroUpgradePreviewModal();
                if (_rosterPanel.gameObject.activeInHierarchy) RefreshCamp();
                if (_lodge.gameObject.activeInHierarchy) RefreshLodge();
            }
            else if (_missionsPanel.gameObject.activeInHierarchy && _boardMinute != utc.Hour*60 + utc.Minute)
                UpdateMissionClock(utc);
        }

        private void RebuildMissionsList()
        {
            for (int i = 0; i < _missionsSpawnedRows.Count; i++)
                if (_missionsSpawnedRows[i] != null)
                {
                    _missionsSpawnedRows[i].SetActive(false);
                    Destroy(_missionsSpawnedRows[i]);
                }
            _missionsSpawnedRows.Clear();

            int today = UtcDay();
            MissionsAndAlbumCatalog.RollCounters(_profile, today);
            UpdateMissionClock(DateTime.UtcNow);

            var ev = MissionsAndAlbumCatalog.ActiveSpecialEvent(today);
            _missionsEventTitle.text = ev.Title;
            _missionsEventTitle.color = ev.Accent;
            _missionsEventSub.text = $"{ev.Subtitle}\n{ev.BonusDetail}";

            if (_missionsTabIndex == 0)
            {
                _missionsListContent.sizeDelta = new Vector2(_missionsListContent.sizeDelta.x, 760f);
                for (int i = 0; i < MissionsAndAlbumCatalog.DailyMissions.Length; i++)
                {
                    int idx = i;
                    var m = MissionsAndAlbumCatalog.DailyMissions[i];
                    int prog = MissionsAndAlbumCatalog.DailyProgress(_profile, i);
                    bool claimed = (_profile.commercial.dailyMissionsClaimedMask & (1 << m.BitIndex)) != 0;
                    AddMissionRow(i, m.Title, m.Detail, prog, m.Target, FormatMissionReward(m), claimed,
                        () => ClaimDailyMissionAction(idx), "CobrarDiaria_" + i, i == 2 ? MissionStop.Modes : MissionStop.Map);
                }
            }
            else if (_missionsTabIndex == 1)
            {
                _missionsListContent.sizeDelta = new Vector2(_missionsListContent.sizeDelta.x, 760f);
                for (int i = 0; i < MissionsAndAlbumCatalog.WeeklyMissions.Length; i++)
                {
                    int idx = i;
                    var m = MissionsAndAlbumCatalog.WeeklyMissions[i];
                    int prog = MissionsAndAlbumCatalog.WeeklyProgress(_profile, i);
                    bool claimed = (_profile.commercial.weeklyMissionsClaimedMask & (1 << m.BitIndex)) != 0;
                    AddMissionRow(i, m.Title, m.Detail, prog, m.Target, FormatMissionReward(m), claimed,
                        () => ClaimWeeklyMissionAction(idx), "CobrarSemanal_" + i, i == 2 ? MissionStop.Orchard : i == 1 ? MissionStop.Team : MissionStop.Map);
                }
            }
            else if (_missionsTabIndex == 2)
            {
                int count = MissionsAndAlbumCatalog.Achievements.Length;
                _missionsListContent.sizeDelta = new Vector2(_missionsListContent.sizeDelta.x, count * 239f + 16f);
                for (int i = 0; i < count; i++)
                {
                    var ach = MissionsAndAlbumCatalog.Achievements[i];
                    string capturedId = ach.Id;
                    int prog = MissionsAndAlbumCatalog.AchievementProgress(_profile, _catalogOrder, ach.Id);
                    bool claimed = _profile.commercial.claimedAchievements.Contains(ach.Id);
                    string rew = $"+{ach.RewardGems} gemas" + (ach.RewardEssences > 0 ? $" · +{ach.RewardEssences} esenc." : "") +
                                 (ach.RewardFruits > 0 ? $" · +{ach.RewardFruits} frutas" : "");
                    AddMissionRow(i, ach.Title, ach.Requirement, prog, ach.Target, rew, claimed,
                        () => ClaimAchievementAction(capturedId), "CobrarLogro_" + ach.Id, GoalLocation(ach.Id));
                }
            }
            else
            {
                RebuildRoadmapTabRows();
            }
        }

        private enum MissionStop { Map, Modes, Team, Challenges, Orchard, Boutique, Events, Mastery }
        private static MissionStop GoalLocation(string id) => id switch
        {
            "ach_collector_8" or "rm_short_upgrade" or "rm_mid_evolve2" or "rm_mid_lineup6"
                or "rm_long_collector" or "rm_end_evo5" => MissionStop.Team,
            "rm_long_master3" or "rm_end_relic5" => MissionStop.Mastery,
            "ach_boss_slayer" or "ach_horde_8" => MissionStop.Challenges,
            "ach_apple_harvester" or "rm_short_fruits" => MissionStop.Events,
            "ach_stylist" or "rm_short_cosmetic" => MissionStop.Boutique,
            "ach_minigame_fan" => MissionStop.Orchard,
            "rm_end_eclipse" => MissionStop.Modes,
            _ => MissionStop.Map
        };

        private void FollowMission(MissionStop stop)
        {
            _missionsPanel.gameObject.SetActive(false);
            switch (stop)
            {
                case MissionStop.Map: OpenCampaignMap(); break;
                case MissionStop.Events: ShowHubPage(HubPage.Events); break;
                case MissionStop.Team: ShowHubPage(HubPage.Team); break;
                case MissionStop.Mastery: ShowHubPage(HubPage.Team); SelectCampTabIndex(3); break;
                case MissionStop.Boutique: OpenBoutique(); break;
                default:
                    ShowHubPage(HubPage.Battles);
                    if (stop == MissionStop.Orchard) ShowOrchardModes();
                    if (stop == MissionStop.Challenges) SwitchBattleList(true);
                    break;
            }
        }

        private void AddMissionRow(int rowIndex, string title, string detail, int progress, int target,
            string rewardText, bool claimed, UnityEngine.Events.UnityAction onClaim, string btnName, MissionStop stop)
        {
            float y = -119f - rowIndex * 239f;
            bool ready = !claimed && progress >= target;
            var card = HubCard("FilaMision_" + rowIndex, _missionsListContent, new Vector2(0, y), new Vector2(944, 221),
                HubSlate, ready ? HubAmber : HubAccent);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.anchoredPosition = new Vector2(0, y);
            _missionsSpawnedRows.Add(card.gameObject);

            int index = _missionsTabIndex switch
            {
                0 => new[] { 1,2,0 }[rowIndex],
                1 => new[] { 7,14,5 }[rowIndex],
                2 => new[] { 0,1,2,3,4,5,9,6,5,14 }[rowIndex],
                _ => new[] { 5,14,9,1,2,3,2,4,3,10,9,6 }[rowIndex]
            };
            var badge = Medal(card,claimed ? 12 : index,new Vector2(-353,0),174);
            if (claimed) badge.color = new Color(.65f,.8f,.85f);
            if (ready) CompassMark(card,new Vector2(-279,60),34);
            var tLbl = Label("Titulo", card, title, new Vector2(-38, 66), new Vector2(432, 59), 40, ready ? FlightSun : Cream, true);
            tLbl.font = _flightFont;
            tLbl.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(tLbl, PlumInk, 2);
            var dLbl = Label("Detalle", card, detail,
                new Vector2(-38, 4), new Vector2(432, 72), 28, Parchment);
            dLbl.alignment = TextAnchor.MiddleLeft;
            var rLbl = Label("Premio", card, rewardText, new Vector2(-38, -54), new Vector2(432, 46), 27, Mint, true);
            rLbl.alignment = TextAnchor.MiddleLeft;

            // Progress rail
            var rail = Rect("BarraProgreso", card, new Vector2(-38, -84), new Vector2(432, 14));
            AddArt(rail, null, new Color32(22, 18, 42, 235));
            var fill = Rect("RellenoProgreso", rail, new Vector2(-214, 0), new Vector2(428, 10));
            fill.pivot = new Vector2(0f, 0.5f);
            fill.localScale = new Vector3(Mathf.Clamp01((float)progress / Mathf.Max(1, target)), 1f, 1f);
            AddArt(fill, null, claimed ? Mint : ready ? GoldStar : NovvinAqua);

            Label("Progreso numérico",card,$"{Mathf.Min(progress,target)} / {target}",new Vector2(318,56),new Vector2(241,54),32,ready ? FlightSun : NovvinAqua,true);
            if (!ready && !claimed)
            {
                MakeButton("Ir a " + btnName, card, new Vector2(318, -35), new Vector2(235, 96),
                    Moss, () => FollowMission(stop), out var go);
                go.text = stop switch
                {
                    MissionStop.Team => "Equipo", MissionStop.Orchard => "Huerto", MissionStop.Challenges => "Desafíos",
                    MissionStop.Events => "Eventos", MissionStop.Boutique => "Boutique", MissionStop.Mastery => "Maestría",
                    MissionStop.Modes => "Modos", _ => "Campaña"
                };
                go.fontSize = go.resizeTextMaxSize = 33;
                return;
            }
            var btn = MakeButton(btnName, card, new Vector2(318, -35), new Vector2(235, 96),
                ready ? Saffron : DeepTeal, onClaim, out var btnLbl);
            btn.interactable = ready;
            ApplyButtonSkin(btn, claimed ? "TabInactive" : "BtnGold", darkText: ready);
            btnLbl.text = claimed ? "Cobrado" : "Cobrar";
            btnLbl.fontSize = btnLbl.resizeTextMaxSize = 36;
        }

        private static string FormatMissionReward(MissionSpec m)
        {
            var parts = new List<string>(4);
            if (m.RewardGold > 0) parts.Add($"+{m.RewardGold} oro");
            if (m.RewardGems > 0) parts.Add($"+{m.RewardGems} gemas");
            if (m.RewardFruits > 0) parts.Add($"+{m.RewardFruits} frutas");
            if (m.RewardEssences > 0) parts.Add($"+{m.RewardEssences} esencias");
            if (m.RewardTickets > 0) parts.Add($"+{m.RewardTickets} semilla");
            if (m.RewardChest) parts.Add("+1 cofre");
            return string.Join(" · ", parts);
        }

        private void ClaimDailyMissionAction(int idx)
        {
            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;
            if (!MissionsAndAlbumCatalog.TryClaimDailyMission(_profile, UtcDay(), idx)) return;
            _economy.permanentGold = _profile.gold;
            _economy.gems = _profile.gems;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_achievement_unlock", 0.92f, 0.04f);
            RebuildMissionsList();
            RefreshLobbyMissionsBadge();
            RefreshHud();
        }

        private void ClaimWeeklyMissionAction(int idx)
        {
            _profile.gold = _economy.permanentGold;
            _profile.gems = _economy.gems;
            if (!MissionsAndAlbumCatalog.TryClaimWeeklyMission(_profile, UtcDay(), idx)) return;
            _economy.permanentGold = _profile.gold;
            _economy.gems = _profile.gems;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_achievement_unlock", 0.92f, 0.04f);
            RebuildMissionsList();
            RefreshLobbyMissionsBadge();
            RefreshHud();
        }

        private void ClaimAchievementAction(string id)
        {
            _profile.gems = _economy.gems;
            if (!MissionsAndAlbumCatalog.TryClaimAchievement(_profile, _catalogOrder, id)) return;
            _economy.gems = _profile.gems;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_achievement_unlock", 0.95f, 0.04f);
            RebuildMissionsList();
            RefreshLobbyMissionsBadge();
            RefreshHud();
        }

        internal void RefreshLobbyMissionsBadge()
        {
            if (_lobbyMissionsBtnLabel == null || _profile == null) return;
            int ready = MissionsAndAlbumCatalog.TotalClaimableCount(_profile, _catalogOrder, UtcDay());
            _readyCount.text = ready.ToString();
            _readyCount.transform.parent.gameObject.SetActive(ready > 0);
        }

        // Gameplay progression hooks for Missions & Achievements
        private void RecordMissionMerge()
        {
            if (_profile == null) return;
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            _profile.commercial.dailyMerges++;
            _profile.commercial.totalMerges++;
        }

        private void RecordMissionKill(bool isBoss)
        {
            if (_profile == null) return;
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            _profile.commercial.dailyKills++;
            if (isBoss) _profile.commercial.totalBossKills++;
        }

        private void RecordMissionBattleFinished(bool won)
        {
            if (_profile == null) return;
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            _profile.commercial.dailyGames++;
            if (won) _profile.commercial.weeklyWins++;
            RefreshLobbyMissionsBadge();
        }

        private void RecordMissionUpgrade()
        {
            if (_profile == null) return;
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            _profile.commercial.weeklyUpgrades++;
            RefreshLobbyMissionsBadge();
        }

        internal void RecordMissionMinigameWin(int minigameIndex)
        {
            if (_profile == null) return;
            MissionsAndAlbumCatalog.RollCounters(_profile, UtcDay());
            _profile.commercial.dailyGames++;
            _profile.commercial.totalMinigameWins++;
            if (minigameIndex >= 0 && minigameIndex < 16)
                _profile.commercial.weeklyMinigamesMask |= 1 << minigameIndex;
            RefreshLobbyMissionsBadge();
        }

        // ============================================================
        // COLLECTION ALBUM (5 SETS) + SIDE-BY-SIDE HERO COMPARATOR
        // ============================================================

        private void CreateCollectionAlbumAndComparator()
        {
            if (_collectionPanel != null)
            {
                // Compact Album, Compare & Upgrade Inspector buttons inside Collection top bar (y=492, below _campTabs y=566, above Vitrina y=310!)
                var albumBtn = MakeButton("Abrir álbum colección", _collectionPanel, new Vector2(-312, 492), new Vector2(296, 54),
                    Saffron, OpenCollectionAlbum, out var albLbl);
                albLbl.text = "Álbum (5) ★";
                albLbl.fontSize = albLbl.resizeTextMaxSize = 24;

                var cmpBtn = MakeButton("Comparar héroes colección", _collectionPanel, new Vector2(0, 492), new Vector2(296, 54),
                    DeepTeal, OpenHeroComparator, out var cmpLbl);
                cmpLbl.text = "Comparar Héroes";
                cmpLbl.fontSize = cmpLbl.resizeTextMaxSize = 24;

                var inspBtn = MakeButton("Inspector mejora colección", _collectionPanel, new Vector2(312, 492), new Vector2(296, 54),
                    Moss, () => OpenHeroUpgradePreviewModal(_collectionSelectedId), out var inspLbl);
                inspLbl.text = "Mejorar / Vista Previa";
                inspLbl.fontSize = inspLbl.resizeTextMaxSize = 23;
            }

            // 1. Collection Album Panel
            _albumPanel = FullHubPage("Álbum de Colección");
            var aHead = Rect("Cabecera álbum", _albumPanel, new Vector2(0, 818), new Vector2(1040, 152));
            PinPortraitEdge(aHead, upper: true);
            var aTitle = Label("Título álbum", aHead, "Álbum de Colección", new Vector2(-60, 26), new Vector2(820, 74), 52, GoldStar, true);
            aTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(aTitle, PlumInk, 3);
            _albumSummaryLabel = Label("Resumen álbum", aHead, "", new Vector2(-60, -34), new Vector2(820, 42), 26, NovvinAqua, true);
            _albumSummaryLabel.alignment = TextAnchor.MiddleLeft;
            AddClose("Cerrar álbum", aHead, 446, 12, () => _albumPanel.gameObject.SetActive(false));

            var aHost = Rect("Contenedor álbum", _albumPanel, new Vector2(0, -60), new Vector2(990, 1340));
            StretchPortraitBand(aHost, 200f, 64f);
            _albumListContent = VerticalHubList(aHost, "Lista álbum", Vector2.zero, new Vector2(980, 1320), 1520f);
            var aScroll = (RectTransform)_albumListContent.parent;
            aScroll.anchorMin = Vector2.zero;
            aScroll.anchorMax = Vector2.one;
            aScroll.offsetMin = Vector2.zero;
            aScroll.offsetMax = Vector2.zero;
            _albumPanel.gameObject.SetActive(false);

            // 2. Side-by-Side Hero Comparator Modal
            _comparePanel = HubPanel("Comparador de héroes", out var shell, 1140f);
            AddClose("Cerrar comparador", shell, 428, 504, () => _comparePanel.gameObject.SetActive(false));
            var cTitle = Label("Título comparador", shell, "Comparar Combatientes", new Vector2(-42, 504), new Vector2(780, 76), 46, GoldStar, true);
            cTitle.alignment = TextAnchor.MiddleLeft;
            AddLabelOutline(cTitle, PlumInk, 3);

            var cardA = HubCard("HeroeA", shell, new Vector2(-232, 130), new Vector2(436, 560), HubSlate, NovvinAqua);
            _compareArtA = AddArt(Rect("RetratoA", cardA, new Vector2(0, 146), Vector2.one * 206f), null, Color.white);
            _compareArtA.preserveAspect = true;
            _compareNameA = Label("NombreA", cardA, "", new Vector2(0, 12), new Vector2(396, 62), 30, GoldStar, true);
            AddLabelOutline(_compareNameA, PlumInk, 2);
            _compareStatsA = Label("StatsA", cardA, "", new Vector2(0, -138), new Vector2(396, 232), 25, Cream);

            var cardB = HubCard("HeroeB", shell, new Vector2(232, 130), new Vector2(436, 560), HubSlate, HubAmber);
            _compareArtB = AddArt(Rect("RetratoB", cardB, new Vector2(0, 146), Vector2.one * 206f), null, Color.white);
            _compareArtB.preserveAspect = true;
            _compareNameB = Label("NombreB", cardB, "", new Vector2(0, 12), new Vector2(396, 62), 30, GoldStar, true);
            AddLabelOutline(_compareNameB, PlumInk, 2);
            _compareStatsB = Label("StatsB", cardB, "", new Vector2(0, -138), new Vector2(396, 232), 25, Cream);

            _compareVerdict = Label("Veredicto comparación", shell, "", new Vector2(0, -234), new Vector2(880, 120), 27, Mint, true);

            MakeButton("Comparar anterior B", shell, new Vector2(-232, -390), new Vector2(416, 86),
                DeepTeal, () => CycleCompareHero(-1), out var prevLbl);
            prevLbl.text = "◀ Héroe anterior";
            prevLbl.fontSize = prevLbl.resizeTextMaxSize = 27;

            MakeButton("Comparar siguiente B", shell, new Vector2(232, -390), new Vector2(416, 86),
                Saffron, () => CycleCompareHero(1), out var nextLbl);
            nextLbl.text = "Siguiente héroe ▶";
            nextLbl.fontSize = nextLbl.resizeTextMaxSize = 27;
        }

        internal void OpenCollectionAlbum()
        {
            if (_playing || _albumPanel == null) return;
            RebuildAlbumList();
            _albumPanel.SetAsLastSibling();
            _albumPanel.gameObject.SetActive(true);
        }

        private void RebuildAlbumList()
        {
            for (int i = 0; i < _albumSpawnedRows.Count; i++)
                if (_albumSpawnedRows[i] != null) Destroy(_albumSpawnedRows[i]);
            _albumSpawnedRows.Clear();

            int ownedTotal = 0;
            for (int i = 0; i < _catalogOrder.Count; i++)
                if (IsUnitUnlocked(_catalogOrder[i])) ownedTotal++;
            _albumSummaryLabel.text = $"Descubiertos: {ownedTotal}/{_catalogOrder.Count} · Sets cobrados: {_profile.commercial.claimedAlbumSets.Count}/{MissionsAndAlbumCatalog.AlbumSets.Length}";

            _albumListContent.sizeDelta = new Vector2(_albumListContent.sizeDelta.x, MissionsAndAlbumCatalog.AlbumSets.Length * 290f + 40f);
            for (int i = 0; i < MissionsAndAlbumCatalog.AlbumSets.Length; i++)
            {
                var set = MissionsAndAlbumCatalog.AlbumSets[i];
                string capturedId = set.Id;
                int have = MissionsAndAlbumCatalog.AlbumSetProgress(_profile, _catalogOrder, set);
                bool claimed = _profile.commercial.claimedAlbumSets.Contains(set.Id);
                bool ready = !claimed && have >= set.UnitIds.Length;

                float y = -142f - i * 286f;
                var card = HubCard("AlbumSet_" + set.Id, _albumListContent, new Vector2(0, y), new Vector2(944, 268),
                    HubSlate, ready ? HubAmber : HubAccent);
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0, y);
                _albumSpawnedRows.Add(card.gameObject);

                var sTitle = Label("TituloSet", card, $"{set.Title}  ({have}/{set.UnitIds.Length})",
                    new Vector2(-132, 92), new Vector2(620, 46), 32, GoldStar, true);
                sTitle.alignment = TextAnchor.MiddleLeft;
                AddLabelOutline(sTitle, PlumInk, 2);

                string rew = $"+{set.RewardGems} gemas" +
                    (set.RewardFruits > 0 ? $" · +{set.RewardFruits} frutas" : "") +
                    (set.RewardEssences > 0 ? $" · +{set.RewardEssences} esenc." : "") +
                    (set.RewardChest ? " · +1 cofre" : "");
                var rLbl = Label("PremioSet", card, "Recompensa: " + rew, new Vector2(-132, 48), new Vector2(620, 36), 24, Mint, true);
                rLbl.alignment = TextAnchor.MiddleLeft;

                // 4 unit portraits
                for (int u = 0; u < set.UnitIds.Length; u++)
                {
                    string uid = set.UnitIds[u];
                    bool uOwned = _catalog.TryGetValue(uid, out var ue) && IsUnitUnlocked(ue);
                    var p = AddArt(Rect("Miembro_" + u, card, new Vector2(-366 + u * 144, -44), Vector2.one * 114f),
                        HeroPortrait(uid), uOwned ? Color.white : new Color(0.32f, 0.36f, 0.44f, 0.72f));
                    p.preserveAspect = true;
                    var uLbl = Label("NomMiembro", card, ShortHeroName(uid), new Vector2(-366 + u * 144, -110), new Vector2(132, 26), 18,
                        uOwned ? Cream : Parchment, true);
                }

                var btn = MakeButton("CobrarAlbum_" + set.Id, card, new Vector2(320, -14), new Vector2(246, 92),
                    ready ? Saffron : DeepTeal, () => ClaimAlbumSetAction(capturedId), out var btnLbl);
                btn.interactable = ready;
                ApplyButtonSkin(btn, claimed ? "BtnJade" : ready ? "BtnGold" : "TabInactive",
                    ready || claimed ? Color.white : new Color32(180, 184, 210, 220), darkText: ready);
                btnLbl.text = claimed ? "Cobrado ✓" : ready ? "Cobrar Set" : $"{have}/{set.UnitIds.Length}";
                btnLbl.fontSize = btnLbl.resizeTextMaxSize = 27;
            }
        }

        private void ClaimAlbumSetAction(string setId)
        {
            _profile.gems = _economy.gems;
            if (!MissionsAndAlbumCatalog.TryClaimAlbumSet(_profile, _catalogOrder, setId)) return;
            _economy.gems = _profile.gems;
            SaveProfile();
            _audioManager?.PlaySfx("sfx_achievement_unlock", 0.95f, 0.04f);
            RebuildAlbumList();
            RefreshHud();
        }

        internal void OpenHeroComparator()
        {
            if (_playing || _comparePanel == null || _catalogOrder.Count < 2) return;
            int idxA = _catalogOrder.FindIndex(u => u.unit_id == _collectionSelectedId);
            if (idxA < 0) idxA = 0;
            if (_compareIndexB == idxA || _compareIndexB < 0 || _compareIndexB >= _catalogOrder.Count)
                _compareIndexB = (idxA + 1) % _catalogOrder.Count;
            RefreshHeroComparator();
            _comparePanel.SetAsLastSibling();
            _comparePanel.gameObject.SetActive(true);
        }

        private void CycleCompareHero(int delta)
        {
            if (_catalogOrder.Count < 2) return;
            int idxA = _catalogOrder.FindIndex(u => u.unit_id == _collectionSelectedId);
            _compareIndexB = (_compareIndexB + delta + _catalogOrder.Count) % _catalogOrder.Count;
            if (_compareIndexB == idxA)
                _compareIndexB = (_compareIndexB + delta + _catalogOrder.Count) % _catalogOrder.Count;
            RefreshHeroComparator();
        }

        private void RefreshHeroComparator()
        {
            if (!_catalog.TryGetValue(_collectionSelectedId, out var a)) a = _catalogOrder[0];
            var b = _catalogOrder[Mathf.Clamp(_compareIndexB, 0, _catalogOrder.Count - 1)];

            _compareArtA.texture = HeroPortrait(a.unit_id);
            _compareArtB.texture = HeroPortrait(b.unit_id);
            _compareNameA.text = $"{ShortHeroName(a.unit_id)}\n({RarityEs(a.rarity)})";
            _compareNameB.text = $"{ShortHeroName(b.unit_id)}\n({RarityEs(b.rarity)})";

            float dpsA = ComputeEffectiveDps(a);
            float dpsB = ComputeEffectiveDps(b);
            _compareStatsA.text = FormatCompareStats(a, dpsA);
            _compareStatsB.text = FormatCompareStats(b, dpsB);

            float deltaPct = dpsB > 0.01f ? ((dpsA - dpsB) / dpsB) * 100f : 0f;
            string elemA = BattleElements.DisplayName(BattleElements.ForAbility(a.CombatAbility));
            string elemB = BattleElements.DisplayName(BattleElements.ForAbility(b.CombatAbility));
            _compareVerdict.text = $"Comparativa DPS efectivo: {ShortHeroName(a.unit_id)} ({dpsA:0.0}/s · {elemA}) vs {ShortHeroName(b.unit_id)} ({dpsB:0.0}/s · {elemB})\n" +
                (Mathf.Abs(deltaPct) < 2f ? "Daño base equilibrado · Elige por elemento y sinergia de tablero."
                    : deltaPct > 0f ? $"{ShortHeroName(a.unit_id)} aporta +{deltaPct:0}% DPS directo · Combínalos para sinergia."
                    : $"{ShortHeroName(b.unit_id)} aporta +{-deltaPct:0}% DPS directo · Combínalos para sinergia.");
        }

        private float ComputeEffectiveDps(UnitCatalogEntry u)
        {
            int lv = PlayerProgression.Level(_profile, u.unit_id);
            int evo = PlayerProgression.EvolutionStage(_profile, u.unit_id);
            float dmg = u.base_damage * PlayerProgression.TotalPowerMultiplier(lv, evo);
            float interval = Mathf.Max(0.25f, u.attack_interval > 0 ? u.attack_interval : 1.0f);
            return dmg / interval;
        }

        private string FormatCompareStats(UnitCatalogEntry u, float dps)
        {
            int lv = PlayerProgression.Level(_profile, u.unit_id);
            int evo = PlayerProgression.EvolutionStage(_profile, u.unit_id);
            string elem = BattleElements.DisplayName(BattleElements.ForAbility(u.CombatAbility));
            string role = u.CombatAbility switch
            {
                "capi_archer" => "Precisión / Jefes",
                "capi_pyro" => "Área / Quemadura",
                "capi_frost" => "Control / Escarcha",
                "capi_wind_totem" => "Apoyo Velocidad",
                "capi_alchemist" => "Economía Maná",
                "capi_lightning" => "Rayo en Cadena",
                "capi_seismic_golem" => "Aturdimiento / Grieta",
                "capi_solar_valkyrie" => "Ejecución Crítica",
                _ => "Defensor"
            };
            return $"Rol: {role}\nElemento: {elem}\nNivel {lv} · Evo {EvolutionStageRoman(evo)}\n" +
                   $"Daño: {u.base_damage:0} · DPS: {dps:0.0}/s\nCadencia: {u.attack_interval:0.00}s · Alc.: {u.attack_range:0.0}";
        }
    }
}
