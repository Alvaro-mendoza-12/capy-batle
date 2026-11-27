using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CapyMergeDefense.Audio;
using CapyMergeDefense.Combat;
using CapyMergeDefense.Core;
using CapyMergeDefense.Data;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Grid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace CapyMergeDefense.Tests.PlayMode
{
    /// <summary>
    /// Studio QA & Telemetry Verification Suite:
    /// 1) Verifies Studio Architecture upgrades (CapyMixer 4 buses, Dynamic Combat Canvas Split,
    ///    Contact Shadows, Anti-clipping Summon & Profile typography).
    /// 2) Runs deterministic multi-seed Campaign balance simulations across stages 1-01 to 1-04.
    /// 3) Measures real Unity Profiler memory and live 180-frame combat frame-time benchmarks.
    /// </summary>
    public sealed class StudioBalanceAndPerformancePlaytest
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
            _root = new GameObject("Studio_QA_Telemetry");
            _root.SetActive(false);
            _save = _root.AddComponent<SaveAndBackendSyncService>();
            _storageKey = "CAPY_STUDIO_QA_" + Guid.NewGuid().ToString("N");
            _save.StorageKey = _storageKey;
            _game = _root.AddComponent<PortraitMatch>();
            _grid = _root.GetComponent<MergeGridManager>();
            _economy = _root.GetComponent<EconomyAndOfflineManager>();
            _wave = _root.GetComponent<WaveSpawnerAndPath>();
            _root.SetActive(true);
            for (int i = 0; i < 45; i++) _game.AdvanceIntro(0.1f);
            Press("Continuar como invitado");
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
        public void StudioArchitectureAudioMixerAndDynamicCanvasVerified()
        {
            // 1. Real AudioMixer with all 4 child buses
            var audio = _root.GetComponent<CapyAudioManager>();
            Assert.IsNotNull(audio, "CapyAudioManager missing.");
            Assert.IsTrue(audio.HasMixer, "Resources/CapyAudio/CapyMixer.mixer must load at runtime.");
            Assert.AreEqual(4, audio.LoadedMixerBusCount, "CapyMixer must expose Music, SFX, Ambience, and UI buses.");
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/sfx_summon"));
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/sfx_enemy_hit"));
            Assert.IsNotNull(Resources.Load<AudioClip>("CapyAudio/sfx_btn_back"));

            // 2. Dynamic Combat Canvas Split on Recorte de la arena
            Canvas[] canvases = _root.GetComponentsInChildren<Canvas>(true);
            Assert.GreaterOrEqual(canvases.Length, 2, "Expected root Canvas + isolated combat Canvas.");
            Assert.IsTrue(canvases.Any(c => c.name == "Recorte de la arena"),
                "Dynamic combat viewport 'Recorte de la arena' must carry its own Canvas.");

            // 3. Anti-clipping check on Profile labels and Medallion
            Press("Perfil");
            foreach (string labelName in new[] { "Identidad", "Nivel de guardián", "Estado de cuenta", "Experiencia", "Destino actual" })
            {
                Text lbl = _root.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.name == labelName);
                Assert.IsNotNull(lbl, $"Missing profile label '{labelName}'.");
                Assert.AreEqual(VerticalWrapMode.Overflow, lbl.verticalOverflow, $"Profile label '{labelName}' must not truncate vertically.");
                Assert.LessOrEqual(lbl.resizeTextMinSize, 16, $"Profile label '{labelName}' minSize too high.");
            }
            Assert.IsTrue(_root.GetComponentsInChildren<RectTransform>(true).Any(r => r.name == "Insignia medallón"),
                "Guardian Profile Medallion must include level crest badge.");

            // 4. Anti-clipping check on Classic Summon button + Contact Shadows in combat
            Press("Batallas");
            Press("Empezar defensa");
            Press("Invocar");
            foreach (string labelName in new[] { "Costo de invocación", "Disponibilidad de invocación" })
            {
                Text lbl = _root.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.name == labelName);
                Assert.IsNotNull(lbl, $"Missing summon caption '{labelName}'.");
                Assert.AreEqual(VerticalWrapMode.Overflow, lbl.verticalOverflow);
            }
            var summonBtn = SceneButton("Invocar");
            Text summonTitle = summonBtn.GetComponentsInChildren<Text>(true).First(t => t.name == "Texto");
            Assert.AreEqual(VerticalWrapMode.Overflow, summonTitle.verticalOverflow);
            Assert.LessOrEqual(summonTitle.resizeTextMinSize, 20);

            int activeShadows = _root.GetComponentsInChildren<RawImage>(false)
                .Count(img => img.name == "Sombra suave");
            Assert.GreaterOrEqual(activeShadows, 1, "Deployed defender must render an active ground contact shadow.");
            Press("Pausa");
            Press("Volver al refugio");
            Press("Cerrar resultado");
        }

        [Serializable]
        private sealed class StageSimRow
        {
            public int stage;
            public string stageName;
            public int seed;
            public bool won;
            public int wavesCleared;
            public int totalWaves;
            public int livesLeft;
            public float durationSeconds;
            public int summons;
            public float finalMana;
            public long goldEarned;
        }

        [Serializable]
        private sealed class BalanceSimReport
        {
            public string timestampUtc;
            public List<StageSimRow> runs = new List<StageSimRow>();
        }

        [Test]
        public void CampaignProgressionCurveStages1To4DeterministicSimulation()
        {
            var report = new BalanceSimReport { timestampUtc = DateTime.UtcNow.ToString("O") };
            int[] seeds = { 42, 73 };

            for (int stage = 1; stage <= 4; stage++)
            {
                foreach (int seed in seeds)
                {
                    Random.InitState(seed);
                    var profile = _save.LoadLocal();
                    profile.chapter = stage;
                    profile.gold = 0;
                    profile.starterPending = false;
                    // Realistic player roster progression for each stage (matching chapter unlocks)
                    if (stage >= 2 && !profile.journey.adopted.Contains("capi_pyro"))
                        profile.journey.adopted.Add("capi_pyro");
                    if (stage >= 3 && !profile.journey.adopted.Contains("capi_frost"))
                        profile.journey.adopted.Add("capi_frost");
                    if (stage >= 4 && !profile.journey.adopted.Contains("capi_wind_totem"))
                        profile.journey.adopted.Add("capi_wind_totem");
                    _save.SaveLocal(profile);
                    _game.SendMessage("LoadProfile");

                    Press("Batallas");
                    Press("Empezar defensa");

                    int step = 0;
                    for (; step < 9600 && _game.IsPlaying; step++)
                    {
                        if (step % 8 == 0)
                        {
                            PlaySmartTurn();
                            var threat = _root.GetComponentsInChildren<EnemyEntity>()
                                .OrderByDescending(e => e.isBoss)
                                .ThenByDescending(e => e.maxHp)
                                .FirstOrDefault();
                            if (threat != null && SceneButton("Pulso termal").interactable)
                            {
                                Press("Pulso termal");
                                _game.CastPulse(threat.transform.localPosition);
                            }
                        }
                        _game.AdvanceMatch(0.05f);
                    }

                    long goldAfter = _save.LoadLocal().gold;
                    var row = new StageSimRow
                    {
                        stage = stage,
                        stageName = JourneyRules.StageName(stage),
                        seed = seed,
                        won = _game.LastMatchWon,
                        wavesCleared = _wave.currentWave,
                        totalWaves = JourneyRules.StageWaves(stage),
                        livesLeft = _wave.crystalLives,
                        durationSeconds = Mathf.Round(step * 0.05f * 10f) / 10f,
                        summons = _economy.summonsInMatch,
                        finalMana = Mathf.Floor(_economy.currentMana),
                        goldEarned = goldAfter
                    };
                    report.runs.Add(row);
                    Debug.Log($"[StudioBalance] {row.stageName} (seed {seed}): won={row.won} waves={row.wavesCleared}/{row.totalWaves} lives={row.livesLeft} time={row.durationSeconds:F1}s summons={row.summons} gold={row.goldEarned}");
                    Press("Cerrar resultado");
                }
            }

            string logDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "logs"));
            Directory.CreateDirectory(logDir);
            File.WriteAllText(Path.Combine(logDir, "balance_sim.json"), JsonUtility.ToJson(report, true));

            // Stages 1-01 and smoothed 1-02 must be 100% winnable with standard starter play
            Assert.IsTrue(report.runs.Where(r => r.stage == 1).All(r => r.won), "Stage 1-01 must be consistently winnable.");
            Assert.IsTrue(report.runs.Where(r => r.stage == 2).All(r => r.won), "Smoothed Stage 1-02 must be consistently winnable.");
        }

        private enum DefenseStrategy { HoldFour, Reinforce, Tactical, StackLeft }
        private static readonly int[] OuterLaneOrder = { 0, 2, 3, 5, 6, 8, 9, 11, 1, 4, 7, 10 };
        private static readonly int[] LeftLaneOrder = { 0, 3, 6, 9 };

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(8)]
        [TestCase(12)]
        [TestCase(20)]
        public void CampaignStrategyComparison(int stage)
        {
            const float tick = .05f;
            var baseline = _save.LoadLocal();
            baseline.chapter = stage;
            baseline.starterPending = false;
            baseline.tutorialSeen = true;
            baseline.battleLineup.Clear();
            int evolution = stage >= 16 ? 2 : stage >= 8 ? 1 : 0;
            foreach (string hero in new[] { "capi_archer", "capi_pyro", "capi_frost", "capi_wind_totem", "capi_alchemist", "capi_lightning" })
            {
                if (JourneyRules.StarterRosterStage(hero) > stage) continue;
                baseline.battleLineup.Add(hero);
                var progress = PlayerProgression.Find(baseline, hero);
                if (progress == null)
                {
                    progress = new UnitProgress { unitId = hero };
                    baseline.units.Add(progress);
                }
                progress.level = 1;
                progress.evolutionStage = evolution;
            }

            var catalog = JsonUtility.FromJson<UnitCatalog>(Resources.Load<TextAsset>("CapyData/units_catalog").text);
            var team = catalog.units.Where(unit => baseline.battleLineup.Contains(unit.unit_id)).ToList();
            int recommended = CampaignStageCatalog.Get(stage).RecommendedPower;
            int level = 1;
            int power = PlayerProgression.CalculateSquadPower(baseline, team);
            while (stage >= 4 && power < recommended && level < PlayerProgression.MaxLevel)
            {
                level++;
                foreach (var unit in team) PlayerProgression.Find(baseline, unit.unit_id).level = level;
                power = PlayerProgression.CalculateSquadPower(baseline, team);
            }
            string savedBaseline = JsonUtility.ToJson(baseline);
            var rows = new List<string> { "stage,level,evolution,roster,power,recommended,seed,strategy,won,cleared,total,crystal,seconds,summons,squad,pulses,next_summon_cost" };
            int holdWins = 0, tacticalWins = 0, stackedWins = 0;
            int holdWaves = 0, tacticalWaves = 0;
            foreach (int seed in new[] { 12, 29, 61 })
            foreach (DefenseStrategy strategy in Enum.GetValues(typeof(DefenseStrategy)))
            {
                if (strategy == DefenseStrategy.StackLeft && !JourneyRules.UsesTwoTowers(stage)) continue;
                // Replays always start from an identical account, including the very first seed.
                _save.SaveLocal(JsonUtility.FromJson<PlayerSavePayload>(savedBaseline));
                _game.SendMessage("LoadProfile");
                Random.InitState(seed);
                _game.StartModeForTest(PortraitMatch.DefenseMode.Campaign, stage);
                Assert.IsTrue(_game.IsPlaying, "A simulation must start through the campaign entry point.");
                var summon = SceneButton("Invocar");
                var levelUp = SceneButton("Mejorar");
                var pulse = SceneButton("Pulso termal");
                var cells = _root.GetComponentsInChildren<DragDropUnitController>().OrderBy(cell => cell.slotIndex).ToArray();
                int steps = 0, pulses = 0;
                int limit = Mathf.CeilToInt((JourneyRules.StageTimeLimit(stage) + 5) / tick);
                for (; steps < limit && _game.IsPlaying; steps++)
                {
                    if (steps % 20 == 0)
                        pulses += PlayStrategyTurn(strategy, summon, levelUp, pulse, cells);
                    _game.AdvanceMatch(tick);
                }

                Assert.IsFalse(_game.IsPlaying, $"Stage {stage}, {strategy} and seed {seed} exceeded the time limit.");
                int cleared = JourneyRules.Score(_save.LoadLocal().journey, stage)?.waves ?? 0;
                if (strategy == DefenseStrategy.HoldFour)
                {
                    if (_game.LastMatchWon) holdWins++;
                    holdWaves += cleared;
                }
                if (strategy == DefenseStrategy.Tactical)
                {
                    if (_game.LastMatchWon) tacticalWins++;
                    tacticalWaves += cleared;
                }
                if (strategy == DefenseStrategy.StackLeft && _game.LastMatchWon) stackedWins++;
                var row = FormattableString.Invariant($"{stage},{level},{evolution},{team.Count},{power},{recommended},{seed},{strategy},{(_game.LastMatchWon ? 1 : 0)},{cleared},{JourneyRules.StageWaves(stage)},{_wave.crystalLives},{steps * tick:F1},{_economy.summonsInMatch},{_economy.matchSummonLevel},{pulses},{_economy.GetNextSummonManaCost():F0}");
                rows.Add(row);
                Debug.Log("[CampaignStrategy] " + row);
                Press("Cerrar resultado");
            }

            string output = Environment.GetEnvironmentVariable("CAPY_BALANCE_CAPTURE_DIR");
            if (!string.IsNullOrEmpty(output))
            {
                Directory.CreateDirectory(output);
                File.WriteAllLines(Path.Combine(output, $"stage-{stage:00}.csv"), rows);
            }
            if (stage <= 2)
            {
                Assert.AreEqual(3, holdWins, "Level-one starter cards should handle both opening stages without advanced actions.");
                Assert.AreEqual(3, tacticalWins, "An actively defended opening should be reliably winnable.");
            }
            if (stage >= 8)
            {
                if (JourneyRules.UsesTwoTowers(stage))
                    Assert.Less(stackedWins, 3, "Leaving a tower's lane open must carry a risk.");
                if (stage != 12)
                    Assert.Less(holdWins, 3, "Four stationary units must not clear the entire region unaided.");
                Assert.AreEqual(3, tacticalWins, "An actively defended team at the map's recommended power must be able to win.");
                Assert.GreaterOrEqual(tacticalWaves, holdWaves, "Active decisions should help clear waves.");
            }
        }

        private int PlayStrategyTurn(DefenseStrategy strategy, Button summon, Button levelUp, Button pulse,
            DragDropUnitController[] cells)
        {
            int empty = _grid.FindFirstEmptySlot();
            bool fourUnits = strategy is DefenseStrategy.HoldFour or DefenseStrategy.StackLeft;
            if (!fourUnits && empty < 0)
                empty = FreeSlotByMerging(cells);

            int maxSquad = strategy == DefenseStrategy.Tactical ? 4 : 2;
            if (_economy.summonsInMatch >= 4 && _economy.matchSummonLevel < maxSquad &&
                _economy.currentMana >= _economy.NextUpgradeCost)
                levelUp.onClick.Invoke();
            bool summonAllowed = !fourUnits || _economy.summonsInMatch < 4;
            if (summonAllowed && empty >= 0 && _economy.currentMana >= _economy.GetNextSummonManaCost())
            {
                summon.onClick.Invoke();
                if ((strategy is DefenseStrategy.Tactical or DefenseStrategy.StackLeft) && _grid.GetUnitAt(empty) != null)
                {
                    int[] order = strategy == DefenseStrategy.StackLeft ? LeftLaneOrder : OuterLaneOrder;
                    foreach (int dest in order)
                    {
                        if (dest == empty) break;
                        if (_grid.GetUnitAt(dest) != null) continue;
                        cells[empty].OnPointerClick(new PointerEventData(EventSystem.current));
                        cells[dest].OnPointerClick(new PointerEventData(EventSystem.current));
                        break;
                    }
                }
            }
            if (strategy != DefenseStrategy.Tactical || !pulse.interactable) return 0;
            var threat = _root.GetComponentsInChildren<EnemyEntity>().Where(e => e.IsTargetable)
                .OrderByDescending(e => e.isBoss).ThenByDescending(e => e.PathProgress).FirstOrDefault();
            if (threat == null) return 0;
            pulse.onClick.Invoke();
            return _game.CastPulse(threat.transform.localPosition) ? 1 : 0;
        }

        private int FreeSlotByMerging(DragDropUnitController[] cells)
        {
            for (int left = 0; left < cells.Length; left++)
            for (int right = left + 1; right < cells.Length; right++)
            {
                if (!_grid.CanMerge(right, left)) continue;
                cells[right].OnPointerClick(new PointerEventData(EventSystem.current));
                cells[left].OnPointerClick(new PointerEventData(EventSystem.current));
                return _grid.FindFirstEmptySlot();
            }
            return -1;
        }

        [Serializable]
        private sealed class PerfBenchmarkReport
        {
            public string timestampUtc;
            public int sampledFrames;
            public double avgFrameMs;
            public double p50FrameMs;
            public double p95FrameMs;
            public double maxFrameMs;
            public double avgFps;
            public double totalAllocatedMb;
            public double totalReservedMb;
            public double managedHeapMb;
            public int canvasCount;
            public int enemyPoolPeak;
            public bool audioMixerLoaded;
            public int audioMixerBuses;
        }

        [UnityTest]
        public IEnumerator LiveCombatPerformanceAndProfilerBenchmark()
        {
            Random.InitState(42);
            Press("Batallas");
            Press("Jugar oleada");
            _game.SelectHandCard(0);
            _game.TryDeploySelectedCardAt(4);
            _game.SelectHandCard(1);
            _game.TryDeploySelectedCardAt(3);
            _game.SelectHandCard(2);
            _game.TryDeploySelectedCardAt(5);
            Press("Comandante IA");

            // Warm-up frames (let enemies spawn and shaders/textures settle)
            for (int w = 0; w < 40; w++)
            {
                _game.AdvanceMatch(0.05f);
                yield return null;
            }

            const int SampleCount = 180;
            var frameTimesMs = new List<double>(SampleCount);
            var sw = new Stopwatch();
            int enemyPoolPeak = 0;

            for (int f = 0; f < SampleCount; f++)
            {
                sw.Restart();
                if (_game.IsPlaying) _game.AdvanceMatch(0.033f);
                yield return null;
                sw.Stop();
                frameTimesMs.Add(sw.Elapsed.TotalMilliseconds);
                int poolNow = _root.GetComponentsInChildren<EnemyEntity>(true).Length;
                if (poolNow > enemyPoolPeak) enemyPoolPeak = poolNow;
            }

            frameTimesMs.Sort();
            double avgMs = frameTimesMs.Average();
            double p50Ms = frameTimesMs[SampleCount / 2];
            double p95Ms = frameTimesMs[(int)(SampleCount * 0.95)];
            double maxMs = frameTimesMs[SampleCount - 1];
            double allocMb = Profiler.GetTotalAllocatedMemoryLong() / (1024.0 * 1024.0);
            double resMb = Profiler.GetTotalReservedMemoryLong() / (1024.0 * 1024.0);
            double gcMb = GC.GetTotalMemory(false) / (1024.0 * 1024.0);
            var audio = _root.GetComponent<CapyAudioManager>();

            var perf = new PerfBenchmarkReport
            {
                timestampUtc = DateTime.UtcNow.ToString("O"),
                sampledFrames = SampleCount,
                avgFrameMs = Math.Round(avgMs, 2),
                p50FrameMs = Math.Round(p50Ms, 2),
                p95FrameMs = Math.Round(p95Ms, 2),
                maxFrameMs = Math.Round(maxMs, 2),
                avgFps = Math.Round(1000.0 / Math.Max(0.1, avgMs), 1),
                totalAllocatedMb = Math.Round(allocMb, 2),
                totalReservedMb = Math.Round(resMb, 2),
                managedHeapMb = Math.Round(gcMb, 2),
                canvasCount = _root.GetComponentsInChildren<Canvas>(true).Length,
                enemyPoolPeak = enemyPoolPeak,
                audioMixerLoaded = audio != null && audio.HasMixer,
                audioMixerBuses = audio != null ? audio.LoadedMixerBusCount : 0
            };

            string logDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "playtest", "logs"));
            Directory.CreateDirectory(logDir);
            File.WriteAllText(Path.Combine(logDir, "perf_metrics.json"), JsonUtility.ToJson(perf, true));
            Debug.Log($"[StudioPerf] frames={perf.sampledFrames} avg={perf.avgFrameMs}ms p95={perf.p95FrameMs}ms fps={perf.avgFps} alloc={perf.totalAllocatedMb}MB gc={perf.managedHeapMb}MB canvases={perf.canvasCount} mixer={perf.audioMixerLoaded}({perf.audioMixerBuses})");

            Assert.Less(perf.totalAllocatedMb, 512.0, "Unity allocated memory must stay well under 512 MB mobile budget.");
            Assert.GreaterOrEqual(perf.canvasCount, 2);
            Assert.IsTrue(perf.audioMixerLoaded);

            if (_game.IsPlaying)
            {
                Press("Pausa");
                Press("Volver al refugio");
                Press("Cerrar resultado");
            }
        }

        private void PlaySmartTurn()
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
                foreach (int target in OuterLaneOrder)
                {
                    if (target == empty) break;
                    if (_grid.GetUnitAt(target) != null) continue;
                    Tap(empty);
                    Tap(target);
                    break;
                }
            }
        }

        private Button SceneButton(string name) =>
            _root.GetComponentsInChildren<Button>(true).Single(button => button.name == name);

        private void Tap(int slot)
        {
            var target = _root.GetComponentsInChildren<DragDropUnitController>().Single(cell => cell.slotIndex == slot);
            ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private void Press(string name)
        {
            var target = _root.GetComponentsInChildren<Button>(true).Single(button => button.name == name);
            Assert.IsTrue(target.gameObject.activeInHierarchy, $"Button '{name}' is unavailable.");
            target.onClick.Invoke();
        }
    }
}
