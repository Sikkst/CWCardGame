using System;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Battle
{
    /// <summary>Versioned, asset-independent snapshot of a completed experiment, not a live card asset.</summary>
    [Serializable]
    public sealed class CardBalanceSaveData
    {
        public int Version = 1;
        public string SavedAtUtc;
        public string ApplicationVersion;
        public string UnityVersion;
        public string DeckId;
        public string[] EncounterIds;
        public string EnemyAI;
        public int AlgorithmRevision;
        public int CandidateBudget;
        public int CandidatesEvaluated;
        public string Conclusion;
        public string[] FailureReasons;
        public string SearchStopReason;
        public int Seed;
        public int TrainingSeeds;
        public int ValidationSeeds;
        public int SearchRounds;
        public CardBalanceCandidate Original;
        public CardBalanceCandidate Recommendation;
        public int BattlesRun;
        public bool MeetsTestCriteria;
        public double InitialDeviation;
        public double InitialValidationDeviation;
        public bool InitialMeetsTestCriteria;
        public bool SearchPerformed;
        public int ValidationSeedOffset;
        public double TrainingDeviation;
        public double ValidationDeviation;
        public string Report;

        /// <summary>Rejects incompatible or incomplete files before applying any part to the form.</summary>
        public void Validate()
        {
            if (Version != 1) throw new ArgumentException("Непідтримувана версія файлу балансування.");
            if (!DateTimeOffset.TryParse(SavedAtUtc, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out _)
                || string.IsNullOrWhiteSpace(DeckId) || EncounterIds == null || EncounterIds.Length == 0
                || Array.Exists(EncounterIds, string.IsNullOrWhiteSpace) || string.IsNullOrWhiteSpace(EnemyAI)
                || Original == null || Recommendation == null || BattlesRun <= 0
                || TrainingSeeds < 3 || TrainingSeeds > 30 || ValidationSeeds < 3 || ValidationSeeds > 30
                || SearchRounds < 1 || SearchRounds > 20 || string.IsNullOrWhiteSpace(Report)
                || !IsDeviation(InitialDeviation) || !IsDeviation(TrainingDeviation) || !IsDeviation(ValidationDeviation))
                throw new ArgumentException("Файл не містить повного завершеного результату балансування.");
            if (AlgorithmRevision != 0 && ((AlgorithmRevision != 2 && AlgorithmRevision != 3) || CandidateBudget < 12 || CandidateBudget > 256
                || CandidatesEvaluated < 1 || CandidatesEvaluated > CandidateBudget || string.IsNullOrWhiteSpace(Conclusion)
                || FailureReasons == null || string.IsNullOrWhiteSpace(SearchStopReason)
                || MeetsTestCriteria != (FailureReasons.Length == 0)))
                throw new ArgumentException("Некоректні відомості про алгоритм балансування.");
            Original.Validate();
            Recommendation.Validate();
            if (AlgorithmRevision == 3 && (!IsDeviation(InitialValidationDeviation)
                || SearchPerformed == InitialMeetsTestCriteria
                || ValidationSeedOffset != (SearchPerformed ? CardBalanceSession.SearchValidationSeedOffset : CardBalanceSession.InitialValidationSeedOffset)
                || (InitialMeetsTestCriteria && (InitialDeviation > CardBalanceSession.DeviationTolerance
                    || InitialValidationDeviation > CardBalanceSession.DeviationTolerance))
                || (!SearchPerformed && (!MeetsTestCriteria || CandidatesEvaluated != 1
                    || Original.ToString() != Recommendation.ToString()
                    || TrainingDeviation != InitialDeviation || ValidationDeviation != InitialValidationDeviation))))
                throw new ArgumentException("Результат суперечить перевірці початкової карти або використовує неправильну незалежну вибірку.");
            if (Original.Category != Recommendation.Category || Original.Rarity != Recommendation.Rarity
                || Original.Resource != Recommendation.Resource || Original.Exhausts != Recommendation.Exhausts
                || (Original.Damage == 0) != (Recommendation.Damage == 0)
                || (Original.Block == 0) != (Recommendation.Block == 0)
                || (Original.Healing == 0) != (Recommendation.Healing == 0)
                || (MeetsTestCriteria && (TrainingDeviation > CardBalanceSession.DeviationTolerance
                    || ValidationDeviation > CardBalanceSession.DeviationTolerance)))
                throw new ArgumentException("Параметри результату суперечать умовам досліду.");
        }

        private static bool IsDeviation(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;
    }
}
