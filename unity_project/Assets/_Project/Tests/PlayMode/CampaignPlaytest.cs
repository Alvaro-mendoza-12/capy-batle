using System;
using System.Linq;
using System.Collections.Generic;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CapyMergeDefense.Tests.PlayMode
{
    public sealed class CampaignPlaytest
    {
        private GameObject _root;
        private PortraitMatch _game;
        private MergeGridManager _grid;
        private EconomyAndOfflineManager _economy;
        private WaveSpawnerAndPath _wave;
        private SaveAndBackendSyncService _save;
        private string _storageKey;
        private Random.State _randomState;

        [SetUp]
        public void SetUp()
        {
            _randomState = Random.state;
            _root = new GameObject("Campaign QA");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _storageKey = "CAPY_QA_" + Guid.NewGuid().ToString("N");
            _save.StorageKey = _storageKey;
            _game = _root.AddComponent<PortraitMatch>();
            _grid = _root.GetComponent<MergeGridManager>();
            _economy = _root.GetComponent<EconomyAndOfflineManager>();
            _wave = _root.GetComponent<WaveSpawnerAndPath>();
            _root.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            PlayerPrefs.DeleteKey(_storageKey);
            PlayerPrefs.DeleteKey(_storageKey + "_backup");
            Random.state = _randomState;
        }

        [Test]
        public void FloodKeepsItsDailyRewardAfterClosingTheResults()
        {
            Random.InitState(61);
            for (int run = 0; run < 2; run++)
            {
                Press("Eventos");
                Press("Jugar crecida");
                Assert.AreEqual(45, _economy.currentMana);
                Assert.AreEqual(0, _grid.OccupiedCount, "Flood must start with zero auto-deployed units.");
                for (int step = 0; step < 3600 && _game.IsPlaying; step++)
                {
                    if (step % 8 == 0) PlayTurn();
                    _game.AdvanceMatch(.05f);
                }
                Assert.IsFalse(_game.IsPlaying, "Flood never ended.");
                Assert.IsTrue(_game.LastMatchWon, $"Flood lost at wave {_wave.currentWave}.");
                Assert.AreEqual(4, _wave.currentWave);
                var profile = _save.LoadLocal();
                Assert.Greater(profile.floodRewardDay, 0);
                Assert.AreEqual(1, profile.chapter);
                long waveGold = Enumerable.Range(0, 4).Sum(w => Mathf.FloorToInt(14f * Mathf.Pow(1.11f, w)));
                Assert.AreEqual(waveGold * (run + 1) + 220, profile.gold);
                Press("Cerrar resultado");
            }
        }

        [Test]
        public void TowersSpawnOnSeparateLanesAndCoopAidHasACooldown()
        {
            Press("Batallas");
            Press("Elegir desafíos");
            Press("Jugar coop. local");
            Assert.AreEqual(0, _game.SpawnLane(1, 0));
            Assert.AreEqual(1, _game.SpawnLane(1, 1));
            Assert.AreEqual(1, _game.SpawnLane(2, 0));
            float mana = _economy.currentMana;
            Assert.IsTrue(_game.RequestCoopAid());
            Assert.IsFalse(_game.RequestCoopAid());
            Assert.AreEqual(mana + 13, _economy.currentMana);
            for (int step = 0; step < 140; step++) _game.AdvanceMatch(.05f);
            var enemies = _root.GetComponentsInChildren<EnemyEntity>();
            Assert.IsTrue(enemies.Any(enemy => enemy.Lane == 0 && enemy.transform.position.x < 0));
            Assert.IsTrue(enemies.Any(enemy => enemy.Lane == 1 && enemy.transform.position.x > 0));
            for (int step = 0; step < 160 && _game.TowerLife(0) == 5; step++) _game.AdvanceMatch(.05f);
            Assert.AreEqual(4, _game.TowerLife(0));
            Assert.AreEqual(5, _game.TowerLife(1));
        }

        [Test]
        public void ArcherReleasesDamageOnlyAfterDrawingTheBow()
        {
            var attacker = new GameObject("Archery timing");
            var victim = new GameObject("Archery target");
            try
            {
                var combat = attacker.AddComponent<UnitCombatController>();
                combat.Configure(new GridUnitInstance { unitId = "capi_archer", rank = 1 }, null);
                combat.AnimateBow = true;
                EnemyEntity enemy = victim.AddComponent<EnemyEntity>();
                enemy.Initialize(_wave.waypoints, 100, 1, false);
                victim.transform.position = Vector3.right;
                var targets = new System.Collections.Generic.List<EnemyEntity> { enemy };
                combat.TickCombat(.05f, targets, null);
                Assert.IsTrue(combat.DrawingBow);
                combat.TickCombat(.12f, targets, null);
                Assert.Greater(combat.BowDrawFraction, 0);
                Assert.AreEqual(100, enemy.currentHp);
                combat.TickCombat(.15f, targets, null);
                Assert.IsFalse(combat.DrawingBow);
                Assert.Less(enemy.currentHp, 100);
            }
            finally
            {
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(victim);
            }
        }

        [Test]
        public void TwoTapsFuseOpeningPairAndPauseStopsCombat()
        {
            StartCampaign();
            Press("Invocar");
            Press("Invocar");
            Assert.AreEqual(0f, _economy.currentMana);
            Assert.IsTrue(_grid.CanMerge(0, 1));
            Tap(0);
            Tap(1);
            Assert.IsNull(_grid.GetUnitAt(0));
            Assert.AreEqual(2, _grid.GetUnitAt(1).rank);

            Press("Pausa");
            for (int i = 0; i < 1000; i++) _game.AdvanceMatch(0.05f);
            Assert.AreEqual(10, _wave.crystalLives);
            Assert.AreEqual(0, _root.GetComponentsInChildren<EnemyEntity>(true).Length);
            Press("Continuar");
            for (int i = 0; i < 100; i++) _game.AdvanceMatch(0.05f);
            Assert.Greater(_root.GetComponentsInChildren<EnemyEntity>(true).Length, 0);
        }

        [Test]
        public void ASecondRankFireCapiCanDefendFromTheInnerStone()
        {
            var profile = _save.LoadLocal();
            profile.journey.adopted.Add("capi_pyro");
            _save.SaveLocal(profile);
            _game.SendMessage("LoadProfile");
            Press("Batallas");
            Press("Elegir desafíos");
            Press("Jugar horda");
            Assert.IsTrue(_grid.TrySpawnUnit(2, out var fireCapi, true, "capi_pyro"));
            Assert.AreEqual("capi_pyro", fireCapi.unitId);
            Tap(0);
            Tap(4);
            Assert.AreSame(fireCapi, _grid.GetUnitAt(4));
            float startMana = _economy.currentMana;
            for (int step = 0; step < 500 && _game.IsPlaying && _economy.currentMana <= startMana; step++)
                _game.AdvanceMatch(.05f);
            Assert.Greater(_economy.currentMana, startMana);
        }

        [Test]
        public void ThreatsAppearGraduallyAndSurvivePooling()
        {
            Assert.AreEqual(PortraitMatch.EnemyKind.Bandit, PortraitMatch.SelectEnemy(1, 3, false));
            Assert.AreEqual(PortraitMatch.EnemyKind.Scout, PortraitMatch.SelectEnemy(2, 3, false));
            Assert.AreEqual(PortraitMatch.EnemyKind.Tank, PortraitMatch.SelectEnemy(3, 2, false));
            Assert.AreEqual(PortraitMatch.EnemyKind.Flyer, PortraitMatch.SelectEnemy(4, 4, false));
            Assert.AreEqual(PortraitMatch.EnemyKind.Slinger, PortraitMatch.SelectEnemy(5, 6, false));
            Assert.AreEqual(PortraitMatch.EnemyKind.Elite, PortraitMatch.SelectEnemy(7, 9, false));
            Assert.AreEqual(PortraitMatch.EnemyKind.Queen, PortraitMatch.SelectEnemy(10, 9, true));

            var encounter = new GameObject("Enemigo QA").AddComponent<EnemyEntity>();
            try
            {
                encounter.Initialize(_wave.waypoints, 40, 1, false);
                encounter.stunResistance = .6f;
                encounter.ApplyStun(2);
                Assert.AreEqual(.8f, encounter.stunTimer, .01f);
                encounter.crystalDamage = 2;
                _wave.HandleEnemyReachedCrystal(encounter);
                Assert.AreEqual(8, _wave.crystalLives);
                encounter.Initialize(_wave.waypoints, 60, 1, false);
                encounter.ApplyStun(2);
                Assert.AreEqual(2f, encounter.stunTimer);
                Assert.AreEqual(1, encounter.crystalDamage);
            }
            finally { Object.DestroyImmediate(encounter.gameObject); }
        }

        [Test]
        public void ASlowStartupFrameKeepsTheStudioLogoVisible()
        {
            CanvasGroup intro = _root.GetComponentsInChildren<CanvasGroup>().Single(group => group.name == "Presentación del estudio");
            _game.AdvanceIntro(4);
            Assert.IsTrue(intro.gameObject.activeSelf);
            Assert.AreEqual(1f, intro.alpha);
            for (int i = 0; i < 30; i++) _game.AdvanceIntro(.1f);
            Assert.IsFalse(intro.gameObject.activeSelf);
            Assert.IsFalse(_game.IsPlaying);
        }

        [Test]
        public void ThermalPulseHitsNearbyEnemiesAndStopsDuringPause()
        {
            StartCampaign();
            for (int step = 0; step < 100 && _root.GetComponentsInChildren<EnemyEntity>().Length == 0; step++) _game.AdvanceMatch(.05f);
            var enemy = _root.GetComponentsInChildren<EnemyEntity>().First();
            float health = enemy.currentHp;
            Vector2 position = enemy.transform.localPosition;
            Press("Pulso termal");
            Press("Pausa");
            Assert.IsFalse(_game.CastPulse(position));
            Press("Continuar");
            Press("Pulso termal");
            Assert.IsTrue(_game.CastPulse(position));
            Assert.Less(enemy.currentHp, health);
            Assert.Greater(enemy.stunTimer, 1);
            Assert.IsFalse(_game.CastPulse(position));
        }

        [Test]
        public void HordeRecordAndDailyRewardPersistWithoutAdvancingCampaign()
        {
            Random.InitState(71);
            Press("Batallas");
            Press("Elegir desafíos");
            Press("Jugar horda");
            for (int step = 0; step < 2200 && _wave.currentWave < 3 && _game.IsPlaying; step++)
            {
                if (step % 8 == 0) PlayTurn();
                _game.AdvanceMatch(.05f);
            }
            Assert.AreEqual(3, _wave.currentWave);
            Press("Pausa");
            Press("Volver al refugio");
            Assert.AreEqual(2, _save.LoadLocal().hordeRecord);
            Assert.AreEqual(1, _save.LoadLocal().chapter);
            Assert.AreEqual(0, _save.LoadLocal().gems);
            Press("Cerrar resultado");

            for (int match = 0; match < 3; match++)
            {
                StartCampaign();
                Press("Invocar");
                Press("Invocar");
                Tap(0);
                Tap(1);
                Press("Pausa");
                Press("Volver al refugio");
                Press("Cerrar resultado");
            }
            Press("Eventos");
            long gold = _save.LoadLocal().gold;
            Press("Cobrar festival");
            Assert.AreEqual(gold + 180, _save.LoadLocal().gold);
            Assert.IsTrue(_save.LoadLocal().festivalClaimed);
            Press("Cobrar festival");
            Assert.AreEqual(gold + 180, _save.LoadLocal().gold);
        }

        [Test]
        public void DragAndDropFusesIntoTheCellUnderThePointer()
        {
            StartCampaign();
            Press("Invocar");
            Press("Invocar");
            var cells = _root.GetComponentsInChildren<DragDropUnitController>();
            var source = cells.Single(cell => cell.slotIndex == 0);
            var target = cells.Single(cell => cell.slotIndex == 1);
            var empty = cells.Single(cell => cell.slotIndex == 2);
            var mergeBadge = DropBadge(target);
            var moveBadge = DropBadge(empty);
            var pointer = new PointerEventData(EventSystem.current)
            {
                pointerId = 42,
                position = RectTransformUtility.WorldToScreenPoint(null, source.transform.position)
            };
            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.beginDragHandler);
            Assert.IsFalse(DropBadge(source).gameObject.activeSelf);
            Assert.IsTrue(mergeBadge.gameObject.activeInHierarchy);
            Assert.AreEqual("FUSIÓN", mergeBadge.text);
            Assert.IsTrue(moveBadge.gameObject.activeInHierarchy);
            Assert.AreEqual("MOVER", moveBadge.text);
            Assert.IsFalse(mergeBadge.raycastTarget);
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, target.transform.position);
            pointer.pointerCurrentRaycast = new RaycastResult { gameObject = target.gameObject };
            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.dragHandler);
            Assert.AreEqual("FUSIÓN R2", mergeBadge.text);
            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.endDragHandler);
            Assert.IsFalse(mergeBadge.gameObject.activeSelf);
            Assert.IsFalse(moveBadge.gameObject.activeSelf);
            Assert.IsNull(_grid.GetUnitAt(0));
            Assert.AreEqual(2, _grid.GetUnitAt(1).rank);
        }

        [Test]
        public void PausingDragClearsGuideAndIgnoresOldReleaseAfterResume()
        {
            StartCampaign();
            Press("Invocar");
            var cells = _root.GetComponentsInChildren<DragDropUnitController>();
            var source = cells.Single(cell => cell.slotIndex == 0);
            var target = cells.Single(cell => cell.slotIndex == 1);
            var unit = _grid.GetUnitAt(0);
            var pointer = new PointerEventData(EventSystem.current)
            {
                pointerId = 41,
                position = RectTransformUtility.WorldToScreenPoint(null, source.transform.position),
                pointerCurrentRaycast = new RaycastResult { gameObject = target.gameObject }
            };

            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.beginDragHandler);
            Assert.IsTrue(DropBadge(target).gameObject.activeInHierarchy);
            Press("Pausa");
            Assert.IsFalse(DropBadge(target).gameObject.activeSelf);
            Press("Continuar");
            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.endDragHandler);
            Assert.AreSame(unit, _grid.GetUnitAt(0));
            Assert.IsNull(_grid.GetUnitAt(1));

            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.beginDragHandler);
            Assert.IsTrue(DropBadge(target).gameObject.activeInHierarchy);
            ExecuteEvents.Execute(source.gameObject, pointer, ExecuteEvents.endDragHandler);
            Assert.IsFalse(DropBadge(target).gameObject.activeSelf);
            Assert.AreSame(unit, _grid.GetUnitAt(1));
        }

        private static Text DropBadge(DragDropUnitController cell) =>
            cell.GetComponentsInChildren<Text>(true).Single(label => label.name == "Acción al soltar");

        [TestCase(42)]
        [TestCase(61)]
        [TestCase(80)]
        public void AfterTheFirstFusionThePlayerCanAffordAnotherSummon(int seed)
        {
            Random.InitState(seed);
            StartCampaign();
            Press("Invocar");
            Press("Invocar");
            Tap(0);
            Tap(1);
            Assert.AreEqual(0, _economy.currentMana);
            for (int step = 0; step < 1000 && _game.IsPlaying &&
                 _economy.currentMana < _economy.GetNextSummonManaCost(); step++)
                _game.AdvanceMatch(0.05f);
            Assert.IsTrue(_game.IsPlaying);
            Assert.GreaterOrEqual(_economy.currentMana, _economy.GetNextSummonManaCost());
        }

        [Test]
        public void FiftyDefeatsAndRestartsReuseTheEnemyPool()
        {
            var returningProfile = _save.LoadLocal();
            returningProfile.starterPending = false;
            _save.SaveLocal(returningProfile);
            _game.SendMessage("LoadProfile");
            int firstPoolSize = 0;
            for (int run = 0; run < 50; run++)
            {
                StartCampaign();
                for (int step = 0; step < 2200 && _game.IsPlaying; step++) _game.AdvanceMatch(0.05f);
                Assert.IsFalse(_game.IsPlaying, $"Round {run + 1} never ended.");
                Assert.AreEqual(0, _wave.crystalLives);
                Assert.AreEqual(0, _root.GetComponentsInChildren<EnemyEntity>().Length);
                int pool = _root.GetComponentsInChildren<EnemyEntity>(true).Length;
                if (run == 0) firstPoolSize = pool;
                Assert.AreEqual(firstPoolSize, pool);
                Press("Cerrar resultado");
            }
            Assert.AreEqual(1, _save.LoadLocal().chapter);
        }

        [TestCase(12)]
        [TestCase(29)]
        [TestCase(61)]
        [TestCase(7)]
        [TestCase(101)]
        public void FullDefenseCanBeatTheBossAndPersistRewards(int seed)
        {
            Random.InitState(seed);
            StartCampaign();
            int step = 0;
            for (; step < 9500 && _game.IsPlaying; step++)
            {
                if (step % 8 == 0) PlayTurn();
                _game.AdvanceMatch(0.05f);
            }

            Assert.IsFalse(_game.IsPlaying, "The campaign did not finish.");
            Assert.AreEqual(3, _wave.currentWave);
            Assert.Less(step * .05f, 70f);
            Assert.IsTrue(_game.LastMatchWon,
                $"Seed {seed} lost at wave {_wave.currentWave} with {_wave.crystalLives} lives and {_economy.summonsInMatch} summons.");
            Debug.Log($"[CapyQA] Seed {seed}: boss defeated in {step * .05f:F1} seconds over {_wave.currentWave} waves with {_wave.crystalLives} lives and {_economy.summonsInMatch} summons.");
            PlayerSavePayload saved = _save.LoadLocal();
            Assert.AreEqual(2, saved.chapter);
            Assert.AreEqual(0, saved.gems, "Victories reward gold, not premium currency.");
            Assert.Greater(saved.gold, 0L);
            Assert.IsTrue(saved.units.Any(unit => unit.fragments >= 2));
            Press("Cerrar resultado");
            Press("Equipo");
            Press("Santuario");
            Assert.IsFalse(SceneButton("Tirada").interactable);
            Assert.IsTrue(SceneButton("Canjear fragmento").interactable);
            Press("Canjear fragmento");
            Assert.AreEqual(0, _save.LoadLocal().gems);
            Assert.AreEqual(saved.units.Sum(unit => unit.fragments) + 1, _save.LoadLocal().units.Sum(unit => unit.fragments));
        }

        [Test]
        public void WaveCardsModeDeploysChosenCardAndAiCommanderPlaysAutonomously()
        {
            Random.InitState(42);
            Press("Batallas");
            Press("Jugar oleada");
            Assert.IsTrue(_game.IsWaveCardsMode);
            Assert.AreEqual(40f, _economy.currentMana, 0.01f);

            // Manual card selection & deployment into chosen slot 4
            _game.SelectHandCard(0);
            Assert.IsTrue(_game.TryDeploySelectedCardAt(4));
            Assert.IsNotNull(_grid.GetUnitAt(4));

            // Enable Direct AI Commander and simulate frontline wave combat
            Press("Comandante IA");
            Assert.IsTrue(_game.IsAiCommanderActive);
            for (int step = 0; step < 300 && _game.IsPlaying; step++)
                _game.AdvanceMatch(0.05f);

            // AI deployed additional cards and enemies advanced down frontline lanes
            int unitCount = Enumerable.Range(0, MergeGridManager.TotalSlots).Count(i => _grid.GetUnitAt(i) != null);
            Assert.GreaterOrEqual(unitCount, 2);
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");
        }

        [Test]
        public void BossRushAndCollectionAndFrameStripsAndAudioAreReady()
        {
            // Verify true frame-by-frame strips exist with multiple frames (not 1-frame static images)
            var lib = new CapyMergeDefense.Animation.FrameStripLibrary();
            var archer = lib.Get("capi_archer_attack");
            var mascotWalk = lib.Get("mascot_walk");
            var mascotSleep = lib.Get("mascot_sleep");
            var mascotPlay = lib.Get("mascot_play");
            var banditWalk = lib.Get("enemy_Bandit_walk");
            Assert.IsNotNull(archer);
            Assert.AreEqual(6, archer.FrameCount);
            Assert.IsNotNull(mascotWalk);
            Assert.AreEqual(4, mascotWalk.FrameCount);
            Assert.IsNotNull(mascotSleep);
            Assert.AreEqual(4, mascotSleep.FrameCount);
            Assert.IsNotNull(mascotPlay);
            Assert.AreEqual(4, mascotPlay.FrameCount);
            Assert.IsNotNull(banditWalk);
            Assert.AreEqual(4, banditWalk.FrameCount);

            // Verify studio WAV clips load cleanly
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/bgm_refuge"));
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/bgm_battle"));
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/amb_forest_stream"));
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/sfx_bow_shoot"));

            // Verify Ads readiness never fakes unconfigured rewarded ads
            Assert.IsFalse(AdsReadinessService.TryShowRewardedAd("rewarded_chest", null, out string reason));
            Assert.IsNotEmpty(reason);

            // Verify Collection tab opens cleanly and Boss Rush starts on a boss wave
            Press("Equipo");
            Press("Coleccion");
            Press("Cerrar refugio");
            Press("Batallas");
            Press("Elegir desafíos");
            Press("Jugar jefes");
            Assert.IsTrue(_game.IsBossRushMode);
            for (int step = 0; step < 260 && _game.IsPlaying; step++) _game.AdvanceMatch(0.05f);
            Assert.IsTrue(_root.GetComponentsInChildren<EnemyEntity>().Any(e => e.isBoss));
        }

        [Test]
        public void LegacyOpeningStarsSurviveTheShorterVersionOfTheRoute()
        {
            var saved = _save.LoadLocal();
            saved.chapter = 2;
            saved.journey.scores.Add(new StageScore { number = 1, waves = 10, stars = 3, bestSeconds = 236 });
            _save.SaveLocal(saved);
            _game.SendMessage("LoadProfile");
            Press("Ver niveles desde inicio");
            Press("Nivel de la ruta 1");
            Text info = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Desempeño");
            Assert.That(info.text, Does.Contain("3/3 oleadas"));
            Assert.That(info.text, Does.Not.Contain("3:56"));
            Assert.That(info.text, Does.Contain("3/3 estrellas"));

            var journey = _save.LoadLocal().journey;
            Assert.AreEqual(0, JourneyRules.RecordStage(journey, 1, 1, 2, 40, false));
            Assert.AreEqual(3, JourneyRules.Score(journey, 1).stars);
            Assert.AreEqual(2, JourneyRules.RecordStage(journey, 1, 3, 7, 49, true));
            Assert.AreEqual(3, JourneyRules.Score(journey, 1).stars);
            Assert.AreEqual(3, JourneyRules.Score(journey, 1).waves);
            Assert.AreEqual(49, JourneyRules.Score(journey, 1).bestSeconds);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CampaignTwoTowersChangesTheRulesAndPersistsTheCampaignOutcome(bool defend)
        {
            Random.InitState(73);
            var saved = _save.LoadLocal();
            saved.chapter = 12;
            _save.SaveLocal(saved);
            _game.SendMessage("LoadProfile");
            Press("Ver niveles desde inicio");

            Text info = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Desempeño");
            Assert.That(info.text, Does.Contain("Dos rutas"));
            Press("Jugar nivel del mapa");
            Assert.AreEqual(0, _game.SpawnLane(1, 0));
            Assert.AreEqual(1, _game.SpawnLane(1, 1));
            Assert.AreEqual(5, _game.TowerLife(0));
            Assert.AreEqual(5, _game.TowerLife(1));
            Assert.AreEqual(45f, _economy.currentMana);
            Assert.AreEqual(0, _grid.OccupiedCount);
            if (defend)
            {
                Press("Invocar");
                Press("Invocar");
                Tap(1);
                Tap(2);
                Assert.IsNotNull(_grid.GetUnitAt(0));
                Assert.IsNotNull(_grid.GetUnitAt(2));
            }
            for (int step = 0; step < 9600 && _game.IsPlaying; step++)
            {
                if (defend && step % 8 == 0)
                {
                    PlayTurn();
                    var enemy = _root.GetComponentsInChildren<EnemyEntity>()
                        .OrderByDescending(e => e.isBoss).ThenBy(e => e.transform.localPosition.y).FirstOrDefault();
                    if (enemy != null && SceneButton("Pulso termal").interactable)
                    {
                        Press("Pulso termal");
                        _game.CastPulse(enemy.transform.localPosition);
                    }
                }
                _game.AdvanceMatch(.05f);
            }
            Assert.IsFalse(_game.IsPlaying);
            Assert.AreEqual(defend, _game.LastMatchWon,
                $"Torres: {_game.TowerLife(0)}/{_game.TowerLife(1)} · Oleada {_wave.currentWave}.");
            var result = _save.LoadLocal();
            Assert.AreEqual(defend ? 13 : 12, result.chapter);
            if (defend) Assert.That(JourneyRules.Score(result.journey, 12).stars, Is.InRange(1, 3));
            else Assert.AreEqual(0, Mathf.Min(_game.TowerLife(0), _game.TowerLife(1)));
        }

        [Test]
        public void FormationSavesSixDefendersAndControlsInvocationsAndOpeningHand()
        {
            var save = _save.LoadLocal();
            save.chapter = 17;
            _save.SaveLocal(save);
            _game.SendMessage("LoadProfile");
            Press("Equipo");
            Assert.IsFalse(SceneButton("Alineación capi_solar_valkyrie").interactable);
            Press("Alineación capi_pyro");
            Press("Alineación capi_solar_valkyrie");
            var savedTeam = _save.LoadLocal().battleLineup;
            Assert.AreEqual(6, savedTeam.Count);
            Assert.Contains("capi_solar_valkyrie", savedTeam);
            Assert.IsFalse(savedTeam.Contains("capi_pyro"));
            Press("Cerrar refugio");
            _game.SendMessage("LoadProfile");
            StartCampaign();
            Press("Invocar");
            Press("Invocar");
            Assert.Contains(_grid.GetUnitAt(0).unitId, savedTeam);
            Assert.Contains(_grid.GetUnitAt(1).unitId, savedTeam);
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");
            Press("Batallas");
            Press("Jugar oleada");
            _game.SelectHandCard(0);
            Assert.IsTrue(_game.TryDeploySelectedCardAt(4));
            Assert.Contains(_grid.GetUnitAt(4).unitId, savedTeam);
        }

        [Test]
        public void FirstDefenseCanBeWonWithTwoArchersAndNoPermanentUpgrades()
        {
            Assert.IsTrue(_game.StartFirstPlayTutorial());
            Press("Jugar primera defensa");
            Press("Invocar");
            Press("Invocar");
            Tap(0);
            Tap(1);
            for (int i = 0; i < 120 && _root.GetComponentsInChildren<EnemyEntity>().Length == 0; i++) _game.AdvanceMatch(.05f);
            var enemy = _root.GetComponentsInChildren<EnemyEntity>().First();
            Press("Pulso termal");
            Assert.IsTrue(_game.CastPulse(enemy.transform.localPosition));
            int step = 0;
            for (; step < 3600 && _game.IsPlaying; step++)
            {
                if (step % 8 == 0 && _grid.OccupiedCount < 3 && SceneButton("Invocar").interactable)
                    Press("Invocar");
                _game.AdvanceMatch(.05f);
            }
            Assert.IsFalse(_game.IsPlaying);
            Assert.IsTrue(_game.LastMatchWon, $"Oleada {_wave.currentWave}, cristal {_wave.crystalLives}.");
            Assert.AreEqual(2, _save.LoadLocal().chapter);
            Assert.Less(step * .05f, 110f);
        }

        [Test]
        public void MarketOfferShowsItsBenefitsAndCanOpenTheFeaturedCharacter()
        {
            Press("Mercado");
            Press("Ver pack_welcome_099");
            var labels = _root.GetComponentsInChildren<Text>();
            Assert.IsTrue(labels.Any(text => text.text == "300 gemas"));
            Assert.IsTrue(labels.Any(text => text.text.Contains("de oro") && text.name == "Título del beneficio"));
            Press("Ver personaje del paquete");
            Assert.That(_root.GetComponentsInChildren<Text>().Single(text => text.name == "NombreHéroe").text, Does.Contain("Rayo"));
            Press("EtapaPip_3");
            Assert.That(_root.GetComponentsInChildren<Text>().Single(text => text.name == "EtapaEvolucion").text,
                Does.Contain("Vista previa").And.Contain("IV"));
            Assert.AreEqual(0, PlayerProgression.EvolutionStage(_save.LoadLocal(), "capi_lightning"));
            Press("Cerrar refugio");
            Press("Mercado");
            Press("Ver pass_noads_299");
            Assert.IsFalse(SceneButton("Ver personaje del paquete").gameObject.activeInHierarchy);
            Assert.IsFalse(SceneButton("Comprar paquete tienda").interactable);
            Assert.IsTrue(_root.GetComponentsInChildren<Text>().Any(text => text.text == "No disponible"));
        }

        private void PlayTurn()
        {
            int empty = _grid.FindFirstEmptySlot();
            if (empty < 0)
            {
                for (int left = 0; left < MergeGridManager.TotalSlots; left++)
                    for (int right = left + 1; right < MergeGridManager.TotalSlots; right++)
                        if (_grid.CanMerge(right, left))
                        {
                            Tap(right);
                            Tap(left);
                            return;
                        }
            }
            if (_economy.summonsInMatch >= 5 && _economy.NextUpgradeCost != 0 &&
                _economy.currentMana >= _economy.NextUpgradeCost + _economy.GetNextSummonManaCost())
                Press("Mejorar");
            if (empty >= 0 && _economy.currentMana >= _economy.GetNextSummonManaCost())
            {
                Press("Invocar");
                int[] priority = { 0, 2, 3, 5, 6, 8, 9, 11, 1, 4, 7, 10 };
                foreach (int target in priority)
                {
                    if (target == empty) break;
                    if (_grid.GetUnitAt(target) != null) continue;
                    Tap(empty);
                    Tap(target);
                    break;
                }
            }
        }

        [Test]
        public void ChestOpensWhenEmptyAndCreditsAPersistedRewardOnce()
        {
            Press("Cofre");
            Assert.IsTrue(SceneButton("Cerrar cofre").gameObject.activeInHierarchy);
            Assert.IsFalse(SceneButton("Recoger el cofre").interactable);
            Press("Cerrar cofre");

            var profile = _save.LoadLocal();
            profile.pendingOfflineGold = 240;
            profile.lastLogoutUnixUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _save.SaveLocal(profile);
            _game.SendMessage("LoadProfile");

            Press("Cofre");
            Assert.IsTrue(SceneButton("Recoger el cofre").interactable);
            Press("Recoger el cofre");
            Assert.AreEqual(240, _economy.permanentGold);
            Assert.IsFalse(SceneButton("Recoger el cofre").interactable);
            Press("Recoger el cofre");
            Assert.AreEqual(240, _economy.permanentGold);
            Assert.AreEqual(0, _save.LoadLocal().pendingOfflineGold);
        }

        [Test]
        public void CurrencyButtonsAndMarketReachFunctionalActions()
        {
            Press("Oro disponible");
            Press("Usar moneda");
            Assert.IsTrue(SceneButton("Cerrar refugio").gameObject.activeInHierarchy);
            Press("Inicio");
            Press("Gemas disponible");
            Press("Abrir Santuario desde gemas");
            Assert.IsTrue(SceneButton("Tirada").gameObject.activeInHierarchy);
            Press("Mercado");
            Press("Canjes del mercado");
            Assert.IsFalse(SceneButton("Canjear gemas").interactable);

            _economy.gems = 20;
            Press("Mercado");
            Press("Canjes del mercado");
            Press("Canjear gemas");
            Assert.AreEqual(0, _economy.gems);
            Assert.AreEqual(300, _economy.permanentGold);
            Assert.AreEqual(300, _save.LoadLocal().gold);
            Press("Canjear gemas");
            Assert.AreEqual(300, _economy.permanentGold);
        }

        [Test]
        public void CardModeDeploysAUnitAndSpawnsThroughThreeLanes()
        {
            Press("Batallas");
            Press("Jugar oleada");
            Assert.IsTrue(_game.IsWaveCardsMode);
            Assert.IsFalse(SceneButton("Invocar").gameObject.activeInHierarchy);
            float startingMana = _economy.currentMana;
            Press("Carta 1");
            Tap(0);
            Assert.IsNotNull(_grid.GetUnitAt(0));
            Assert.Less(_economy.currentMana, startingMana);
            Assert.AreEqual(3, Enumerable.Range(0, 3).Select(i => _game.SpawnLane(1, i)).Distinct().Count());
            _grid.ClearGrid();
            for (int i = 0; i < 67; i++) _game.AdvanceMatch(.10f);
            Assert.AreEqual(3, _root.GetComponentsInChildren<EnemyEntity>().Select(enemy => enemy.Lane).Distinct().Count());
        }

        [Test]
        public void DailyGiftPersistsAcrossAVisitAndCanOnlyBeClaimedOnce()
        {
            Press("Cofre");
            Assert.IsTrue(SceneButton("Recoger regalo diario").interactable);
            Press("Recoger regalo diario");
            Assert.AreEqual(75, _economy.permanentGold);
            Assert.Greater(_save.LoadLocal().lodgeChestDay, 0);
            Press("Cerrar cofre");
            Press("Cofre");
            Assert.IsFalse(SceneButton("Recoger regalo diario").interactable);
            Press("Recoger regalo diario");
            Assert.AreEqual(75, _save.LoadLocal().gold);
        }

        [Test]
        public void HouseTransitionUnlocksRedPandaAtChapterTwo()
        {
            Press("Entrar a la casa");
            for (int i = 0; i < 26; i++) _game.AnimateLodge(.1f, i * .1f);
            Assert.IsFalse(SceneButton("Jugar con el panda").interactable);
            Press("Salir de la casa");

            _economy.currentChapter = 2;
            Press("Entrar a la casa");
            for (int i = 0; i < 26; i++) _game.AnimateLodge(.1f, i * .1f);
            Assert.IsTrue(SceneButton("Jugar con el panda").interactable);
            Press("Jugar con el panda");
        }

        [Test]
        public void WinterCardsHaveAnExtraManaCostAndUseThreeLanes()
        {
            Press("Eventos");
            Press("Jugar valle nevado");
            Assert.IsTrue(_game.IsWaveCardsMode);
            float mana = _economy.currentMana;
            Press("Carta 1");
            Tap(0);
            Assert.AreEqual(12, mana - _economy.currentMana);
            Assert.AreEqual(3, Enumerable.Range(0, 3).Select(i => _game.SpawnLane(1, i)).Distinct().Count());
            Assert.IsNotNull(Resources.Load<Texture2D>("CapyStory/Lodge/FrostArena"));
        }

        [Test]
        public void GuestChoiceAndAvatarSurviveReloadAndRequireThePetEvolution()
        {
            for (int i = 0; i < 34; i++) _game.AdvanceIntro(.1f);
            var before = _save.LoadLocal();
            Assert.IsTrue(CapyPlayerIdentity.IsPlayerId(before.playerId));
            Assert.IsFalse(before.guestEntered);
            Assert.IsTrue(SceneButton("Continuar como invitado").gameObject.activeInHierarchy);
            Press("Iniciar sesión con NOVVIN");
            Assert.IsFalse(_save.LoadLocal().guestEntered);
            Press("Continuar como invitado");
            Assert.IsTrue(_save.LoadLocal().guestEntered);
            Press("Perfil");
            Press("Abrir galería de avatares");
            Press("Elegir avatar capi_pyro");
            Assert.IsFalse(SceneButton("Usar avatar de CAPY-BATTLE").interactable);
            Press("Elegir avatar capi_archer");
            Press("Forma de avatar 1");
            Assert.IsFalse(SceneButton("Usar avatar de CAPY-BATTLE").interactable);
            Press("Forma de avatar 0");
            Press("Usar avatar de CAPY-BATTLE");
            var saved = _save.LoadLocal();
            Assert.AreEqual("capi_archer", saved.avatarUnitId);
            Assert.AreEqual(before.playerId, saved.playerId);
            var archer = PlayerProgression.Find(saved, "capi_archer");
            if (archer == null)
            {
                PlayerProgression.AddFragments(saved, "capi_archer", 1);
                archer = PlayerProgression.Find(saved, "capi_archer");
            }
            archer.evolutionStage = 1;
            _save.SaveLocal(saved);
            _game.SendMessage("LoadProfile");
            Press("Forma de avatar 1");
            Press("Usar avatar de CAPY-BATTLE");
            saved = _save.LoadLocal();
            Assert.AreEqual(1, saved.avatarStage);
            Assert.AreEqual(before.playerId, saved.playerId);
        }

        [Test]
        public void RotatingHarvestRewardsFoodOnceAndLetsTheArcherTrain()
        {
            Press("Eventos");
            Press("Jugar cosecha");
            int startingFood = _save.LoadLocal().journey.food;
            RunHarvest(false);
            Assert.AreEqual(startingFood, _save.LoadLocal().journey.food);
            RunHarvest(true);
            var harvested = _save.LoadLocal();
            CollectionAssert.Contains(new[] { 12, 14, 16 }, harvested.journey.food - startingFood);
            Assert.Greater(harvested.harvestRewardDay, 0);
            _game.SendMessage("LoadProfile");
            RunHarvest(true);
            Assert.AreEqual(harvested.journey.food, _save.LoadLocal().journey.food);
            Press("Cerrar cosecha");
            Press("Perfil");
            Press("Mascota capi_archer");
            Press("Conseguir frutas desde ficha");
            Assert.IsTrue(SceneButton("Iniciar ronda de cosecha").gameObject.activeInHierarchy);
            Press("Cerrar cosecha");
            Press("Mascota capi_archer");
            Press("Alimentar Ataque");
            Press("Confirmar acción del refugio");
            var trained = _save.LoadLocal();
            Assert.AreEqual(1, PlayerProgression.Find(trained, "capi_archer").attackTraining);
            Assert.AreEqual(harvested.journey.food - JourneyRules.FeedCost(0), trained.journey.food);
        }

        private void RunHarvest(bool catchFruit)
        {
            Press("Iniciar ronda de cosecha");
            _game.AdvanceHarvest(2.04f);
            var fruit = _root.GetComponentsInChildren<RawImage>().Single(art => art.name == "Fruta en caída");
            Assert.AreEqual(544, fruit.texture.width);
            var timing = _root.GetComponentsInChildren<Text>().Single(label => label.name == "Estado de cosecha");
            string[] lanes = { "Izquierda", "Centro", "Derecha" };
            for (int turn = 1; turn <= 12; turn++)
            {
                Assert.AreEqual($"Turno {turn} de 12", timing.text);
                int target = Mathf.RoundToInt(fruit.rectTransform.anchoredPosition.x / 282) + 1;
                Press("Mover a " + lanes[catchFruit ? target : (target + 1) % 3]);
                string previous = timing.text;
                for (int step = 0; step < 35 && timing.text == previous; step++) _game.AdvanceHarvest(.05f);
            }
            Assert.IsTrue(SceneButton("Iniciar ronda de cosecha").interactable);
        }

        [TestCase(1, "Arena", false)]
        [TestCase(9, "ArenaFrost", false)]
        [TestCase(12, "TowersFrost", true)]
        [TestCase(17, "ArenaJungle", false)]
        [TestCase(20, "TowersJungle", true)]
        [TestCase(21, "ArenaRuinsV4", false)]
        [TestCase(25, "ArenaVolcano", false)]
        [TestCase(28, "Desert", true)]
        [TestCase(33, "ArenaAstralV4", false)]
        [TestCase(41, "Arena", false)]
        [TestCase(49, "ArenaFrost", false)]
        public void CampaignKeepsItsArenaAlignedWithTheRegionAndRoute(int stage, string textureName, bool twoTowers)
        {
            var saved = _save.LoadLocal();
            saved.chapter = stage;
            _save.SaveLocal(saved);
            _game.SendMessage("LoadProfile");
            Press("Ver niveles desde inicio");
            Press("Jugar nivel del mapa");

            var arena = _root.GetComponentsInChildren<RawImage>().Single(art => art.name == "Defensa" && art.texture?.name == textureName);
            Assert.AreEqual(textureName == "Arena" ? 1054 : 1080, arena.texture.width);
            Assert.AreEqual(textureName == "Arena" ? 1493 : 1920, arena.texture.height);
            Assert.AreEqual(Color.white, arena.color);
            var portals = _root.GetComponentsInChildren<RawImage>().Where(art => art.name.StartsWith("Vórtice")).ToList();
            Assert.AreEqual(twoTowers ? 2 : 1, portals.Count);
            foreach (var portal in portals)
            {
                Assert.That(portal.uvRect.width, Is.InRange(.23f, .25f));
                Assert.That(portal.uvRect.height, Is.InRange(.31f, 1f / 3f));
            }
            var landscapeBreak = _root.GetComponentsInChildren<ArenaTerrainFill>(false).SingleOrDefault();
            Assert.AreEqual(!twoTowers, landscapeBreak != null);
            if (landscapeBreak != null)
            {
                Assert.AreSame(arena.texture, landscapeBreak.texture);
                Assert.IsFalse(landscapeBreak.raycastTarget);
                Assert.AreEqual(_wave.waypoints[0].y, _wave.waypoints[1].y);
                Assert.Greater(_wave.waypoints[1].x, _wave.waypoints[0].x);
                Assert.Less(_wave.waypoints.Last().y, _wave.waypoints[0].y);
            }
            bool usesCrystalArt = textureName is "ArenaRuinsV4" or "ArenaAstralV4" or "ArenaVolcano";
            var crystalArt = _root.GetComponentsInChildren<PortraitArtwork>(false)
                .SingleOrDefault(art => art.name == "Cristal de defensa");
            Assert.AreEqual(usesCrystalArt, crystalArt != null);
            if (textureName == "ArenaVolcano") CaptureJourneyScreen("crater-inicio.png");
            if (crystalArt != null)
            {
                Vector2 finish = (Vector2)_wave.waypoints.Last() * 100f;
                Assert.AreEqual(finish.x, crystalArt.rectTransform.anchoredPosition.x);
                Assert.That(finish.y - crystalArt.rectTransform.anchoredPosition.y,
                    Is.InRange(crystalArt.rectTransform.rect.yMin, crystalArt.rectTransform.rect.yMax));
                Assert.IsFalse(crystalArt.raycastTarget);
            }
            if (twoTowers)
            {
                Assert.AreEqual(0, _game.SpawnLane(1, 0));
                Assert.AreEqual(1, _game.SpawnLane(1, 1));
            }
            else Assert.AreEqual(-1, _game.SpawnLane(1, 0));

            var props = _root.GetComponentsInChildren<RectTransform>(true)
                .Single(item => item.name == "Naturaleza animada de arena");
            Assert.AreEqual(stage == 1,
                props.GetComponentsInChildren<RawImage>().Any(art => art.name == "PropMushrooms"));
        }

        [Test]
        public void BattleActorsAndEffectsStayInAnArenaMaskSeparateFromTheHud()
        {
            Press("Batallas");
            Press("Jugar oleada");
            var mask = _root.GetComponentsInChildren<RectMask2D>().Single(m => m.name == "Recorte de la arena");
            var arena = mask.GetComponent<RectTransform>();
            var hud = SceneButton("Pulso termal").GetComponent<RectTransform>();
            Assert.IsFalse(hud.IsChildOf(arena));
            Assert.Less(hud.anchoredPosition.y + hud.rect.height / 2, arena.anchoredPosition.y - arena.rect.height / 2);
            foreach (var name in new[] { "Enemigos", "Destellos de combate", "Onda termal", "Partículas del junco" })
                Assert.IsTrue(arena.GetComponentsInChildren<RectTransform>(true).Any(node => node.name == name), name);
        }

        [Test]
        public void OpeningBossWalksWithEscortsAndThePulseInterruptsItsRoar()
        {
            StartCampaign();
            var bossFrames = new System.Collections.Generic.HashSet<UnityEngine.Rect>();
            EnemyEntity queen = null;
            bool sawEscorts = false;
            for (int i = 0; i < 2600 && _game.IsPlaying; i++)
            {
                foreach (var enemy in _root.GetComponentsInChildren<EnemyEntity>())
                    if (!enemy.isBoss && _wave.currentWave < 3) enemy.TakeDamage(enemy.maxHp);
                if (_wave.currentWave == 3 && queen == null)
                    queen = _root.GetComponentsInChildren<EnemyEntity>().FirstOrDefault(e => e.isBoss);
                if (queen != null)
                {
                    var liveEnemies = _root.GetComponentsInChildren<EnemyEntity>();
                    sawEscorts |= liveEnemies.Count(e => !e.isBoss) >= 2;
                    var sprite = _root.GetComponentsInChildren<RawImage>()
                        .FirstOrDefault(art => art.texture?.name == "enemy_QueenStride_walk");
                    if (sprite != null) bossFrames.Add(sprite.uvRect);
                    var roar = _root.GetComponentsInChildren<RawImage>()
                        .FirstOrDefault(art => art.texture?.name == "enemy_QueenStride_roar");
                    if (roar != null)
                    {
                        Assert.IsTrue(sawEscorts);
                        Assert.GreaterOrEqual(bossFrames.Count, 6);
                        Press("Pulso termal");
                        Assert.IsTrue(_root.GetComponentsInChildren<Text>().Any(t => t.name == "Objetivo del pulso"));
                        Assert.IsTrue(_game.CastPulse(queen.transform.localPosition));
                        Assert.IsFalse(_root.GetComponentsInChildren<RectTransform>().Any(t => t.name == "Telegrafiado jefe"));
                        return;
                    }
                }
                _game.AdvanceMatch(.05f);
            }
            Assert.Fail("The escorted boss never entered its roar animation.");
        }

        [Test]
        public void NewPlayersSeeAnArcherCardAndHaveOnlyOneDefender()
        {
            Press("Equipo");
            Assert.That(_root.GetComponentsInChildren<Text>().Single(t => t.name == "Cupos de combate").text,
                Does.Contain("1/6"));
            Assert.IsFalse(SceneButton("Alineación capi_pyro").interactable);
            Press("Cerrar refugio");
            Assert.IsTrue(_game.StartFirstPlayTutorial());
            Assert.IsTrue(_root.GetComponentsInChildren<RawImage>().Any(t => t.name == "Arquero de bienvenida"));
        }

        [TestCase(10, "ObsidianColossus")]
        [TestCase(15, "VenomHydra")]
        [TestCase(20, "MagmaEmperor")]
        [TestCase(25, "EclipseSovereign")]
        public void HordeBossCyclesItsOwnWalkWindupAndRecovery(int wave, string creature)
        {
            bool initialSetting = PortraitMatch.IsReducedMotionPreferred;
            string captureDir = Environment.GetEnvironmentVariable("CAPY_CREATURE_CAPTURE_DIR");
            try
            {
                PortraitMatch.SetReducedMotionPreference(false);
                Press("Batallas");
                Press("Elegir desafíos");
                Press("Jugar horda");
                _game.JumpToWaveForTest(wave);
                _game.ForceSpawnBossForTest();

                string walk = "enemy_" + creature + "_walk";
                string roar = "enemy_" + creature + "_roar";
                var art = _root.GetComponentsInChildren<RawImage>().Single(image => image.texture?.name == walk);
                Assert.AreEqual(16, art.texture.width / art.texture.height);
                var footsteps = new HashSet<float>();
                for (int tick = 0; tick < 60; tick++)
                {
                    _game.AdvanceMatch(.025f);
                    footsteps.Add(art.uvRect.x);
                }
                Assert.AreEqual(16, footsteps.Count, "All sixteen footsteps must be reachable at normal speed.");
                if (!string.IsNullOrWhiteSpace(captureDir))
                    VisualVerificationPlaytest.CaptureCanvas(_root.GetComponentInChildren<Canvas>(), captureDir, creature + "_marcha.png", art.rectTransform);

                PortraitMatch.SetReducedMotionPreference(true);
                _game.AdvanceMatch(.05f);
                var quietFootstep = art.uvRect;
                _game.AdvanceMatch(.20f);
                Assert.AreEqual(quietFootstep, art.uvRect);
                for (int tick = 0; tick < 160 && art.texture.name != roar; tick++) _game.AdvanceMatch(.05f);
                Assert.AreEqual(roar, art.texture.name, "Reduced motion must still show the boss preparing the attack.");
                var quietTell = art.uvRect;
                if (!string.IsNullOrWhiteSpace(captureDir))
                    VisualVerificationPlaytest.CaptureCanvas(_root.GetComponentInChildren<Canvas>(), captureDir, creature + "_carga.png", art.rectTransform);
                _game.AdvanceMatch(.15f);
                Assert.AreEqual(quietTell, art.uvRect);

                PortraitMatch.SetReducedMotionPreference(false);
                var gesture = new HashSet<int>();
                for (int tick = 0; tick < 120; tick++)
                {
                    _game.AdvanceMatch(.025f);
                    if (art.texture.name != roar) break;
                    gesture.Add(Mathf.FloorToInt(art.uvRect.center.x * 16));
                }
                Assert.IsTrue(gesture.Contains(11), "The charged pose must be shown before release.");
                for (int pose = 12; pose < 16; pose++)
                    Assert.IsTrue(gesture.Contains(pose), $"Missing recovery pose {pose}.");
                Assert.AreEqual(walk, art.texture.name, "The boss must return to its own gait after attacking.");
            }
            finally
            {
                PortraitMatch.SetReducedMotionPreference(initialSetting);
            }
        }

        [Test]
        public void InterruptedColossusSkipsTheReleaseEvenAcrossALongFrame()
        {
            Press("Batallas");
            Press("Elegir desafíos");
            Press("Jugar horda");
            _game.JumpToWaveForTest(10);
            _game.ForceSpawnBossForTest();
            var boss = _root.GetComponentsInChildren<EnemyEntity>().Single(enemy => enemy.isBoss);
            var art = _root.GetComponentsInChildren<RawImage>()
                .Single(image => image.texture?.name == "enemy_ObsidianColossus_walk");
            for (int tick = 0; tick < 170 && art.texture.name != "enemy_ObsidianColossus_roar"; tick++)
                _game.AdvanceMatch(.05f);
            Assert.AreEqual("enemy_ObsidianColossus_roar", art.texture.name);
            Press("Pulso termal");
            Assert.IsTrue(_game.CastPulse(boss.transform.localPosition));
            _game.AdvanceMatch(.7f);
            Assert.AreEqual("enemy_ObsidianColossus_walk", art.texture.name);
        }

        [Test]
        public void BossSpritesStayAboveNewEscortsAndBelowHealthAndTheRoarWarning()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("This draw-order regression samples a rendered pixel and requires a graphics device.");
            _game.StartModeForTest(PortraitMatch.DefenseMode.Horde);
            _game.JumpToWaveForTest(10);
            _game.ForceSpawnBossForTest();
            _game.JumpToWaveForTest(15);
            _game.ForceSpawnBossForTest();
            var ring = _root.GetComponentsInChildren<RawImage>(true).Single(image => image.name == "Telegrafiado jefe");
            for (int tick = 0; tick < 200 && !ring.gameObject.activeInHierarchy; tick++)
                _game.AdvanceMatch(.05f);
            _game.SendMessage("RefreshHud");
            Canvas.ForceUpdateCanvases();

            var stack = _root.GetComponentsInChildren<RectTransform>().Single(rect => rect.name == "Enemigos");
            var bosses = stack.Find("Jefes").GetComponentsInChildren<RawImage>();
            var escorts = stack.Find("Invasores").GetComponentsInChildren<RawImage>();
            Assert.AreEqual(2, bosses.Length);
            Assert.IsTrue(bosses.Any(image => image.texture.name.Contains("ObsidianColossus")));
            Assert.IsTrue(bosses.Any(image => image.texture.name.Contains("VenomHydra")));
            Assert.Greater(escorts.Length, 0, "A newly spawned escort must share the scene with the bosses.");
            var bars = stack.Find("Salud de invasores").GetComponentsInChildren<RawImage>();
            Assert.AreEqual(bosses.Length + escorts.Length, bars.Count(image => image.name == "Salud"));
            Assert.IsTrue(ring.gameObject.activeInHierarchy);
            var meter = _root.GetComponentsInChildren<RectTransform>().Single(rect => rect.name == "Indicador del caimán");
            var viewport = _root.GetComponentsInChildren<RectTransform>().Single(rect => rect.name == "Recorte de la arena");
            Assert.AreSame(meter.parent, viewport.parent);
            Assert.Greater(meter.GetSiblingIndex(), viewport.GetSiblingIndex());

            // Opaque markers isolate drawing order from each frame's transparent margins.
            var spot = new Vector2(0f, -170f);
            var colossus = bosses.Single(image => image.texture.name.Contains("ObsidianColossus"));
            var hydra = bosses.Single(image => image.texture.name.Contains("VenomHydra"));
            foreach (var escort in escorts) PaintOrderMarker(escort, spot, Color.red);
            PaintOrderMarker(colossus, spot, Color.blue);
            PaintOrderMarker(hydra, spot, Color.green);
            VisualVerificationPlaytest.WithPortraitCamera(_root.GetComponentInChildren<Canvas>(), (camera, target) =>
            {
                Vector2 pixel = RectTransformUtility.WorldToScreenPoint(camera, hydra.rectTransform.position);
                AssertRenderedColor(camera, target, pixel, Color.green, "The active Hydra must cover its escorts and the earlier boss.");
                hydra.enabled = false;
                AssertRenderedColor(camera, target, pixel, Color.blue, "The earlier Colossus must also render above new escorts.");
                colossus.enabled = false;
                AssertRenderedColor(camera, target, pixel, Color.red, "The escorts must actually occupy the sampled pixel.");
                colossus.enabled = hydra.enabled = true;

                var bar = bars.First(image => image.name == "Salud");
                ((RectTransform)bar.transform.parent).anchoredPosition = spot;
                PaintOrderMarker(bar, Vector2.zero, Color.yellow);
                AssertRenderedColor(camera, target, pixel, Color.yellow, "A health bar must remain visible over both bodies.");
                PaintOrderMarker(ring, spot, Color.magenta);
                AssertRenderedColor(camera, target, pixel, Color.magenta, "The roar warning must appear over bodies and health bars.");
            });

            _game.FinishMatchForTest(false);
            Assert.IsEmpty(stack.Find("Salud de invasores").GetComponentsInChildren<RawImage>());
            Press("Cerrar resultado");
            _game.StartModeForTest(PortraitMatch.DefenseMode.Horde);
            for (int tick = 0; tick < 150 && stack.Find("Invasores").GetComponentsInChildren<RawImage>().Length == 0; tick++)
                _game.AdvanceMatch(.05f);
            Assert.IsNotEmpty(stack.Find("Invasores").GetComponentsInChildren<RawImage>());
            Assert.IsEmpty(stack.Find("Jefes").GetComponentsInChildren<RawImage>(), "Pooled enemies must draw in their current role.");
        }

        private static void PaintOrderMarker(RawImage graphic, Vector2 center, Color color)
        {
            graphic.texture = Texture2D.whiteTexture;
            graphic.uvRect = new Rect(0f, 0f, 1f, 1f);
            graphic.material = null;
            graphic.color = color;
            var rect = graphic.rectTransform;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = Vector2.one * 48f;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static void AssertRenderedColor(Camera camera, RenderTexture target, Vector2 point, Color expected, string description)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(Mathf.Floor(point.x), Mathf.Floor(point.y), 1, 1), 0, 0);
                pixel.Apply();
                Color actual = pixel.GetPixel(0, 0);
                Assert.AreEqual(expected.r, actual.r, .12f, description + " red");
                Assert.AreEqual(expected.g, actual.g, .12f, description + " green");
                Assert.AreEqual(expected.b, actual.b, .12f, description + " blue");
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(pixel);
            }
        }

        [Test]
        public void TheTutorialCanBeSkippedAndCampaignStartsWithEmptyBoard()
        {
            Assert.IsTrue(_game.StartFirstPlayTutorial());
            Press("Saltar guía");
            Assert.IsTrue(_save.LoadLocal().tutorialSeen);
            Assert.IsFalse(_game.StartFirstPlayTutorial());
            StartCampaign();
            Assert.AreEqual(0, _grid.OccupiedCount, "Campaign must NEVER auto-deploy units at match start.");
            Assert.AreEqual(30, _economy.currentMana);
            Assert.IsFalse(_save.LoadLocal().starterPending);
        }

        [TestCase(12)]
        [TestCase(29)]
        [TestCase(61)]
        public void InteractiveLessonWaitsForSummonMergeAndPulseHit(int seed)
        {
            Random.InitState(seed);
            Assert.IsTrue(_game.StartFirstPlayTutorial());
            Press("Jugar primera defensa");
            Text step = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Paso de combate");
            Assert.That(step.text, Does.Contain("Invoca"));
            Assert.AreEqual(0, _grid.OccupiedCount, "Interactive lesson must start with an empty board.");
            Assert.IsFalse(SceneButton("Pulso termal").interactable);
            _game.AdvanceMatch(12f);
            Assert.IsEmpty(_root.GetComponentsInChildren<EnemyEntity>());

            Press("Invocar");
            Assert.AreEqual(1, _grid.OccupiedCount);
            Assert.That(step.text, Does.Contain("Invoca"), "Step 1 should wait until 2 units are summoned.");
            Press("Invocar");
            Assert.AreEqual(2, _grid.OccupiedCount);
            Assert.That(step.text, Does.Contain("Fusiona"));
            Assert.IsTrue(_grid.CanMerge(0, 1));
            _game.AdvanceMatch(12f);
            Assert.IsEmpty(_root.GetComponentsInChildren<EnemyEntity>());
            Tap(0);
            Tap(1);
            Assert.AreEqual(2, _grid.GetUnitAt(1)?.rank);

            for (int i = 0; i < 120 && _root.GetComponentsInChildren<EnemyEntity>().Length == 0; i++) _game.AdvanceMatch(.05f);
            var enemy = _root.GetComponentsInChildren<EnemyEntity>().First();
            Assert.IsTrue(SceneButton("Pulso termal").interactable);
            Press("Pulso termal");
            Assert.IsTrue(_game.CastPulse(enemy.transform.localPosition));
            Assert.That(step.text, Does.Contain("defender"));
            Assert.IsTrue(_save.LoadLocal().tutorialSeen);
            Assert.IsFalse(_save.LoadLocal().starterPending);

            int ticks = 0;
            for (; ticks < JourneyRules.StageTimeLimit(1) * 20 && _game.IsPlaying; ticks++)
            {
                if (ticks % 20 == 0) PlayTurn();
                _game.AdvanceMatch(.05f);
            }
            Assert.IsTrue(_game.LastMatchWon, "Following the lesson and reinforcing once per second should protect the opening crystal.");
            Assert.AreEqual(2, _save.LoadLocal().chapter);
            Debug.Log($"[CampaignLesson] seed={seed}, crystal={_wave.crystalLives}, furtherSeconds={ticks * .05f:F1}");
        }

        [Test]
        public void SettingsCanReplayTheLessonAndReturningFromBackgroundStaysPaused()
        {
            Assert.IsTrue(_game.StartFirstPlayTutorial());
            Press("Saltar guía");
            Press("Ajustes");
            Press("Repetir la guía de defensa");
            _game.SendMessage("OnApplicationPause", true);
            Assert.IsTrue(SceneButton("Cerrar pausa").gameObject.activeInHierarchy);
            Assert.IsFalse(SceneButton("Salir de la guía de combate").gameObject.activeInHierarchy);
            _game.SendMessage("OnApplicationPause", false);
            Assert.IsTrue(SceneButton("Cerrar pausa").gameObject.activeInHierarchy);
            Press("Cerrar pausa");
            Assert.IsTrue(SceneButton("Salir de la guía de combate").gameObject.activeInHierarchy);
            Press("Salir de la guía de combate");
            for (int i = 0; i < 100 && _root.GetComponentsInChildren<EnemyEntity>().Length == 0; i++) _game.AdvanceMatch(.05f);
            Assert.IsNotEmpty(_root.GetComponentsInChildren<EnemyEntity>());
        }

        [Test]
        public void EnemiesCauseDefeatIfThePlayerDoesNotDefend()
        {
            Press("Batallas");
            Press("Jugar oleada");
            for (int i = 0; i < 900 && _game.IsPlaying; i++) _game.AdvanceMatch(.05f);
            Assert.IsFalse(_game.IsPlaying, "Lost lives must end the battle.");
            Assert.IsFalse(_game.LastMatchWon);
            Assert.AreEqual(0, _wave.crystalLives);
        }

        [Test]
        public void RechargeNeverMintsGemsAndRoomOptionsPersist()
        {
            Press("Gemas disponible");
            Press("Recarga gems_bag_199");
            Assert.IsTrue(SceneButton("Cerrar recarga").gameObject.activeInHierarchy);
            Assert.AreEqual(0, _save.LoadLocal().gems);
            Press("Cerrar recarga");
            Press("Entrar a la casa");
            for (int i = 0; i < 27; i++) _game.AnimateLodge(.1f, i * .1f);
            Press("Pestaña decoración");
            Press("Cambiar tapete");
            Press("Cambiar ventana");
            Press("Cambiar adorno");
            Assert.AreEqual(1, _save.LoadLocal().lodgeRug);
            Assert.AreEqual(1, _save.LoadLocal().lodgeWindow);
            Assert.AreEqual(1, _save.LoadLocal().lodgeDecor);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TimeTrialUsesKillQuotaAndTimeLimit(bool defeatInvaders)
        {
            Press("Batallas");
            Press("Elegir desafíos");
            Press("Jugar contrarreloj");
            for (int step = 0; step < 920 && _game.IsPlaying; step++)
            {
                _game.AdvanceMatch(.1f);
                if (!defeatInvaders) continue;
                foreach (var enemy in _root.GetComponentsInChildren<EnemyEntity>())
                    enemy.TakeDamage(enemy.maxHp);
            }
            Assert.IsFalse(_game.IsPlaying);
            Assert.AreEqual(defeatInvaders, _game.LastMatchWon);
            Assert.AreEqual(1, _economy.currentChapter);
        }

        [Test]
        public void CollectionContainsTwentyFiveAnimatedCombatants()
        {
            var catalog = JsonUtility.FromJson<UnitCatalog>(Resources.Load<TextAsset>("CapyData/units_catalog").text);
            Assert.AreEqual(25, catalog.units.Length);
            Assert.AreEqual(25, catalog.units.Select(unit => unit.unit_id).Distinct().Count());
            var strips = new Animation.FrameStripLibrary();
            foreach (var unit in catalog.units.Where(unit => unit.unlock_chapter > 0))
            {
                var strip = strips.Get(unit.unit_id + "_attack");
                Assert.That(strip?.FrameCount, Is.EqualTo(4), unit.unit_id);
                Assert.IsNotNull(Resources.Load<Texture2D>("CapyStory/Heroes/" + unit.unit_id), unit.unit_id);
            }
        }

        [Test]
        public void BiomeEventsHaveCharacteristicallyDifferentRoutes()
        {
            Press("Eventos");
            Press("Elegir biomas");
            Press("Jugar Jungle");
            Assert.AreEqual(3, Enumerable.Range(0, 3).Select(i => _game.SpawnLane(1, i)).Distinct().Count());
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");
            Press("Eventos");
            Press("Elegir biomas");
            Press("Jugar Desert");
            Assert.AreEqual(2, Enumerable.Range(0, 3).Select(i => _game.SpawnLane(1, i)).Distinct().Count());
        }

        [Test]
        public void V12AudioPackAndBiomeAtmosphereAreWired()
        {
            string[] v12Clips =
            {
                "bgm_lodge", "bgm_winter", "bgm_desert", "bgm_jungle",
                "amb_fireplace", "amb_winter_wind", "amb_desert_wind", "amb_jungle_night",
                "sfx_door_open", "sfx_panda_play", "sfx_memory_flip", "sfx_memory_match", "sfx_gift_open"
            };
            foreach (string id in v12Clips)
                Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/" + id), "Missing v1.2 WAV: " + id);

            // Frost biome hides summer red mushrooms and keeps weather clipped inside the arena mask
            Press("Eventos");
            Press("Jugar valle nevado");
            var mask = _root.GetComponentsInChildren<RectMask2D>().Single(m => m.name == "Recorte de la arena");
            Assert.IsTrue(mask.GetComponentsInChildren<RectTransform>(true).Any(t => t.name == "Clima de bioma"));
            var env = _root.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "Naturaleza animada de arena");
            var mushrooms = env.GetComponentsInChildren<RawImage>(true).Where(r => r.name == "PropMushrooms").ToArray();
            Assert.IsNotEmpty(mushrooms);
            Assert.IsTrue(mushrooms.All(m => !m.gameObject.activeSelf), "Summer mushrooms must hide in snowy Frost biome.");
        }

        [Test]
        public void CardEvolutionRequiresLongTermResourcesAndBoostsUnitStageAndPersistence()
        {
            var profile = _save.LoadLocal();
            // Cannot evolve at Level 1 with 0 essences
            Assert.IsFalse(PlayerProgression.CanEvolve(profile, "capi_frost"));

            // Simulate multi-day progression: Level 3, 15 fragments, 700 gold, 2 evolution essences
            PlayerProgression.AddFragments(profile, "capi_frost", 15);
            PlayerProgression.Find(profile, "capi_frost").level = 3;
            profile.gold = 700;
            profile.evolutionEssence = 2;
            _save.SaveLocal(profile);
            _game.SendMessage("LoadProfile");

            Press("Equipo");
            Press("Coleccion");
            Press("Tarjeta_capi_frost");
            Assert.IsTrue(SceneButton("Evolucionar carta").interactable);
            Press("Evolucionar carta");

            var saved = _save.LoadLocal();
            Assert.AreEqual(1, PlayerProgression.EvolutionStage(saved, "capi_frost"));
            Assert.AreEqual(0, saved.evolutionEssence);
            Assert.AreEqual(100, saved.gold);
            Assert.Greater(PlayerProgression.TotalPowerMultiplier(3, 1), PlayerProgression.DamageMultiplier(3));
        }

        [Test]
        public void CompetitiveArenaDuelAndSolarLaneSiegeAndSeasonSkinsWorkEndToEnd()
        {
            // 1. Solar Lane Siege: 3 lanes + 3 barricades + collectible Solar Mana Orb!
            Press("Batallas");
            Press("Jugar asedio solar");
            Assert.IsTrue(_game.IsLaneSiegeMode);
            Assert.AreEqual(3, _game.BarricadeLife(0));
            for (int i = 0; i < 110; i++) _game.AdvanceMatch(0.05f);
            float manaBefore = _economy.currentMana;
            Assert.IsTrue(_game.CollectSolarOrb(), "Solar mana orb should spawn and be tappable in Lane Siege.");
            Assert.AreEqual(manaBefore + 18f, _economy.currentMana, 0.01f);
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");

            // 2. Competitive Arena Duel: merging Rank 2+ applies pressure to Rival HP!
            Press("Eventos");
            Press("Elegir liga");
            Press("Jugar duelo desde liga");
            Assert.IsTrue(_game.IsArenaDuelMode);
            float rivalBefore = _game.RivalHealthPercent;
            Press("Invocar");
            Press("Invocar");
            Tap(0);
            Tap(1);
            Assert.Less(_game.RivalHealthPercent, rivalBefore, "Merging must send competitive pressure to the Rival!");
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");

            // 3. Season Pass claim + Skin unlock & equip persistence + 6-tier Gem Recharge
            var p = _save.LoadLocal();
            p.seasonXp = 220; // Unlocks Tier 1 & Tier 2 (+ Skin 1 Guardia Real Novvin!)
            _save.SaveLocal(p);
            _game.SendMessage("LoadProfile");
            Press("Eventos");
            Press("Elegir liga");
            Press("Cobrar pase");
            Assert.AreEqual(1, _save.LoadLocal().seasonClaimedTier);
            Assert.GreaterOrEqual(_save.LoadLocal().evolutionEssence, 1);
            Press("Equipar skin 1");
            Assert.AreEqual(1, _save.LoadLocal().equippedSkin);

            // Verify 6 progressive gem tiers (starting at 60-gem handful up to 5500 chest)
            Press("Inicio");
            Press("Gemas disponible");
            Assert.IsTrue(SceneButton("Recarga gems_handful_099").gameObject.activeInHierarchy);
            Assert.IsTrue(SceneButton("Recarga gems_chest_5500").gameObject.activeInHierarchy);
        }

        [Test]
        public void LocalLeagueDisclosesAiAndShowsPauseAwarePressureCountdown()
        {
            Text LabelByName(string name) =>
                _root.GetComponentsInChildren<Text>(true).Single(label => label.name == name);

            Press("Eventos");
            Press("Elegir liga");
            StringAssert.Contains("Contra la IA", LabelByName("TituloLiga").text);
            StringAssert.Contains("Puesto local", LabelByName("Clasificacion").text);
            Press("Jugar duelo desde liga");
            StringAssert.Contains("RIVAL IA", LabelByName("NombreRival").text);
            Assert.IsTrue(_root.GetComponentsInChildren<Text>(true).Any(label =>
                label.name == "Oleada" && label.text == "DUELO VS. IA  ·  OLEADA 1 / 5"));

            var timer = LabelByName("Próximo ataque del rival");
            Assert.AreEqual("Ataque en 14 s", timer.text);
            _game.AdvanceMatch(1.05f);
            Assert.AreEqual("Ataque en 13 s", timer.text);
            Press("Pausa");
            _game.AdvanceMatch(4f);
            Assert.AreEqual("Ataque en 13 s", timer.text);
            Press("Continuar");
            for (int i = 0; i < 261; i++) _game.AdvanceMatch(.05f);
            Assert.AreEqual("Ataque en 15 s", timer.text);
            StringAssert.Contains("envió un invasor extra", LabelByName("PresionDuelo").text);
        }

        [Test]
        public void MovingAlchemistKeepsPartialManaChargeAcrossSlots()
        {
            StartCampaign();
            Assert.IsTrue(_grid.TrySpawnUnitAt(4, "capi_alchemist", 1, out var original));
            var noEnemies = new List<EnemyEntity>();
            float mana = 0f;
            void Tick(int slot, float seconds) =>
                AlchemistSlotCombat(slot).TickCombat(seconds, noEnemies, amount => mana += amount);

            Tick(4, 3f);
            Assert.IsTrue(_grid.TryMoveOrMerge(4, 6));
            Assert.AreSame(original, _grid.GetUnitAt(6));
            Tick(6, .75f);
            Assert.AreEqual(0f, mana);
            Assert.IsTrue(_grid.TryMoveOrMerge(6, 4));
            Tick(4, .5f);
            Assert.AreEqual(6f, mana);
            Tick(4, 3.5f);
            Assert.AreEqual(6f, mana);
            Tick(4, .5f);
            Assert.AreEqual(12f, mana);
        }

        [Test]
        public void NewAlchemistAndFusedAlchemistStartWithNoManaCharge()
        {
            StartCampaign();
            _grid.ConfigureSummons(new[] { "capi_alchemist" }, _ => false);
            Assert.IsTrue(_grid.TrySpawnUnitAt(4, "capi_alchemist", 1, out var first));
            var noEnemies = new List<EnemyEntity>();
            float mana = 0f;
            void Tick(int slot, float seconds) =>
                AlchemistSlotCombat(slot).TickCombat(seconds, noEnemies, amount => mana += amount);

            Tick(4, 3.75f);
            Assert.IsTrue(_grid.TryMoveOrMerge(4, 6));
            Assert.IsTrue(_grid.TrySpawnUnitAt(4, "capi_alchemist", 1, out _));
            Tick(4, .5f);
            Assert.AreEqual(0f, mana, "A fresh summon must not inherit the previous occupant’s timer.");
            Assert.IsTrue(_grid.TryMoveOrMerge(4, 6));
            Assert.AreNotSame(first, _grid.GetUnitAt(6));
            Assert.AreEqual(2, _grid.GetUnitAt(6).rank);
            Tick(6, .5f);
            Assert.AreEqual(0f, mana, "A new fusion must not inherit either ingredient’s charge.");
            Tick(6, 3.75f);
            Assert.AreEqual(12f, mana);
        }

        private UnitCombatController AlchemistSlotCombat(int slot) =>
            _root.GetComponentsInChildren<UnitCombatController>().Single(combat =>
                combat.name == "Combate de la casilla " + (slot + 1));

        [Test]
        public void ReplayingAnEarlierStageStoresPerformanceWithoutAdvancingCampaign()
        {
            var profile = _save.LoadLocal();
            profile.chapter = 3;
            _save.SaveLocal(profile);
            _game.SendMessage("LoadProfile");

            Press("Batallas");
            Press("Ver ruta de campaña");
            Assert.IsFalse(SceneButton("Nivel de la ruta 4").interactable);
            Press("Nivel de la ruta 1");
            Press("Jugar nivel del mapa");
            Assert.AreEqual(1, _wave.chapter);
            for (int step = 0; step < 4900 && _game.IsPlaying; step++)
            {
                _game.AdvanceMatch(.05f);
                foreach (var enemy in _root.GetComponentsInChildren<EnemyEntity>(false))
                    enemy.TakeDamage(enemy.maxHp);
            }
            Assert.IsTrue(_game.LastMatchWon);
            var saved = _save.LoadLocal();
            Assert.AreEqual(3, saved.chapter);
            Assert.AreEqual(3, JourneyRules.Score(saved.journey, 1).stars);
            Assert.AreEqual(3, JourneyRules.Score(saved.journey, 1).waves);
        }

        [Test]
        public void ProfileTrainingAndFruitWheelPersistAndOnlySpendOnce()
        {
            Press("Perfil");
            Press("Mascota capi_archer");
            Press("Alimentar Ataque");
            Press("Confirmar acción del refugio");
            var trained = _save.LoadLocal();
            Assert.AreEqual(1, PlayerProgression.Find(trained, "capi_archer").attackTraining);
            Assert.AreEqual(9, trained.journey.food);
            Press("Cerrar ficha de mascota");
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar tómbola");
            Press("Girar o parar tómbola");
            Press("Girar o parar tómbola");
            Assert.AreEqual(trained.journey.tickets - 1, _save.LoadLocal().journey.tickets);
            _game.SendMessage("AnimateJourneyGames", Time.unscaledTime + 1.5f);
            var played = _save.LoadLocal();
            Assert.AreEqual(1, played.journey.orchardPlays);
            Assert.AreEqual(1, played.journey.tickets);
        }

        [Test]
        public void RescueOpensWithATimedGoalAndClosesBackToModes()
        {
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar rescate de luciérnagas");
            Press("Empezar rescate");
            _game.SendMessage("AnimateFireflyRescue", Time.unscaledTime);
            Assert.AreEqual(1, _root.GetComponentsInChildren<Button>().Count(b =>
                b.name.StartsWith("Refugio de luciérnaga") && b.interactable));
            Press("Cerrar rescate");
            Assert.IsFalse(SceneButton("Empezar rescate").gameObject.activeInHierarchy);
        }

        [Test]
        public void EvolvedFennecHitsASecondEnemyOutsideItsArea()
        {
            var catalog = JsonUtility.FromJson<UnitCatalog>(Resources.Load<TextAsset>("CapyData/units_catalog").text);
            var fennec = catalog.units.Single(unit => unit.unit_id == "fenec");
            var actor = new GameObject("Fenec QA");
            actor.transform.SetParent(_root.transform);
            var combat = actor.AddComponent<UnitCombatController>();
            var first = new GameObject("First").AddComponent<EnemyEntity>();
            first.transform.SetParent(actor.transform);
            first.transform.position = Vector3.right * .5f;
            first.currentHp = first.maxHp = 1000;
            var second = new GameObject("Second").AddComponent<EnemyEntity>();
            second.transform.SetParent(actor.transform);
            second.transform.position = new Vector3(2.45f, 0);
            second.currentHp = second.maxHp = 1000;
            var enemies = new System.Collections.Generic.List<EnemyEntity> { first, second };
            combat.Configure(new GridUnitInstance { unitId = "fenec", rank = 1 }, fennec, 1, 1);
            combat.TickCombat(.05f, enemies, null);
            Assert.AreEqual(1000, second.currentHp);
            combat.Configure(new GridUnitInstance { unitId = "fenec", rank = 1 }, fennec, 1, 3);
            combat.TickCombat(.05f, enemies, null);
            Assert.Less(second.currentHp, 1000);
            Assert.Greater(second.stunTimer, 0);
        }

        [Test]
        public void Segmented320LevelCurveAndMasteryTalentsAndStarRelicsWorkEndToEnd()
        {
            // 1. Verify 320-level segmented difficulty curve keeps scaling strictly past chapter 30 with no NaN/Infinity
            int[] checkpoints = { 1, 16, 32, 64, 100, 150, 250, 320 };
            float prev = 0f;
            foreach (int ch in checkpoints)
            {
                _wave.chapter = ch;
                float hp = _wave.ComputeEnemyHp(1, false);
                Assert.IsFalse(float.IsNaN(hp) || float.IsInfinity(hp));
                Assert.Greater(hp, prev, $"Enemy HP must strictly increase at chapter {ch}.");
                prev = hp;
            }
            _wave.chapter = 1;

            // 2. Verify all 6 new v1.5 studio WAVs load cleanly
            foreach (string sfx in new[] { "sfx_fruit_link", "sfx_recipe_done", "sfx_wheel_tick", "sfx_wheel_win", "sfx_firefly_catch", "sfx_talent_up" })
                Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/" + sfx), "Missing v1.5 WAV: " + sfx);

            // 3. Verify Mastery Talent upgrade & Star Relic unlock + persistence (formatVersion 12)
            var prof = _save.LoadLocal();
            prof.gold = 500;
            for (int st = 1; st <= 5; st++)
                JourneyRules.RecordStage(prof.journey, st, 10, 10, 45, true); // 15 stars -> unlocks Relic 0 (12★)
            _save.SaveLocal(prof);
            _game.SendMessage("LoadProfile");

            Press("Equipo");
            Press("Maestria");
            Assert.IsTrue(SceneButton("Subir talento 0").interactable);
            Press("Subir talento 0");
            Assert.IsTrue(SceneButton("Equipar reliquia 0").interactable);
            Assert.IsFalse(SceneButton("Equipar reliquia 1").interactable);
            Press("Equipar reliquia 0");

            var saved = _save.LoadLocal();
            Assert.AreEqual(1, saved.masteryLevels[0]);
            Assert.AreEqual(0, saved.equippedRelic);
            Assert.Less(saved.gold, 500L);
        }

        [Test]
        public void CrystalCounterKeepsTheMasteryCapacityAfterDamage()
        {
            var profile = _save.LoadLocal();
            profile.masteryLevels[4] = 5;
            _save.SaveLocal(profile);
            _game.SendMessage("LoadProfile");
            StartCampaign();
            var counter = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Cristal");
            Assert.AreEqual(11, _wave.crystalLives);
            StringAssert.Contains("11/11", counter.text);
            _wave.crystalLives--;
            _game.SendMessage("RefreshHud");
            StringAssert.Contains("10/11", counter.text);
        }

        [Test]
        public void SkinsUseOneDebitPersistAndChangeTheBattleAtlas()
        {
            var old = _save.LoadLocal();
            old.gems = 200;
            _save.SaveLocal(old);
            _game.SendMessage("LoadProfile");
            Press("Mercado");
            Press("Abrir vestidor del mercado");
            Press("Acción de skin lunar");
            Press("Confirmar acción del refugio");
            Assert.AreEqual(20, _save.LoadLocal().gems);
            Press("Acción de skin lunar");
            Assert.IsTrue(_save.LoadLocal().localContent.equipsMoonArcher);
            _game.SendMessage("LoadProfile");
            Press("Cerrar vestidor");
            StartCampaign();
            Press("Invocar");
            Assert.IsTrue(_root.GetComponentsInChildren<RawImage>()
                .Any(img => img.texture != null && img.texture.name == "capi_archer_moon_idle"));
            Assert.AreEqual(20, _save.LoadLocal().gems);
        }

        [Test]
        public void ArcherReleasesBeforeDamageAndIgnoresTheNextLifeOfAPooledEnemy()
        {
            StartCampaign();
            Press("Invocar");
            EnemyEntity target = null;
            bool sawArrow = false;
            for (int i = 0; i < 1200; i++)
            {
                _game.AdvanceMatch(.016f);
                var arrow = _root.GetComponentsInChildren<RawImage>().FirstOrDefault(x => x.name == "Flecha en vuelo");
                if (arrow == null) continue;
                target = _root.GetComponentsInChildren<EnemyEntity>().First(x => x.gameObject.activeSelf);
                sawArrow = true;
                Assert.AreEqual(target.maxHp, target.currentHp);
                break;
            }
            Assert.IsTrue(sawArrow);
            var path = new System.Collections.Generic.List<Vector3> { target.transform.position, Vector3.up * 99 };
            target.Initialize(path, 500, 0, false);
            _game.AdvanceMatch(.21f);
            Assert.AreEqual(500, target.currentHp);
        }

        [Test]
        public void FireflyRescueIsCompletableAndRaisesDifficulty()
        {
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar rescate de luciérnagas");
            Press("Empezar rescate");
            for (int count = 0; count < 8; count++)
            {
                _game.SendMessage("AnimateFireflyRescue", Time.unscaledTime + 1f);
                var target = _root.GetComponentsInChildren<Button>().Single(b =>
                    b.name.StartsWith("Refugio de luciérnaga") && b.interactable);
                target.onClick.Invoke();
            }
            var profile = _save.LoadLocal();
            Assert.AreEqual(1, profile.localContent.rescueLevel);
            Assert.AreEqual(18, profile.journey.food);
            Assert.AreEqual(20, profile.journey.experience);
        }

        [Test]
        public void GemCheckoutRequiresAProductReturnedByPlay()
        {
            Press("Gemas disponible");
            var billing = _root.GetComponent<GooglePlayBillingService>();
            Assert.IsFalse(SceneButton("Recarga gems_bag_199").interactable);
            billing.OnPlayBillingState("READY");
            Assert.IsFalse(SceneButton("Recarga gems_bag_199").interactable);
            billing.OnPlayBillingProductsJson("{\"items\":[{\"sku\":\"gems_bag_199\",\"price\":\"S/ 5.00\"}]}");
            Assert.IsTrue(SceneButton("Recarga gems_bag_199").interactable);
            Assert.IsFalse(SceneButton("Recarga gems_bag_499").interactable);
            billing.OnPlayBillingState("DISCONNECTED");
            Assert.IsFalse(SceneButton("Recarga gems_bag_199").interactable);
            Assert.AreEqual(0, _save.LoadLocal().gems);
        }

        [Test]
        public void LodgeGardenReturnsFromPetCardAndClosesBackToLodge()
        {
            Press("Entrar a la casa");
            for (int f = 0; f < 30; f++) _game.AnimateLodge(.1f, f * .1f);
            Press("Jardín desde cabaña");
            Press("Ver mascota del jardín 0");
            Assert.IsTrue(SceneButton("Cerrar ficha de mascota").gameObject.activeInHierarchy);
            Press("Cerrar ficha de mascota");
            Press("Cerrar jardín");
            Assert.IsTrue(SceneButton("Salir de la casa").gameObject.activeInHierarchy);
        }

        [Test]
        public void BridgeChallengeCanBeWonAndItsChestCanBeOpenedOnlyOnce()
        {
            Random.InitState(29);
            Press("Eventos");
            Press("Desafío diario desde eventos");
            Press("Jugar desafío del puente");
            for (int i = 0; i < 9500 && _game.IsPlaying; i++)
            {
                if (i % 8 == 0) PlayTurn();
                _game.AdvanceMatch(.05f);
            }
            Assert.IsTrue(_game.LastMatchWon);
            Assert.AreEqual(4, _wave.currentWave);
            var won = _save.LoadLocal();
            Assert.AreEqual(1, won.localContent.pantryChests);
            Assert.AreEqual(1, won.chapter);
            Press("Cerrar resultado");
            Press("Perfil");
            Press("Inventario desde perfil");
            Press("Abrir cofre de inventario");
            Assert.AreEqual(0, _save.LoadLocal().localContent.pantryChests);
            Assert.AreEqual(won.journey.food + 12, _save.LoadLocal().journey.food);
            Press("Abrir cofre de inventario");
            Assert.AreEqual(won.journey.food + 12, _save.LoadLocal().journey.food);
        }

        [Test]
        public void DailyWheelAwardsOneSavedPrizeAndDoesNotSpendASeed()
        {
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar taller frutal");
            Press("Pestaña tómbola");
            var before = _save.LoadLocal();
            Press("Giro diario de tómbola");
            _game.SendMessage("AnimateJourneyGames", Time.unscaledTime + 3f);
            var won = _save.LoadLocal();
            Assert.AreEqual(before.journey.orchardPlays + 1, won.journey.orchardPlays);
            Assert.AreEqual(before.journey.tickets, won.journey.tickets);
            Assert.That(won.localContent.history.Single(), Does.StartWith("Tómbola · "));
            Assert.IsTrue(SceneButton("Aceptar premio de tómbola").gameObject.activeInHierarchy);
            Press("Aceptar premio de tómbola");
            Assert.IsFalse(SceneButton("Giro diario de tómbola").interactable);
            _game.SendMessage("LoadProfile");
            Press("Giro diario de tómbola");
            _game.SendMessage("AnimateJourneyGames", Time.unscaledTime + 3f);
            Assert.AreEqual(won.journey.orchardPlays, _save.LoadLocal().journey.orchardPlays);
        }

        [Test]
        public void GardenTrailValidatesMovesAndAwardsOnlyOnceAfterReturningHome()
        {
            int day = (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 86400);
            int[][] paths =
            {
                new[] { 1, 2, 6, 7, 11, 15, 11, 10, 6, 5, 1, 0 },
                new[] { 1, 2, 3, 7, 11, 10, 9, 13, 9, 5, 1, 0 },
                new[] { 1, 2, 6, 10, 14, 10, 9, 8, 9, 5, 1, 0 }
            };
            int[] path = paths[PortraitMatch.TrailLayoutIndex(day)];
            Press("Perfil");
            Press("Jardín desde perfil");
            Press("Jugar paseo de huellas");

            var initial = _save.LoadLocal();
            Assert.IsFalse(SceneButton("Piedra del paseo 15").interactable);
            Press("Piedra del paseo 15");
            for (int i = 0; i < 14; i++) StepGardenTrail(i % 2 == 0 ? 1 : 0);
            Assert.IsFalse(SceneButton("Piedra del paseo 1").interactable);
            Assert.AreEqual(initial.journey.food, _save.LoadLocal().journey.food);
            Press("Reiniciar paseo");

            for (int i = 0; i < path.Length - 1; i++) StepGardenTrail(path[i]);
            Assert.AreEqual(initial.journey.food, _save.LoadLocal().journey.food);
            StepGardenTrail(path[path.Length - 1]);
            var won = _save.LoadLocal();
            Assert.AreEqual(initial.journey.food + 8, won.journey.food);
            Assert.AreEqual(initial.journey.tickets + 1, won.journey.tickets);
            Assert.AreEqual(day, won.gardenTrailRewardDay);

            Press("Cerrar paseo");
            Assert.IsTrue(SceneButton("Cerrar jardín").gameObject.activeInHierarchy);
            _game.SendMessage("LoadProfile");
            Press("Jugar paseo de huellas");
            foreach (int step in path) StepGardenTrail(step);
            Assert.AreEqual(won.journey.food, _save.LoadLocal().journey.food);
            Assert.AreEqual(won.journey.tickets, _save.LoadLocal().journey.tickets);
        }

        [Test]
        public void HomeOrchardOpensPetsAndWorkshopGuidesTheFirstChain()
        {
            Press("Abrir huerto de juegos");
            Assert.IsTrue(SceneButton("Cerrar jardín").gameObject.activeInHierarchy);
            Press("Juegos desde jardín");
            Assert.IsFalse(SceneButton("Cerrar jardín").gameObject.activeInHierarchy);
            Assert.IsTrue(SceneButton("Fruta del taller 5").interactable);
            Assert.IsFalse(SceneButton("Deshacer enlace del taller").interactable);
            Press("Empezar receta");
            Assert.IsTrue(SceneButton("Fruta del taller 8").interactable);
            for (int i = 5; i <= 8; i++)
            {
                string tile = "Fruta del taller " + i;
                Assert.IsTrue(SceneButton(tile).interactable);
                Press(tile);
            }
            var recipe = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Receta");
            _game.SendMessage("AnimateJourneyGames", Time.unscaledTime + .01f);
            Assert.That(recipe.text, Does.Contain("1/3"));
            Press("Cerrar huerto de juegos");
            Assert.IsTrue(SceneButton("Cerrar jardín").gameObject.activeInHierarchy);
        }

        [Test]
        public void PreviewingLockedRegionsDoesNotStartAClosedStage()
        {
            Press("Ver niveles desde inicio");
            Press("Región siguiente");
            Assert.IsFalse(SceneButton("Jugar nivel del mapa").interactable);
            Press("Jugar nivel del mapa");
            Assert.IsFalse(_game.IsPlaying);
            Assert.That(_root.GetComponentsInChildren<Text>().Single(t => t.name == "Premio de región").text,
                Does.Contain("2/40"));
        }

        [Test]
        public void OnlyArcherIsUnlockedForNewPlayersAndPauseCloseResumes()
        {
            var profile = _save.LoadLocal();
            var archer = new UnitCatalogEntry { unit_id = "capi_archer" };
            var pyro = new UnitCatalogEntry { unit_id = "capi_pyro" };
            Assert.IsTrue(JourneyRules.Owns(profile, archer));
            Assert.IsFalse(JourneyRules.Owns(profile, pyro));
            profile.chapter++;
            Assert.IsTrue(JourneyRules.Owns(profile, pyro));

            StartCampaign();
            Press("Invocar");
            var sprite = _root.GetComponentsInChildren<RawImage>().Single(r => r.texture?.name == "capi_archer_idle");
            Vector2 origin = sprite.rectTransform.anchoredPosition;
            Vector3 drawnAt = sprite.rectTransform.position;
            Press("Pausa");
            Press("Cerrar pausa");
            Assert.IsFalse(SceneButton("Cerrar pausa").gameObject.activeInHierarchy);
            for (int i = 0; i < 520; i++)
            {
                _game.AdvanceMatch(.016f);
                Assert.AreEqual(origin, sprite.rectTransform.anchoredPosition);
                Assert.That(Vector3.Distance(drawnAt, sprite.rectTransform.position), Is.LessThan(.001f));
            }
        }

        private void StepGardenTrail(int cell)
        {
            var button = SceneButton("Piedra del paseo " + cell);
            Assert.IsTrue(button.interactable);
            button.onClick.Invoke();
            _game.SendMessage("AnimateGardenTrail", Time.unscaledTime + .4f);
        }

        [Test]
        public void JuncoJumpUsesSolidPlatformsAndSavesUnlocksWithoutRepeatingTheDailyPrize()
        {
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar Saltos del Junco");
            Assert.IsFalse(SceneButton("Siguiente nivel de salto").interactable);
            Press("Reto de salto doble");
            int before = _save.LoadLocal().journey.food;
            var frog = _root.GetComponentsInChildren<RawImage>().Single(view => view.name == "Rana jugable").rectTransform;

            void SetHeld(string control, bool held)
            {
                var target = SceneButton(control).gameObject;
                var data = new PointerEventData(EventSystem.current) { pointerId = 10 };
                if (held) ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
                else ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
            }

            void Advance(int frames)
            {
                for (int i = 0; i < frames; i++) _game.SendMessage("TickJuncoJump", .016f);
            }

            void Jump()
            {
                SetHeld("Saltar", true);
                SetHeld("Saltar", false);
            }

            void MoveTo(float x, int jumpWait = -1)
            {
                if (jumpWait >= 0)
                {
                    Jump();
                    Advance(jumpWait + 1);
                }
                string control = x >= frog.anchoredPosition.x ? "Caminar a la derecha" : "Caminar a la izquierda";
                SetHeld(control, true);
                int frame = 0;
                for (; frame < 120 && Mathf.Abs(frog.anchoredPosition.x - x) > 6; frame++) Advance(1);
                SetHeld(control, false);
                Advance(Mathf.Max(0, 70 - frame));
            }

            void Complete()
            {
                MoveTo(-320);
                Jump();
                float peak = float.MinValue;
                for (int i = 0; i < 46; i++)
                {
                    Advance(1);
                    peak = Mathf.Max(peak, frog.anchoredPosition.y);
                }
                Assert.That(peak, Is.EqualTo(-301f).Within(.1f), "El personaje no debe atravesar el techo.");
                Assert.That(frog.anchoredPosition.y, Is.EqualTo(-332f).Within(.1f));

                MoveTo(-70);
                MoveTo(-281);
                MoveTo(-366, 12);
                Assert.That(frog.anchoredPosition.y, Is.EqualTo(-202f).Within(.1f), "Los pies aterrizan sobre la plataforma.");
                MoveTo(-248, 6);
                MoveTo(-129, 6);
                MoveTo(-6, 6);
                MoveTo(115, 6);
                MoveTo(239, 6);
                MoveTo(367, 6);
                var hud = _root.GetComponentsInChildren<Text>().Single(label => label.name == "Fruta y tiempo");
                Assert.That(hud.text, Does.Contain("8/8"));
                Assert.IsTrue(SceneButton("Reintentar Saltos").gameObject.activeInHierarchy);
                Assert.IsTrue(SceneButton("Siguiente nivel de salto").interactable);
            }

            Complete();
            var claimed = _save.LoadLocal();
            Assert.AreEqual(before + 6, claimed.journey.food);
            Assert.Greater(claimed.arcadeFruitRewardDay, 0);
            Assert.AreEqual(1, claimed.arcadeJumpBestLevel);
            Assert.AreEqual(20, claimed.formatVersion);
            Press("Reintentar Saltos");
            Complete();
            Assert.AreEqual(before + 6, _save.LoadLocal().journey.food);
            Press("Siguiente nivel de salto");
            Assert.IsTrue(_root.GetComponentsInChildren<RawImage>().Any(view => view.name == "Patrulla del huerto"));
            Press("Cerrar Saltos del Junco");
            Press("Jugar Saltos del Junco");
            Assert.That(_root.GetComponentsInChildren<Text>().Single(label => label.name == "Nivel de Saltos").text,
                Does.Contain("Nivel 2/3"));
            frog = _root.GetComponentsInChildren<RawImage>().Single(view => view.name == "Rana jugable").rectTransform;
            MoveTo(-336);
            MoveTo(342);
            MoveTo(281);
            MoveTo(369, 12);
            var inPlay = _root.GetComponentsInChildren<Text>().Single(label => label.name == "Fruta y tiempo");
            Assert.That(inPlay.text, Does.Contain("2/3 vidas"), "Cruzar la patrulla debe quitar una vida.");
            foreach (float x in new[] { 240f, 117f, -8f, -127f, -258f, -379f }) MoveTo(x, 6);
            Assert.AreEqual(2, _save.LoadLocal().arcadeJumpBestLevel);
            Press("Siguiente nivel de salto");
            frog = _root.GetComponentsInChildren<RawImage>().Single(view => view.name == "Rana jugable").rectTransform;
            MoveTo(-352);
            MoveTo(50);
            MoveTo(-293);
            MoveTo(-370, 10);
            foreach (float x in new[] { -214f, -111f, 12f, 126f, 249f, 374f }) MoveTo(x, 6);
            Assert.AreEqual(3, _save.LoadLocal().arcadeJumpBestLevel);
            Assert.AreEqual(before + 6, _save.LoadLocal().journey.food);
        }

        [Test]
        public void RiverCrossingHasDistinctControlsThreeStagesAndDailyReward()
        {
            Press("Batallas");
            Press("Elegir juegos del huerto");
            Press("Jugar cruce de corrientes");
            Assert.IsTrue(_root.GetComponentsInChildren<RectTransform>().Any(view => view.name == "Fondo a pantalla completa"));
            int before = _save.LoadLocal().journey.food;
            for (int i = 0; i < 3; i++)
            {
                Press(new[] { "Balsa a derecha", "Balsa a izquierda", "Balsa a izquierda" }[i]);
                _game.SendMessage("TickRiverCrossing", 1.95f);
            }
            Assert.That(_root.GetComponentsInChildren<Text>().Single(label => label.name == "Estado del cruce").text,
                Does.Contain("0/3 vidas"));
            Assert.AreEqual(before, _save.LoadLocal().journey.food);
            Press("Repetir cruce");
            int[] route = { 0, 2, 1, 0, 2, 1, 2, 0, 1, 2, 0, 1, 2, 1, 0 };
            var buttons = new[] { "Balsa a izquierda", "Balsa a centro", "Balsa a derecha" };
            var durations = new[] { 1.95f, 1.55f, 1.18f };
            for (int attempt = 0; attempt < 2; attempt++)
            {
                for (int i = 0; i < route.Length; i++)
                {
                    Press(buttons[route[i]]);
                    _game.SendMessage("TickRiverCrossing", durations[i / 5]);
                }
                Assert.That(_root.GetComponentsInChildren<Text>().Single(label => label.name == "Estado del cruce").text,
                    Does.Contain("Tramo 3/3").And.Contain("15 frutas"));
                Assert.AreEqual(before + 6, _save.LoadLocal().journey.food);
                Press("Repetir cruce");
            }
            Press("Cerrar cruce");
            Assert.IsTrue(SceneButton("Jugar cruce de corrientes").gameObject.activeInHierarchy);
        }

        [Test]
        public void SquadUpgradeShowsTheDefenderAndStopsAtLevelFour()
        {
            StartCampaign();
            Press("Invocar");
            int slot = Enumerable.Range(0, MergeGridManager.TotalSlots).First(index => _grid.GetUnitAt(index) != null);
            GridUnitInstance defender = _grid.GetUnitAt(slot);
            float initialHealth = defender.BattleMaxHealth;
            Tap(slot);
            Assert.That(_root.GetComponentsInChildren<Text>().Single(text => text.name == "Estadísticas en combate").text,
                Does.Contain("vida"));
            _economy.currentMana = 1000;
            for (int i = 0; i < 4; i++) Press("Mejorar");
            Assert.AreEqual(4, _economy.matchSummonLevel);
            Assert.AreEqual(initialHealth + 24, defender.BattleMaxHealth);
            Assert.That(_root.GetComponentsInChildren<Text>().Single(text => text.name == "Estadísticas en combate").text,
                Does.Contain("Ataque"));
        }

        [Test]
        public void CampaignCounterattacksDamageDefendersAndHealingCostsMana()
        {
            var profile = _save.LoadLocal();
            profile.chapter = 3;
            _save.SaveLocal(profile);
            _game.SendMessage("LoadProfile");
            StartCampaign();
            Press("Invocar");
            int i = Enumerable.Range(0, MergeGridManager.TotalSlots).First(index => _grid.GetUnitAt(index) != null);
            var defender = _grid.GetUnitAt(i);
            var combat = _root.GetComponentsInChildren<UnitCombatController>().Single(view => view.slotIndex == i && view.unitId == defender.unitId);
            _game.SendMessage("SpawnEnemy", true);
            var enemy = _root.GetComponentsInChildren<EnemyEntity>().Single(view => view.isBoss);
            enemy.baseSpeed = 0;
            enemy.transform.position = combat.transform.position + Vector3.up;
            for (int frame = 0; frame < 40; frame++) _game.AdvanceMatch(.05f);
            Assert.Less(defender.BattleHealth, defender.BattleMaxHealth);
            Assert.Greater(defender.BattleHealth, 0);
            float injured = defender.BattleHealth;
            _economy.currentMana = 45;
            Tap(i);
            Assert.IsTrue(SceneButton("Curar capi").interactable);
            Press("Curar capi");
            Assert.AreEqual(27, _economy.currentMana);
            Assert.Greater(defender.BattleHealth, injured);
            Assert.LessOrEqual(defender.BattleHealth, defender.BattleMaxHealth);
        }

        [Test]
        public void Cycle13_ZeroAutoDeployedUnits_PortalWalkInProtection_ManaCap_AndEarlyWaveCall()
        {
            StartCampaign();
            // 1. Zero auto-deployed units at match start & Preparation Phase active
            Assert.AreEqual(0, _grid.OccupiedCount);
            Assert.AreEqual(30f, _economy.currentMana, 0.01f);
            Assert.IsTrue(_game.CanCallWaveEarly, "Preparation Phase should allow calling Wave 1 early.");

            // 2. Accelerated summon cost & hard mana cap 180
            _economy.AddMana(500f);
            Assert.AreEqual(EconomyAndOfflineManager.MaxMatchMana, _economy.currentMana, 0.01f);
            Assert.AreEqual(10f, _economy.GetNextSummonManaCost(), 0.01f);
            for (int n = 0; n < 5; n++) Press("Invocar");
            Assert.AreEqual(5, _grid.OccupiedCount);
            // Summon 6 (summonsInMatch==5) costs 10 + 50 + (5-3)*5 = 70 mana!
            Assert.AreEqual(70f, _economy.GetNextSummonManaCost(), 0.01f);

            // 3. Call wave early gives +5 tactical mana and spawns first enemy
            _economy.currentMana = 20f;
            Assert.IsTrue(_game.CallNextWaveEarly());
            Assert.AreEqual(25f, _economy.currentMana, 0.01f);
            _game.AdvanceMatch(0.10f);
            var firstEnemy = _root.GetComponentsInChildren<EnemyEntity>().FirstOrDefault();
            Assert.IsNotNull(firstEnemy, "Calling wave early should spawn the first enemy promptly.");
            // Portal walk-in grace protects enemy while emerging onto the lane
            Assert.IsFalse(firstEnemy.IsTargetable, "Freshly spawned enemy inside portal must NOT be sniped immediately.");
            float initialHp = firstEnemy.currentHp;
            _game.AdvanceMatch(0.15f);
            Assert.AreEqual(initialHp, firstEnemy.currentHp, 0.01f, "Units must not damage enemies still emerging from the portal.");

            // Once past portal grace & distance, enemy becomes fully targetable
            for (int step = 0; step < 30 && firstEnemy.gameObject.activeSelf && !firstEnemy.IsTargetable; step++)
                _game.AdvanceMatch(0.05f);
            Assert.IsTrue(firstEnemy.IsTargetable || !firstEnemy.gameObject.activeSelf, "Enemy must become targetable after walking out of the portal.");
        }

        [Test]
        public void Cycle13_PurchaseCelebrationModal_FiresOnGemAndSkinPurchases_AndEquipsCosmetic()
        {
            // 1. Gem recharge triggers ¡FELICIDADES! Celebration Modal & updates balance
            bool delivered = _game.HandlePlayBillingPurchaseGranted("gems_handful_099", "cycle13_test_receipt_gems_60");
            Assert.IsTrue(delivered);
            Assert.IsTrue(_game.IsPurchaseCelebrationVisible, "Gem purchase MUST trigger the celebration modal!");
            Assert.AreEqual("¡FELICIDADES!", _game.PurchaseCelebrationHeadline);
            Assert.That(_game.PurchaseCelebrationItemTitle, Does.Contain("120")); // First purchase x2 bonus (60 -> 120)
            Assert.AreEqual(120, _economy.gems);
            Press("Cerrar celebración");
            Assert.IsFalse(_game.IsPurchaseCelebrationVisible);

            // Duplicate receipt must NEVER re-trigger celebration or grant extra gems
            Assert.IsTrue(_game.HandlePlayBillingPurchaseGranted("gems_handful_099", "cycle13_test_receipt_gems_60"));
            Assert.IsFalse(_game.IsPurchaseCelebrationVisible, "Duplicate receipt must NOT re-open celebration modal.");
            Assert.AreEqual(120, _economy.gems);

            // 2. Buying a Boutique skin triggers ¡FELICIDADES! Celebration Modal, equips & persists!
            _economy.AddGems(500);
            _game.OpenBoutique();
            _game.OpenBoutiquePreview("skin_samurai");
            Press("Acción cosmético previa");
            Press("Confirmar acción del refugio");
            Assert.IsTrue(_game.IsPurchaseCelebrationVisible, "Buying a Boutique skin MUST trigger the celebration modal!");
            Assert.That(_game.PurchaseCelebrationItemTitle, Does.Contain("Samurái"));
            Assert.IsTrue(CosmeticCatalog.Owns(_save.LoadLocal(), "skin_samurai"));
            Assert.IsTrue(CosmeticCatalog.IsEquipped(_save.LoadLocal(), "skin_samurai"));
            _game.TriggerPurchaseCelebrationPrimaryAction();
            Assert.IsFalse(_game.IsPurchaseCelebrationVisible);
        }

        [Test]
        public void Cycle13_RedesignedLobbyProfileShop_AndNativeDiagnosticsParser_AreConsistent()
        {
            // Lobby: Cabaña button is relocated cleanly to right utility rail (y > 50, NOT overlapping campers at y < -100!)
            var cabinBtn = SceneButton("Entrar a la casa");
            var cabinRt = (RectTransform)cabinBtn.transform;
            Assert.Greater(cabinRt.anchoredPosition.y, 50f, "Cabaña button must NOT overlap lobby campers in the meadow.");

            // Profile: empty feedback bar is hidden by default and 4th Torre KPI exists
            Press("Perfil");
            var feedbackBar = _root.GetComponentsInChildren<RectTransform>(true).Single(r => r.name == "Fondo de confirmación");
            Assert.IsFalse(feedbackBar.gameObject.activeSelf, "Empty profile feedback bar must be hidden until an action occurs.");
            Assert.IsTrue(_root.GetComponentsInChildren<RectTransform>(true).Any(r => r.name == "Estadística Torre"));

            // Unified Shop: both Boutique and Skins/Armas live inside the unified showcase card
            Press("Mercado");
            Assert.IsTrue(SceneButton("Abrir boutique comercial").gameObject.activeInHierarchy);
            Assert.IsTrue(SceneButton("Abrir vestidor del mercado").gameObject.activeInHierarchy);

            // Native Android diagnostics payload parser
            var parsed = RuntimePerformanceProfiler.ParseNativeTelemetryPayload("82|true|34.5|LIGHT|2450|6144|34|arm64-v8a", true);
            Assert.IsTrue(parsed.IsNativeAndroid);
            Assert.AreEqual(82, parsed.BatteryPercent);
            Assert.IsTrue(parsed.IsCharging);
            Assert.AreEqual(34.5f, parsed.BatteryTempCelsius, 0.01f);
            Assert.AreEqual("LIGHT", parsed.ThermalStatus);
            Assert.AreEqual(2450L, parsed.AvailableRamMb);
            Assert.AreEqual(6144L, parsed.TotalRamMb);
            Assert.AreEqual(34, parsed.AndroidSdkInt);
            Assert.AreEqual("arm64-v8a", parsed.PrimaryAbi);
        }

        [Test]
        public void CampaignReplayShowsThisRunsStarsAndPaysItsTacticOnlyOnce()
        {
            var save = _save.LoadLocal();
            save.chapter = 3;
            save.journey.scores.Add(new StageScore { number = 2, waves = 4, stars = 3, bestSeconds = 84 });
            _save.SaveLocal(save);
            _game.SendMessage("LoadProfile");
            _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, 2);
            _wave.crystalLives = 3;
            _game.FinishMatchForTest(true);
            Assert.AreEqual(1, _root.GetComponentsInChildren<RawImage>().Count(x => x.name.StartsWith("Estrella Corona ")));
            Assert.AreEqual(3, JourneyRules.Score(_save.LoadLocal().journey, 2).stars);
            Assert.IsFalse(JourneyRules.Score(_save.LoadLocal().journey, 2).tacticRewardClaimed);
            CaptureJourneyScreen("resultado-una-estrella.png");
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Press("Reintentar defensa");
                Assert.IsTrue(_grid.TrySpawnUnit(1, out var first, preferredId: "capi_archer"));
                Assert.IsTrue(_grid.TrySpawnUnit(1, out var second, preferredId: "capi_archer"));
                Tap(first.slotIndex);
                Tap(second.slotIndex);
                _game.FinishMatchForTest(true);
                string summary = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Progreso").text;
                Assert.AreEqual(attempt == 0, summary.Contains("Objetivo táctico cumplido"));
                Assert.IsTrue(JourneyRules.Score(_save.LoadLocal().journey, 2).tacticRewardClaimed);
            }
            Press("Salir del resultado");
            Press("Ver niveles desde inicio");
            Press("Nivel de la ruta 2");
            var objective = _root.GetComponentsInChildren<Text>().Single(t => t.name == "Objetivo táctico del nivel");
            Assert.That(objective.text, Does.Contain("Fusiona dos").And.Contain("Premio cobrado"));
            CaptureJourneyScreen("mapa-objetivo-cobrado.png");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HydraTacticRequiresPreventingAnActualHeal(bool interrupt)
        {
            var save = _save.LoadLocal();
            save.chapter = 20;
            _save.SaveLocal(save);
            _game.SendMessage("LoadProfile");
            _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, 20);
            _game.ForceSpawnBossForTest();
            var hydra = _root.GetComponentsInChildren<EnemyEntity>().Single(e => e.isBoss);
            Assert.AreEqual(2, hydra.bossArchetype);
            hydra.currentHp = hydra.maxHp * .85f;
            if (interrupt) hydra.ApplySlow(.3f, 16f);
            for (int i = 0; i < 110; i++) _game.AdvanceMatch(.05f);
            _game.FinishMatchForTest(true);
            Assert.AreEqual(interrupt, JourneyRules.Score(_save.LoadLocal().journey, 20).tacticRewardClaimed);
        }

        [Test]
        public void WorkshopShowsEvolutionArtAndRoutesToTheFirstMissingMaterial()
        {
            var save = _save.LoadLocal();
            save.journey.food = 0;
            save.gold = 0;
            PlayerProgression.AddFragments(save, "capi_archer", 1);
            PlayerProgression.Find(save, "capi_archer").level = 2;
            _save.SaveLocal(save);
            _game.SendMessage("LoadProfile");
            _game.OpenHeroUpgradePreviewModal("capi_archer");
            Text ActiveText(string name) => _root.GetComponentsInChildren<Text>().Single(t => t.name == name);
            Assert.That(ActiveText("Siguiente paso").text, Does.Contain("Frutas"));
            Assert.That(SceneButton("Ir a conseguir recursos").GetComponentInChildren<Text>().text, Does.Contain("cosecha"));
            CaptureJourneyScreen("entrenamiento.png");
            Press("Ver evolución");
            var portrait = _root.GetComponentsInChildren<RawImage>().Single(t => t.name == "Forma del guardián");
            Assert.AreEqual("capi_archer_evo2", portrait.texture.name);
            Assert.That(ActiveText("Cambio previsto").text, Does.Contain("II"));
            Assert.IsTrue(SceneButton("Evolucionar desde inspector").gameObject.activeInHierarchy);
            CaptureJourneyScreen("evolucion.png");
            Press("Ver entrenamiento");
            Press("Ir a conseguir recursos");
            Assert.IsTrue(SceneButton("Cerrar cosecha").gameObject.activeInHierarchy);
        }

        private void CaptureJourneyScreen(string file)
        {
            string folder = Environment.GetEnvironmentVariable("CAPY_JOURNEY_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(folder))
                VisualVerificationPlaytest.CaptureCanvas(_root.GetComponentInChildren<Canvas>(), folder, file);
        }

        private Button SceneButton(string name) =>
            _root.GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private void StartCampaign()
        {
            Press("Batallas");
            Press("Empezar defensa");
        }

        private void Tap(int slot)
        {
            var target = _root.GetComponentsInChildren<DragDropUnitController>().Single(cell => cell.slotIndex == slot);
            ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private void Press(string name)
        {
            var target = _root.GetComponentsInChildren<Button>(true).Single(button => button.name == name);
            Assert.IsTrue(target.gameObject.activeInHierarchy, $"{name} is unavailable.");
            target.onClick.Invoke();
        }
    }
}
