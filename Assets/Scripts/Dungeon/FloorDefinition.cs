using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Content pool for one floor. Its boss is separate from ordinary encounters.</summary>
    [CreateAssetMenu(menuName = "Card Game/Dungeon Floor")]
    public sealed class FloorDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField, TextArea] private string _victoryText = string.Empty;
        [SerializeField] private EncounterDefinition[] _encounters = Array.Empty<EncounterDefinition>();
        [SerializeField] private EncounterDefinition _boss = null;
        [SerializeField] private DungeonEventDefinition[] _events = Array.Empty<DungeonEventDefinition>();
        [SerializeField] private ShopDefinition _shop = null;
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public string VictoryText => _victoryText;
        public IReadOnlyList<EncounterDefinition> Encounters => Array.AsReadOnly(_encounters);
        public EncounterDefinition Boss => _boss;
        public IReadOnlyList<DungeonEventDefinition> Events => Array.AsReadOnly(_events);
        public ShopDefinition Shop => _shop;

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _encounters == null || _encounters.Length == 0 || _boss == null
                || _events == null || _events.Length == 0 || _shop == null)
                throw new InvalidOperationException("Floor requires an Id, name, encounters, events, shop and a boss: " + name);
            _boss.Validate();
            _shop.Validate();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (EncounterDefinition encounter in _encounters)
            {
                if (encounter == null) throw new InvalidOperationException("Empty floor encounter: " + name);
                encounter.Validate();
                if (!ids.Add(encounter.Id) || encounter.Id == _boss.Id)
                    throw new InvalidOperationException("Duplicate encounter Id or boss in regular floor pool: " + encounter.Id);
            }
            ids.Clear();
            foreach (DungeonEventDefinition definition in _events)
            {
                if (definition == null) throw new InvalidOperationException("Empty floor event: " + name);
                definition.Validate();
                if (!ids.Add(definition.Id)) throw new InvalidOperationException("Duplicate floor event Id: " + definition.Id);
            }
        }
    }
}
