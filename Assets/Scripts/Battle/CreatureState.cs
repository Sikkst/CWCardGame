using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Battle
{
    /// <summary>One creature on the board. Its identity remains stable when other creatures die.</summary>
    public sealed class CreatureState
    {
        public int Id { get; }
        public CreatureDefinition Definition { get; }
        public int Attack { get; private set; }
        public int MaxHealth { get; private set; }
        public int Health => Math.Max(0, MaxHealth - _damage);
        public int Block { get; private set; }
        public bool IsAlive => Health > 0;
        /// <summary>Whether this allied creature may attack during the current player turn.</summary>
        public bool CanAttack { get; private set; }
        private int _baseAttack;
        private int _baseMaxHealth;
        private int _damage;
        private readonly List<StatusState> _statuses = new List<StatusState>();
        private readonly ReadOnlyCollection<StatusState> _readOnlyStatuses;
        public IReadOnlyList<StatusState> Statuses => _readOnlyStatuses;

        internal CreatureState(int id, CreatureDefinition definition, int attackBonus = 0)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            if (attackBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(attackBonus));
            Id = id;
            Definition = definition;
            _baseAttack = checked(definition.Attack + attackBonus);
            _baseMaxHealth = definition.MaxHealth;
            _readOnlyStatuses = _statuses.AsReadOnly();
            RefreshStats();
            CanAttack = false;
        }

        internal void ReadyForPlayerTurn()
        {
            CanAttack = IsAlive;
        }

        internal void Exhaust()
        {
            CanAttack = false;
        }

        internal void TakeDamage(int damage)
        {
            if (damage < 0)
                throw new ArgumentOutOfRangeException(nameof(damage));
            int absorbed = Math.Min(Block, damage);
            Block -= absorbed;
            _damage = (int)Math.Min(MaxHealth, (long)_damage + damage - absorbed);
            if (!IsAlive)
                CanAttack = false;
        }

        internal CreatureState Copy()
        {
            var copy = new CreatureState(Id, Definition)
            {
                _baseAttack = _baseAttack, _baseMaxHealth = _baseMaxHealth, _damage = _damage,
                Block = Block, CanAttack = CanAttack
            };
            foreach (StatusState status in _statuses) copy._statuses.Add(status.Copy());
            copy.RefreshStats();
            return copy;
        }

        internal void Heal(int amount) => _damage = Math.Max(0, _damage - amount);
        internal void AddBlock(int amount) => Block = checked(Block + amount);
        internal void ClearBlock() => Block = 0;

        internal void ModifyStats(int attackChange, int healthChange)
        {
            _baseAttack = checked((int)Math.Max(0L, (long)_baseAttack + attackChange));
            _baseMaxHealth = checked((int)Math.Max(0L, (long)_baseMaxHealth + healthChange));
            RefreshStats();
        }

        internal void ApplyStatus(StatusDefinition definition)
        {
            _statuses.Add(new StatusState(definition));
            RefreshStats();
        }

        internal void ExpireStatusesAtTurnEnd()
        {
            foreach (StatusState status in _statuses) status.Tick();
            _statuses.RemoveAll(status => status.RemainingTurns <= 0);
            RefreshStats();
        }

        private void RefreshStats()
        {
            long attack = _baseAttack;
            long health = _baseMaxHealth;
            foreach (StatusState status in _statuses)
            {
                attack += status.Definition.AttackChange;
                health += status.Definition.HealthChange;
            }
            // Independent modifiers must not permanently lose information when a debuff
            // temporarily pushes a value below zero, or when one stack expires.
            Attack = (int)Math.Max(0L, Math.Min(int.MaxValue, attack));
            MaxHealth = (int)Math.Max(0L, Math.Min(int.MaxValue, health));
            if (!IsAlive)
                CanAttack = false;
        }
    }
}
