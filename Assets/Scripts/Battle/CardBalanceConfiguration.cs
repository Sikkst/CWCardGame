using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using CardGamePrototype.Dungeon;
using UnityEngine;

namespace CardGamePrototype.Battle
{
    /// <summary>Explicit category-to-deck mapping and reproducible test/search budgets.</summary>
    [CreateAssetMenu(menuName = "Card Game/Card Balance Configuration")]
    public sealed class CardBalanceConfiguration : ScriptableObject
    {
        [SerializeField] private StartingDeckDefinition _physicalDeck = null;
        [SerializeField] private StartingDeckDefinition _spellDeck = null;
        [SerializeField] private StartingDeckDefinition _summonDeck = null;
        [SerializeField] private DungeonDefinition _dungeon = null;
        [SerializeField] private CardGamePrototype.AI.EnemyAIConfiguration _enemyAI = null;
        public CardGamePrototype.AI.EnemyAIConfiguration EnemyAI => _enemyAI;
        [SerializeField] private int _seed = 12345;
        [SerializeField, Range(3, 30)] private int _trainingSeeds = 18;
        [SerializeField, Range(3, 30)] private int _validationSeeds = 30;
        [SerializeField, Range(1, 20)] private int _searchRounds = 8;
        public int Seed => _seed;
        public int TrainingSeeds => _trainingSeeds;
        public int ValidationSeeds => _validationSeeds;
        public int SearchRounds => _searchRounds;
        [SerializeField, Range(12, 256)] private int _candidateBudget = 80;
        public int CandidateBudget => _candidateBudget;

        public StartingDeckDefinition DeckFor(CardCategory category)
        {
            switch (category)
            {
                case CardCategory.PhysicalAction: return _physicalDeck;
                case CardCategory.Spell: return _spellDeck;
                case CardCategory.Summon: return _summonDeck;
                default: throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        public IReadOnlyList<EncounterDefinition> GetEncounters()
        {
            Validate();
            var encounters = new List<EncounterDefinition>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var floor in _dungeon.Floors)
            {
                foreach (var encounter in floor.Encounters) if (ids.Add(encounter.Id)) encounters.Add(encounter);
                if (ids.Add(floor.Boss.Id)) encounters.Add(floor.Boss);
            }
            return encounters.AsReadOnly();
        }

        public void Validate()
        {
            if (_physicalDeck == null || _spellDeck == null || _summonDeck == null || _dungeon == null
                || _trainingSeeds < 3 || _trainingSeeds > 30 || _validationSeeds < 3 || _validationSeeds > 30
                || _searchRounds < 1 || _searchRounds > 20 || _candidateBudget < 12 || _candidateBudget > 256)
                throw new InvalidOperationException("Неповна конфігурація балансування або завеликий бюджет тестів.");
            _physicalDeck.Validate(); _spellDeck.Validate(); _summonDeck.Validate(); _dungeon.Validate();
            if (_enemyAI != null) _enemyAI.Validate();
        }
    }
}
