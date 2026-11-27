using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardGamePrototype.Cards
{
    /// <summary>Explicit registry of supported card definitions with unique stable identities.</summary>
    [CreateAssetMenu(menuName = "Card Game/Card Catalog")]
    public sealed class CardCatalog : ScriptableObject
    {
        [SerializeField] private CardDefinition[] _cards = Array.Empty<CardDefinition>();
        public IReadOnlyList<CardDefinition> Cards => Array.AsReadOnly(_cards);

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (_cards == null)
                throw new InvalidOperationException("Missing card list in catalog: " + name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CardDefinition card in _cards)
            {
                if (card == null)
                    throw new InvalidOperationException("Empty card reference in catalog: " + name);
                card.Validate();
                if (!ids.Add(card.Id))
                    throw new InvalidOperationException("Duplicate card Id in catalog: " + card.Id);
            }
        }

        /// <summary>Requires the exact registered asset, not another asset reusing its Id.</summary>
        public bool Contains(CardDefinition card)
        {
            return card != null && Array.IndexOf(_cards, card) >= 0;
        }

        public bool TryGetCard(string id, out CardDefinition card)
        {
            Validate();
            card = Array.Find(_cards, entry => string.Equals(entry.Id, id, StringComparison.Ordinal));
            return card != null;
        }
    }
}
