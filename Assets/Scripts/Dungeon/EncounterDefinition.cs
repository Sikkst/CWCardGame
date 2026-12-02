using System;
using System.Collections.Generic;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using UnityEngine;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Ordered enemy slots; repeated creature references spawn independent instances.</summary>
    [CreateAssetMenu(menuName = "Card Game/Encounter")]
    public sealed class EncounterDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField] private CreatureDefinition[] _enemies = Array.Empty<CreatureDefinition>();
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public IReadOnlyList<CreatureDefinition> Enemies => Array.AsReadOnly(_enemies);

        /// <summary>Creates an unsaved encounter for controlled simulation variants.</summary>
        public static EncounterDefinition CreateRuntime(string id, string displayName, CreatureDefinition[] enemies)
        {
            var encounter = CreateInstance<EncounterDefinition>();
            encounter._id = id; encounter._displayName = displayName;
            encounter._enemies = enemies == null ? null : (CreatureDefinition[])enemies.Clone();
            encounter.Validate();
            return encounter;
        }

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _enemies == null || _enemies.Length < 1 || _enemies.Length > BattleModel.MaxCreaturesPerSide)
                throw new InvalidOperationException("Encounter requires an Id, name and 1–7 enemy slots: " + name);
            foreach (CreatureDefinition enemy in _enemies)
            {
                if (enemy == null) throw new InvalidOperationException("Empty enemy slot in encounter: " + name);
                enemy.Validate();
            }
        }

        /// <summary>Returns a separate formation list; creature definitions remain shared static data.</summary>
        public CreatureDefinition[] CreateFormation()
        {
            Validate();
            return (CreatureDefinition[])_enemies.Clone();
        }
    }
}
