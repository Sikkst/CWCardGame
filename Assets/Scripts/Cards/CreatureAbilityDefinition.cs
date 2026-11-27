using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGamePrototype.Cards
{
    /// <summary>An automatically targeted sequence on a creature event.</summary>
    [Serializable]
    public sealed class CreatureAbilityDefinition
    {
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] private CreatureTrigger _trigger = CreatureTrigger.OnSummon;
        [SerializeField] private CardEffectDefinition[] _effects = Array.Empty<CardEffectDefinition>();
        public string DisplayName => _displayName;
        public CreatureTrigger Trigger => _trigger;
        public IReadOnlyList<CardEffectDefinition> Effects => Array.AsReadOnly(_effects);

        internal void Validate(HashSet<CreatureDefinition> visited)
        {
            if (string.IsNullOrWhiteSpace(_displayName) || !Enum.IsDefined(typeof(CreatureTrigger), _trigger)
                || _effects == null || _effects.Length == 0)
                throw new InvalidOperationException("Invalid creature ability.");
            foreach (CardEffectDefinition effect in _effects)
            {
                if (effect == null || effect.Target == CardTarget.SelectedAlly || effect.Target == CardTarget.SelectedEnemy
                    || (effect.Target == CardTarget.AttackTarget && _trigger != CreatureTrigger.OnAttack))
                    throw new InvalidOperationException("Abilities require automatic targets; AttackTarget is only for OnAttack.");
                effect.Validate(visited, ability: true);
            }
        }
    }
}
