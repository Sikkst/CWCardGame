using System;
using System.Collections.Generic;
using UnityEngine;
namespace CardGamePrototype.Cards
{
    /// <summary>Shared creature data; current health and readiness belong to battle state.</summary>
    [CreateAssetMenu(menuName = "Card Game/Creature")]
    public sealed class CreatureDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, Min(0)] private int _attack = 0;
        [SerializeField, Min(1)] private int _maxHealth = 1;
        [SerializeField] private CreatureAbilityDefinition[] _abilities = Array.Empty<CreatureAbilityDefinition>();
        public string Id => _id;
        public string DisplayName => _displayName;
        public int Attack => _attack;
        public int MaxHealth => _maxHealth;
        public IReadOnlyList<CreatureAbilityDefinition> Abilities => Array.AsReadOnly(_abilities);

        /// <summary>Checks the static identity and starting statistics of a creature.</summary>
        public void Validate() => Validate(new HashSet<CreatureDefinition>());

        internal void Validate(HashSet<CreatureDefinition> visited)
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _attack < 0 || _maxHealth < 1 || _abilities == null)
                throw new InvalidOperationException("Invalid creature definition: " + name);
            // Recursive summon references can be legitimate; validate each definition once.
            if (!visited.Add(this)) return;
            foreach (CreatureAbilityDefinition ability in _abilities)
            {
                if (ability == null) throw new InvalidOperationException("Empty creature ability: " + name);
                ability.Validate(visited);
            }
        }
    }
}
