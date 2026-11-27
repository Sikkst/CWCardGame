using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using CardGamePrototype.Rewards;
using UnityEngine;

namespace CardGamePrototype.Decks
{
    [Serializable]
    public sealed class DeckCardEntry
    {
        [SerializeField] private CardDefinition _card = null;
        [SerializeField, Min(1)] private int _copies = 1;
        public CardDefinition Card => _card;
        public int Copies => _copies;
    }

    /// <summary>Editable starting composition; creating a run never modifies this asset.</summary>
    [CreateAssetMenu(menuName = "Card Game/Starting Deck")]
    public sealed class StartingDeckDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField] private CardCatalog _catalog = null;
        [SerializeField] private DeckCardEntry[] _cards = Array.Empty<DeckCardEntry>();
        [SerializeField] private PactDefinition[] _startingPacts = Array.Empty<PactDefinition>();
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public CardCatalog Catalog => _catalog;
        public IReadOnlyList<DeckCardEntry> Cards => Array.AsReadOnly(_cards);
        public IReadOnlyList<PactDefinition> StartingPacts => Array.AsReadOnly(_startingPacts);

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _catalog == null || _cards == null || _cards.Length == 0 || _startingPacts == null)
                throw new InvalidOperationException("Incomplete starting deck: " + name);
            _catalog.Validate();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int total = 0;
            foreach (DeckCardEntry entry in _cards)
            {
                if (entry == null || entry.Card == null || entry.Copies < 1 || !_catalog.Contains(entry.Card))
                    throw new InvalidOperationException("Invalid card or copy count in deck: " + name);
                if (!ids.Add(entry.Card.Id))
                    throw new InvalidOperationException("Repeated deck entry; use Copies instead: " + entry.Card.Id);
                total = checked(total + entry.Copies);
            }
            ids.Clear();
            foreach (PactDefinition pact in _startingPacts)
            {
                if (pact == null)
                    throw new InvalidOperationException("Empty starting pact in deck: " + name);
                pact.Validate();
                if (!ids.Add(pact.Id))
                    throw new InvalidOperationException("Duplicate starting pact: " + pact.Id);
            }
        }

        /// <summary>Builds a new list of card copies, independent of every other run.</summary>
        public List<CardDefinition> ExpandCards()
        {
            Validate();
            var cards = new List<CardDefinition>();
            foreach (DeckCardEntry entry in _cards)
                for (int i = 0; i < entry.Copies; i++)
                    cards.Add(entry.Card);
            return cards;
        }

        public RunDeck CreateRunDeck() => new RunDeck(ExpandCards());
    }
}
