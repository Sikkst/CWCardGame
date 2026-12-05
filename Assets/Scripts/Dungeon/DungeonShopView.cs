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
            RunScreenStyle.Background(canvas.transform, "ShopBackdrop");
            RunScreenStyle.Label("Title", visit.DisplayName, canvas.transform,
                new Vector2(0.5f, 0.91f), Vector2.zero, new Vector2(1500f, 85f), 44, TextAnchor.MiddleCenter);
            RunScreenStyle.Label("Status", string.Format("Поверх {0} • Кімната {1} • Золото: {2} • Здоров’я: {3}/{4} • Карт: {5} • Пактів: {6}",
                room.FloorNumber, room.RoomNumber, run.Gold, run.Health, run.MaxHealth, run.Deck.Count, run.Pacts.Count), canvas.transform,
                new Vector2(0.5f, 0.81f), Vector2.zero, new Vector2(1650f, 65f), 26, TextAnchor.MiddleCenter);
            for (int i = 0; i < visit.Offers.Count; i++)
            {
                ShopOffer offer = visit.Offers[i];
                bool available = visit.CanBuy(run, offer, out string reason);
                RunScreenStyle.ShopTile(canvas.transform, offer, i, available, reason, delegate
                {
                    if (flow.BuyShopOffer(room, offer)) flow.GetComponent<GameAudio>()?.Play(GameSound.Gold);
                });
            }
            string message = visit.Offers.Count == 0 ? "Немає доступних товарів. Можна продовжити шлях."
                : string.IsNullOrEmpty(flow.LastShopMessage) ? "Кожну позицію можна придбати один раз. Асортимент не оновлюється."
                : flow.LastShopMessage;
            if (string.IsNullOrEmpty(flow.LastShopMessage) && !string.IsNullOrEmpty(visit.Description))
                message = visit.Description + "\n" + message;
            RunScreenStyle.Label("Message", message, canvas.transform,
                new Vector2(0.5f, 0.19f), Vector2.zero, new Vector2(1500f, 65f), 25, TextAnchor.MiddleCenter);
            Button leave = RunScreenStyle.Button("Leave Shop", "ПРОДОВЖИТИ ШЛЯХ", canvas.transform,
                new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(530f, 75f), flow.CompleteNonCombatRoom,
                true, 27);
            leave.interactable = run.IsAlive;
            RuntimeUIFactory.EnsureEventSystem();
        }

    }
}
