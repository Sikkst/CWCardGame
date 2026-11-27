using System;
using CardGamePrototype.Cards;

namespace CardGamePrototype.Rewards
{
    /// <summary>Exactly one card or pact in an immutable victory offer.</summary>
    public sealed class RewardOption
    {
        public CardDefinition Card { get; }
        public PactDefinition Pact { get; }
        public bool IsPact => Pact != null;
        public string DisplayName => IsPact ? Pact.DisplayName : Card.DisplayName;
        public string Description => IsPact ? Pact.Description : Card.Description;
        public ContentRarity Rarity => IsPact ? Pact.Rarity : Card.Rarity;

        public RewardOption(CardDefinition card)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Card.Validate();
        }

        public RewardOption(PactDefinition pact)
        {
            Pact = pact ?? throw new ArgumentNullException(nameof(pact));
            Pact.Validate();
        }
    }
}
