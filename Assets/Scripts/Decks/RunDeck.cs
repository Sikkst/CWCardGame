using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Decks
{
    /// <summary>Mutable card collection for one run; battles copy its cards when they start.</summary>
    public sealed class RunDeck
    {
        public const int StartingStrikeCards = 6;
        public const int StartingGuardCards = 4;

        private readonly List<CardType> _cards = new List<CardType>();
        private readonly ReadOnlyCollection<CardType> _readOnlyCards;

        /// <summary>Cards currently owned for the run.</summary>
        public IReadOnlyList<CardType> Cards
        {
            get { return _readOnlyCards; }
        }

        /// <summary>Number of cards currently owned for the run.</summary>
        public int Count
        {
            get { return _cards.Count; }
        }

        /// <summary>Creates a run deck with the prototype's starter cards.</summary>
        public RunDeck()
        {
            _readOnlyCards = _cards.AsReadOnly();
            AddCopies(CardType.Strike, StartingStrikeCards);
            AddCopies(CardType.Guard, StartingGuardCards);
        }

        /// <summary>Adds one card to the run deck.</summary>
        public void AddCard(CardType card)
        {
            if (card != CardType.Strike && card != CardType.Guard)
            {
                throw new ArgumentOutOfRangeException("card", "The card type is not available in this prototype.");
            }

            _cards.Add(card);
        }

        private void AddCopies(CardType card, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _cards.Add(card);
            }
        }
    }
}
