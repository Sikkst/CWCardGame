using System;
using CardGamePrototype.Cards;
using UnityEngine;
namespace CardGamePrototype.Rewards
{
    public enum PactBonus { MaxHealth = 0, AlliedCreatureDamage = 1, PhysicalActionBlock = 2, FirstHealthCardMana = 3 }

    /// <summary>Shared passive bonus configuration. RunState owns acquired pacts and their totals.</summary>
    [CreateAssetMenu(menuName = "Card Game/Pact")]
    public sealed class PactDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField, Tooltip("Optional pact illustration; does not affect its bonus.")] private Texture2D _artwork = null;
        [SerializeField] private ContentRarity _rarity = ContentRarity.Common;
        [SerializeField] private PactBonus _bonus = PactBonus.MaxHealth;
        [SerializeField, Min(1)] private int _amount = 1;
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Texture2D Artwork => _artwork;
        public ContentRarity Rarity => _rarity;
        public PactBonus Bonus => _bonus;
        public int Amount => _amount;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _amount < 1 || !Enum.IsDefined(typeof(PactBonus), _bonus)
                || !Enum.IsDefined(typeof(ContentRarity), _rarity))
                throw new InvalidOperationException("Invalid pact definition: " + name);
        }
    }
}
