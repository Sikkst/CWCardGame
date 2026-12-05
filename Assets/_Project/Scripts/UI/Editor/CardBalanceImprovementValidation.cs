#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using CardGamePrototype.Dungeon;
using UnityEditor;
using UnityEngine;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Regression, independent-holdout checks and replay of the reported 3-mana 14/3 summon.</summary>
    public static class CardBalanceImprovementValidation
    {
        private static readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();
        private static T Own<T>(T value) where T : UnityEngine.Object { Owned.Add(value); return value; }
        private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        private static void Set(UnityEngine.Object asset, string field, UnityEngine.Object value)
        { var s = new SerializedObject(asset); s.FindProperty(field).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static void SetInt(UnityEngine.Object asset, string field, int value)
        { var s = new SerializedObject(asset); s.FindProperty(field).intValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static CardBalanceSession Execute(CardBalanceConfiguration configuration, CardBalanceCandidate input, string name)
        {
            var clock = Stopwatch.StartNew(); var session = new CardBalanceSession(configuration, input);
            foreach (var step in session.Execute()) { }
            var data = session.CreateSaveData(); data.Validate();
            Directory.CreateDirectory("Logs/BalanceV2");
            File.WriteAllText("Logs/BalanceV2/" + name + ".txt", session.Report);
            File.WriteAllText("Logs/BalanceV2/" + name + ".json", JsonUtility.ToJson(data, true));
            var restored = JsonUtility.FromJson<CardBalanceSaveData>(JsonUtility.ToJson(data)); restored.Validate();
            Check(restored.CandidatesEvaluated == session.CandidatesEvaluated && restored.Conclusion == session.Conclusion, "New metadata lost in round trip.");
            restored.AlgorithmRevision = 0; restored.FailureReasons = null; restored.Validate();
            Check(session.CandidatesEvaluated <= configuration.CandidateBudget, "Candidate budget exceeded.");
            UnityEngine.Debug.Log("[BalanceV2] " + name + ": " + session.Recommendation + "; training=" + session.TrainingDeviation
                + "; holdout=" + session.ValidationDeviation + "; success=" + session.MeetsTestCriteria
                + "; candidates=" + session.CandidatesEvaluated + "; seconds=" + clock.Elapsed.TotalSeconds);
            return session;
        }
        private static CardBalanceConfiguration Fixture(CardBalanceConfiguration source)
        {
            var deck = Own(UnityEngine.Object.Instantiate(source.DeckFor(CardCategory.PhysicalAction)));
            var serialized = new SerializedObject(deck);
            var entries = serialized.FindProperty("_cards"); entries.arraySize = 1;
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("_card").objectReferenceValue = Resources.Load<CardDefinition>("Prototype/Cards/Strike");
            entries.GetArrayElementAtIndex(0).FindPropertyRelative("_copies").intValue = 1;
            serialized.FindProperty("_startingPacts").arraySize = 0; serialized.ApplyModifiedPropertiesWithoutUndo();
            var enemy = Own(CreatureDefinition.CreateRuntime("balance_fixture_enemy", 0, 1));
            var normal = Own(EncounterDefinition.CreateRuntime("balance_fixture_normal", "Fixture", new[] { enemy }));
            var boss = Own(EncounterDefinition.CreateRuntime("balance_fixture_boss", "Fixture boss", new[] { enemy }));
            var dungeonSource = Resources.Load<DungeonDefinition>("Prototype/Configuration/Dungeon");
            if (dungeonSource == null) dungeonSource = PrototypeContent.Dungeon;
            var floor = Own(UnityEngine.Object.Instantiate(dungeonSource.Floors[0]));
            serialized = new SerializedObject(floor); var encounters = serialized.FindProperty("_encounters"); encounters.arraySize = 1;
            encounters.GetArrayElementAtIndex(0).objectReferenceValue = normal; serialized.FindProperty("_boss").objectReferenceValue = boss;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var dungeon = Own(UnityEngine.Object.Instantiate(dungeonSource));
            serialized = new SerializedObject(dungeon); var floors = serialized.FindProperty("_floors"); floors.arraySize = 1;
            floors.GetArrayElementAtIndex(0).objectReferenceValue = floor; serialized.ApplyModifiedPropertiesWithoutUndo();
            var config = Own(UnityEngine.Object.Instantiate(source));
            Set(config, "_dungeon", dungeon); Set(config, "_physicalDeck", deck); Set(config, "_spellDeck", deck); Set(config, "_summonDeck", deck);
            SetInt(config, "_trainingSeeds", 18); SetInt(config, "_validationSeeds", 30); SetInt(config, "_candidateBudget", 12); SetInt(config, "_searchRounds", 2);
            config.Validate(); return config;
        }
        public static void Run()
        {
            try
            {
                CardGamePrototype.Battle.Editor.CardBalanceValidation.Run();
                CardGamePrototype.Battle.Editor.RunSafetyValidation.Run();
                var source = Resources.Load<CardBalanceConfiguration>("Prototype/Configuration/CardBalance"); source.Validate();
                var fixture = Fixture(source);
                var confirmed = Execute(fixture, new CardBalanceCandidate { Cost = 1, Damage = 6 }, "confirmed-fixture");
                Check(confirmed.MeetsTestCriteria && confirmed.TrainingDeviation == 0 && confirmed.ValidationDeviation == 0,
                    "Equivalent useful card should satisfy the criterion in a deterministic fixture.");
                var unplayed = Execute(fixture, new CardBalanceCandidate { Category = CardCategory.Spell, Damage = 0, Healing = 1 }, "unplayed-fixture");
                Check(!unplayed.MeetsTestCriteria && unplayed.FailureReasons.Any(s => s.Contains("розіграшів")), "Unplayed heal was falsely confirmed.");
                SetInt(fixture, "_validationSeeds", 7);
                var differentHoldout = Execute(fixture, new CardBalanceCandidate { Cost = 1, Damage = 6 }, "holdout-isolation");
                Check(confirmed.Recommendation.ToString() == differentHoldout.Recommendation.ToString()
                    && confirmed.TrainingDeviation == differentHoldout.TrainingDeviation
                    && confirmed.CandidatesEvaluated == differentHoldout.CandidatesEvaluated, "Holdout leaked into search.");
                var original = new CardBalanceCandidate { Category = CardCategory.Summon, Rarity = ContentRarity.Rare, Cost = 3, Attack = 14, Health = 3 };
                var result = Execute(source, original, "reported-summon-14-3");
                Check(original.Cost == 3 && original.Attack == 14 && original.Health == 3, "Search changed the user's input.");
                File.WriteAllText("Logs/BalanceV2/validation.txt", "PASS: real assets and all three categories; repeatability; bounded search; confirmed and insufficient-exposure fixtures; holdout isolation; old/new save metadata; exact user-example replay. See per-case reports for actual success or failure.\n");
                UnityEngine.Debug.Log("[BalanceV2] VALIDATION PASS");
            }
            finally { for (int i = Owned.Count - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(Owned[i]); Owned.Clear(); }
        }
    }
}
#endif
