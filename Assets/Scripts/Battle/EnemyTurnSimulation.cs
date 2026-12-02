using System;
using System.Collections.Generic;

namespace CardGamePrototype.Battle
{
    /// <summary>
    /// Independent tactical state through the end of this enemy turn. Shares only immutable definitions.
    /// Exposes no player hand, deck order, future draws or live battle reference.
    /// </summary>
    public sealed class EnemyTurnSimulation
    {
        private readonly BattleModel _model;
        private readonly int[] _attackers;
        private int _index;
        public BattleOutcome Outcome => _model.Outcome;
        public int PlayerHealth => _model.PlayerHealth;
        public int PlayerMaxHealth => _model.PlayerMaxHealth;
        public int PlayerBlock => _model.PlayerBlock;
        public IReadOnlyList<CreatureState> Allies => _model.Allies;
        public IReadOnlyList<CreatureState> Enemies => _model.Enemies;
        public bool IsComplete => Outcome != BattleOutcome.InProgress || _index >= _attackers.Length;
        public int? AttackerId => IsComplete ? (int?)null : _attackers[_index];

        internal EnemyTurnSimulation(BattleModel model, int[] attackers)
        { _model = model; _attackers = (int[])attackers.Clone(); SkipDeadAttackers(); }

        private EnemyTurnSimulation(EnemyTurnSimulation source)
        {
            _model = source._model.CopyForEnemySimulation();
            _attackers = source._attackers; // Private, immutable after construction.
            _index = source._index;
        }

        /// <summary>Copies creatures, wounds, readiness, modifiers, status lifetimes and ability budget.</summary>
        public EnemyTurnSimulation Copy() => new EnemyTurnSimulation(this);

        public IReadOnlyList<int?> GetLegalTargets()
        {
            var targets = new List<int?>();
            if (!IsComplete)
            {
                targets.Add(null);
                foreach (var ally in _model.Allies) if (ally.IsAlive) targets.Add(ally.Id);
            }
            return targets.AsReadOnly();
        }

        /// <summary>Applies exactly one legal enemy attack using the real combat/ability rules on this copy.</summary>
        public void ApplyTarget(int? target)
        {
            if (IsComplete) throw new InvalidOperationException("Enemy turn simulation is complete.");
            bool legal = false;
            foreach (int? value in GetLegalTargets()) if (value == target) { legal = true; break; }
            if (!legal) throw new ArgumentException("Invalid simulated enemy target.", nameof(target));
            _model.ApplyEnemySimulationAttack(_attackers[_index++], target);
            SkipDeadAttackers();
            if (_index == _attackers.Length && Outcome == BattleOutcome.InProgress)
                _model.FinishEnemySimulationTurn();
        }

        private void SkipDeadAttackers()
        {
            while (_index < _attackers.Length)
            {
                bool alive = false;
                foreach (var enemy in _model.Enemies) if (enemy.Id == _attackers[_index] && enemy.IsAlive) { alive = true; break; }
                if (alive) break;
                _index++;
            }
        }
    }
}
