using System;
using UnityEngine;

namespace CardGamePrototype.Cards
{
    /// <summary>Reusable temporary stat modifier. Runtime duration belongs to StatusState.</summary>
    [CreateAssetMenu(menuName = "Card Game/Status")]
    public sealed class StatusDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField] private int _attackChange = 0;
        [SerializeField] private int _healthChange = 0;
        [SerializeField, Min(1)] private int _durationTurns = 1;
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public int AttackChange => _attackChange;
        public int HealthChange => _healthChange;
        public int DurationTurns => _durationTurns;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _durationTurns < 1 || (_attackChange == 0 && _healthChange == 0))
                throw new InvalidOperationException("Invalid stat status: " + name);
        }
    }
}
