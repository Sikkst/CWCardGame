using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Displays finite visit stock; prices, eligibility and purchases are enforced outside the view.</summary>
    public static class DungeonShopView
    {
        public static void Show(RunFlowController flow, DungeonRoom room)
        {
            ShopVisit visit = flow.CurrentShop;
            if (visit == null || !ReferenceEquals(visit.Room, room))
                throw new System.InvalidOperationException("Entered shop room has no matching visit.");
            RunState run = flow.CurrentRun;
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Shop Canvas", new Color(0.09f, 0.065f, 0.105f, 1f));
            RuntimeUIFactory.CreateLabel("Title", visit.DisplayName, canvas.transform,
                new Vector2(0.5f, 0.91f), Vector2.zero, new Vector2(1500f, 85f), 44, TextAnchor.MiddleCenter);
            RuntimeUIFactory.CreateLabel("Status", string.Format("Поверх {0} • Кімната {1} • Золото: {2} • Здоров’я: {3}/{4} • Карт: {5} • Пактів: {6}",
                room.FloorNumber, room.RoomNumber, run.Gold, run.Health, run.MaxHealth, run.Deck.Count, run.Pacts.Count), canvas.transform,
                new Vector2(0.5f, 0.81f), Vector2.zero, new Vector2(1650f, 65f), 26, TextAnchor.MiddleCenter);
            for (int i = 0; i < visit.Offers.Count; i++)
            {
                ShopOffer offer = visit.Offers[i];
                bool available = visit.CanBuy(run, offer, out string reason);
                string label = offer.DisplayName + "\n" + Describe(offer) + "\nЦіна: " + offer.Price + " золота";
                if (!available) label += "\n" + reason;
                Color color = offer.Type == ShopProductType.Card ? RarityPresentation.GetCardColor(offer.Card.Rarity)
                    : offer.Type == ShopProductType.Pact ? RarityPresentation.GetCardColor(offer.Pact.Rarity)
                    : new Color(0.18f, 0.36f, 0.29f, 1f);
                Button button = RuntimeUIFactory.CreateButton("Shop Offer " + i, label, canvas.transform,
                    new Vector2(0.5f, i < 3 ? 0.61f : 0.365f), new Vector2((i % 3 - 1) * 505f, 0f),
                    new Vector2(475f, 225f), delegate { flow.BuyShopOffer(room, offer); }, color, 22);
                button.interactable = available;
            }
            string message = visit.Offers.Count == 0 ? "Немає доступних товарів. Можна продовжити шлях."
                : string.IsNullOrEmpty(flow.LastShopMessage) ? "Кожну позицію можна придбати один раз. Асортимент не оновлюється."
                : flow.LastShopMessage;
            if (string.IsNullOrEmpty(flow.LastShopMessage) && !string.IsNullOrEmpty(visit.Description))
                message = visit.Description + "\n" + message;
            RuntimeUIFactory.CreateLabel("Message", message, canvas.transform,
                new Vector2(0.5f, 0.19f), Vector2.zero, new Vector2(1500f, 65f), 25, TextAnchor.MiddleCenter);
            Button leave = RuntimeUIFactory.CreateButton("Leave Shop", "ПРОДОВЖИТИ ШЛЯХ", canvas.transform,
                new Vector2(0.35f, 0.08f), Vector2.zero, new Vector2(530f, 75f), flow.CompleteNonCombatRoom,
                new Color(0.19f, 0.34f, 0.48f, 1f), 27);
            leave.interactable = run.IsAlive;
            RuntimeUIFactory.CreateButton("Main Menu", "ГОЛОВНЕ МЕНЮ", canvas.transform,
                new Vector2(0.7f, 0.08f), Vector2.zero, new Vector2(390f, 75f), flow.EndRun,
                new Color(0.35f, 0.29f, 0.2f, 1f), 24);
            RuntimeUIFactory.EnsureEventSystem();
        }

        private static string Describe(ShopOffer offer)
        {
            switch (offer.Type)
            {
                case ShopProductType.Card:
                    return "Карта • " + RarityPresentation.GetName(offer.Card.Rarity) + "\nРозіграш: " + offer.Card.Cost
                        + (offer.Card.CostResource == CardCostResource.Mana ? " мани" : " здоров’я") + "\n" + offer.Card.Description + (offer.Card.Exhausts ? "\nВиснаження." : string.Empty);
                case ShopProductType.Pact:
                    return "Пакт • " + RarityPresentation.GetName(offer.Pact.Rarity) + "\n" + offer.Pact.Description;
                case ShopProductType.Heal:
                    return "Зцілення до " + offer.HealAmount + " здоров’я\nНе перевищує максимум здоров’я.";
                default: throw new System.InvalidOperationException("Unknown shop offer type.");
            }
        }
    }
}
