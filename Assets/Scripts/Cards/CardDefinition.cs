using System;
using System.Collections.Generic;
using UnityEngine;
namespace CardGamePrototype.Cards
{
    /// <summary>Shared card configuration, containing no mutable battle state.</summary>
    [CreateAssetMenu(menuName = "Card Game/Card")]
    public sealed class CardDefinition : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField, TextArea] private string _description = string.Empty;
        [SerializeField, Tooltip("Optional illustration; leaves battle rules unchanged.")] private Texture2D _artwork = null;
        [SerializeField] private Vector2 _artworkFocus = new Vector2(0.5f, 0.6f);
        [SerializeField] private CardCategory _category = CardCategory.PhysicalAction;
        [SerializeField] private ContentRarity _rarity = ContentRarity.Common;
        [SerializeField] private CardCostResource _costResource = CardCostResource.Mana;
        [SerializeField, Min(0)] private int _cost = 0;
        [SerializeField] private bool _exhausts = false;
        [SerializeField] private CardEffectDefinition[] _effects = Array.Empty<CardEffectDefinition>();
        // Read old, user-authored assets without losing their serialized single effect.
        [SerializeField, HideInInspector] private CardEffect _effect = (CardEffect)(-1);
        [SerializeField, HideInInspector] private int _amount = 0;
        [SerializeField, HideInInspector] private CreatureDefinition _creature = null;
        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Texture2D Artwork => _artwork;
        public Vector2 ArtworkFocus => _artworkFocus;
        public CardCategory Category => _category;
        public ContentRarity Rarity => _rarity;
        public CardCostResource CostResource => _costResource;
        public int Cost => _cost;
        public bool Exhausts => _exhausts;
        public IReadOnlyList<CardEffectDefinition> Effects
        {
            get
            {
                if (_effects != null && _effects.Length > 0)
                    return Array.AsReadOnly(_effects);
                if (_effects == null || !Enum.IsDefined(typeof(CardEffect), _effect))
                    return Array.Empty<CardEffectDefinition>();
                CardTarget target = _effect == CardEffect.Damage ? CardTarget.SelectedEnemy
                    : _effect == CardEffect.Summon ? CardTarget.AlliedBoard : CardTarget.Witch;
                return Array.AsReadOnly(new[] { new CardEffectDefinition(_effect, target,
                    _effect == CardEffect.Summon ? 1 : _amount, _creature) });
            }
        }

        public bool RequiresAllyTarget => HasTarget(CardTarget.SelectedAlly);
        public bool RequiresEnemyTarget => HasTarget(CardTarget.SelectedEnemy);

        /// <summary>Creates an unsaved definition for isolated simulations; never changes catalog assets.</summary>
        public static CardDefinition CreateRuntime(string id, CardCategory category, ContentRarity rarity,
            CardCostResource resource, int cost, bool exhausts, CardEffectDefinition[] effects)
        {
            var card = CreateInstance<CardDefinition>();
            card._id = id;
            card._displayName = "Тестова карта";
            card._category = category;
            card._rarity = rarity;
            card._costResource = resource;
            card._cost = cost;
            card._exhausts = exhausts;
            card._effects = effects == null ? null : (CardEffectDefinition[])effects.Clone();
            card.Validate();
            return card;
        }

        private bool HasTarget(CardTarget target)
        {
            foreach (CardEffectDefinition effect in Effects)
                if (effect != null && effect.Target == target)
                    return true;
            return false;
        }

        [ContextMenu("Migrate Legacy Effect")]
        private void MigrateLegacyEffect()
        {
            if (_effects != null && _effects.Length == 0 && Enum.IsDefined(typeof(CardEffect), _effect))
            {
                var effects = new List<CardEffectDefinition>(Effects);
                _effects = effects.ToArray();
                _effect = (CardEffect)(-1);
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(this);
#endif
            }
        }

        /// <summary>Rejects malformed definitions before they enter a run deck.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(_id) || string.IsNullOrWhiteSpace(_displayName)
                || _cost < 0
                || !Enum.IsDefined(typeof(CardCategory), _category)
                || !Enum.IsDefined(typeof(ContentRarity), _rarity)
                || !Enum.IsDefined(typeof(CardCostResource), _costResource) || Effects.Count == 0)
                throw new InvalidOperationException("Invalid card definition: " + name);
            bool summons = false;
            foreach (CardEffectDefinition effect in Effects)
            {
                if (effect == null)
                    throw new InvalidOperationException("Empty effect in card: " + name);
                effect.Validate();
                summons |= effect.Effect == CardEffect.Summon;
            }
            if ((_category == CardCategory.Summon) != summons)
                throw new InvalidOperationException("Summon category must contain summoning, and other categories cannot summon: " + name);
        }
    }
}
