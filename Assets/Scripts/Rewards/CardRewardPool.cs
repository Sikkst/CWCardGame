using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using UnityEngine;

namespace CardGamePrototype.Rewards
{
    /// <summary>Victory reward settings. The existing asset type is retained for scene/asset compatibility.</summary>
    [CreateAssetMenu(menuName = "Card Game/Card Reward Pool")]
    public sealed class CardRewardPool : ScriptableObject
    {
        [SerializeField] private CardCatalog _catalog = null;
        [SerializeField] private CardDefinition[] _cards = Array.Empty<CardDefinition>();
        [SerializeField] private PactDefinition[] _pacts = Array.Empty<PactDefinition>();
        [SerializeField, Min(1)] private int _guaranteedGold = 20;
        [SerializeField, Range(0f, 1f)] private float _pactChance = 0.2f;
        [SerializeField] private RarityWeights _cardRarityWeights = new RarityWeights();
        [SerializeField] private RarityWeights _pactRarityWeights = new RarityWeights();
        public IReadOnlyList<CardDefinition> Cards => Array.AsReadOnly(_cards);
        public IReadOnlyList<PactDefinition> Pacts => Array.AsReadOnly(_pacts);
        public CardCatalog Catalog => _catalog;
        public int GuaranteedGold => _guaranteedGold;

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (_catalog == null || _cards == null || _pacts == null || _guaranteedGold < 1
                || float.IsNaN(_pactChance) || _pactChance < 0 || _pactChance > 1
                || _cardRarityWeights == null || _pactRarityWeights == null)
                throw new InvalidOperationException("Incomplete card reward pool: " + name);
            _catalog.Validate();
            _cardRarityWeights.Validate();
            _pactRarityWeights.Validate();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CardDefinition card in _cards)
            {
                if (card == null || !_catalog.Contains(card))
                    throw new InvalidOperationException("Unregistered or empty reward card in: " + name);
                if (!ids.Add(card.Id))
                    throw new InvalidOperationException("Duplicate card in reward pool: " + card.Id);
            }
            ids.Clear();
            foreach (PactDefinition pact in _pacts)
            {
                if (pact == null) throw new InvalidOperationException("Empty pact in reward pool: " + name);
                pact.Validate();
                if (!ids.Add(pact.Id)) throw new InvalidOperationException("Duplicate reward pact Id: " + pact.Id);
            }
        }

        /// <summary>Card-only compatibility API using configured rarity weights.</summary>
        public IReadOnlyList<CardDefinition> CreateOffer(System.Random random, int count = 3)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));
            Validate();
            var available = new List<CardDefinition>();
            foreach (CardDefinition card in _cards)
                if (_cardRarityWeights.GetWeight(card.Rarity) > 0) available.Add(card);
            int offerCount = Math.Min(count, available.Count);
            var offer = new List<CardDefinition>(offerCount);
            for (int i = 0; i < offerCount; i++)
            {
                int index = _cardRarityWeights.PickIndex(available, card => card.Rarity, random);
                offer.Add(available[index]);
                available.RemoveAt(index);
            }
            return offer.AsReadOnly();
        }

        /// <summary>Generates distinct choices; owned pact identities are never offered.</summary>
        public IReadOnlyList<RewardOption> CreateRewards(System.Random random, IEnumerable<PactDefinition> ownedPacts, int count = 3)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (ownedPacts == null) throw new ArgumentNullException(nameof(ownedPacts));
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            Validate();
            var owned = new HashSet<string>(StringComparer.Ordinal);
            foreach (PactDefinition pact in ownedPacts)
            {
                if (pact == null) throw new ArgumentException("Owned pact list contains null.", nameof(ownedPacts));
                owned.Add(pact.Id);
            }
            var cards = new List<CardDefinition>();
            foreach (CardDefinition card in _cards)
                if (_cardRarityWeights.GetWeight(card.Rarity) > 0) cards.Add(card);
            var pacts = new List<PactDefinition>();
            if (_pactChance > 0)
                foreach (PactDefinition pact in _pacts)
                    if (!owned.Contains(pact.Id) && _pactRarityWeights.GetWeight(pact.Rarity) > 0) pacts.Add(pact);

            var offer = new List<RewardOption>();
            while (offer.Count < count && (cards.Count > 0 || pacts.Count > 0))
            {
                bool choosePact = pacts.Count > 0 && (cards.Count == 0 || random.NextDouble() < _pactChance);
                if (choosePact)
                {
                    int index = _pactRarityWeights.PickIndex(pacts, pact => pact.Rarity, random);
                    offer.Add(new RewardOption(pacts[index]));
                    pacts.RemoveAt(index);
                }
                else
                {
                    int index = _cardRarityWeights.PickIndex(cards, card => card.Rarity, random);
                    offer.Add(new RewardOption(cards[index]));
                    cards.RemoveAt(index);
                }
            }
            return offer.AsReadOnly();
        }
    }
}
