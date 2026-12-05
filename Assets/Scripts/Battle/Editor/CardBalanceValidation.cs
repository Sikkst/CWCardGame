#if UNITY_EDITOR
using System;
using System.Linq;
using CardGamePrototype.Cards;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CardGamePrototype.Battle.Editor
{
    /// <summary>Runs real-asset regression checks without starting a run or saving any asset.</summary>
    public static class CardBalanceValidation
    {
        [MenuItem("Card Game/Validate Card Balance")]
        public static void Run()
        {
            var source = Resources.Load<CardBalanceConfiguration>("Prototype/Configuration/CardBalance");
            if (source == null) throw new InvalidOperationException("Missing card balance configuration.");
            source.Validate();
            var configuration = UnityEngine.Object.Instantiate(source);
            int checks = 0;
            void Check(bool condition, string message)
            { if (!condition) throw new InvalidOperationException(message); checks++; }
            try
            {
                var serialized = new SerializedObject(configuration);
                serialized.FindProperty("_trainingSeeds").intValue = 3;
                serialized.FindProperty("_validationSeeds").intValue = 3;
                serialized.FindProperty("_searchRounds").intValue = 2;
                serialized.FindProperty("_candidateBudget").intValue = 16;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                string sourceBefore = EditorJsonUtility.ToJson(source);
                string catalogBefore = EditorJsonUtility.ToJson(PrototypeContent.Catalog);
                string[] decksBefore = Enum.GetValues(typeof(CardCategory)).Cast<CardCategory>()
                    .Select(c => EditorJsonUtility.ToJson(configuration.DeckFor(c))).ToArray();
                var candidates = new[] {
                    new CardBalanceCandidate(),
                    new CardBalanceCandidate { Cost = 0, Damage = 50 },
                    new CardBalanceCandidate { Category = CardCategory.Spell, Cost = 10, Damage = 1 },
                    new CardBalanceCandidate { Category = CardCategory.Spell, Resource = CardCostResource.Health, Cost = 4, Damage = 8, Healing = 2 },
                    new CardBalanceCandidate { Category = CardCategory.Summon, Cost = 0, Attack = 30, Health = 50 },
                    new CardBalanceCandidate { Category = CardCategory.Summon, Cost = 2, Attack = 0, Health = 5 }
                };
                int battles = 0;
                foreach (var candidate in candidates)
                {
                    string input = candidate.ToString();
                    var session = new CardBalanceSession(configuration, candidate);
                    foreach (var step in session.Execute()) { }
                    var repeat = new CardBalanceSession(configuration, candidate);
                    foreach (var step in repeat.Execute()) { }
                    battles += session.BattlesRun + repeat.BattlesRun;
                    Check(session.Report == repeat.Report, "Non-reproducible balance session.");
                    Check(session.Report.Length > 0 && session.Recommendation != null, "Missing result.");
                    if (session.InitialCardBattles >= Math.Max(3, (configuration.GetEncounters().Count * 2 * configuration.TrainingSeeds + 9) / 10))
                        Check(session.TrainingDeviation <= session.InitialDeviation + 0.000001, "Search worsened an exposed original.");
                    Check(session.CandidatesEvaluated <= configuration.CandidateBudget, "Search exceeded candidate budget.");
                    Check((session.FailureReasons.Length == 0) == session.MeetsTestCriteria, "Verdict reasons contradict success flag.");
                    session.CreateSaveData().Validate();
                    Check(candidate.ToString() == input, "Search mutated user input.");
                    session.Recommendation.Validate(); checks++;
                    Check(session.Recommendation.Category == candidate.Category && session.Recommendation.Resource == candidate.Resource
                        && session.Recommendation.Rarity == candidate.Rarity && session.Recommendation.Exhausts == candidate.Exhausts, "Search changed card identity.");
                    if (candidate.Category == CardCategory.Summon && candidate.Attack == 30)
                        Check(session.Recommendation.ToString() != input, "Overpowered summon was not adjusted.");
                    Debug.Log("[CardBalanceValidation] " + input + " -> " + session.Recommendation
                        + "; deviation " + session.InitialDeviation + " -> " + session.TrainingDeviation
                        + "; validation " + session.ValidationDeviation + "; criteria " + session.MeetsTestCriteria);
                }
                // Disposing between yields must release the current temporary candidate and scenario.
                int before = Resources.FindObjectsOfTypeAll<CardDefinition>().Length;
                using (var work = new CardBalanceSession(configuration, candidates[0]).Execute().GetEnumerator())
                    for (int i = 0; i < configuration.GetEncounters().Count * 6 + 3; i++) Check(work.MoveNext(), "Unexpected early completion.");
                Check(Resources.FindObjectsOfTypeAll<CardDefinition>().Length == before, "Cancellation leaked a test card.");
                var invalid = new CardBalanceCandidate { Cost = -1 };
                bool rejected = false;
                try { invalid.Validate(); } catch (ArgumentException) { rejected = true; }
                Check(rejected, "Negative cost accepted.");
                Check(sourceBefore == EditorJsonUtility.ToJson(source), "Source configuration changed.");
                Check(catalogBefore == EditorJsonUtility.ToJson(PrototypeContent.Catalog), "Catalog changed.");
                int index = 0;
                foreach (CardCategory category in Enum.GetValues(typeof(CardCategory)))
                    Check(decksBefore[index++] == EditorJsonUtility.ToJson(configuration.DeckFor(category)), "Starter template changed.");
                string scenePath = "Assets/Scenes/CardBalance.unity";
                Check(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == scenePath), "Balance scene missing from build.");
                var scene = EditorSceneManager.OpenPreviewScene(scenePath);
                try { Check(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UI.CardBalanceSceneController>(true)).Count() == 1, "Scene controller missing."); }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
                Debug.Log("[CardBalanceValidation] PASS: " + checks + " real-Unity checks; " + battles + " automated battles.");
            }
            finally { UnityEngine.Object.DestroyImmediate(configuration); }
        }
    }
}
#endif
