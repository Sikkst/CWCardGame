#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.UI;
using UnityEditor;
using UnityEngine;

namespace CardGamePrototype.Battle.Editor
{
    /// <summary>Regression checks for surrender, invalidation and real Unity JSON/disk persistence.</summary>
    public static class RunSafetyValidation
    {
        [MenuItem("Card Game/Validate Run Safety And Saves")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before running validation.");
            int checks = 0;
            void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); checks++; }
            void Reject(Action action, string message)
            {
                bool rejected = false;
                try { action(); } catch (ArgumentException) { rejected = true; }
                Check(rejected, message);
            }
            string directory = Path.Combine(Path.GetTempPath(), "CardGameSafety-" + Guid.NewGuid().ToString("N"));
            var enemy = CreatureDefinition.CreateRuntime("safety_enemy", 2, 10);
            var go = new GameObject("Run Safety Fixture");
            try
            {
                var deck = PrototypeContent.StartingDecks.Decks[0].CreateRunDeck();
                var battle = new BattleModel(deck, new[] { enemy }, 42);
                int hand = battle.Hand.Count;
                Check(battle.Surrender().Succeeded, "Surrender rejected.");
                Check(battle.Outcome == BattleOutcome.PlayerLost && battle.PlayerHealth == 0, "Surrender did not lose.");
                Check(!battle.IsPlayerTurn && !battle.EndPlayerTurn().Succeeded && !battle.PlayCard(0).Succeeded,
                    "Commands remained available after surrender.");
                Check(!battle.Surrender().Succeeded && battle.Hand.Count == hand && battle.Enemies.Count == 1, "Repeated surrender mutated state.");
                var flow = go.AddComponent<RunFlowController>();
                typeof(RunFlowController).GetProperty(nameof(RunFlowController.CurrentRun)).SetValue(flow, new RunState(deck));
                void Set(string field, object value) => typeof(RunFlowController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(flow, value);
                Set("_activeBattle", battle);
                Set("_activeRewardPool", PrototypeContent.RewardPool);
                Check(flow.CompleteBattle(battle), "Lost result was not recorded.");
                Check(flow.CurrentRun.Health == 0 && flow.LastVictoryGold == 0 && flow.RewardOffer.Count == 0, "Surrender granted a reward.");
                Check(!flow.CompleteBattle(battle) && !flow.SkipReward(), "Loss result replayed or offered rewards.");
                flow.AbortRunAfterError();
                Check(flow.CurrentRun == null && flow.CurrentRunDeck == null && flow.ActiveStartingDeck == null
                    && flow.CurrentShop == null && flow.RewardOffer.Count == 0, "Unsafe run survived abort.");
                Check(!flow.CompleteBattle(battle) && !flow.TryAddPact(null), "Stale callbacks accepted after abort.");
                flow.AbortRunAfterError();
                Check(flow.CurrentRun == null, "Abort is not idempotent.");

                var config = Resources.Load<CardBalanceConfiguration>("Prototype/Configuration/CardBalance");
                var incomplete = new CardBalanceSession(config, new CardBalanceCandidate());
                bool unavailable = false;
                try { incomplete.CreateSaveData(); } catch (InvalidOperationException) { unavailable = true; }
                Check(unavailable, "Incomplete session could be saved.");
                // File fixture is deliberately marked unconfirmed; no fabricated completed simulation is asserted.
                var data = new CardBalanceSaveData
                {
                    SavedAtUtc = DateTime.UtcNow.ToString("O"), ApplicationVersion = "validation", UnityVersion = Application.unityVersion,
                    DeckId = "fixture", EncounterIds = new[] { "fixture_enemy" }, EnemyAI = "Mcts; iterations=96; UCT=0.7",
                    Original = new CardBalanceCandidate(), Recommendation = new CardBalanceCandidate { Cost = 2 },
                    Seed = 42, TrainingSeeds = 3, ValidationSeeds = 3, SearchRounds = 1, BattlesRun = 24,
                    Report = "Тест UTF-8: відьма, здоров’я, пакт. Баланс не підтверджено.",
                    InitialDeviation = 0.9, TrainingDeviation = 0.5, ValidationDeviation = 0.6
                };
                string first = CardBalanceResultStore.Save(directory, data);
                data.Original.Cost = 3;
                string second = CardBalanceResultStore.Save(directory, data);
                var restored = CardBalanceResultStore.LoadLatest(directory, out string latest);
                Check(first != second && File.Exists(first) && latest == second, "Save overwrote history or latest was wrong.");
                Check(restored.Report == data.Report && restored.Seed == 42 && restored.Original.Cost == 3
                    && restored.Recommendation.Cost == 2 && !restored.MeetsTestCriteria, "JSON round trip changed result.");
                Check(restored.EnemyAI == data.EnemyAI && restored.EncounterIds[0] == "fixture_enemy", "Experiment metadata lost.");
                restored.Original.Cost = 9;
                Check(CardBalanceResultStore.LoadLatest(directory, out _).Original.Cost == 3, "Loaded result aliased disk.");
                File.WriteAllText(Path.Combine(directory, "balance-zzzz.json.tmp"), "interrupted");
                Check(CardBalanceResultStore.LoadLatest(directory, out _) != null, "Temporary write was treated as a result.");
                restored.Version = 2;
                Reject(() => CardBalanceResultStore.Save(directory, restored), "Unknown schema accepted.");
                restored.Version = 1; restored.ValidationDeviation = double.NaN;
                Reject(() => CardBalanceResultStore.Save(directory, restored), "NaN accepted.");
                restored.ValidationDeviation = 0.6; restored.MeetsTestCriteria = true;
                Reject(() => CardBalanceResultStore.Save(directory, restored), "False balance confirmation accepted.");
                Check(Directory.GetFiles(directory, "*.json").Length == 2, "Rejected saves wrote results.");
                File.WriteAllText(second, "{broken");
                bool corrupt = false;
                try { CardBalanceResultStore.LoadLatest(directory, out _); }
                catch (InvalidDataException) { corrupt = true; } catch (ArgumentException) { corrupt = true; }
                Check(corrupt && File.Exists(first), "Corrupt newest result was accepted or old result destroyed.");
                Debug.Log("[RunSafetyValidation] PASS: " + checks + " real-Unity checks; no gameplay assets changed.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                UnityEngine.Object.DestroyImmediate(enemy);
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [MenuItem("Card Game/Testing/Trigger Critical Battle Error")]
        public static void TriggerCriticalBattleError()
        {
            var battle = UnityEngine.Object.FindAnyObjectByType<BattleSceneController>();
            if (!Application.isPlaying || battle == null)
            { Debug.LogWarning("Start a test battle in Play Mode first. This command ends that test run."); return; }
            SceneFailureHandler.Execute(battle.gameObject.scene,
                () => throw new InvalidOperationException("Controlled critical battle error for recovery verification."));
        }
    }
}
#endif
