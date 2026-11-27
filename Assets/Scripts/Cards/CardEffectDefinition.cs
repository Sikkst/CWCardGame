using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGamePrototype.Cards
{
    /// <summary>One ordered effect with its own targeting rule and parameters.</summary>
    [Serializable]
    public sealed class CardEffectDefinition
    {
        [SerializeField] private CardEffect _effect = CardEffect.Damage;
        [SerializeField] private CardTarget _target = CardTarget.SelectedEnemy;
        [SerializeField, Min(0)] private int _amount = 1;
        [SerializeField] private int _attackChange = 0;
        [SerializeField] private int _healthChange = 0;
        [SerializeField] private CreatureDefinition _creature = null;
        [SerializeField] private StatusDefinition _status = null;
        public CardEffect Effect => _effect;
        public CardTarget Target => _target;
        public int Amount => _amount;
        public int AttackChange => _attackChange;
        public int HealthChange => _healthChange;
        public CreatureDefinition Creature => _creature;
        public StatusDefinition Status => _status;

        public CardEffectDefinition() { }

        public CardEffectDefinition(CardEffect effect, CardTarget target, int amount = 1,
            CreatureDefinition creature = null, int attackChange = 0, int healthChange = 0, StatusDefinition status = null)
        {
            _effect = effect; _target = target; _amount = amount;
            _creature = creature; _attackChange = attackChange; _healthChange = healthChange;
            _status = status;
        }

        public void Validate() => Validate(new HashSet<CreatureDefinition>(), ability: false);

        internal void Validate(HashSet<CreatureDefinition> visited, bool ability)
        {
            if (!Enum.IsDefined(typeof(CardEffect), _effect) || !Enum.IsDefined(typeof(CardTarget), _target) || _amount < 0)
                throw new InvalidOperationException("Invalid card effect or target.");
            if (!ability && _target >= CardTarget.Source)
                throw new InvalidOperationException("Relative targets are only available to creature abilities.");
            if (_effect == CardEffect.Summon)
            {
                if ((_target != CardTarget.AlliedBoard && _target != CardTarget.FriendlyBoard && _target != CardTarget.OpposingBoard)
                    || _creature == null || _amount < 1)
                    throw new InvalidOperationException("Summon requires a board, a creature, and a positive count.");
                _creature.Validate(visited);
            }
            else if (_effect == CardEffect.Draw)
            {
                if (_target != CardTarget.Witch)
                    throw new InvalidOperationException("Draw must target the witch.");
            }
            else if (_effect == CardEffect.ModifyStats || _effect == CardEffect.ApplyStatus)
            {
                if (_target != CardTarget.SelectedAlly && _target != CardTarget.SelectedEnemy
                    && _target != CardTarget.AllAllies && _target != CardTarget.AllEnemies && _target != CardTarget.AllCreatures
                    && _target != CardTarget.Source && _target != CardTarget.AttackTarget
                    && _target != CardTarget.FriendlyCreatures && _target != CardTarget.OpposingCreatures)
                    throw new InvalidOperationException("Stat changes must target creatures.");
                if (_effect == CardEffect.ApplyStatus)
                {
                    if (_amount != 1)
                        throw new InvalidOperationException("ApplyStatus applies one independent stack per effect entry; Amount must be 1.");
                    if (_status == null) throw new InvalidOperationException("ApplyStatus requires a status definition.");
                    _status.Validate();
                }
            }
            else if (_target == CardTarget.AlliedBoard || _target == CardTarget.FriendlyBoard || _target == CardTarget.OpposingBoard)
                throw new InvalidOperationException("Only summoning targets the board.");
        }
    }
}
