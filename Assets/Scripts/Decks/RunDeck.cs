using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Decks
{
    /// <summary>Mutable card collection for one run; battles copy its cards when they start.</summary>
    public sealed class RunDeck
    {
        private readonly List<CardDefinition> _cards = new List<CardDefinition>();
        private readonly ReadOnlyCollection<CardDefinition> _readOnlyCards;

        /// <summary>Cards currently owned for the run.</summary>
        public IReadOnlyList<CardDefinition> Cards
        {
            get { return _readOnlyCards; }
        }

        /// <summary>Number of cards currently owned for the run.</summary>
        public int Count
        {
            get { return _cards.Count; }
        }

        /// <summary>Creates a run deck with the prototype's starter cards.</summary>
        public RunDeck() : this(PrototypeContent.StartingDeck.ExpandCards()) { }

        /// <summary>Creates a run deck from explicitly supplied card definitions.</summary>
        public RunDeck(IEnumerable<CardDefinition> cards)
        {
            if (cards == null)
                throw new ArgumentNullException("cards");
            _readOnlyCards = _cards.AsReadOnly();
            foreach (CardDefinition card in cards)
                AddCard(card);
            if (_cards.Count == 0)
                throw new ArgumentException("A run deck must contain at least one card.", "cards");
        }

        /// <summary>Adds one card to the run deck.</summary>
        public void AddCard(CardDefinition card)
        {
            if (card == null)
                throw new ArgumentNullException("card");
            card.Validate();
            _cards.Add(card);
        }

    }
}
