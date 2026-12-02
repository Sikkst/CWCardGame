#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using CardGamePrototype.AI;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace CardGamePrototype.Battle.Editor
{
    /// <summary>Real-rule tactical, isolation, deterministic search and content regression checks.</summary>
    public static class MctsValidation
    {
        private sealed class ProbePolicy : IEnemyTurnTargetSelector
        {
            public Func<EnemyTurnSimulation, int?> Choose;
            public int? SelectTarget(EnemyTurnSimulation position) => Choose(position);
            public int? SelectTarget(IReadOnlyList<int> ids) => throw new InvalidOperationException("Missing context.");
        }

        [MenuItem("Card Game/Validate MCTS")]
        public static void Run()
        {
            var owned = new List<UnityEngine.Object>();
            int checks = 0;
            void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; }
            T Own<T>(T value) where T : UnityEngine.Object { owned.Add(value); return value; }
            CreatureDefinition Creature(string id, int attack, int health, params CreatureAbilityDefinition[] abilities)
                => Own(CreatureDefinition.CreateRuntime(id, attack, health, abilities));
            CardDefinition Card(params CardEffectDefinition[] effects)
                => Own(CardDefinition.CreateRuntime("fixture", effects.Any(e => e.Effect == CardEffect.Summon) ? CardCategory.Summon : CardCategory.Spell,
                    ContentRarity.Common, CardCostResource.Mana, 0, false, effects));
            CardEffectDefinition Summon(CreatureDefinition creature, int count = 1)
                => new CardEffectDefinition(CardEffect.Summon, CardTarget.AlliedBoard, count, creature);
            void Play(BattleModel model) { Check(model.PlayCard(0, model.Enemies[0].Id).Succeeded, "Fixture play rejected."); }
            try
            {
                var source = PrototypeContent.EnemyAI; source.Validate();
                Check(source.Algorithm == EnemyAIAlgorithm.Mcts, "Gameplay MCTS is not configured.");
                var ally = Creature("strong_ally", 20, 20);
                var enemy = Creature("lethal", 3, 7);
                var summon = Card(Summon(ally));
                for (int seed = 0; seed < 12; seed++)
                {
                    var ai = new MctsEnemyTargetSelector(seed);
                    var battle = new BattleModel(new RunDeck(new[] { summon }), new[] { enemy }, seed, ai, playerHealth: 3);
                    Play(battle); battle.EndPlayerTurn();
                    Check(battle.Outcome == BattleOutcome.PlayerLost && battle.Allies.Count == 1, "MCTS missed direct lethal.");
                    Check(ai.LastIterations == MctsEnemyTargetSelector.DefaultIterations, "Search exceeded or skipped iteration budget.");
                    Check(ai.LastNodeCount <= ai.LastIterations + 1, "Too many expanded nodes.");
                }
                // Blocked witch versus a valuable, safe removal.
                var fragile = Creature("threat", 8, 3);
                var trader = Creature("trader", 3, 10);
                var blockSummon = Card(new CardEffectDefinition(CardEffect.Block, CardTarget.Witch, 10), Summon(fragile));
                for (int seed = 0; seed < 12; seed++)
                {
                    var battle = new BattleModel(new RunDeck(new[] { blockSummon }), new[] { trader }, seed, new MctsEnemyTargetSelector(seed));
                    Play(battle); battle.EndPlayerTurn();
                    Check(battle.Allies.Count == 0 && battle.Enemies[0].Health == 2 && battle.PlayerHealth == 30, "MCTS ignored valuable removal.");
                }
                // Two-step coordination: small attacker removes the 0/1, large attacker removes the 6/5.
                var smallAlly = Creature("small_ally", 0, 1); var largeAlly = Creature("large_ally", 6, 5);
                var smallEnemy = Creature("small_enemy", 1, 1); var largeEnemy = Creature("large_enemy", 5, 10);
                var formationCard = Card(new CardEffectDefinition(CardEffect.Block, CardTarget.Witch, 30), Summon(largeAlly), Summon(smallAlly));
                for (int seed = 0; seed < 12; seed++)
                {
                    var battle = new BattleModel(new RunDeck(new[] { formationCard }), new[] { smallEnemy, largeEnemy }, seed, new MctsEnemyTargetSelector(seed, 256));
                    Play(battle); battle.EndPlayerTurn();
                    Check(battle.Allies.Count == 0 && battle.Enemies.Count == 2, "MCTS did not coordinate remaining attacks.");
                }
                // Copy/rollout must not change the supplied position, live board, or subsequent shuffle.
                var roster = PrototypeContent.StartingDecks;
                var probe = new ProbePolicy();
                var inspected = new BattleModel(roster.Decks[2].CreateRunDeck(), PrototypeContent.Dungeon.Floors[0].Boss.CreateFormation(), 2026, probe);
                var control = new BattleModel(roster.Decks[2].CreateRunDeck(), PrototypeContent.Dungeon.Floors[0].Boss.CreateFormation(), 2026, new WitchPolicy());
                int summonIndex = Enumerable.Range(0, inspected.Hand.Count).First(i => inspected.Hand[i].Category == CardCategory.Summon);
                Check(inspected.PlayCard(summonIndex).Succeeded && control.PlayCard(summonIndex).Succeeded,
                    "Isolation fixture requires an ally so MCTS actually searches.");
                probe.Choose = position =>
                {
                    string liveBefore = Fingerprint(inspected);
                    string supplied = Fingerprint(position);
                    var ai = new MctsEnemyTargetSelector(83);
                    int? first = ai.SelectTarget(position);
                    Check(first == new MctsEnemyTargetSelector(83).SelectTarget(position), "Seeded MCTS is not repeatable.");
                    Check(Fingerprint(position) == supplied, "MCTS mutated its supplied snapshot.");
                    for (int i = 0; i < 12; i++)
                    {
                        var copy = position.Copy();
                        while (!copy.IsComplete) copy.ApplyTarget(null);
                        Check(Fingerprint(position) == supplied && Fingerprint(inspected) == liveBefore, "Rollout mutated another state.");
                    }
                    return null;
                };
                inspected.EndPlayerTurn(); control.EndPlayerTurn();
                Check(Fingerprint(inspected) == Fingerprint(control), "Search consumed live random stream or changed hand/state.");

                // Simulated and real end-of-turn statuses, abilities and death chains must agree.
                void Compare(CardDefinition fixture, CreatureDefinition[] enemies, int hp, int? target)
                {
                    var p = new ProbePolicy(); string simulated = null;
                    p.Choose = position =>
                    {
                        if (simulated == null)
                        {
                            var copy = position.Copy();
                            while (!copy.IsComplete) copy.ApplyTarget(target);
                            simulated = Fingerprint(copy);
                        }
                        return target;
                    };
                    var battle = new BattleModel(new RunDeck(new[] { fixture }), enemies, 13, p, playerHealth: hp);
                    Play(battle);
                    if (target.HasValue) target = battle.Allies[0].Id;
                    battle.EndPlayerTurn();
                    Check(simulated == BoardFingerprint(battle), "Simulation disagrees with actual resolution.");
                }
                var wisp = Resources.Load<CreatureDefinition>("Prototype/Creatures/Wisp");
                if (wisp == null) wisp = roster.Decks[2].Cards.Select(e => e.Card).SelectMany(c => c.Effects)
                    .Where(e => e.Creature != null && e.Creature.Abilities.Count > 0).Select(e => e.Creature).First();
                Compare(Card(Summon(wisp)), new[] { Creature("wisp_killer", wisp.MaxHealth, 20) }, 20, 1);
                Compare(summon, PrototypeContent.Dungeon.Floors[0].Boss.CreateFormation(), 30, null);
                var death = Ability(CreatureTrigger.OnDeath, new CardEffectDefinition(CardEffect.Damage, CardTarget.Witch, 1));
                var doomed = Creature("doomed", 1, 1, death);
                Compare(Card(Summon(doomed)), new[] { Creature("last_enemy", 1, 1) }, 1, 1);
                var spawned = Creature("spawned", 7, 10);
                var summoner = Creature("summoner", 5, 1, Ability(CreatureTrigger.OnDeath,
                    new CardEffectDefinition(CardEffect.Summon, CardTarget.FriendlyBoard, 1, spawned)));
                Compare(Card(Summon(Creature("retaliator", 1, 10))), new[] { summoner }, 30, 1);
                var status = Own(ScriptableObject.CreateInstance<StatusDefinition>());
                Set(status, "_id", "temporary_hp"); Set(status, "_displayName", "Temporary HP");
                Set(status, "_healthChange", 2); Set(status, "_durationTurns", 1);
                var statusCard = Card(new CardEffectDefinition(CardEffect.ApplyStatus, CardTarget.SelectedEnemy, status: status),
                    new CardEffectDefinition(CardEffect.Damage, CardTarget.SelectedEnemy, 2));
                Compare(statusCard, new[] { Creature("expiring", 0, 1) }, 30, null);

                // Seven versus seven: exercise the full branching factor and report a measured budget.
                var worstCard = Card(Summon(Creature("seven_allies", 2, 10), 7));
                var worstEnemy = Creature("seven_enemies", 2, 10);
                var timedAI = new MctsEnemyTargetSelector(2026);
                var worst = new BattleModel(new RunDeck(new[] { worstCard }), Enumerable.Repeat(worstEnemy, 7), 2026, timedAI);
                Play(worst); var timer = Stopwatch.StartNew(); worst.EndPlayerTurn(); timer.Stop();
                Check(worst.IsPlayerTurn || worst.Outcome != BattleOutcome.InProgress, "Seven-slot turn did not finish.");
                Debug.Log("[MctsValidation] 7×7 enemy turn: " + timer.Elapsed.TotalMilliseconds.ToString("F2")
                    + " ms; last search: " + timedAI.LastSearchMilliseconds.ToString("F2") + " ms; nodes=" + timedAI.LastNodeCount);

                int fights = 0;
                foreach (var deck in roster.Decks)
                    foreach (var encounter in PrototypeContent.Dungeon.Floors[0].Encounters.Concat(new[] { PrototypeContent.Dungeon.Floors[0].Boss }))
                        for (int seed = 0; seed < 3; seed++)
                        {
                            var scenario = Own(BattleTestScenario.CreateRuntime(deck, encounter, 12345 + seed, source));
                            var first = BattleTestRunner.Run(scenario); var second = BattleTestRunner.Run(scenario);
                            Check(first.IsCompleted && second.IsCompleted, "Real-content MCTS battle failed: " + first.Error);
                            Check(first.ToText() == second.ToText(), "MCTS battle journal is not repeatable."); fights += 2;
                        }
                Debug.Log("[MctsValidation] PASS: " + checks + " checks; " + fights + " real-content battles.");
            }
            finally { foreach (var value in owned) UnityEngine.Object.DestroyImmediate(value); }
        }

        private sealed class WitchPolicy : IEnemyTargetSelector
        { public int? SelectTarget(IReadOnlyList<int> ids) => null; }

        private static CreatureAbilityDefinition Ability(CreatureTrigger trigger, params CardEffectDefinition[] effects)
        {
            var ability = new CreatureAbilityDefinition(); Set(ability, "_displayName", "Fixture ability");
            Set(ability, "_trigger", trigger); Set(ability, "_effects", effects); return ability;
        }
        private static void Set(object value, string field, object data)
            => value.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, data);
        private static string Boards(IReadOnlyList<CreatureState> allies, IReadOnlyList<CreatureState> enemies)
        {
            var text = new StringBuilder();
            foreach (var board in new[] { allies, enemies })
            {
                text.Append('|');
                foreach (var c in board)
                {
                    text.Append(c.Id).Append(':').Append(c.Attack).Append('/').Append(c.Health).Append('/').Append(c.MaxHealth).Append('/').Append(c.Block);
                    foreach (var s in c.Statuses) text.Append(':').Append(s.Definition.Id).Append('/').Append(s.RemainingTurns);
                    text.Append(';');
                }
            }
            return text.ToString();
        }
        private static string BoardFingerprint(BattleModel value)
            => value.Outcome + ":" + value.PlayerHealth + Boards(value.Allies, value.Enemies);
        private static string Fingerprint(EnemyTurnSimulation value)
            => value.Outcome + ":" + value.PlayerHealth + Boards(value.Allies, value.Enemies);
        private static string Fingerprint(BattleModel value)
            => BoardFingerprint(value) + ":" + value.PlayerMana + ":" + value.PlayerBlock + ":" + value.TurnNumber
                + ":" + value.DrawPileCount + ":" + value.DiscardPileCount + ":" + value.ExhaustedCardCount
                + ":" + string.Join(",", value.Hand.Select(c => c.Id));
    }
}
#endif
