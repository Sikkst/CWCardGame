using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using CardGamePrototype.Rewards;
using UnityEngine;

namespace CardGamePrototype.Dungeon
{
    public enum EventConditionType { GoldAtLeast, HealthAtLeast, HasCard, HasPact, LacksPact }
    public enum EventEffectType { AddGold, SpendGold, Heal, Damage, AddCard, AddPact }

    [Serializable]
    public sealed class EventCondition
    {
        [SerializeField] private EventConditionType _type = EventConditionType.GoldAtLeast;
        [SerializeField, Min(1)] private int _amount = 1;
        [SerializeField] private CardDefinition _card = null;
        [SerializeField] private PactDefinition _pact = null;
        public EventConditionType Type => _type;
        public int Amount => _amount;
        public CardDefinition Card => _card;
        public PactDefinition Pact => _pact;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(EventConditionType), _type)) throw new InvalidOperationException("Unknown event condition.");
            if ((_type == EventConditionType.GoldAtLeast || _type == EventConditionType.HealthAtLeast) && _amount < 1)
                throw new InvalidOperationException("Event condition amount must be positive.");
            if (_type == EventConditionType.HasCard)
            {
                if (_card == null) throw new InvalidOperationException("Missing condition card.");
                _card.Validate();
            }
            if (_type == EventConditionType.HasPact || _type == EventConditionType.LacksPact)
            {
                if (_pact == null) throw new InvalidOperationException("Missing condition pact.");
                _pact.Validate();
            }
        }
    }

    [Serializable]
    public sealed class EventEffect
    {
        [SerializeField] private EventEffectType _type = EventEffectType.AddGold;
        [SerializeField, Min(1)] private int _amount = 1;
        [SerializeField] private CardDefinition _card = null;
        [SerializeField] private PactDefinition _pact = null;
        public EventEffectType Type => _type;
        public int Amount => _amount;
        public CardDefinition Card => _card;
        public PactDefinition Pact => _pact;

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(EventEffectType), _type) || _amount < 1)
                throw new InvalidOperationException("Invalid event effect type or amount.");
            if (_type == EventEffectType.AddCard)
            {
                if (_card == null || _amount != 1) throw new InvalidOperationException("Event card reward must reference one card.");
                _card.Validate();
            }
            if (_type == EventEffectType.AddPact)
            {
                if (_pact == null || _amount != 1) throw new InvalidOperationException("Event pact reward must reference one pact.");
                _pact.Validate();
            }
        }
    }

    /// <summary>All conditions are required. Effects resolve in order after a complete preflight.</summary>
    [Serializable]
    public sealed class EventChoiceDefinition
    {
        [SerializeField] private string _text = string.Empty;
        [SerializeField, TextArea] private string _resultText = string.Empty;
        [SerializeField] private EventCondition[] _conditions = Array.Empty<EventCondition>();
        [SerializeField] private EventEffect[] _effects = Array.Empty<EventEffect>();
        public string Text => _text;
        public string ResultText => _resultText;
        public IReadOnlyList<EventCondition> Conditions => Array.AsReadOnly(_conditions);
        public IReadOnlyList<EventEffect> Effects => Array.AsReadOnly(_effects);
        public bool IsSafeExit => _conditions != null && _effects != null && _conditions.Length == 0 && _effects.Length == 0;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_text) || string.IsNullOrWhiteSpace(_resultText) || _conditions == null || _effects == null)
                throw new InvalidOperationException("Incomplete event choice.");
            foreach (EventCondition condition in _conditions)
            {
                if (condition == null) throw new InvalidOperationException("Empty event condition.");
                condition.Validate();
            }
            foreach (EventEffect effect in _effects)
            {
                if (effect == null) throw new InvalidOperationException("Empty event effect.");
                effect.Validate();
            }
        }
    }
}
