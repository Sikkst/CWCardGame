using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;

namespace CardGamePrototype.Battle
{
    /// <summary>Final outcome of a battle encounter.</summary>
    public enum BattleOutcome
    {
        InProgress,
        PlayerWon,
        PlayerLost
    }

    /// <summary>Result returned by a player command.</summary>
    public sealed class BattleCommandResult
    {
        /// <summary>Whether the command changed battle state.</summary>
        public bool Succeeded { get; private set; }

        /// <summary>Short description suitable for logs or UI feedback.</summary>
        public string Message { get; private set; }

        internal BattleCommandResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }
    }

    /// <summary>
    /// Holds and updates the state for one player-versus-enemy battle.
    /// All state changes are made through player commands and the battle rules.
    /// </summary>
    public sealed class BattleModel
    {
        public const int StartingHealth = 30;
        public const int EnergyPerTurn = 3;
        public const int StrikeCost = 1;
        public const int StrikeDamage = 6;
        public const int GuardCost = 1;
        public const int GuardBlock = 5;
        public const int EnemyAttackDamage = 5;
        public const int StartingHandSize = 5;

        private readonly List<CardType> _drawPile = new List<CardType>();
        private readonly List<CardType> _hand = new List<CardType>();
        private readonly List<CardType> _discardPile = new List<CardType>();
        private readonly ReadOnlyCollection<CardType> _readOnlyHand;
        private readonly Random _random;

        /// <summary>Player health remaining.</summary>
        public int PlayerHealth { get; private set; }

        /// <summary>Maximum player health for this encounter.</summary>
        public int PlayerMaxHealth { get; private set; }

        /// <summary>Player block available to absorb incoming damage.</summary>
        public int PlayerBlock { get; private set; }

        /// <summary>Enemy health remaining.</summary>
        public int EnemyHealth { get; private set; }

        /// <summary>Maximum enemy health for this encounter.</summary>
        public int EnemyMaxHealth { get; private set; }

        /// <summary>Player energy available in the current turn.</summary>
        public int PlayerEnergy { get; private set; }

        /// <summary>Number of the current player turn, starting at one.</summary>
        public int TurnNumber { get; private set; }

        /// <summary>Current encounter result.</summary>
        public BattleOutcome Outcome { get; private set; }

        /// <summary>Cards currently available to play.</summary>
        public IReadOnlyList<CardType> Hand
        {
            get { return _readOnlyHand; }
        }

        /// <summary>Number of cards remaining to draw before reshuffling.</summary>
        public int DrawPileCount
        {
            get { return _drawPile.Count; }
        }

        /// <summary>Number of cards in the discard pile.</summary>
        public int DiscardPileCount
        {
            get { return _discardPile.Count; }
        }

        /// <summary>True while the player may issue battle commands.</summary>
        public bool IsPlayerTurn
        {
            get { return Outcome == BattleOutcome.InProgress; }
        }

        /// <summary>Creates a battle and shuffles the starting deck.</summary>
        public BattleModel() : this(new RunDeck(), null)
        {
        }

        /// <summary>Creates a battle from the run deck with an optional seed for repeatable order.</summary>
        public BattleModel(RunDeck runDeck, int? randomSeed = null)
        {
            if (runDeck == null)
            {
                throw new ArgumentNullException("runDeck");
            }

            _readOnlyHand = _hand.AsReadOnly();
            _random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();

            PlayerHealth = StartingHealth;
            PlayerMaxHealth = StartingHealth;
            EnemyHealth = StartingHealth;
            EnemyMaxHealth = StartingHealth;
            PlayerBlock = 0;
            PlayerEnergy = EnergyPerTurn;
            TurnNumber = 1;
            Outcome = BattleOutcome.InProgress;

            _drawPile.AddRange(runDeck.Cards);
            Shuffle(_drawPile);
            DrawCards(StartingHandSize);
        }

        /// <summary>Attempts to play a card from the player's current hand.</summary>
        public BattleCommandResult PlayCard(int handIndex)
        {
            if (Outcome != BattleOutcome.InProgress)
            {
                return Rejected("Бій уже завершено.");
            }

            if (handIndex < 0 || handIndex >= _hand.Count)
            {
                return Rejected("Такої карти немає в руці.");
            }

            CardType card = _hand[handIndex];
            int cost;
            if (!TryGetCardCost(card, out cost))
            {
                return Rejected("Ця карта недоступна.");
            }

            if (PlayerEnergy < cost)
            {
                return Rejected("Недостатньо енергії.");
            }

            PlayerEnergy -= cost;
            _hand.RemoveAt(handIndex);
            _discardPile.Add(card);

            switch (card)
            {
                case CardType.Strike:
                    ApplyEnemyDamage(StrikeDamage);
                    if (EnemyHealth == 0)
                    {
                        Outcome = BattleOutcome.PlayerWon;
                        return Accepted("Удар переміг ворога!");
                    }
                    return Accepted("Удар завдав ворогу 6 шкоди.");

                case CardType.Guard:
                    PlayerBlock += GuardBlock;
                    return Accepted("Захист додав 5 блоку.");

                default:
                    return Rejected("Ця карта недоступна.");
            }
        }

        /// <summary>Ends the player turn, resolves the enemy attack, and draws a new hand if alive.</summary>
        public BattleCommandResult EndPlayerTurn()
        {
            if (Outcome != BattleOutcome.InProgress)
            {
                return Rejected("Бій уже завершено.");
            }

            DiscardHand();
            ApplyPlayerDamage(EnemyAttackDamage);
            if (PlayerHealth == 0)
            {
                Outcome = BattleOutcome.PlayerLost;
                return Accepted("Атака ворога перемогла вас.");
            }

            TurnNumber++;
            PlayerEnergy = EnergyPerTurn;
            PlayerBlock = 0;
            int drawnCards = DrawCards(StartingHandSize);
            return Accepted(string.Format("Ворог атакував. Ви добрали {0} карт і почали наступний хід.", drawnCards));
        }

        private int DrawCards(int count)
        {
            int drawnCards = 0;
            while (drawnCards < count)
            {
                if (_drawPile.Count == 0)
                {
                    if (_discardPile.Count == 0)
                    {
                        break;
                    }

                    _drawPile.AddRange(_discardPile);
                    _discardPile.Clear();
                    Shuffle(_drawPile);
                }

                int lastIndex = _drawPile.Count - 1;
                _hand.Add(_drawPile[lastIndex]);
                _drawPile.RemoveAt(lastIndex);
                drawnCards++;
            }

            return drawnCards;
        }

        private void DiscardHand()
        {
            _discardPile.AddRange(_hand);
            _hand.Clear();
        }

        private void Shuffle(List<CardType> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int swapIndex = _random.Next(i + 1);
                CardType current = cards[i];
                cards[i] = cards[swapIndex];
                cards[swapIndex] = current;
            }
        }

        private static bool TryGetCardCost(CardType card, out int cost)
        {
            switch (card)
            {
                case CardType.Strike:
                    cost = StrikeCost;
                    return true;
                case CardType.Guard:
                    cost = GuardCost;
                    return true;
                default:
                    cost = 0;
                    return false;
            }
        }

        private void ApplyEnemyDamage(int damage)
        {
            EnemyHealth -= damage;
            if (EnemyHealth < 0)
            {
                EnemyHealth = 0;
            }
        }

        private void ApplyPlayerDamage(int damage)
        {
            int absorbedDamage = damage < PlayerBlock ? damage : PlayerBlock;
            PlayerBlock -= absorbedDamage;
            int healthDamage = damage - absorbedDamage;
            PlayerHealth -= healthDamage;
            if (PlayerHealth < 0)
            {
                PlayerHealth = 0;
            }
        }

        private static BattleCommandResult Accepted(string message)
        {
            return new BattleCommandResult(true, message);
        }

        private static BattleCommandResult Rejected(string message)
        {
            return new BattleCommandResult(false, message);
        }
    }
}
