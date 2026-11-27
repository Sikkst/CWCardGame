using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using UnityEngine;

namespace CardGamePrototype.Dungeon
{
    [CreateAssetMenu(menuName = "Card Game/Dungeon Event")]
    public sealed class DungeonEventDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField] private EventChoiceDefinition[] _choices = Array.Empty<EventChoiceDefinition>();
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public IReadOnlyList<EventChoiceDefinition> Choices => Array.AsReadOnly(_choices);

        [ContextMenu("Validate Configuration")]
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || string.IsNullOrWhiteSpace(_description) || _choices == null || _choices.Length < 2 || _choices.Length > 4)
                throw new InvalidOperationException("Event needs an Id, name, description and 2–4 choices: " + name);
            bool safeExit = false;
            foreach (EventChoiceDefinition choice in _choices)
            {
                if (choice == null) throw new InvalidOperationException("Empty event choice: " + name);
                choice.Validate();
                safeExit |= choice.IsSafeExit;
            }
            if (!safeExit) throw new InvalidOperationException("Event needs an unconditional, effect-free exit: " + name);
        }

        /// <summary>Event cards must belong to the run's shared catalog, including condition references.</summary>
        public void ValidateCards(CardCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            Validate();
            foreach (EventChoiceDefinition choice in _choices)
            {
                foreach (EventCondition condition in choice.Conditions)
                    if (condition.Type == EventConditionType.HasCard && !catalog.Contains(condition.Card))
                        throw new InvalidOperationException("Unregistered event condition card in: " + name);
                foreach (EventEffect effect in choice.Effects)
                    if (effect.Type == EventEffectType.AddCard && !catalog.Contains(effect.Card))
                        throw new InvalidOperationException("Unregistered event reward card in: " + name);
            }
        }
    }
}
