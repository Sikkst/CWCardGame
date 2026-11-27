using System;
using System.Linq;
using CardGamePrototype.Core;

namespace CardGamePrototype.Dungeon
{
    /// <summary>Checks a choice on an independent state copy before applying deterministic ordered effects.</summary>
    public static class EventResolver
    {
        public static bool CanChoose(RunState run, EventChoiceDefinition choice, out string reason)
        {
            if (run == null || choice == null) { reason = "Немає активного вибору."; return false; }
            choice.Validate();
            if (!run.IsAlive || run.Dungeon.IsCompleted) { reason = "Забіг завершено."; return false; }
            foreach (EventCondition condition in choice.Conditions)
            {
                bool met;
                switch (condition.Type)
                {
                    case EventConditionType.GoldAtLeast: met = run.Gold >= condition.Amount; reason = "Потрібно золота: " + condition.Amount; break;
                    case EventConditionType.HealthAtLeast: met = run.Health >= condition.Amount; reason = "Потрібно здоров’я: " + condition.Amount; break;
                    case EventConditionType.HasCard: met = run.Deck.Cards.Any(card => card.Id == condition.Card.Id); reason = "Потрібна карта: " + condition.Card.DisplayName; break;
                    case EventConditionType.HasPact: met = run.Pacts.Any(pact => pact.Id == condition.Pact.Id); reason = "Потрібен пакт: " + condition.Pact.DisplayName; break;
                    case EventConditionType.LacksPact: met = run.Pacts.All(pact => pact.Id != condition.Pact.Id); reason = "Пакт уже отримано: " + condition.Pact.DisplayName; break;
                    default: throw new InvalidOperationException("Unknown event condition.");
                }
                if (!met) return false;
            }
            try
            {
                RunState preview = run.CreatePreview();
                bool available = ApplyEffects(preview, choice, out reason);
                if (available && !preview.IsAlive) reason = "Цей вибір призведе до загибелі відьми та поразки.";
                return available;
            }
            catch (OverflowException) { reason = "Наслідки перевищують допустиму кількість ресурсу."; return false; }
        }

        /// <summary>Unavailable choices change nothing. Room ownership and one-time resolution are enforced by RunFlowController.</summary>
        public static bool TryApply(RunState run, EventChoiceDefinition choice, out string reason)
        {
            if (!CanChoose(run, choice, out reason)) return false;
            return ApplyEffects(run, choice, out reason);
        }

        private static bool ApplyEffects(RunState run, EventChoiceDefinition choice, out string reason)
        {
            reason = string.Empty;
            foreach (EventEffect effect in choice.Effects)
            {
                switch (effect.Type)
                {
                    case EventEffectType.AddGold: run.AddGold(effect.Amount); break;
                    case EventEffectType.SpendGold:
                        if (!run.TrySpendGold(effect.Amount)) { reason = "Недостатньо золота: " + effect.Amount; return false; }
                        break;
                    case EventEffectType.Heal: run.Heal(effect.Amount); break;
                    case EventEffectType.Damage: run.TakeDamage(effect.Amount); break;
                    case EventEffectType.AddCard:
                        run.Deck.AddCard(effect.Card);
                        break;
                    case EventEffectType.AddPact:
                        if (!run.TryAddPact(effect.Pact)) { reason = "Пакт уже отримано: " + effect.Pact.DisplayName; return false; }
                        break;
                    default: throw new InvalidOperationException("Unknown event effect.");
                }
                // Death is terminal: no later healing or rewards can undo it.
                if (!run.IsAlive) break;
            }
            return true;
        }
    }
}
