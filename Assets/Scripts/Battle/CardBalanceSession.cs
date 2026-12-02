using System;
using System.Collections.Generic;
using System.Text;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using CardGamePrototype.Dungeon;
using UnityEngine;

namespace CardGamePrototype.Battle
{
    /// <summary>Paired battle batches and bounded numerical search. Yields after each battle for UI cancellation.</summary>
    public sealed class CardBalanceSession
    {
        public const double DeviationTolerance = 0.35;
        private readonly CardBalanceConfiguration _configuration;
        private readonly StartingDeckDefinition _deck;
        private readonly IReadOnlyList<EncounterDefinition> _encounters;
        private readonly CardBalanceCandidate _original;
        private readonly StringBuilder _history = new StringBuilder();
        public CardBalanceCandidate Recommendation { get; private set; }
        public string Progress { get; private set; } = "Підготовка";
        public string Report { get; private set; } = "";
        public int BattlesRun { get; private set; }
        public bool MeetsTestCriteria { get; private set; }
        public double InitialDeviation { get; private set; }
        public double TrainingDeviation { get; private set; }
        public double ValidationDeviation { get; private set; }

        /// <summary>Captures a completed experiment. Failed or cancelled batches cannot be saved as results.</summary>
        public CardBalanceSaveData CreateSaveData()
        {
            if (Recommendation == null || string.IsNullOrEmpty(Report))
                throw new InvalidOperationException("Немає завершеного результату для збереження.");
            var ids = new string[_encounters.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = _encounters[i].Id;
            var data = new CardBalanceSaveData
            {
                SavedAtUtc = DateTime.UtcNow.ToString("O"), ApplicationVersion = Application.version,
                UnityVersion = Application.unityVersion, DeckId = _deck.Id, EncounterIds = ids,
                EnemyAI = _configuration.EnemyAI != null ? _configuration.EnemyAI.ToString() : "Random (legacy)",
                Seed = _configuration.Seed, TrainingSeeds = _configuration.TrainingSeeds,
                ValidationSeeds = _configuration.ValidationSeeds, SearchRounds = _configuration.SearchRounds,
                Original = _original.Copy(), Recommendation = Recommendation.Copy(), BattlesRun = BattlesRun,
                MeetsTestCriteria = MeetsTestCriteria, InitialDeviation = InitialDeviation,
                TrainingDeviation = TrainingDeviation, ValidationDeviation = ValidationDeviation, Report = Report
            };
            data.Validate();
            return data;
        }

        public CardBalanceSession(CardBalanceConfiguration configuration, CardBalanceCandidate candidate)
        {
            if (configuration == null || candidate == null) throw new ArgumentNullException();
            configuration.Validate(); candidate.Validate();
            _configuration = configuration;
            _deck = configuration.DeckFor(candidate.Category);
            _encounters = configuration.GetEncounters();
            _original = candidate.Copy();
        }

        public IEnumerable<object> Execute()
        {
            if (BattlesRun != 0) throw new InvalidOperationException("A balance session can run only once.");
            var baseline = new Measurements(_encounters.Count * 2);
            foreach (var step in Measure(null, baseline, false, "Еталонна колода")) yield return step;
            CardBalanceCandidate best = _original.Copy();
            var bestResults = new Measurements(_encounters.Count * 2);
            foreach (var step in Measure(best, bestResults, false, "Початкова карта")) yield return step;
            double initialScore = Distance(baseline, bestResults);
            InitialDeviation = initialScore;
            double bestScore = initialScore;
            string originalMetrics = bestResults.Summary;
            var visited = new HashSet<string>(StringComparer.Ordinal) { best.ToString() };
            for (int round = 0; round < _configuration.SearchRounds && bestScore > 0.25; round++)
            {
                CardBalanceCandidate next = best;
                Measurements nextResults = bestResults;
                double nextScore = bestScore;
                foreach (var neighbour in best.Neighbours())
                {
                    if (!visited.Add(neighbour.ToString())) continue;
                    var results = new Measurements(_encounters.Count * 2);
                    foreach (var step in Measure(neighbour, results, false, "Пошук, крок " + (round + 1))) yield return step;
                    double score = Distance(baseline, results);
                    // Strict improvement and stable enumeration make equal-score choices reproducible.
                    if (score + 0.000001 < nextScore)
                    { next = neighbour; nextResults = results; nextScore = score; }
                }
                if (ReferenceEquals(next, best)) break;
                best = next; bestResults = nextResults; bestScore = nextScore;
                _history.Append("Крок ").Append(round + 1).Append(": ").Append(best).Append("; відхилення ")
                    .AppendLine(bestScore.ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
            }
            var validationBaseline = new Measurements(_encounters.Count * 2);
            foreach (var step in Measure(null, validationBaseline, true, "Перевірка: еталон")) yield return step;
            var validation = new Measurements(_encounters.Count * 2);
            foreach (var step in Measure(best, validation, true, "Перевірка: результат")) yield return step;
            double validationScore = Distance(validationBaseline, validation);
            TrainingDeviation = bestScore;
            ValidationDeviation = validationScore;
            bool exposed = bestResults.BattlesWithCard >= Math.Max(3, (bestResults.Count + 9) / 10)
                && validation.BattlesWithCard >= Math.Max(3, (validation.Count + 9) / 10);
            MeetsTestCriteria = bestScore <= DeviationTolerance && validationScore <= DeviationTolerance && exposed;
            Recommendation = best.Copy();
            var text = new StringBuilder();
            text.AppendLine(MeetsTestCriteria ? "Кандидат відповідає тестовому критерію." : "Баланс не підтверджено. Потрібна ручна перевірка / ширша вибірка.")
                .Append("Колода: ").AppendLine(_deck.DisplayName)
                .Append("ШІ ворогів: ").AppendLine(_configuration.EnemyAI != null ? _configuration.EnemyAI.ToString() : "Random (legacy)")
                .AppendLine("До колоди додано одну карту; початкові карти та пакт збережено.")
                .Append("Початково: ").AppendLine(_original.ToString()).Append("Рекомендація: ").AppendLine(best.ToString())
                .Append("Зерно: ").Append(_configuration.Seed).Append("; зіткнень: ").Append(_encounters.Count)
                .Append("; навчальних зерен: ").Append(_configuration.TrainingSeeds)
                .Append("; окремих перевірочних: ").AppendLine(_configuration.ValidationSeeds.ToString())
                .AppendLine("НАВЧАЛЬНА ВИБІРКА").Append("Еталон: ").AppendLine(baseline.Summary)
                .Append("Початкова карта: ").AppendLine(originalMetrics).Append("Після пошуку: ").AppendLine(bestResults.Summary)
                .Append("Відхилення до / після: ").Append(initialScore.ToString("F3")).Append(" / ").AppendLine(bestScore.ToString("F3"))
                .AppendLine("НЕЗАЛЕЖНІ ЗЕРНА").Append("Еталон: ").AppendLine(validationBaseline.Summary)
                .Append("Рекомендація: ").AppendLine(validation.Summary).Append("Відхилення: ").AppendLine(validationScore.ToString("F3"))
                .AppendLine("Критерій: середньоквадратичне нормоване відхилення ≤ 0,35 на обох вибірках; карта зіграна щонайменше у 10% боїв (мінімум 3).")
                .AppendLine("Масштаби за кожним зіткненням: 5 в.п. перемог, 10% максимального HP, 0,75 штрафного ходу. Поразка має 30 штрафних ходів.")
                .AppendLine("Рідкість зберігається; окремої цільової сили за рідкістю поки немає.")
                .AppendLine("Кожне зіткнення тестується у звичайному вигляді та з потрійним HP ворогів, щоб виявляти силу карт у довших боях. Це тестові копії, не зміна гри.")
                .AppendLine("Це локальний пошук і оцінка поточної простої політики гравця, не гарантія глобального балансу. Здібності, масові ефекти та синергії інших колод тут не оцінюються.")
                .Append("Виконано боїв: ").AppendLine(BattlesRun.ToString()).Append(_history);
            for (int i = 0; i < validation.Groups.Length; i++)
                text.Append(_encounters[i / 2].Id).Append(i % 2 == 0 ? " [звичайний]" : " [HP ×3]")
                    .Append(": еталон ").Append(validationBaseline.Groups[i].Summary)
                    .Append("; кандидат ").AppendLine(validation.Groups[i].Summary);
            Report = text.ToString();
            Progress = "Завершено";
        }

        private IEnumerable<object> Measure(CardBalanceCandidate candidate, Measurements results, bool validation, string stage)
        {
            CardDefinition card = null;
            CreatureDefinition creature = null;
            try
            {
                if (candidate != null) card = candidate.CreateCard(out creature);
                int seeds = validation ? _configuration.ValidationSeeds : _configuration.TrainingSeeds;
                for (int group = 0; group < _encounters.Count * 2; group++)
                {
                    EncounterDefinition encounter = _encounters[group / 2];
                    var stressCreatures = new List<CreatureDefinition>();
                    EncounterDefinition stress = null;
                    try
                    {
                        if (group % 2 == 1)
                        {
                            foreach (var enemy in encounter.Enemies)
                                stressCreatures.Add(CreatureDefinition.CreateRuntime(enemy.Id + "_stress", enemy.Attack,
                                    checked(enemy.MaxHealth * 3), new List<CreatureAbilityDefinition>(enemy.Abilities).ToArray()));
                            stress = EncounterDefinition.CreateRuntime(encounter.Id + "_stress", encounter.DisplayName + " [HP ×3]", stressCreatures.ToArray());
                            encounter = stress;
                        }
                        for (int seed = 0; seed < seeds; seed++)
                        {
                            // Disjoint ranges modulo int, identical across baseline and candidate; encounter order cannot alter seeds.
                            int randomSeed = unchecked(_configuration.Seed + (validation ? 100000 : 0) + seed);
                            var scenario = BattleTestScenario.CreateRuntime(_deck, encounter, randomSeed, _configuration.EnemyAI);
                            BattleTestReport report;
                            try { report = BattleTestRunner.Run(scenario, additionalCard: card); }
                            finally { DestroyTransient(scenario); }
                            BattlesRun++;
                            if (!report.IsCompleted)
                                throw new InvalidOperationException("Тест перервано: " + report.EncounterId + ", seed=" + randomSeed
                                    + ", " + report.StopReason + "\n" + report.Error);
                            results.Add(group, report);
                            Progress = stage + " • " + encounter.DisplayName + " • " + (seed + 1) + "/" + seeds + " • всього боїв: " + BattlesRun;
                            yield return null;
                        }
                    }
                    finally { DestroyTransient(stress); foreach (var enemy in stressCreatures) DestroyTransient(enemy); }
                }
            }
            finally { DestroyTransient(card); DestroyTransient(creature); }
        }

        private static void DestroyTransient(UnityEngine.Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }

        private static double Distance(Measurements baseline, Measurements candidate)
        {
            double total = 0;
            for (int i = 0; i < baseline.Groups.Length; i++)
            {
                var a = baseline.Groups[i]; var b = candidate.Groups[i];
                double wins = (a.WinRate - b.WinRate) / 0.05;
                double health = (a.Health - b.Health) / 0.10;
                double turns = (a.Turns - b.Turns) / 0.75;
                total += wins * wins + health * health + turns * turns;
            }
            return Math.Sqrt(total / (3 * baseline.Groups.Length));
        }

        private sealed class Measurements
        {
            public readonly Aggregate[] Groups;
            private readonly Aggregate _total = new Aggregate();
            public int Count => _total.Count;
            public int BattlesWithCard => _total.Exposure;
            public string Summary => _total.Summary;
            public Measurements(int count)
            { Groups = new Aggregate[count]; for (int i = 0; i < count; i++) Groups[i] = new Aggregate(); }
            public void Add(int group, BattleTestReport report) { Groups[group].Add(report); _total.Add(report); }
        }

        private sealed class Aggregate
        {
            public int Count;
            public int Exposure;
            private int _wins;
            private double _health;
            private double _turns;
            public double WinRate => (double)_wins / Count;
            public double Health => _health / Count;
            public double Turns => _turns / Count;
            public void Add(BattleTestReport report)
            {
                Count++;
                bool won = report.Outcome == BattleOutcome.PlayerWon;
                if (won) _wins++;
                _health += (double)report.PlayerHealth / report.PlayerMaxHealth;
                _turns += won ? report.TurnsPlayed : 30;
                if (report.CardsPlayed.ContainsKey(CardBalanceCandidate.CardId)) Exposure++;
            }
            public string Summary => $"{Count} боїв; перемоги {WinRate:P1}; HP {Health:P1}; штрафні ходи {Turns:F2}; карту зіграно у {Exposure} боях";
        }
    }
}
