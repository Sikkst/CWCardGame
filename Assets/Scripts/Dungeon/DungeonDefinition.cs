using System;
using System.Collections.Generic;
using UnityEngine;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Ordered floor content. The last configured floor contains the final boss.</summary>
    [CreateAssetMenu(menuName = "Card Game/Dungeon")]
    public sealed class DungeonDefinition : ScriptableObject
    {
        [SerializeField] private FloorDefinition[] _floors = Array.Empty<FloorDefinition>();
        public IReadOnlyList<FloorDefinition> Floors => Array.AsReadOnly(_floors);

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (_floors == null || _floors.Length == 0)
                throw new InvalidOperationException("Dungeon must contain at least one floor: " + name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            // The same encounter can be shared, but one Id must always identify the same asset.
            var encounters = new Dictionary<string, EncounterDefinition>(StringComparer.Ordinal);
            var events = new Dictionary<string, DungeonEventDefinition>(StringComparer.Ordinal);
            foreach (FloorDefinition floor in _floors)
            {
                if (floor == null) throw new InvalidOperationException("Empty dungeon floor: " + name);
                floor.Validate();
                if (!ids.Add(floor.Id)) throw new InvalidOperationException("Repeated dungeon floor Id: " + floor.Id);
                foreach (EncounterDefinition encounter in floor.Encounters) RegisterEncounter(encounter, encounters);
                RegisterEncounter(floor.Boss, encounters);
                foreach (DungeonEventDefinition definition in floor.Events)
                {
                    if (events.TryGetValue(definition.Id, out DungeonEventDefinition existing) && existing != definition)
                        throw new InvalidOperationException("Different event assets share an Id: " + definition.Id);
                    events[definition.Id] = definition;
                }
            }
        }

        public void ValidateCards(CardCatalog catalog)
        {
            Validate();
            foreach (FloorDefinition floor in _floors)
            {
                floor.Shop.ValidateCards(catalog);
                foreach (DungeonEventDefinition definition in floor.Events) definition.ValidateCards(catalog);
            }
        }

        private static void RegisterEncounter(EncounterDefinition encounter, Dictionary<string, EncounterDefinition> encounters)
        {
            if (encounters.TryGetValue(encounter.Id, out EncounterDefinition existing) && existing != encounter)
                throw new InvalidOperationException("Different encounter assets share an Id: " + encounter.Id);
            encounters[encounter.Id] = encounter;
        }
    }
}
