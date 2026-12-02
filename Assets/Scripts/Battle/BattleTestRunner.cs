using System;
using System.Collections.Generic;
using System.Text;
using CardGamePrototype.AI;
using CardGamePrototype.Core;
using CardGamePrototype.Dungeon;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Battle
{
    /// <summary>Runs one bounded, seeded battle with fresh state and no scenes, UI or run rewards.</summary>
    public static class BattleTestRunner
    {
        public static BattleTestReport Run(BattleTestScenario scenario, ITestPlayerPolicy policy = null,
            Func<int, IEnemyTargetSelector> enemyFactory = null, CardDefinition additionalCard = null)
        {
            if (scenario == null) throw new ArgumentNullException(nameof(scenario));
            scenario.Validate();
            policy = policy ?? new RuleBasedTestPlayer();
            if (string.IsNullOrWhiteSpace(policy.Name)) throw new ArgumentException("Test policy requires a stable name.", nameof(policy));
            var run = new RunState(scenario.StartingDeck.CreateRunDeck(), DungeonProgress.Generate(new Random(scenario.Seed)));
            if (additionalCard != null) run.Deck.AddCard(additionalCard);
            foreach (var pact in scenario.StartingDeck.StartingPacts) run.TryAddPact(pact);
            run.Heal(run.MaxHealth);
            if (!scenario.FullHealth) run.RecordBattleHealth(scenario.InitialHealth);
            IEnemyTargetSelector enemies = enemyFactory != null ? enemyFactory(scenario.Seed)
                : scenario.EnemyAI != null ? scenario.EnemyAI.CreateSelector(scenario.Seed) : new RandomEnemyTargetSelector(scenario.Seed);
            if (enemies == null) throw new InvalidOperationException("Enemy policy factory returned null.");
            var battle = new BattleModel(run.Deck, scenario.Encounter.CreateFormation(), scenario.Seed, enemies,
                run.Health, run.MaxHealth, run.AlliedCreatureDamageBonus, run.PhysicalActionBlockBonus, run.FirstHealthCardManaBonus);
            string initial = BattleTestReport.CaptureState(battle);
            string setup = DescribeSetup(scenario, run, additionalCard);
            var steps = new List<BattleTestStep>();
            var cardsPlayed = new Dictionary<string, int>(StringComparer.Ordinal);
            BattleTestStopReason stop;
            string error = null;
            while (true)
            {
                if (battle.Outcome != BattleOutcome.InProgress)
                { stop = battle.Outcome == BattleOutcome.PlayerWon ? BattleTestStopReason.PlayerWon : BattleTestStopReason.PlayerLost; break; }
                if (battle.TurnNumber > scenario.TurnLimit) { stop = BattleTestStopReason.TurnLimit; break; }
                if (steps.Count >= scenario.ActionLimit) { stop = BattleTestStopReason.ActionLimit; break; }
                int turn = battle.TurnNumber;
                string attemptedAction = "Вибір дії";
                try
                {
                    BattleAction action = policy.ChooseAction(battle);
                    if (action == null) { stop = BattleTestStopReason.InvalidAction; error = "Player policy returned null."; break; }
                    string cardId = action.Type == BattleActionType.PlayCard && action.HandIndex >= 0 && action.HandIndex < battle.Hand.Count
                        ? battle.Hand[action.HandIndex].Id : null;
                    string description = DescribeAction(action, cardId);
                    attemptedAction = description;
                    BattleCommandResult result = action.Execute(battle);
                    var message = new StringBuilder(result.Message);
                    if (action.Type == BattleActionType.EndTurn)
                        foreach (string line in battle.LastEnemyTurnLog) message.AppendLine().Append(line);
                    foreach (string line in battle.LastAbilityLog) message.AppendLine().Append(line);
                    steps.Add(new BattleTestStep(turn, description, result.Succeeded, message.ToString(), BattleTestReport.CaptureState(battle)));
                    if (!result.Succeeded) { stop = BattleTestStopReason.InvalidAction; error = result.Message; break; }
                    if (cardId != null) cardsPlayed[cardId] = cardsPlayed.TryGetValue(cardId, out int count) ? count + 1 : 1;
                }
                catch (Exception exception)
                {
                    // Preserve the full failure; a broken simulation must not become a balance defeat.
                    stop = BattleTestStopReason.RuleError;
                    error = exception.ToString();
                    steps.Add(new BattleTestStep(turn, attemptedAction, false, exception.Message, BattleTestReport.CaptureState(battle)));
                    break;
                }
            }
            return new BattleTestReport(scenario, policy.Name, enemies.GetType().Name, setup, initial, battle, stop, error, steps, cardsPlayed);
        }

        private static string DescribeAction(BattleAction action, string cardId)
        {
            switch (action.Type)
            {
                case BattleActionType.PlayCard:
                    return "Карта [" + action.HandIndex + "] " + (cardId ?? "<відсутня>")
                        + "; ворог=" + (action.EnemyTargetId?.ToString() ?? "—") + "; союзник=" + (action.AllyTargetId?.ToString() ?? "—");
                case BattleActionType.AttackWithCreature: return "Атака #" + action.AllyId + " → #" + action.EnemyTargetId;
                case BattleActionType.EndTurn: return "Завершити хід";
                default: throw new InvalidOperationException("Unknown battle action.");
            }
        }

        private static string DescribeSetup(BattleTestScenario scenario, RunState run, CardDefinition additionalCard)
        {
            var text = new StringBuilder();
            var creatures = new Queue<CreatureDefinition>();
            text.Append("Ліміти: ходів=").Append(scenario.TurnLimit).Append(", команд=").Append(scenario.ActionLimit).AppendLine();
            text.Append("Налаштування ШІ сценарію: ").AppendLine(scenario.EnemyAI != null ? scenario.EnemyAI.ToString() : "Random (legacy)");
            foreach (var entry in scenario.StartingDeck.Cards)
            {
                text.Append(entry.Copies).Append(" x ").Append(entry.Card.Id).Append(" | ").Append(entry.Card.Category)
                    .Append(" | ").Append(entry.Card.CostResource).Append(':').Append(entry.Card.Cost)
                    .Append(" | exhaust=").Append(entry.Card.Exhausts).Append(" | ").AppendLine(entry.Card.Description);
                AppendEffects(text, entry.Card.Effects, creatures);
            }
            foreach (var pact in run.Pacts) text.Append("Пакт: ").Append(pact.Id).Append(" | ").Append(pact.Bonus).Append('=').AppendLine(pact.Amount.ToString());
            if (additionalCard != null)
            {
                text.Append("Додано 1 x ").Append(additionalCard.Id).Append(" | ").Append(additionalCard.Category)
                    .Append(" | ").Append(additionalCard.CostResource).Append(':').Append(additionalCard.Cost)
                    .Append(" | exhaust=").AppendLine(additionalCard.Exhausts.ToString());
                AppendEffects(text, additionalCard.Effects, creatures);
            }
            foreach (var enemy in scenario.Encounter.Enemies)
            {
                text.Append("Ворог: ").Append(enemy.Id).Append(" | ").Append(enemy.Attack).Append('/').AppendLine(enemy.MaxHealth.ToString());
                creatures.Enqueue(enemy);
            }
            var visited = new HashSet<CreatureDefinition>();
            while (creatures.Count > 0)
            {
                CreatureDefinition creature = creatures.Dequeue();
                if (!visited.Add(creature)) continue;
                text.Append("Істота: ").Append(creature.Id).Append(" | ").Append(creature.Attack).Append('/').AppendLine(creature.MaxHealth.ToString());
                foreach (CreatureAbilityDefinition ability in creature.Abilities)
                {
                    text.Append("  ").Append(ability.Trigger).Append(": ").AppendLine(ability.DisplayName);
                    AppendEffects(text, ability.Effects, creatures);
                }
            }
            text.Append("Повторення потребує незмінних assets, правил, політик і середовища виконання.");
            return text.ToString();
        }

        private static void AppendEffects(StringBuilder text, IReadOnlyList<CardEffectDefinition> effects, Queue<CreatureDefinition> creatures)
        {
            foreach (CardEffectDefinition effect in effects)
            {
                text.Append("  ").Append(effect.Effect).Append(" → ").Append(effect.Target).Append(" amount=").Append(effect.Amount)
                    .Append(" atk=").Append(effect.AttackChange).Append(" hp=").Append(effect.HealthChange);
                if (effect.Creature != null) { text.Append(" creature=").Append(effect.Creature.Id); creatures.Enqueue(effect.Creature); }
                if (effect.Status != null)
                    text.Append(" status=").Append(effect.Status.Id).Append(" atk=").Append(effect.Status.AttackChange)
                        .Append(" hp=").Append(effect.Status.HealthChange).Append(" turns=").Append(effect.Status.DurationTurns);
                text.AppendLine();
            }
        }
    }
}
