#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.AI;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Decks;
using CardGamePrototype.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Debug = UnityEngine.Debug;

namespace CardGamePrototype.Battle.Editor
{
    /// <summary>Reproducible Editor quality run. Measures rules, never presenting headless timing as rendering FPS.</summary>
    public static class PrototypeQualityValidation
    {
        private const int WarmupCount = 5;
        private const int SampleCount = 100;
        private static bool _allocationCounterSupported;

        [Serializable]
        public sealed class Measurement
        {
            public string Name;
            public int Samples;
            public double MeanMilliseconds;
            public double MedianMilliseconds;
            public double P95Milliseconds;
            public double MaximumMilliseconds;
            public double MeanAllocatedBytes;
            public bool AllocationCounterSupported;
            public double[] Milliseconds;
            public long[] AllocatedBytes;
        }

        [Serializable]
        public sealed class Suite
        {
            public string Name;
            public bool Passed;
            public double Milliseconds;
            public string[] Messages;
        }

        [Serializable]
        public sealed class QualityReport
        {
            public int Version = 1;
            public string CompletedUtc;
            public string UnityVersion;
            public string OperatingSystem;
            public string Processor;
            public int LogicalProcessors;
            public int SystemMemoryMb;
            public string Environment;
            public bool ManagedAllocationCounterSupported;
            public int WarmupsPerSyntheticCase = WarmupCount;
            public int BaseSeed = 12345;
            public int MctsIterations = MctsEnemyTargetSelector.DefaultIterations;
            public double Exploration = 0.7;
            public bool Passed;
            public string Error;
            public Suite[] Suites;
            public Measurement[] Measurements;
            public string ControlBattleFile;
        }

