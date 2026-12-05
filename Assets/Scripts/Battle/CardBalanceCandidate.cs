using System;
using System.Collections.Generic;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;

namespace CardGamePrototype.Battle
{
    /// <summary>Editable numerical inputs. The search preserves category, effects, rarity and payment resource.</summary>
    [Serializable]
    public sealed class CardBalanceCandidate
    {
        public const string CardId = "__balance_candidate__";
        public CardCategory Category = CardCategory.PhysicalAction;
        public ContentRarity Rarity = ContentRarity.Common;
        public CardCostResource Resource = CardCostResource.Mana;
        public int Cost = 1;
        public int Damage = 6;
        public int Block;
        public int Healing;
        public int Attack = 2;
        public int Health = 3;
        public bool Exhausts;

        public CardBalanceCandidate Copy() => (CardBalanceCandidate)MemberwiseClone();

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(CardCategory), Category) || !Enum.IsDefined(typeof(ContentRarity), Rarity)
                || !Enum.IsDefined(typeof(CardCostResource), Resource) || Cost < 0 || Cost > MaximumCost
                || Damage < 0 || Damage > 50 || Block < 0 || Block > 50 || Healing < 0 || Healing > 50
                || Attack < 0 || Attack > 30 || Health < 1 || Health > 50
                || (Category != CardCategory.Summon && Damage + Block + Healing == 0))
                throw new ArgumentException("Перевірте межі: мана 0–10, ціна здоров’ям 0–29, ефекти 0–50, атака 0–30, здоров’я істоти 1–50. Потрібен хоча б один ефект.");
        }

        public int MaximumCost => Resource == CardCostResource.Mana ? 10 : 29;

        public CardDefinition CreateCard(out CreatureDefinition creature)
        {
            Validate();
            creature = null;
            var effects = new List<CardEffectDefinition>();
            if (Category == CardCategory.Summon)
            {
                creature = CreatureDefinition.CreateRuntime(CardId + "_creature", Attack, Health);
                effects.Add(new CardEffectDefinition(CardEffect.Summon, CardTarget.AlliedBoard, 1, creature));
            }
            else
            {
                if (Damage > 0) effects.Add(new CardEffectDefinition(CardEffect.Damage, CardTarget.SelectedEnemy, Damage));
                if (Block > 0) effects.Add(new CardEffectDefinition(CardEffect.Block, CardTarget.Witch, Block));
                if (Healing > 0) effects.Add(new CardEffectDefinition(CardEffect.Heal, CardTarget.Witch, Healing));
            }
            return CardDefinition.CreateRuntime(CardId, Category, Rarity, Resource, Cost, Exhausts, effects.ToArray());
        }

        /// <summary>Bounded coordinate search; a zero effect stays absent, an existing effect stays positive.</summary>
        public IEnumerable<CardBalanceCandidate> Neighbours()
        {
            for (int field = 0; field < 6; field++)
            {
                if (field > 0 && ((Category == CardCategory.Summon) != (field >= 4))) continue;
                int value = Get(field);
                if (field > 0 && field != 4 && value == 0) continue;
                int min = field == 0 || field == 4 ? 0 : 1;
                int max = field == 0 ? MaximumCost : field == 4 ? 30 : 50;
                var values = new HashSet<int>();
                foreach (int step in new[] { 1, Math.Max(1, value / 3) })
                    foreach (int direction in new[] { -1, 1 })
                    {
                        int next = Math.Max(min, Math.Min(max, value + direction * step));
                        if (next == value || !values.Add(next)) continue;
                        var copy = Copy(); copy.Set(field, next); yield return copy;
                    }
            }
        }

        /// <summary>Independent anchors preserve the original effect shape, rarity, payment and exhaustion.</summary>
        public IEnumerable<CardBalanceCandidate> StartingPoints(StartingDeckDefinition deck)
        {
            yield return Copy();
            foreach (var entry in deck.Cards)
            {
                CardDefinition card = entry.Card;
                if (card.Category != Category || card.CostResource != Resource) continue;
                var anchor = Copy(); anchor.Cost = card.Cost;
                if (Category == CardCategory.Summon)
                {
                    if (card.Effects.Count != 1 || card.Effects[0].Effect != CardEffect.Summon || card.Effects[0].Creature == null) continue;
                    anchor.Attack = card.Effects[0].Creature.Attack; anchor.Health = card.Effects[0].Creature.MaxHealth;
                }
                else
                {
                    anchor.Damage = anchor.Block = anchor.Healing = 0;
                    bool supported = true;
                    foreach (var effect in card.Effects)
                    {
                        if (effect.Effect == CardEffect.Damage && effect.Target == CardTarget.SelectedEnemy) anchor.Damage += effect.Amount;
                        else if (effect.Effect == CardEffect.Block && effect.Target == CardTarget.Witch) anchor.Block += effect.Amount;
                        else if (effect.Effect == CardEffect.Heal && effect.Target == CardTarget.Witch) anchor.Healing += effect.Amount;
                        else supported = false;
                    }
                    if (!supported || (Damage == 0) != (anchor.Damage == 0) || (Block == 0) != (anchor.Block == 0)
                        || (Healing == 0) != (anchor.Healing == 0)) continue;
                }
                // A game asset may legally exceed the narrower limits of this numeric editor.
                if (anchor.Cost < 0 || anchor.Cost > MaximumCost || anchor.Damage > 50 || anchor.Block > 50
                    || anchor.Healing > 50 || anchor.Attack > 30 || anchor.Health > 50) continue;
                anchor.Validate(); yield return anchor;
            }
            foreach (double scale in new[] { .5, 1.5 })
            {
                var anchor = Copy(); anchor.Cost = Math.Max(0, Math.Min(MaximumCost, Cost + (scale < 1 ? -1 : 1)));
                for (int field = Category == CardCategory.Summon ? 4 : 1; field <= (Category == CardCategory.Summon ? 5 : 3); field++)
                {
                    int value = Get(field);
                    if (value == 0) continue;
                    anchor.Set(field, Math.Max(1, Math.Min(field == 4 ? 30 : 50, (int)Math.Round(value * scale))));
                }
                anchor.Validate(); yield return anchor;
            }
        }

        private int Get(int field) => field == 0 ? Cost : field == 1 ? Damage : field == 2 ? Block : field == 3 ? Healing : field == 4 ? Attack : Health;
        private void Set(int field, int value)
        {
            switch (field) { case 0: Cost = value; break; case 1: Damage = value; break; case 2: Block = value; break;
                case 3: Healing = value; break; case 4: Attack = value; break; case 5: Health = value; break; }
        }

        public override string ToString() => $"{Category}; {Rarity}; {Resource}: {Cost}; "
            + (Category == CardCategory.Summon ? $"атака {Attack}, здоров’я {Health}" : $"шкода {Damage}, блок {Block}, лікування {Healing}")
            + (Exhausts ? "; виснаження" : "");
    }
}
