using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGamePrototype.Decks
{
    /// <summary>Ordered menu roster; every template uses the same catalog as the run's other content.</summary>
    [CreateAssetMenu(menuName = "Card Game/Starting Deck List")]
    public sealed class StartingDeckListDefinition : ScriptableObject
    {
        [SerializeField] private StartingDeckDefinition[] _decks = Array.Empty<StartingDeckDefinition>();
        public IReadOnlyList<StartingDeckDefinition> Decks => Array.AsReadOnly(_decks);

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (_decks == null || _decks.Length == 0)
                throw new InvalidOperationException("Starting deck list must contain at least one template: " + name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (StartingDeckDefinition deck in _decks)
            {
                if (deck == null) throw new InvalidOperationException("Empty starting deck template: " + name);
                deck.Validate();
                if (!ids.Add(deck.Id)) throw new InvalidOperationException("Repeated starting deck Id: " + deck.Id);
                if (deck.Catalog != _decks[0].Catalog)
                    throw new InvalidOperationException("All selectable starting decks must use the same card catalog.");
            }
        }
    }
}
