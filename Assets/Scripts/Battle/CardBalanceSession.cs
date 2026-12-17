using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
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
        public const int InitialValidationSeedOffset = 100000;
        public const int SearchValidationSeedOffset = 200000;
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
        public string Conclusion { get; private set; } = "";
        public string[] FailureReasons { get; private set; } = Array.Empty<string>();
        public string SearchStopReason { get; private set; } = "";
        public int CandidatesEvaluated { get; private set; }
        public int InitialCardBattles { get; private set; }
        public double InitialDeviation { get; private set; }
        public double InitialValidationDeviation { get; private set; }
        public bool InitialMeetsTestCriteria { get; private set; }
        public bool SearchPerformed { get; private set; }
        public int ValidationSeedOffset { get; private set; }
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
                AlgorithmRevision = 3, CandidateBudget = _configuration.CandidateBudget,
                InitialValidationDeviation = InitialValidationDeviation, InitialMeetsTestCriteria = InitialMeetsTestCriteria,
                SearchPerformed = SearchPerformed, ValidationSeedOffset = ValidationSeedOffset,
                CandidatesEvaluated = CandidatesEvaluated, Conclusion = Conclusion,
                FailureReasons = (string[])FailureReasons.Clone(), SearchStopReason = SearchStopReason,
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
            foreach (var step in Measure(null, baseline, 0, "Еталонна колода: навчальна вибірка")) yield return step;
            var original = new Trial(_original.Copy(), 0, _encounters.Count * 2);
            foreach (var step in Evaluate(original, baseline, "Перевірка початкової карти: навчання")) yield return step;
            InitialDeviation = original.Deviation; InitialCardBattles = original.Results.BattlesWithCard;
            var initialValidationBaseline = new Measurements(_encounters.Count * 2);
            foreach (var step in Measure(null, initialValidationBaseline, InitialValidationSeedOffset,
                "Перша незалежна перевірка: еталон")) yield return step;
            var initialValidation = new Measurements(_encounters.Count * 2);
            foreach (var step in Measure(original.Candidate, initialValidation, InitialValidationSeedOffset,
                "Перша незалежна перевірка: початкова карта")) yield return step;
            InitialValidationDeviation = Distance(initialValidationBaseline, initialValidation);
            InitialMeetsTestCriteria = Exposed(original.Results) && InitialDeviation <= DeviationTolerance
                && Exposed(initialValidation) && InitialValidationDeviation <= DeviationTolerance;
            SearchPerformed = !InitialMeetsTestCriteria;
            var trials = new List<Trial> { original };
            _history.Append("Початкова карта: ").Append(original.Candidate)
                .Append("; навчальне D = ").Append(Format(InitialDeviation))
                .Append("; перше незалежне D = ").AppendLine(Format(InitialValidationDeviation));
            if (SearchPerformed)
            {
                var visited = new HashSet<string>(StringComparer.Ordinal) { original.Candidate.ToString() };
                foreach (var candidate in _original.StartingPoints(_deck))
                {
                    if (!visited.Add(candidate.ToString())) continue;
                    var trial = new Trial(candidate, trials.Count, _encounters.Count * 2);
                    foreach (var step in Evaluate(trial, baseline, "Старт " + (trials.Count + 1))) yield return step;
                    trials.Add(trial);
                    _history.Append("Старт ").Append(trials.Count).Append(": ").Append(candidate)
                        .Append("; відхилення ").AppendLine(Format(trial.Deviation));
                    if (trials.Count == 3) break;
                }
                var expanded = new HashSet<string>(StringComparer.Ordinal);
                SearchStopReason = "Досягнуто ліміту кроків пошуку.";
                for (int round = 0; round < _configuration.SearchRounds && trials.Count < _configuration.CandidateBudget; round++)
                {
                    trials.Sort(CompareTrials);
                    var frontier = new List<Trial>();
                    foreach (Trial trial in trials)
                    {
                        if (expanded.Contains(trial.Candidate.ToString())) continue;
                        frontier.Add(trial);
                        if (frontier.Count == 2) break;
                    }
                    if (frontier.Count == 0) { SearchStopReason = "Усі доступні напрямки перевірено."; break; }
                    foreach (Trial parent in frontier)
                    {
                        expanded.Add(parent.Candidate.ToString());
                        foreach (var candidate in parent.Candidate.Neighbours())
                        {
                            if (trials.Count >= _configuration.CandidateBudget) break;
                            if (!visited.Add(candidate.ToString())) continue;
                            var trial = new Trial(candidate, trials.Count, _encounters.Count * 2);
                            foreach (var step in Evaluate(trial, baseline, "Пошук, крок " + (round + 1))) yield return step;
                            trials.Add(trial);
                        }
                    }
                    trials.Sort(CompareTrials);
                    _history.Append("Крок ").Append(round + 1).Append(": ").Append(trials[0].Candidate)
                        .Append("; відхилення ").AppendLine(Format(trials[0].Deviation));
                }
                if (trials.Count >= _configuration.CandidateBudget) SearchStopReason = "Вичерпано бюджет кандидатів.";
            }
            else SearchStopReason = "Пошук не запускався: початкова карта пройшла обидві перевірки.";
            trials.Sort(CompareTrials); Trial best = trials[0];
            CandidatesEvaluated = trials.Count;
            var validationBaseline = initialValidationBaseline;
            var validation = initialValidation;
            ValidationSeedOffset = InitialValidationSeedOffset;
            if (SearchPerformed)
            {
                // Freeze the training-selected candidate before measuring a completely fresh holdout.
                ValidationSeedOffset = SearchValidationSeedOffset;
                validationBaseline = new Measurements(_encounters.Count * 2);
                foreach (var step in Measure(null, validationBaseline, ValidationSeedOffset,
                    "Нова незалежна перевірка: еталон")) yield return step;
                validation = new Measurements(_encounters.Count * 2);
                foreach (var step in Measure(best.Candidate, validation, ValidationSeedOffset,
                    "Нова незалежна перевірка: рекомендація")) yield return step;
            }
            TrainingDeviation = best.Deviation; ValidationDeviation = Distance(validationBaseline, validation);
            var reasons = new List<string>();
            if (!Exposed(best.Results) || !Exposed(validation))
                reasons.Add("Недостатньо розіграшів карти: навчання " + best.Results.BattlesWithCard + "/" + RequiredExposure(best.Results)
                    + ", незалежна перевірка " + validation.BattlesWithCard + "/" + RequiredExposure(validation) + " (факт/мінімум).");
            if (TrainingDeviation > DeviationTolerance)
                reasons.Add("Навчальне відхилення " + Format(TrainingDeviation) + " перевищує поріг " + Format(DeviationTolerance) + ".");
            if (ValidationDeviation > DeviationTolerance)
                reasons.Add("Незалежне відхилення " + Format(ValidationDeviation) + " перевищує поріг " + Format(DeviationTolerance) + ".");
            FailureReasons = reasons.ToArray(); MeetsTestCriteria = reasons.Count == 0;
            Conclusion = InitialMeetsTestCriteria ? "Початкова карта відповідає тестовому критерію. Зміни не потрібні."
                : MeetsTestCriteria ? "Рекомендована карта відповідає тестовому критерію."
                : !Exposed(best.Results) || !Exposed(validation) ? "Недостатньо даних про розігрування рекомендованої карти."
                : TrainingDeviation <= DeviationTolerance ? "Рекомендована карта пройшла навчальну, але не пройшла незалежну перевірку."
                : "Рекомендована карта не пройшла навчальну перевірку.";
            Recommendation = best.Candidate.Copy();
            var text = new StringBuilder();
            text.AppendLine("ВИСНОВОК ЩОДО РЕКОМЕНДОВАНОЇ КАРТИ")
                .Append("Рекомендовані характеристики: ").AppendLine(Recommendation.ToString())
                .AppendLine(Conclusion)
                .AppendLine(SearchPerformed ? "Висновок стосується рекомендації після пошуку. Початкову карту перевірено окремо."
                    : "Рекомендація збігається з початковою картою: пошук і зміна характеристик не потрібні.");
            foreach (string reason in FailureReasons) text.Append("• ").AppendLine(reason);
            text.Append("Навчальна перевірка рекомендації: ").AppendLine(CheckSummary(best.Results, TrainingDeviation))
                .Append("Незалежна перевірка рекомендації: ").AppendLine(CheckSummary(validation, ValidationDeviation))
                .AppendLine(SearchPerformed ? "Обидві перевірки мають пройти. Фінальні незалежні зерна не використовувалися для вибору рекомендації."
                    : "Початкова карта пройшла обидві перевірки; подальший підбір не запускався.")
                .AppendLine()
                .AppendLine("1. КОЛОДА БЕЗ НОВОЇ КАРТИ — ЕТАЛОН")
                .AppendLine("Початковий склад колоди та стартовий пакт; тестову карту не додано.")
                .Append("Навчальна вибірка: ").AppendLine(baseline.OutcomeSummary)
                .Append("Перша незалежна вибірка (для початкової карти): ").AppendLine(initialValidationBaseline.OutcomeSummary);
            if (SearchPerformed)
                text.Append("Нова незалежна вибірка (для рекомендації): ").AppendLine(validationBaseline.OutcomeSummary);
            text
                .AppendLine()
                .AppendLine("2. КОЛОДА З ПОЧАТКОВОЮ КАРТОЮ — ВВЕДЕНІ ПАРАМЕТРИ")
                .Append("Початкова карта: ").AppendLine(_original.ToString());
            AppendCardMeasurements(text, "Навчальна вибірка", original.Results, baseline, InitialDeviation);
            AppendCardMeasurements(text, "Перша незалежна вибірка", initialValidation, initialValidationBaseline, InitialValidationDeviation);
            text.AppendLine(InitialMeetsTestCriteria ? "Початкова карта пройшла обидві перевірки: характеристики збережено."
                : "Початкова карта не пройшла всі умови: запущено пошук. Причини позначено у перевірках вище.");
            if (!Exposed(original.Results))
                text.AppendLine("Початкову карту розігрували недостатньо часто для підтвердження її балансу. Навіть невикористана карта може змінити добір інших карт.");
            text
                .AppendLine()
                .AppendLine(SearchPerformed ? "3. КОЛОДА З РЕКОМЕНДОВАНОЮ КАРТОЮ — ПІСЛЯ ПОШУКУ"
                    : "3. ПІДСУМКОВА РЕКОМЕНДАЦІЯ — ПОЧАТКОВА КАРТА БЕЗ ЗМІН")
                .Append("Рекомендована карта: ").AppendLine(Recommendation.ToString());
            AppendCardMeasurements(text, "Навчальна вибірка", best.Results, baseline, TrainingDeviation);
            AppendCardMeasurements(text, SearchPerformed ? "Нова незалежна вибірка" : "Перша незалежна вибірка",
                validation, validationBaseline, ValidationDeviation);
            text.AppendLine("Порівняння завжди з еталоном на тій самій вибірці. Покращення рекомендації не означає покращення початкової карти.")
                .AppendLine()
                .AppendLine("УМОВИ ТА ХІД ПОШУКУ")
                .Append("Зупинка пошуку: ").AppendLine(SearchStopReason)
                .Append("Перевірено варіантів: ").Append(CandidatesEvaluated).Append("/").AppendLine(_configuration.CandidateBudget.ToString())
                .Append("Колода: ").AppendLine(_deck.DisplayName)
                .Append("ШІ ворогів: ").AppendLine(_configuration.EnemyAI != null ? _configuration.EnemyAI.ToString() : "Random (legacy)")
                .AppendLine("До колоди додано одну карту; початкові карти та пакт збережено.")
                .Append("Зерно: ").Append(_configuration.Seed).Append("; зіткнень: ").Append(_encounters.Count)
                .Append("; навчальних зерен: ").Append(_configuration.TrainingSeeds)
                .Append("; незалежних: ").AppendLine(_configuration.ValidationSeeds.ToString())
                .Append("Зміщення зерен: навчання +0; початкова карта +").Append(InitialValidationSeedOffset)
                .Append("; фінальна рекомендація +").AppendLine(ValidationSeedOffset.ToString())
                .AppendLine("НАЙБІЛЬШІ РОЗБІЖНОСТІ РЕКОМЕНДАЦІЇ З ЕТАЛОНОМ НА НЕЗАЛЕЖНИХ ЗЕРНАХ");
            var groups = new List<int>();
            for (int i = 0; i < validation.Groups.Length; i++) groups.Add(i);
            groups.Sort((a, b) => {
                int result = GroupDistance(validationBaseline.Groups[b], validation.Groups[b]).CompareTo(GroupDistance(validationBaseline.Groups[a], validation.Groups[a]));
                return result != 0 ? result : a.CompareTo(b);
            });
            for (int i = 0; i < Math.Min(3, groups.Count); i++) AppendGroup(text, groups[i], validationBaseline, validation);
            text.AppendLine("Критерій: нормоване RMS-відхилення ≤ 0,35 на обох вибірках; карту розіграно щонайменше у 10% боїв (мінімум 3).")
                .AppendLine("D — відхилення від еталонної колоди, не відсоток дисбалансу. Менше D означає ближчий результат, а не сильнішу карту.")
                .AppendLine("Залишок HP — частка максимального здоров’я відьми; менше штрафних ходів — краще.")
                .AppendLine("Масштаби: 5 в.п. перемог, 10% максимального HP, 0,75 штрафного ходу. Поразка має 30 штрафних ходів.")
                .AppendLine("До трьох різних стартів; два напрямки пошуку; кожен варіант обчислюється один раз. Важлива достатня частота розіграшу.")
                .AppendLine("Рідкість зберігається; окремої цільової сили за рідкістю поки немає.")
                .AppendLine("Кожне зіткнення перевіряється у звичайному вигляді та на тестовій копії з HP ворогів ×3.")
                .AppendLine("Перша незалежна перевірка визначає потребу в пошуку. Кандидати порівнюються лише на навчальних зернах.")
                .AppendLine("Після пошуку фінальні незалежні результати не змінюють рекомендацію. Поріг не є статистичним довірчим інтервалом.")
                .AppendLine("Це оцінка простої політики гравця, не гарантія глобального балансу. Синергії інших колод і нові здібності не оцінюються.")
                .Append("Виконано боїв: ").AppendLine(BattlesRun.ToString()).Append(_history)
                .AppendLine("УСІ НЕЗАЛЕЖНІ СЦЕНАРІЇ: РЕКОМЕНДОВАНА КАРТА ПРОТИ ЕТАЛОНУ");
            for (int i = 0; i < validation.Groups.Length; i++) AppendGroup(text, i, validationBaseline, validation);
            Report = text.ToString(); Progress = Conclusion;
        }

        private IEnumerable<object> Evaluate(Trial trial, Measurements baseline, string stage)
        {
            foreach (var step in Measure(trial.Candidate, trial.Results, 0, stage)) yield return step;
            trial.Deviation = Distance(baseline, trial.Results);
        }
        private static int RequiredExposure(Measurements results) => Math.Max(3, (results.Count + 9) / 10);
        private static bool Exposed(Measurements results) => results.BattlesWithCard >= RequiredExposure(results);
        private static int CompareTrials(Trial a, Trial b)
        {
            int result = Exposed(b.Results).CompareTo(Exposed(a.Results));
            if (result == 0 && !Exposed(a.Results)) result = b.Results.BattlesWithCard.CompareTo(a.Results.BattlesWithCard);
            if (result == 0) result = a.Deviation.CompareTo(b.Deviation);
            return result != 0 ? result : a.Order.CompareTo(b.Order);
        }
        private static string Format(double value) => value.ToString("F3", CultureInfo.InvariantCulture);
        private static string Signed(double value) => value.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);

        private static string CheckSummary(Measurements results, double deviation)
        {
            string status = Exposed(results) && deviation <= DeviationTolerance ? "ПРОЙДЕНО" : "НЕ ПРОЙДЕНО";
            return status + "; D = " + Format(deviation) + " (потрібно ≤ " + Format(DeviationTolerance)
                + "); карту розіграно у " + results.BattlesWithCard + " боях (потрібно ≥ " + RequiredExposure(results) + ").";
        }

        private static void AppendCardMeasurements(StringBuilder text, string label, Measurements results,
            Measurements baseline, double deviation)
        {
            text.Append(label).Append(": ").AppendLine(results.Summary)
                .Append("  Зміна проти колоди без нової карти на цій вибірці: ").AppendLine(results.DifferenceFrom(baseline))
                .Append("  Перевірка цього варіанта: ").AppendLine(CheckSummary(results, deviation));
        }

        private static double GroupDistance(Aggregate a, Aggregate b)
        {
            double wins = (a.WinRate - b.WinRate) / .05, health = (a.Health - b.Health) / .10, turns = (a.Turns - b.Turns) / .75;
            return Math.Sqrt((wins * wins + health * health + turns * turns) / 3);
        }
        private void AppendGroup(StringBuilder text, int index, Measurements baseline, Measurements candidate)
        {
            text.Append(_encounters[index / 2].Id).Append(index % 2 == 0 ? " [звичайний]" : " [HP ×3]")
                .Append("; відхилення ").Append(Format(GroupDistance(baseline.Groups[index], candidate.Groups[index])))
                .AppendLine()
                .Append("  Колода без нової карти: ").AppendLine(baseline.Groups[index].OutcomeSummary)
                .Append("  Колода з рекомендованою картою: ").AppendLine(candidate.Groups[index].Summary);
        }
        private sealed class Trial
        {
            public readonly CardBalanceCandidate Candidate;
            public readonly Measurements Results;
            public readonly int Order;
            public double Deviation;
            public Trial(CardBalanceCandidate candidate, int order, int groups)
            { Candidate = candidate; Order = order; Results = new Measurements(groups); }
        }

        private IEnumerable<object> Measure(CardBalanceCandidate candidate, Measurements results, int seedOffset, string stage)
        {
            CardDefinition card = null;
            CreatureDefinition creature = null;
            try
            {
                if (candidate != null) card = candidate.CreateCard(out creature);
                int seeds = seedOffset == 0 ? _configuration.TrainingSeeds : _configuration.ValidationSeeds;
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
                            int randomSeed = unchecked(_configuration.Seed + seedOffset + seed);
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
            public string OutcomeSummary => _total.OutcomeSummary;
            public string DifferenceFrom(Measurements baseline)
                => "перемоги " + Signed(100 * (_total.WinRate - baseline._total.WinRate)) + " в.п.; залишок HP "
                    + Signed(100 * (_total.Health - baseline._total.Health)) + " в.п.; штрафні ходи "
                    + Signed(_total.Turns - baseline._total.Turns) + ".";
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
            public string OutcomeSummary => $"{Count} боїв; перемоги {WinRate:P1}; залишок HP {Health:P1}; штрафні ходи {Turns:F2}";
            public string Summary => OutcomeSummary + $"; нову карту розіграно у {Exposure} боях";
        }
    }
}
