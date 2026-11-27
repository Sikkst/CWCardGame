using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using CardGamePrototype.Rewards;
using UnityEngine;

namespace CardGamePrototype.Dungeon
{
    public enum ShopProductType { Card, Pact, Heal }

    /// <summary>Static merchandise and its gold price; card mana/health costs remain separate.</summary>
    [Serializable]
    public sealed class ShopProductDefinition
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private ShopProductType _type = ShopProductType.Card;
        [SerializeField, Min(1)] private int _price = 1;
        [SerializeField] private CardDefinition _card = null;
        [SerializeField] private PactDefinition _pact = null;
        [SerializeField, Min(1)] private int _healAmount = 10;
        public string Id => _id;
        public ShopProductType Type => _type;
        public int Price => _price;
        public CardDefinition Card => _card;
        public PactDefinition Pact => _pact;
        public int HealAmount => _healAmount;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || _price < 1 || !Enum.IsDefined(typeof(ShopProductType), _type))
                throw new InvalidOperationException("Shop product needs an Id, valid type and positive price.");
            switch (_type)
            {
                case ShopProductType.Card:
                    if (_card == null) throw new InvalidOperationException("Missing shop card: " + _id);
                    _card.Validate();
                    break;
                case ShopProductType.Pact:
                    if (_pact == null) throw new InvalidOperationException("Missing shop pact: " + _id);
                    _pact.Validate();
                    break;
                case ShopProductType.Heal:
                    if (_healAmount < 1) throw new InvalidOperationException("Shop healing must be positive: " + _id);
                    break;
            }
        }
    }

    [CreateAssetMenu(menuName = "Card Game/Shop")]
    public sealed class ShopDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField, Range(1, 6)] private int _offerCount = 5;
        [SerializeField] private ShopProductDefinition[] _products = Array.Empty<ShopProductDefinition>();
        public string DisplayName => _displayName;
        public string Description => _description;
        public int OfferCount => _offerCount;
        public IReadOnlyList<ShopProductDefinition> Products => Array.AsReadOnly(_products);

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_displayName) || _offerCount < 1 || _offerCount > 6 || _products == null)
                throw new InvalidOperationException("Shop needs a name, 1–6 offer slots and a product array: " + name);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var cards = new HashSet<string>(StringComparer.Ordinal);
            var pacts = new HashSet<string>(StringComparer.Ordinal);
            foreach (ShopProductDefinition product in _products)
            {
                if (product == null) throw new InvalidOperationException("Empty shop product: " + name);
                product.Validate();
                if (!ids.Add(product.Id)) throw new InvalidOperationException("Repeated shop product Id: " + product.Id);
                if (product.Type == ShopProductType.Card && !cards.Add(product.Card.Id)
                    || product.Type == ShopProductType.Pact && !pacts.Add(product.Pact.Id))
                    throw new InvalidOperationException("Repeated card/pact in shop pool: " + product.Id);
            }
        }

        public void ValidateCards(CardCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            Validate();
            foreach (ShopProductDefinition product in _products)
                if (product.Type == ShopProductType.Card && !catalog.Contains(product.Card))
                    throw new InvalidOperationException("Unregistered shop card: " + product.Card.Id);
        }
    }
}
