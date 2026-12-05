using CardGamePrototype.Core;
using CardGamePrototype.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Presentation only: rule checks and mutations belong to EventResolver and RunFlowController.</summary>
    public static class DungeonEventView
    {
        public static void Show(RunFlowController flow, DungeonRoom room)
        {
            RunState run = flow.CurrentRun;
            DungeonEventDefinition definition = room.Event;
            if (definition == null) throw new System.InvalidOperationException("Entered event room has no event data.");
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Event Canvas", new Color(0.085f, 0.055f, 0.12f, 1f));
            RunScreenStyle.Background(canvas.transform);
            var illustration = RunScreenStyle.Panel("Event Illustration", canvas.transform, new Vector2(.215f, .49f), Vector2.zero, new Vector2(440, 620));
            RunScreenStyle.Art(illustration, RunScreenStyle.EventArt(definition), Vector2.zero, new Vector2(416, 596));
            var reading = RunScreenStyle.Panel("Event Reading Panel", canvas.transform, new Vector2(.635f, .49f), Vector2.zero, new Vector2(920, 620));
            RunScreenStyle.Label("Title", definition.DisplayName, canvas.transform,
                new Vector2(0.5f, 0.91f), Vector2.zero, new Vector2(1500f, 85f), 44, TextAnchor.MiddleCenter);
            RunScreenStyle.Label("Status", string.Format("Поверх {0} • Кімната {1} • Здоров’я: {2}/{3} • Золото: {4} • Карт: {5} • Пактів: {6}",
                room.FloorNumber, room.RoomNumber, run.Health, run.MaxHealth, run.Gold, run.Deck.Count, run.Pacts.Count), canvas.transform,
                new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(1650f, 65f), 25, TextAnchor.MiddleCenter);
            bool resolved = flow.IsEventResolved(room);
            string story = resolved ? flow.LastEventResult : definition.Description;
            if (!run.IsAlive) story += "\nВідьма загинула. Забіг завершено.";
            RunScreenStyle.Label("Story", story, reading,
                new Vector2(0.5f, 1f), new Vector2(0, -92), new Vector2(860f, 136f), 26, TextAnchor.MiddleCenter);
            if (!resolved && run.IsAlive)
            {
                for (int i = 0; i < definition.Choices.Count; i++)
                {
                    EventChoiceDefinition choice = definition.Choices[i];
                    bool available = EventResolver.CanChoose(run, choice, out string reason);
                    string text = choice.Text + "\n" + DescribeChoice(choice);
                    if (!available) text += "\nНедоступно: " + reason;
                    else if (!string.IsNullOrEmpty(reason)) text += "\n" + reason;
                    Button button = RunScreenStyle.Button("Event Choice " + i, text, reading,
                        new Vector2(0.5f, 1f), new Vector2(0, -220 - i * 112), new Vector2(860f, 104f),
                        delegate { flow.ChooseEventOption(room, choice); }, false, 20);
                    button.interactable = available;
                }
            }
            else if (run.IsAlive)
                RunScreenStyle.Button("Continue", "ПРОДОВЖИТИ ШЛЯХ", reading,
                    new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(620f, 90f), flow.CompleteNonCombatRoom,
                    true, 28);
            else
                RunScreenStyle.Button("End Run", "ЗАВЕРШИТИ ЗАБІГ", reading,
                    new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(620f, 90f), flow.EndRun,
                    true, 28);
            RuntimeUIFactory.EnsureEventSystem();
        }

        private static string DescribeChoice(EventChoiceDefinition choice)
        {
            string text = "";
            foreach (EventCondition condition in choice.Conditions)
            {
                string requirement;
                switch (condition.Type)
                {
                    case EventConditionType.GoldAtLeast: requirement = "золота ≥ " + condition.Amount; break;
                    case EventConditionType.HealthAtLeast: requirement = "здоров’я ≥ " + condition.Amount; break;
                    case EventConditionType.HasCard: requirement = "карта «" + condition.Card.DisplayName + "»"; break;
                    case EventConditionType.HasPact: requirement = "пакт «" + condition.Pact.DisplayName + "»"; break;
                    case EventConditionType.LacksPact: requirement = "без пакту «" + condition.Pact.DisplayName + "»"; break;
                    default: throw new System.InvalidOperationException("Unknown event condition.");
                }
                text += (text.Length == 0 ? "Умови: " : "; ") + requirement;
            }
            if (text.Length > 0) text += ". ";
            foreach (EventEffect effect in choice.Effects)
            {
                switch (effect.Type)
                {
                    case EventEffectType.AddGold: text += "+" + effect.Amount + " золота; "; break;
                    case EventEffectType.SpendGold: text += "−" + effect.Amount + " золота; "; break;
                    case EventEffectType.Heal: text += "зцілення " + effect.Amount + "; "; break;
                    case EventEffectType.Damage: text += "−" + effect.Amount + " здоров’я; "; break;
                    case EventEffectType.AddCard: text += "карта «" + effect.Card.DisplayName + "»; "; break;
                    case EventEffectType.AddPact: text += "пакт «" + effect.Pact.DisplayName + "»; "; break;
                    default: throw new System.InvalidOperationException("Unknown event effect.");
                }
            }
            return text.Length == 0 ? "Без наслідків." : text.TrimEnd(' ', ';');
        }
    }
}
