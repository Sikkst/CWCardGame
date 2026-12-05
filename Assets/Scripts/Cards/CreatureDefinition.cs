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
        [SerializeField] private Texture2D _artwork = null;
        [SerializeField] private Vector2 _artworkFocus = new Vector2(0.5f, 0.65f);
        [SerializeField, Min(0)] private int _attack = 0;
        [SerializeField, Min(1)] private int _maxHealth = 1;
        [SerializeField] private CreatureAbilityDefinition[] _abilities = Array.Empty<CreatureAbilityDefinition>();
        public string Id => _id;
        public string DisplayName => _displayName;
        public Texture2D Artwork => _artwork;
        public Vector2 ArtworkFocus => _artworkFocus;
        public int Attack => _attack;
        public int MaxHealth => _maxHealth;
        public IReadOnlyList<CreatureAbilityDefinition> Abilities => Array.AsReadOnly(_abilities);

        /// <summary>Creates an unsaved creature for isolated simulation cards.</summary>
        public static CreatureDefinition CreateRuntime(string id, int attack, int health, CreatureAbilityDefinition[] abilities = null)
        {
            var creature = CreateInstance<CreatureDefinition>();
            creature._id = id;
            creature._displayName = "Тестова істота";
            creature._attack = attack;
            creature._maxHealth = health;
            creature._abilities = abilities == null ? Array.Empty<CreatureAbilityDefinition>() : (CreatureAbilityDefinition[])abilities.Clone();
            creature.Validate();
            return creature;
        }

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
