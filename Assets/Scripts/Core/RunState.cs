using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CardGamePrototype.Decks;
using CardGamePrototype.Rewards;
using CardGamePrototype.Dungeon;

namespace CardGamePrototype.Core
{
    /// <summary>In-memory progress for one run. Contains no temporary battle resources.</summary>
    public sealed class RunState
    {
        public const int StartingHealth = 30;
        private readonly List<PactDefinition> _pacts = new List<PactDefinition>();
        private readonly ReadOnlyCollection<PactDefinition> _readOnlyPacts;

        public RunDeck Deck { get; }
        public DungeonProgress Dungeon { get; }
        public bool IsVictorious => IsAlive && Dungeon.IsCompleted;
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public int Gold { get; private set; }
        public int AlliedCreatureDamageBonus { get; private set; }
        public int PhysicalActionBlockBonus { get; private set; }
        public int FirstHealthCardManaBonus { get; private set; }
        public IReadOnlyList<PactDefinition> Pacts => _readOnlyPacts;
        public bool IsAlive => Health > 0;

        public RunState(RunDeck deck, DungeonProgress dungeon = null)
        {
            Deck = deck ?? throw new ArgumentNullException(nameof(deck));
            Dungeon = dungeon ?? DungeonProgress.Generate(new Random());
            _readOnlyPacts = _pacts.AsReadOnly();
            Health = MaxHealth = StartingHealth;
        }

        /// <summary>Records final battle health. Adding pacts is only allowed between battles by the run controller.</summary>
        public void RecordBattleHealth(int health)
        {
            if (health < 0 || health > MaxHealth)
                throw new ArgumentOutOfRangeException(nameof(health));
            if (!IsAlive && health > 0)
                throw new InvalidOperationException("A defeated run cannot be revived.");
            Health = health;
        }

        /// <summary>Adds one unique pact; returns false for an owned Id or a defeated run.</summary>
        public bool TryAddPact(PactDefinition pact)
        {
            if (pact == null)
                throw new ArgumentNullException(nameof(pact));
            pact.Validate();
            if (!IsAlive || _pacts.Exists(owned => owned.Id == pact.Id))
                return false;

            if (pact.Bonus == PactBonus.MaxHealth)
                MaxHealth = checked(MaxHealth + pact.Amount);
            else if (pact.Bonus == PactBonus.AlliedCreatureDamage)
                AlliedCreatureDamageBonus = checked(AlliedCreatureDamageBonus + pact.Amount);
            else if (pact.Bonus == PactBonus.PhysicalActionBlock)
                PhysicalActionBlockBonus = checked(PhysicalActionBlockBonus + pact.Amount);
            else if (pact.Bonus == PactBonus.FirstHealthCardMana)
                FirstHealthCardManaBonus = checked(FirstHealthCardManaBonus + pact.Amount);
            _pacts.Add(pact);
            return true;
        }

        /// <summary>Heals a living witch without exceeding her maximum; does not revive a lost run.</summary>
        public void Heal(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (IsAlive)
                Health = (int)Math.Min((long)Health + amount, MaxHealth);
        }

        /// <summary>Applies run-level damage, clamped at zero; a dead run stays dead.</summary>
        public void TakeDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Health = (int)Math.Max(0L, (long)Health - amount);
        }

        internal RunState CreatePreview()
        {
            var preview = new RunState(new RunDeck(Deck.Cards), Dungeon);
            preview.Health = Health;
            preview.MaxHealth = MaxHealth;
            preview.Gold = Gold;
            preview.AlliedCreatureDamageBonus = AlliedCreatureDamageBonus;
            preview.PhysicalActionBlockBonus = PhysicalActionBlockBonus;
            preview.FirstHealthCardManaBonus = FirstHealthCardManaBonus;
            preview._pacts.AddRange(_pacts);
            return preview;
        }

        /// <summary>Adds gold for future rewards and events.</summary>
        public void AddGold(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            Gold = checked(Gold + amount);
        }

        /// <summary>Spends gold only if the run has sufficient funds.</summary>
        public bool TrySpendGold(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (Gold < amount)
                return false;
            Gold -= amount;
            return true;
        }
    }
}
