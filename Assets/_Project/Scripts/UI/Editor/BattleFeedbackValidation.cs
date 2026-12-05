#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CardGamePrototype.AI;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using UnityEditor;
using UnityEngine;

namespace CardGamePrototype.UI.Editor
{
    /// <summary>Checks feedback ordering and isolation, then runs the existing tactical regression suite.</summary>
    public static class BattleFeedbackValidation
    {
        private sealed class Probe : IEnemyTurnTargetSelector
        {
            public int Calls;
            public int? SelectTarget(IReadOnlyList<int> targets) => throw new InvalidOperationException("Expected tactical context.");
            public int? SelectTarget(EnemyTurnSimulation position)
            {
                Calls++;
                var model = (BattleModel)typeof(EnemyTurnSimulation).GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(position);
                if (model.RecordFeedback || model.Feedback.Count != 0) throw new InvalidOperationException("Search inherited feedback.");
                var copy = position.Copy(); copy.ApplyTarget(null);
                var copiedModel = (BattleModel)typeof(EnemyTurnSimulation).GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(copy);
                if (copiedModel.Feedback.Count != 0) throw new InvalidOperationException("Rollout produced presentation events.");
                return new MctsEnemyTargetSelector(seed: 21).SelectTarget(position);
            }
        }
        [MenuItem("Card Game/Validate Battle Feedback")]
        public static void Run()
        {
            int checks = 0;
            var owned = new List<UnityEngine.Object>();
            void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; }
            CardDefinition Card(string id, CardCostResource cost, int amount, params CardEffectDefinition[] effects)
            {
                var card = CardDefinition.CreateRuntime(id, effects.Any(e => e.Effect == CardEffect.Summon) ? CardCategory.Summon : CardCategory.Spell,
                    ContentRarity.Common, cost, amount, false, effects); owned.Add(card); return card;
            }
            try
            {
                var enemy = CreatureDefinition.CreateRuntime("feedback_enemy", 1, 10); owned.Add(enemy);
                var card = Card("heal_damage", CardCostResource.Health, 2,
                    new CardEffectDefinition(CardEffect.Heal, CardTarget.Witch, 5),
                    new CardEffectDefinition(CardEffect.Damage, CardTarget.AllEnemies, 1));
                var battle = new BattleModel(new RunDeck(new[] { card }), new[] { enemy }, randomSeed: 1, playerHealth: 20) { RecordFeedback = true };
                Check(battle.CanPlayCard(0, null, null, out _), "Preflight permits fixture");
                Check(battle.Feedback.Count == 0, "Preflight is silent");
                Check(battle.PlayCard(0).Succeeded, "Card resolves");
                Check(battle.Feedback.Select(e => e.Kind).SequenceEqual(new[] { BattleFeedbackKind.CardPlayed, BattleFeedbackKind.Damage,
                    BattleFeedbackKind.Heal, BattleFeedbackKind.Damage }), "Payment, heal and damage retain exact order");
                Check(battle.Feedback[1].HealthChange == -2 && battle.Feedback[2].HealthChange == 5 && battle.PlayerHealth == 23, "Gross changes are preserved, not only net healing");
                Check(battle.Feedback[3].Creature.Health == 9 && battle.Feedback[3].HealthChange == -1, "Creature result is captured");
                var snapshot = battle.Feedback[3].Creature;
                battle.EndPlayerTurn();
                battle.PlayCard(0);
                Check(snapshot.Health == 9, "Feedback creature state is detached from later commands");

                var wisp = Resources.Load<CreatureDefinition>("Prototype/Creatures/WanderingWisp");
                var summon = Card("summon", CardCostResource.Mana, 0, new CardEffectDefinition(CardEffect.Summon, CardTarget.AlliedBoard, 1, wisp));
                var blast = Card("blast", CardCostResource.Mana, 0, new CardEffectDefinition(CardEffect.Damage, CardTarget.AllCreatures, 100));
                battle = new BattleModel(new RunDeck(new[] { summon, blast }), new[] { enemy }, randomSeed: 2, playerHealth: 20) { RecordFeedback = true };
                int index = Enumerable.Range(0, battle.Hand.Count).Single(i => battle.Hand[i] == summon);
                Check(battle.PlayCard(index).Succeeded && battle.Feedback.Any(e => e.Kind == BattleFeedbackKind.Summon), "Summon event exists");
                Check(battle.PlayCard(0).Succeeded, "Group damage resolves");
                var list = battle.Feedback.ToList();
                Check(list.Count(e => e.Kind == BattleFeedbackKind.Death) == 2, "One death per actual creature");
                Check(list.FindIndex(e => e.Kind == BattleFeedbackKind.Heal) > list.FindLastIndex(e => e.Kind == BattleFeedbackKind.Death), "Death ability follows death observations");
                Check(battle.PlayerHealth == 21 && battle.Outcome == BattleOutcome.PlayerWon, "Death heal and victory retain rules");

                var probe = new Probe();
                battle = new BattleModel(new RunDeck(new[] { summon, summon }), new[] { enemy, enemy }, randomSeed: 3, enemyTargetSelector: probe) { RecordFeedback = true };
                battle.PlayCard(0); battle.EndPlayerTurn();
                Check(probe.Calls > 0, "Context selector exercised");
                Check(battle.Feedback.Count(e => e.Kind == BattleFeedbackKind.Attack) == battle.LastEnemyTurnLog.Count, "Only executed attacks enter feedback");
                Check(battle.Feedback.Any(e => e.Kind == BattleFeedbackKind.Discard) || battle.DiscardPileCount > 0, "Discard path exercised");
                Check(battle.Feedback.Any(e => e.Kind == BattleFeedbackKind.Draw), "New hand draw is observed");
                var silent = new BattleModel(new RunDeck(new[] { card }), new[] { enemy }, randomSeed: 1, playerHealth: 20);
                silent.PlayCard(0); Check(silent.Feedback.Count == 0, "Default simulations allocate no event snapshots");
                int oldHealth = silent.PlayerHealth; Check(!silent.PlayCard(999).Succeeded && silent.PlayerHealth == oldHealth, "Rejected action remains unchanged");
                CardGamePrototype.Battle.Editor.MctsValidation.Run();
                Directory.CreateDirectory("Logs/Presentation");
                File.WriteAllText("Logs/Presentation/battle-feedback.txt", "PASS: " + checks + " feedback checks plus existing MCTS regression. Ordering, gross health deltas, detached states, death triggers, real enemy attacks only, silent search copies, draw and rejection.\n");
                Debug.Log("Battle feedback validation passed: " + checks + " checks.");
            }
            finally { foreach (var item in owned) UnityEngine.Object.DestroyImmediate(item); }
        }
    }
}
#endif
