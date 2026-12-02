using System;
using CardGamePrototype.Decks;
using CardGamePrototype.Dungeon;
using UnityEngine;

namespace CardGamePrototype.Battle
{
    /// <summary>Inputs for one isolated battle. Does not start scenes or change the player's current run.</summary>
    [CreateAssetMenu(menuName = "Card Game/Battle Test Scenario")]
    public sealed class BattleTestScenario : ScriptableObject
    {
        public const int MaximumTurnLimit = 1000;
        public const int MaximumActionLimit = 10000;
        [SerializeField] private StartingDeckDefinition _startingDeck = null;
        [SerializeField] private EncounterDefinition _encounter = null;
        [SerializeField] private int _seed = 12345;
        [SerializeField] private bool _fullHealth = true;
        [SerializeField, Min(1)] private int _initialHealth = 30;
        [SerializeField, Min(1)] private int _turnLimit = 30;
        [SerializeField, Min(1)] private int _actionLimit = 500;
        [SerializeField] private CardGamePrototype.AI.EnemyAIConfiguration _enemyAI = null;
        public CardGamePrototype.AI.EnemyAIConfiguration EnemyAI => _enemyAI;
        public StartingDeckDefinition StartingDeck => _startingDeck;
        public EncounterDefinition Encounter => _encounter;
        public int Seed => _seed;
        public bool FullHealth => _fullHealth;
        public int InitialHealth => _initialHealth;
        public int TurnLimit => _turnLimit;
        public int ActionLimit => _actionLimit;

        /// <summary>Creates an unsaved, full-health scenario for a batch of isolated tests.</summary>
        public static BattleTestScenario CreateRuntime(StartingDeckDefinition deck, EncounterDefinition encounter, int seed,
            CardGamePrototype.AI.EnemyAIConfiguration enemyAI = null)
        {
            var scenario = CreateInstance<BattleTestScenario>();
            scenario.name = "Card balancing";
            scenario._startingDeck = deck;
            scenario._encounter = encounter;
            scenario._seed = seed;
            scenario._enemyAI = enemyAI;
            scenario.Validate();
            return scenario;
        }

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (_startingDeck == null || _encounter == null || _initialHealth < 1 || _turnLimit < 1 || _actionLimit < 1
                || _turnLimit > MaximumTurnLimit || _actionLimit > MaximumActionLimit)
                throw new InvalidOperationException("Battle test requires a deck, encounter and positive health/limits.");
            _startingDeck.Validate();
            _encounter.Validate();
            if (_enemyAI != null) _enemyAI.Validate();
        }
    }
}