        /// <summary>Runs existing regression suites and saves raw timings plus a real-content control journal.</summary>
        [MenuItem("Card Game/Validate Quality And Performance")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before measuring Editor rules.");
            _allocationCounterSupported = ProbeAllocationCounter();
            var report = new QualityReport
            {
                UnityVersion = Application.unityVersion, OperatingSystem = SystemInfo.operatingSystem,
                Processor = SystemInfo.processorType, LogicalProcessors = SystemInfo.processorCount,
                SystemMemoryMb = SystemInfo.systemMemorySize,
                ManagedAllocationCounterSupported = _allocationCounterSupported,
                Environment = Application.isBatchMode ? "Unity Editor batchmode -nographics; no rendering or FPS" : "Unity Editor Edit Mode; no rendering or FPS"
            };
            var suites = new List<Suite>();
            var measurements = new List<Measurement>();
            string directory = Path.GetFullPath(Path.Combine("Logs", "QualityValidation"));
            Directory.CreateDirectory(directory);
            try
            {
                suites.Add(RunSuite("MctsValidation", MctsValidation.Run));
                suites.Add(RunSuite("CardBalanceValidation", CardBalanceValidation.Run));
                suites.Add(RunSuite("RunSafetyValidation", RunSafetyValidation.Run));
                suites.Add(RunSuite("FailureBoundary", ValidateFailureBoundary));
                MeasureCommands(measurements);
                MeasureRealBattles(measurements, directory, report);
                report.Passed = true;
            }
            catch (Exception exception)
            {
                report.Error = exception.ToString();
                throw;
            }
            finally
            {
                report.CompletedUtc = DateTime.UtcNow.ToString("O");
                report.Suites = suites.ToArray(); report.Measurements = measurements.ToArray();
                string path = Path.Combine(directory, "quality-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".json");
                File.WriteAllText(path, JsonUtility.ToJson(report, true), new System.Text.UTF8Encoding(false));
                Debug.Log("[PrototypeQualityValidation] " + (report.Passed ? "PASS" : "FAIL") + "; report=" + path);
            }
        }

        private static Suite RunSuite(string name, Action action)
        {
            var messages = new List<string>();
            void Capture(string message, string trace, LogType type)
            {
                if (message.StartsWith("[" + name + "]", StringComparison.Ordinal)) messages.Add(message);
            }
            var timer = Stopwatch.StartNew();
            Application.logMessageReceived += Capture;
            try
            {
                action(); timer.Stop();
                return new Suite { Name = name, Passed = true, Milliseconds = timer.Elapsed.TotalMilliseconds, Messages = messages.ToArray() };
            }
            finally { Application.logMessageReceived -= Capture; }
        }

        private static void MeasureCommands(List<Measurement> results)
        {
            var ally = CreatureDefinition.CreateRuntime("benchmark_ally", 2, 10);
            var enemy = CreatureDefinition.CreateRuntime("benchmark_enemy", 2, 10);
            var summon = CardDefinition.CreateRuntime("benchmark_summon", CardCategory.Summon, ContentRarity.Common,
                CardCostResource.Mana, 0, false, new[] { new CardEffectDefinition(CardEffect.Summon, CardTarget.AlliedBoard, 7, ally) });
            var damage = CardDefinition.CreateRuntime("benchmark_damage", CardCategory.Spell, ContentRarity.Common,
                CardCostResource.Mana, 0, false, new[] { new CardEffectDefinition(CardEffect.Damage, CardTarget.SelectedEnemy, 1) });
            try
            {
                var phase = new List<double>(); var phaseBytes = new List<long>();
                var card = new List<double>(); var cardBytes = new List<long>();
                // No forced GC between samples: real collection pauses remain in the measured distribution.
                for (int i = -WarmupCount; i < SampleCount; i++)
                {
                    int seed = 12345 + i;
                    var model = new BattleModel(new RunDeck(new[] { damage }), new[] { enemy }, seed);
                    var timer = new Stopwatch();
                    long before = GC.GetAllocatedBytesForCurrentThread(); timer.Start();
                    BattleCommandResult played = model.PlayCard(0, model.Enemies[0].Id);
                    timer.Stop(); long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (!played.Succeeded) throw new InvalidOperationException("Benchmark card rejected.");
                    if (i >= 0) { card.Add(timer.Elapsed.TotalMilliseconds); cardBytes.Add(bytes); }

                    var ai = new MctsEnemyTargetSelector(seed);
                    model = new BattleModel(new RunDeck(new[] { summon }), Enumerable.Repeat(enemy, 7), seed, ai);
                    if (!model.PlayCard(0).Succeeded || model.Allies.Count != 7 || model.Enemies.Count != 7)
                        throw new InvalidOperationException("Benchmark 7x7 setup failed.");
                    timer.Reset(); before = GC.GetAllocatedBytesForCurrentThread(); timer.Start();
                    BattleCommandResult ended = model.EndPlayerTurn();
                    timer.Stop(); bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (!ended.Succeeded || (!model.IsPlayerTurn && model.Outcome == BattleOutcome.InProgress))
                        throw new InvalidOperationException("Benchmark turn failed.");
                    if (i >= 0) { phase.Add(timer.Elapsed.TotalMilliseconds); phaseBytes.Add(bytes); }
                }
                results.Add(Summarize("PlayCard damage 1; one enemy; no UI; setup excluded", card, cardBytes));
                results.Add(Summarize("EndPlayerTurn 7x7; 2/10 creatures; MCTS96; no abilities/UI; setup excluded", phase, phaseBytes));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(damage); UnityEngine.Object.DestroyImmediate(summon);
                UnityEngine.Object.DestroyImmediate(enemy); UnityEngine.Object.DestroyImmediate(ally);
            }
        }

        private static void MeasureRealBattles(List<Measurement> results, string directory, QualityReport output)
        {
            var times = new List<double>(); var bytes = new List<long>();
            var floor = PrototypeContent.Dungeon.Floors[0];
            // Warm the actual runner once, outside the measured population.
            var warm = BattleTestScenario.CreateRuntime(PrototypeContent.StartingDecks.Decks[0], floor.Boss, 12345, PrototypeContent.EnemyAI);
            try { if (!BattleTestRunner.Run(warm).IsCompleted) throw new InvalidOperationException("Runner warmup failed."); }
            finally { UnityEngine.Object.DestroyImmediate(warm); }
            foreach (var deck in PrototypeContent.StartingDecks.Decks)
                foreach (var encounter in floor.Encounters.Concat(new[] { floor.Boss }))
                    for (int seed = 12345; seed < 12348; seed++)
                    {
                        var scenario = BattleTestScenario.CreateRuntime(deck, encounter, seed, PrototypeContent.EnemyAI);
                        try
                        {
                            var timer = new Stopwatch(); long before = GC.GetAllocatedBytesForCurrentThread(); timer.Start();
                            BattleTestReport battle = BattleTestRunner.Run(scenario);
                            timer.Stop(); times.Add(timer.Elapsed.TotalMilliseconds);
                            bytes.Add(GC.GetAllocatedBytesForCurrentThread() - before);
                            if (!battle.IsCompleted) throw new InvalidOperationException("Content benchmark failed: " + battle.Error);
                            if (ReferenceEquals(deck, PrototypeContent.StartingDecks.Decks[0]) && ReferenceEquals(encounter, floor.Boss) && seed == 12345)
                            {
                                output.ControlBattleFile = Path.Combine(directory, "control-battle.txt");
                                File.WriteAllText(output.ControlBattleFile, battle.ToText(), new System.Text.UTF8Encoding(false));
                            }
                        }
                        finally { UnityEngine.Object.DestroyImmediate(scenario); }
                    }
            results.Add(Summarize("Whole BattleTestRunner incl. policy/state log; 3 decks x 6 encounters x 3 seeds", times, bytes));
        }

        private static Measurement Summarize(string name, List<double> times, List<long> bytes)
        {
            double[] sorted = times.OrderBy(t => t).ToArray(); int n = sorted.Length;
            return new Measurement
            {
                Name = name, Samples = n, MeanMilliseconds = times.Average(),
                MedianMilliseconds = n % 2 == 0 ? (sorted[n / 2 - 1] + sorted[n / 2]) / 2 : sorted[n / 2],
                P95Milliseconds = sorted[(int)Math.Ceiling(0.95 * n) - 1], MaximumMilliseconds = sorted[n - 1],
                AllocationCounterSupported = _allocationCounterSupported,
                MeanAllocatedBytes = _allocationCounterSupported ? bytes.Average(v => (double)v) : -1,
                Milliseconds = times.ToArray(),
                AllocatedBytes = _allocationCounterSupported ? bytes.ToArray() : Enumerable.Repeat(-1L, n).ToArray()
            };
        }

        private static bool ProbeAllocationCounter()
        {
            // Some Mono/GC configurations expose the API but return zero for every call.
            long before = GC.GetAllocatedBytesForCurrentThread();
            byte[] probe = new byte[4096];
            long after = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(probe);
            return after - before >= probe.Length;
        }

        private static void ValidateFailureBoundary()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            var eventSystemsBefore = new HashSet<EventSystem>(UnityEngine.Object.FindObjectsByType<EventSystem>());
            GameObject go = null;
            try
            {
                // Run ownership is global; keep the fixture discoverable while recovery UI lives in a preview scene.
                go = new GameObject("Fixture Run"); var flow = go.AddComponent<RunFlowController>();
                typeof(RunFlowController).GetProperty(nameof(RunFlowController.CurrentRun)).SetValue(flow, new RunState(PrototypeContent.StartingDecks.Decks[0].CreateRunDeck()));
                bool applied = false;
                // This exception is intentional and remains in the log; it is not a swallowed failure.
                SceneFailureHandler.Execute(scene, () => throw new InvalidOperationException("QUALITY_EXPECTED_CRITICAL_ERROR"));
                if (flow.CurrentRun != null) throw new InvalidOperationException("Failed run survived the boundary.");
                SceneFailureHandler.Execute(scene, () => applied = true);
                if (applied) throw new InvalidOperationException("Failed UI command could be retried.");
                var roots = scene.GetRootGameObjects();
                if (roots.SelectMany(r => r.GetComponentsInChildren<SceneFailureHandler>()).Count() != 1)
                    throw new InvalidOperationException("Missing recovery boundary.");
                var canvas = roots.SelectMany(r => r.GetComponentsInChildren<Canvas>()).Single(c => c.name == "Critical Error Canvas");
                if (canvas.GetComponentsInChildren<Button>().Count(b => b.interactable) != 2)
                    throw new InvalidOperationException("Missing recovery controls.");
                Debug.Log("[FailureBoundary] PASS: 4 checks; expected injected exception logged; menu transition not executed in Edit Mode.");
            }
            finally
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
                foreach (var events in UnityEngine.Object.FindObjectsByType<EventSystem>())
                    if (!eventSystemsBefore.Contains(events)) UnityEngine.Object.DestroyImmediate(events.gameObject);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
#endif
