using System;
using System.Collections.Generic;
using System.Linq;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Rewards;

namespace CardGamePrototype.Dungeon
{
    /// <summary>One immutable price/content snapshot with a mutable sold-out flag owned by this visit.</summary>
    public sealed class ShopOffer
    {
        public string Id { get; }
        public ShopProductType Type { get; }
        public int Price { get; }
        public CardDefinition Card { get; }
        public PactDefinition Pact { get; }
        public int HealAmount { get; }
        public bool IsSoldOut { get; private set; }
        public string DisplayName => Type == ShopProductType.Card ? Card.DisplayName
            : Type == ShopProductType.Pact ? Pact.DisplayName : "Відновлення здоров’я";

        internal ShopOffer(ShopProductDefinition product)
        {
            Id = product.Id;
            Type = product.Type;
            Price = product.Price;
            Card = product.Card;
            Pact = product.Pact;
            HealAmount = product.HealAmount;
        }

        internal void MarkSoldOut() { IsSoldOut = true; }
    }

    /// <summary>Finite stock for one room. No rerolls or shared asset mutations during purchases.</summary>
    public sealed class ShopVisit
    {
        private readonly RunState _run;
        public DungeonRoom Room { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public IReadOnlyList<ShopOffer> Offers { get; }

        public ShopVisit(DungeonRoom room, RunState run, Random random)
        {
            if (room == null) throw new ArgumentNullException(nameof(room));
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (room.Type != DungeonRoomType.Shop || room.Shop == null || !ReferenceEquals(room, run.Dungeon.CurrentRoom)
                || !run.IsAlive) throw new InvalidOperationException("A living run's current configured shop room is required.");
            ShopDefinition definition = room.Shop;
            definition.Validate();
            Room = room;
            _run = run;
            DisplayName = definition.DisplayName;
            Description = definition.Description;
            var available = new List<ShopProductDefinition>();
            foreach (ShopProductDefinition product in definition.Products)
                if (product.Type != ShopProductType.Pact || run.Pacts.All(pact => pact.Id != product.Pact.Id)) available.Add(product);
            var offers = new List<ShopOffer>();
            while (offers.Count < definition.OfferCount && available.Count > 0)
            {
                int index = random.Next(available.Count);
                offers.Add(new ShopOffer(available[index]));
                available.RemoveAt(index);
            }
            Offers = offers.AsReadOnly();
        }

        /// <summary>Checks current resources and pact ownership without changing stock or run state.</summary>
        public bool CanBuy(RunState run, ShopOffer offer, out string reason)
        {
            if (run == null || !ReferenceEquals(run, _run) || !run.IsAlive
                || !ReferenceEquals(run.Dungeon.CurrentRoom, Room) || !run.Dungeon.IsRoomEntered)
            { reason = "Магазин зараз недоступний."; return false; }
            if (offer == null || !Offers.Contains(offer)) { reason = "Цього товару немає в асортименті."; return false; }
            if (offer.IsSoldOut) { reason = "Продано."; return false; }
            if (offer.Type == ShopProductType.Pact && run.Pacts.Any(pact => pact.Id == offer.Pact.Id))
            { reason = "Цей пакт уже отримано."; return false; }
            if (offer.Type == ShopProductType.Heal && run.Health >= run.MaxHealth)
            { reason = "Здоров’я вже повне."; return false; }
            if (run.Gold < offer.Price) { reason = "Недостатньо золота."; return false; }
            try { Grant(run.CreatePreview(), offer); }
            catch (OverflowException) { reason = "Підсилення перевищує допустиме значення."; return false; }
            reason = string.Empty;
            return true;
        }

        /// <summary>Preflights before spending. Each offered instance can be bought exactly once.</summary>
        public bool TryBuy(RunState run, ShopOffer offer, out string reason)
        {
            if (!CanBuy(run, offer, out reason)) return false;
            if (!run.TrySpendGold(offer.Price)) { reason = "Недостатньо золота."; return false; }
            Grant(run, offer);
            offer.MarkSoldOut();
            return true;
        }

        private static void Grant(RunState run, ShopOffer offer)
        {
            switch (offer.Type)
            {
                case ShopProductType.Card: run.Deck.AddCard(offer.Card); break;
                case ShopProductType.Pact:
                    if (!run.TryAddPact(offer.Pact)) throw new InvalidOperationException("Pact ownership changed during purchase.");
                    break;
                case ShopProductType.Heal: run.Heal(offer.HealAmount); break;
                default: throw new InvalidOperationException("Unknown shop offer type.");
            }
        }
    }
}
