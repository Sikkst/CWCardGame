using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace CardGamePrototype.Battle
{
    public enum BattleTestStopReason { PlayerWon, PlayerLost, TurnLimit, ActionLimit, InvalidAction, RuleError }

    public sealed class BattleTestStep
    {
        public int Turn { get; }
        public string Action { get; }
        public bool Succeeded { get; }
        public string Message { get; }
        public string StateAfter { get; }
        internal BattleTestStep(int turn, string action, bool succeeded, string message, string stateAfter)
        { Turn = turn; Action = action; Succeeded = succeeded; Message = message; StateAfter = stateAfter; }
    }

    /// <summary>Immutable record of one simulation. A limit/error is never counted as a player defeat.</summary>
    public sealed class BattleTestReport
    {
        public string ScenarioName { get; }
        public string DeckId { get; }
        public string EncounterId { get; }
        public int Seed { get; }
        public string PlayerPolicy { get; }
        public string EnemyPolicy { get; }
        public string Setup { get; }
        public string InitialState { get; }
        public string FinalState { get; }
        public BattleTestStopReason StopReason { get; }
        public BattleOutcome Outcome { get; }
        public string Error { get; }
        public int PlayerHealth { get; }
        public int PlayerMaxHealth { get; }
        public int RemainingEnemies { get; }
        public long RemainingEnemyHealth { get; }
        public int TurnsPlayed { get; }
        public IReadOnlyList<BattleTestStep> Steps { get; }
        public IReadOnlyDictionary<string, int> CardsPlayed { get; }
        public bool IsCompleted => StopReason == BattleTestStopReason.PlayerWon || StopReason == BattleTestStopReason.PlayerLost;

        internal BattleTestReport(BattleTestScenario scenario, string policy, string enemyPolicy, string setup,
            string initial, BattleModel battle, BattleTestStopReason stop, string error,
            List<BattleTestStep> steps, Dictionary<string, int> cardsPlayed)
        {
            ScenarioName = scenario.name; DeckId = scenario.StartingDeck.Id; EncounterId = scenario.Encounter.Id;
            Seed = scenario.Seed; PlayerPolicy = policy; EnemyPolicy = enemyPolicy; Setup = setup;
            InitialState = initial; FinalState = CaptureState(battle); StopReason = stop; Outcome = battle.Outcome;
            Error = error ?? string.Empty; PlayerHealth = battle.PlayerHealth; PlayerMaxHealth = battle.PlayerMaxHealth;
            RemainingEnemies = battle.Enemies.Count;
            foreach (CreatureState enemy in battle.Enemies) RemainingEnemyHealth += enemy.Health;
            TurnsPlayed = steps.Count == 0 ? 0 : steps[steps.Count - 1].Turn;
            Steps = new List<BattleTestStep>(steps).AsReadOnly();
            CardsPlayed = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(cardsPlayed, StringComparer.Ordinal));
        }

        public string ToText()
        {
            var text = new StringBuilder();
            text.AppendLine("ТЕСТОВИЙ БІЙ / формат 1").Append("Сценарій: ").AppendLine(ScenarioName)
                .Append("Колода: ").AppendLine(DeckId).Append("Зіткнення: ").AppendLine(EncounterId)
                .Append("Seed: ").AppendLine(Seed.ToString()).Append("Гравець: ").AppendLine(PlayerPolicy)
                .Append("Вороги: ").AppendLine(EnemyPolicy).AppendLine(Setup)
                .Append("Завершення: ").AppendLine(StopReason.ToString()).Append("Стан бою: ").AppendLine(Outcome.ToString())
                .Append("Ходів оброблено: ").Append(TurnsPlayed).Append("; команд: ").AppendLine(Steps.Count.ToString())
                .Append("Здоров’я: ").Append(PlayerHealth).Append('/').Append(PlayerMaxHealth)
                .Append("; ворогів: ").Append(RemainingEnemies).Append("; їхнє здоров’я: ").AppendLine(RemainingEnemyHealth.ToString())
                .AppendLine("Початковий стан:").AppendLine(InitialState);
            foreach (BattleTestStep step in Steps)
                text.Append("Хід ").Append(step.Turn).Append(" | ").Append(step.Action).Append(" | ")
                    .AppendLine(step.Succeeded ? "Виконано" : "Відхилено")
                    .AppendLine(step.Message).AppendLine(step.StateAfter);
            text.AppendLine("Кінцевий стан:").AppendLine(FinalState).AppendLine("Розіграно карт:");
            var ids = new List<string>(CardsPlayed.Keys); ids.Sort(StringComparer.Ordinal);
            foreach (string id in ids) text.Append(id).Append(": ").AppendLine(CardsPlayed[id].ToString());
            if (Error.Length > 0) text.AppendLine("ПОМИЛКА:").AppendLine(Error);
            return text.ToString();
        }

        internal static string CaptureState(BattleModel battle)
        {
            var text = new StringBuilder();
            text.Append("Хід=").Append(battle.TurnNumber).Append("; HP=").Append(battle.PlayerHealth).Append('/').Append(battle.PlayerMaxHealth)
                .Append("; мана=").Append(battle.PlayerMana).Append('/').Append(battle.PlayerMaxMana)
                .Append("; блок=").Append(battle.PlayerBlock).Append("; добір=").Append(battle.DrawPileCount)
                .Append("; скид=").Append(battle.DiscardPileCount).Append("; виснажено=").Append(battle.ExhaustedCardCount)
                .Append("; результат=").Append(battle.Outcome).AppendLine().Append("Рука: ");
            for (int i = 0; i < battle.Hand.Count; i++) text.Append('[').Append(i).Append(':').Append(battle.Hand[i].Id).Append("] ");
            text.AppendLine().Append("Союзники: "); AppendCreatures(text, battle.Allies);
            text.AppendLine().Append("Вороги: "); AppendCreatures(text, battle.Enemies);
            return text.ToString();
        }

        private static void AppendCreatures(StringBuilder text, IReadOnlyList<CreatureState> creatures)
        {
            foreach (CreatureState creature in creatures)
            {
                text.Append('#').Append(creature.Id).Append(':').Append(creature.Definition.Id)
                    .Append(" atk=").Append(creature.Attack).Append(" hp=").Append(creature.Health).Append('/').Append(creature.MaxHealth)
                    .Append(" block=").Append(creature.Block).Append(" ready=").Append(creature.CanAttack).Append(" statuses=[");
                foreach (StatusState status in creature.Statuses) text.Append(status.Definition.Id).Append(':').Append(status.RemainingTurns).Append(' ');
                text.Append("] ");
            }
        }
    }
}
