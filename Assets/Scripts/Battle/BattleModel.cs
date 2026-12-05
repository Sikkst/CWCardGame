using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using CardGamePrototype.AI;
using CardGamePrototype.Core;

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
    /// Holds and updates the state for a battle against an enemy formation.
    /// All state changes are made through player commands and the battle rules.
    /// </summary>
    public sealed class BattleModel
    {
        public const int StartingHealth = RunState.StartingHealth;
        public const int StartingMana = 3;
        public const int ManaLimit = 10;
        public const int MaxCreaturesPerSide = 7;
        public const int StartingHandSize = 5;
        private readonly List<BattleFeedbackEvent> _feedback = new List<BattleFeedbackEvent>();
        /// <summary>Opt-in observations for presentation. Search/preflight copies never inherit this setting.</summary>
        public bool RecordFeedback { get; set; }
        public IReadOnlyList<BattleFeedbackEvent> Feedback => _feedback.AsReadOnly();

        private void Observe(BattleFeedbackKind kind, int source = 0, int target = 0,
            CreatureState creature = null, bool isAlly = false, int health = 0, int block = 0,
            int amount = 0, CardDefinition card = null)
        {
            if (RecordFeedback && !_isEffectPreview)
                _feedback.Add(new BattleFeedbackEvent(kind, source, target, creature, isAlly, health, block, amount, card));
        }

        private readonly List<CardDefinition> _drawPile = new List<CardDefinition>();
        private readonly List<CardDefinition> _hand = new List<CardDefinition>();
        private readonly List<CardDefinition> _discardPile = new List<CardDefinition>();
        private readonly List<CardDefinition> _exhaustedCards = new List<CardDefinition>();
        /// <summary>Played card instances removed from circulation for this battle only.</summary>
        public int ExhaustedCardCount => _exhaustedCards.Count;
        private readonly ReadOnlyCollection<CardDefinition> _readOnlyHand;
        private readonly Random _random;
        private readonly List<CreatureState> _enemies = new List<CreatureState>();
        private readonly ReadOnlyCollection<CreatureState> _readOnlyEnemies;
        private readonly List<CreatureState> _allies = new List<CreatureState>();
        private readonly ReadOnlyCollection<CreatureState> _readOnlyAllies;
        private int _nextCreatureId;
        private readonly IEnemyTargetSelector _enemyTargetSelector;
        private bool _isEnemyTurn;
        private readonly List<string> _enemyTurnLog = new List<string>();
        private readonly ReadOnlyCollection<string> _readOnlyEnemyTurnLog;
        private readonly int _alliedCreatureDamageBonus;
        private readonly int _physicalActionBlockBonus;
        private readonly int _firstHealthCardManaBonus;
        private bool _healthCardManaUsed;
        private readonly bool _isEffectPreview;
        public const int MaxAbilitiesPerAction = 128;
        private readonly Queue<AbilityInvocation> _abilityQueue = new Queue<AbilityInvocation>();
        private readonly List<string> _abilityLog = new List<string>();
        private readonly ReadOnlyCollection<string> _readOnlyAbilityLog;
        private bool _isDrainingAbilities;
        private int _processedAbilities;
        public IReadOnlyList<string> LastAbilityLog => _readOnlyAbilityLog;

        private sealed class AbilityInvocation
        {
            public CreatureState Source;
            public bool SourceIsAlly;
            public CreatureAbilityDefinition Ability;
            public CreatureState AttackTarget;
            public bool TargetsWitch;
        }

        private sealed class AbilityChainException : InvalidOperationException
        {
            public AbilityChainException() : base("Creature ability chain exceeded its per-action limit. Check for cyclic abilities.") { }
        }

        /// <summary>Actual resolved attacks from the last enemy turn; never future intentions.</summary>
        public IReadOnlyList<string> LastEnemyTurnLog => _readOnlyEnemyTurnLog;

        /// <summary>Player health remaining.</summary>
        public int PlayerHealth { get; private set; }

        /// <summary>Maximum player health for this encounter.</summary>
        public int PlayerMaxHealth { get; private set; }

        /// <summary>Player block available to absorb incoming damage.</summary>
        public int PlayerBlock { get; private set; }

        /// <summary>Living enemies, in board order. Use Id rather than an index to target one.</summary>
        public IReadOnlyList<CreatureState> Enemies => _readOnlyEnemies;

        /// <summary>Living allied creatures. Summons have independent health and attack readiness.</summary>
        public IReadOnlyList<CreatureState> Allies => _readOnlyAllies;

        /// <summary>Mana available to spend in the current player turn.</summary>
        public int PlayerMana { get; private set; }

        /// <summary>Current turn's mana capacity; grows from 3 to 10 within each battle.</summary>
        public int PlayerMaxMana { get; private set; }

        /// <summary>Number of the current player turn, starting at one.</summary>
        public int TurnNumber { get; private set; }

        /// <summary>Current encounter result.</summary>
        public BattleOutcome Outcome { get; private set; }

        /// <summary>Cards currently available to play.</summary>
        public IReadOnlyList<CardDefinition> Hand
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
            get { return Outcome == BattleOutcome.InProgress && !_isEnemyTurn && !_isDrainingAbilities; }
        }

        /// <summary>Creates a battle and shuffles the starting deck.</summary>
        public BattleModel() : this(new RunDeck())
        {
        }

        /// <summary>Creates a battle from the run deck with an optional seed for repeatable order.</summary>
        public BattleModel(RunDeck runDeck, int? randomSeed = null)
            : this(runDeck, PrototypeContent.LoadEnemyFormation(), randomSeed)
        {
        }

        /// <summary>Creates an encounter with one to seven enemies, each with independent health.</summary>
        public BattleModel(RunDeck runDeck, IEnumerable<CreatureDefinition> enemies, int? randomSeed = null,
            IEnemyTargetSelector enemyTargetSelector = null, int playerHealth = StartingHealth,
            int playerMaxHealth = StartingHealth, int alliedCreatureDamageBonus = 0,
            int physicalActionBlockBonus = 0, int firstHealthCardManaBonus = 0)
        {
            if (runDeck == null)
            {
                throw new ArgumentNullException("runDeck");
            }

            if (enemies == null)
                throw new ArgumentNullException(nameof(enemies));
            if (playerMaxHealth < 1 || playerHealth < 1 || playerHealth > playerMaxHealth)
                throw new ArgumentOutOfRangeException(nameof(playerHealth), "A battle requires a living witch within her maximum health.");
            if (alliedCreatureDamageBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(alliedCreatureDamageBonus));
            _alliedCreatureDamageBonus = alliedCreatureDamageBonus;
            if (physicalActionBlockBonus < 0) throw new ArgumentOutOfRangeException(nameof(physicalActionBlockBonus));
            if (firstHealthCardManaBonus < 0) throw new ArgumentOutOfRangeException(nameof(firstHealthCardManaBonus));
            _physicalActionBlockBonus = physicalActionBlockBonus;
            _firstHealthCardManaBonus = firstHealthCardManaBonus;

            foreach (CreatureDefinition definition in enemies)
            {
                if (_enemies.Count == MaxCreaturesPerSide)
                    throw new ArgumentException("An encounter supports at most seven enemies.", nameof(enemies));
                _enemies.Add(new CreatureState(_enemies.Count + 1, definition));
            }
            if (_enemies.Count == 0)
                throw new ArgumentException("An encounter must contain at least one enemy.", nameof(enemies));
            _readOnlyEnemies = _enemies.AsReadOnly();
            _readOnlyAllies = _allies.AsReadOnly();
            _readOnlyEnemyTurnLog = _enemyTurnLog.AsReadOnly();
            _readOnlyAbilityLog = _abilityLog.AsReadOnly();
            _enemyTargetSelector = enemyTargetSelector ?? new MctsEnemyTargetSelector(randomSeed);
            _nextCreatureId = _enemies.Count + 1;

            _readOnlyHand = _hand.AsReadOnly();
            _random = randomSeed.HasValue ? new Random(randomSeed.Value) : new Random();

            PlayerHealth = playerHealth;
            PlayerMaxHealth = playerMaxHealth;
            PlayerBlock = 0;
            PlayerMaxMana = StartingMana;
            PlayerMana = PlayerMaxMana;
            TurnNumber = 1;
            Outcome = BattleOutcome.InProgress;

            _drawPile.AddRange(runDeck.Cards);
            Shuffle(_drawPile);
            DrawCards(StartingHandSize);
        }

        // Preview only the state that effects can change. Draw does not affect legality,
        // so it is skipped and never consumes the real random stream during preflight.
        private BattleModel(BattleModel source)
        {
            foreach (CreatureState enemy in source._enemies) _enemies.Add(enemy.Copy());
            foreach (CreatureState ally in source._allies) _allies.Add(ally.Copy());
            _readOnlyEnemies = _enemies.AsReadOnly();
            _readOnlyAllies = _allies.AsReadOnly();
            _readOnlyHand = _hand.AsReadOnly();
            _readOnlyEnemyTurnLog = _enemyTurnLog.AsReadOnly();
            _readOnlyAbilityLog = _abilityLog.AsReadOnly();
            _random = new Random(0);
            _enemyTargetSelector = source._enemyTargetSelector;
            _alliedCreatureDamageBonus = source._alliedCreatureDamageBonus;
            _physicalActionBlockBonus = source._physicalActionBlockBonus;
            _firstHealthCardManaBonus = source._firstHealthCardManaBonus;
            _healthCardManaUsed = source._healthCardManaUsed;
            _nextCreatureId = source._nextCreatureId;
            PlayerHealth = source.PlayerHealth; PlayerMaxHealth = source.PlayerMaxHealth;
            PlayerBlock = source.PlayerBlock; PlayerMana = source.PlayerMana;
            PlayerMaxMana = source.PlayerMaxMana; TurnNumber = source.TurnNumber;
            Outcome = source.Outcome;
            _isEffectPreview = true;
        }

        // Enemy search ends before the next hand is drawn. Draw/log side effects are unnecessary for this horizon.
        internal BattleModel CopyForEnemySimulation()
        {
            if (!_isEnemyTurn || _isDrainingAbilities || _abilityQueue.Count != 0)
                throw new InvalidOperationException("Enemy simulation requires a settled enemy decision boundary.");
            var copy = new BattleModel(this);
            copy._isEnemyTurn = true;
            copy._processedAbilities = _processedAbilities;
            return copy;
        }

        internal void ApplyEnemySimulationAttack(int attackerId, int? target)
        {
            CreatureState enemy = _enemies.Find(value => value.Id == attackerId && value.IsAlive);
            if (enemy == null) throw new InvalidOperationException("Missing simulated attacker.");
            ResolveEnemyAttack(enemy, target);
        }

        internal void FinishEnemySimulationTurn() => FinishEnemyAttacks();

        private void FinishEnemyAttacks()
        {
            foreach (CreatureState enemy in _enemies.ToArray()) enemy.ExpireStatusesAtTurnEnd();
            RemoveDeadCreaturesAndResolveOutcome();
        }

        /// <summary>Validates the whole sequence before paying once. Selected targets use stable creature Ids.</summary>
        public BattleCommandResult PlayCard(int handIndex, int? targetEnemyId = null, int? targetAllyId = null)
        {
            _feedback.Clear();
            string error = GetCardPlayError(handIndex, targetEnemyId, targetAllyId);
            if (error != null) return Rejected(error);
            CardDefinition card = _hand[handIndex];
            Observe(BattleFeedbackKind.CardPlayed, card: card);
            ResetAbilityResolution();
            PayCardCost(card);
            _hand.RemoveAt(handIndex);

            if (PlayerHealth == 0)
            {
                Outcome = BattleOutcome.PlayerLost;
                FinishPlayedCard(card);
                return Accepted("Оплата карти здоров’ям призвела до поразки.");
            }
            ApplyHealthPaymentPact(card);
            string resolutionError = ResolveCardEffects(card, targetEnemyId, targetAllyId);
            if (resolutionError != null)
                throw new InvalidOperationException("Card resolution diverged from preflight: " + resolutionError);
            // Keep the card being played out of the discard while its draw effects resolve.
            ApplyPhysicalActionPact(card);
            FinishPlayedCard(card);
            RemoveDeadCreaturesAndResolveOutcome();
            return Accepted(card.DisplayName + ": " + card.Description);
        }

        /// <summary>Runs the same preflight as PlayCard without paying, drawing or consuming random state.</summary>
        public bool CanPlayCard(int handIndex, int? targetEnemyId, int? targetAllyId, out string reason)
        {
            reason = GetCardPlayError(handIndex, targetEnemyId, targetAllyId);
            return reason == null;
        }

        private string GetCardPlayError(int handIndex, int? targetEnemyId, int? targetAllyId)
        {
            if (!IsPlayerTurn)
            {
                return "Дія доступна лише під час вашого ходу в незавершеному бою.";
            }

            if (handIndex < 0 || handIndex >= _hand.Count)
            {
                return "Такої карти немає в руці.";
            }

            CardDefinition card = _hand[handIndex];
            card.Validate();
            if (card.RequiresEnemyTarget && !_enemies.Exists(enemy => enemy.Id == targetEnemyId && enemy.IsAlive))
                return "Оберіть живого ворога для карти.";
            if (card.RequiresAllyTarget && !_allies.Exists(ally => ally.Id == targetAllyId && ally.IsAlive))
                return "Оберіть живу союзну істоту для карти.";
            if (card.CostResource == CardCostResource.Mana && PlayerMana < card.Cost)
                return "Недостатньо мани.";
            if (card.CostResource == CardCostResource.Health && PlayerHealth < card.Cost)
                return "Недостатньо здоров’я.";

            var preview = new BattleModel(this);
            preview.PayCardCost(card);
            if (preview.PlayerHealth > 0)
            {
                try
                {
                    preview.ApplyHealthPaymentPact(card);
                    string error = preview.ResolveCardEffects(card, targetEnemyId, targetAllyId);
                    if (error != null)
                        return error;
                    preview.ApplyPhysicalActionPact(card);
                }
                catch (OverflowException)
                {
                    return "Значення характеристик перевищує допустиму межу.";
                }
                catch (AbilityChainException)
                {
                    return "Ланцюг здібностей надто довгий. Перевірте циклічні здібності істот.";
                }
            }

            return null;
        }

        private void PayCardCost(CardDefinition card)
        {
            if (card.CostResource == CardCostResource.Mana) PlayerMana -= card.Cost;
            else
            {
                PlayerHealth -= card.Cost;
                Observe(BattleFeedbackKind.Damage, health: -card.Cost);
            }
        }

        private void FinishPlayedCard(CardDefinition card)
        {
            if (card.Exhausts) _exhaustedCards.Add(card);
            else _discardPile.Add(card);
        }

        private void ApplyHealthPaymentPact(CardDefinition card)
        {
            if (PlayerHealth == 0 || _healthCardManaUsed || _firstHealthCardManaBonus == 0
                || card.CostResource != CardCostResource.Health || card.Cost == 0) return;
            _healthCardManaUsed = true;
            PlayerMana = (int)Math.Min(PlayerMaxMana, (long)PlayerMana + _firstHealthCardManaBonus);
        }

        private void ApplyPhysicalActionPact(CardDefinition card)
        {
            if (PlayerHealth > 0 && card.Category == CardCategory.PhysicalAction)
            {
                PlayerBlock = checked(PlayerBlock + _physicalActionBlockBonus);
                if (_physicalActionBlockBonus > 0) Observe(BattleFeedbackKind.Block, block: _physicalActionBlockBonus);
            }
        }

        private string ResolveCardEffects(CardDefinition card, int? enemyId, int? allyId)
            => ResolveEffects(card.Effects, enemyId, allyId, null);

        private string ResolveEffects(IReadOnlyList<CardEffectDefinition> effects, int? enemyId, int? allyId, AbilityInvocation context)
        {
            foreach (CardEffectDefinition effect in effects)
            {
                if (effect.Effect == CardEffect.Summon)
                {
                    bool summonAllies = effect.Target == CardTarget.AlliedBoard
                        || (effect.Target == CardTarget.FriendlyBoard && context.SourceIsAlly)
                        || (effect.Target == CardTarget.OpposingBoard && !context.SourceIsAlly);
                    List<CreatureState> board = summonAllies ? _allies : _enemies;
                    if (context == null && (long)board.Count + effect.Amount > MaxCreaturesPerSide)
                        return "Для всіх прикликань цієї карти бракує місця на полі.";
                    int count = Math.Min(effect.Amount, MaxCreaturesPerSide - board.Count);
                    checked { _ = _nextCreatureId + count; }
                    for (int i = 0; i < count; i++)
                    {
                        var creature = new CreatureState(_nextCreatureId++, effect.Creature, summonAllies ? _alliedCreatureDamageBonus : 0);
                        board.Add(creature);
                        Observe(BattleFeedbackKind.Summon, target: creature.Id, creature: creature, isAlly: summonAllies);
                        QueueAbilities(creature, summonAllies, CreatureTrigger.OnSummon);
                    }
                }
                else if (effect.Effect == CardEffect.Draw)
                {
                    if (!_isEffectPreview) DrawCards(effect.Amount);
                }
                else
                {
                    if (TargetsWitch(effect.Target, context)) ApplyEffectToWitch(effect);
                    foreach (CreatureState creature in GetEffectCreatures(effect.Target, enemyId, allyId, context))
                        ApplyEffectToCreature(effect, creature);
                }
                // A group effect finishes on every member before deaths are removed.
                // Victory waits until the whole card, so damage + draw still draws.
                RemoveDeadCreaturesAndResolveOutcome(resolveVictory: false);
                if (PlayerHealth == 0) break;
            }
            return null;
        }

        private static bool TargetsWitch(CardTarget target, AbilityInvocation context)
        {
            return target == CardTarget.Witch || target == CardTarget.AllFriendly || target == CardTarget.AllCharacters
                || (context != null && ((target == CardTarget.AttackTarget && context.TargetsWitch)
                    || (target == CardTarget.FriendlyCharacters && context.SourceIsAlly)
                    || (target == CardTarget.OpposingCharacters && !context.SourceIsAlly)));
        }

        private List<CreatureState> GetEffectCreatures(CardTarget target, int? enemyId, int? allyId, AbilityInvocation context)
        {
            var targets = new List<CreatureState>();
            if (context != null && (target == CardTarget.Source || target == CardTarget.AttackTarget))
            {
                CreatureState creature = target == CardTarget.Source ? context.Source : context.AttackTarget;
                if (creature != null && creature.IsAlive) targets.Add(creature);
                return targets;
            }
            bool friendly = target == CardTarget.FriendlyCreatures || target == CardTarget.FriendlyCharacters;
            bool opposing = target == CardTarget.OpposingCreatures || target == CardTarget.OpposingCharacters;
            foreach (CreatureState ally in _allies)
                if (ally.IsAlive && (target == CardTarget.AllAllies || target == CardTarget.AllCreatures
                    || target == CardTarget.AllCharacters || target == CardTarget.AllFriendly
                    || (target == CardTarget.SelectedAlly && ally.Id == allyId)
                    || (context != null && ((friendly && context.SourceIsAlly) || (opposing && !context.SourceIsAlly)))))
                    targets.Add(ally);
            foreach (CreatureState enemy in _enemies)
                if (enemy.IsAlive && (target == CardTarget.AllEnemies || target == CardTarget.AllCreatures
                    || target == CardTarget.AllCharacters || (target == CardTarget.SelectedEnemy && enemy.Id == enemyId)
                    || (context != null && ((friendly && !context.SourceIsAlly) || (opposing && context.SourceIsAlly)))))
                    targets.Add(enemy);
            return targets;
        }

        private void ApplyEffectToWitch(CardEffectDefinition effect)
        {
            int oldHealth = PlayerHealth, oldBlock = PlayerBlock;
            switch (effect.Effect)
            {
                case CardEffect.Damage: ApplyPlayerDamage(effect.Amount); break;
                case CardEffect.Heal: PlayerHealth = (int)Math.Min((long)PlayerHealth + effect.Amount, PlayerMaxHealth); break;
                case CardEffect.Block: PlayerBlock = checked(PlayerBlock + effect.Amount); break;
            }
            if (effect.Effect != CardEffect.Damage && (oldHealth != PlayerHealth || oldBlock != PlayerBlock))
                Observe(effect.Effect == CardEffect.Heal ? BattleFeedbackKind.Heal : BattleFeedbackKind.Block,
                    health: PlayerHealth - oldHealth, block: PlayerBlock - oldBlock);
        }

        private void ApplyEffectToCreature(CardEffectDefinition effect, CreatureState creature)
        {
            int oldHealth = creature.Health, oldBlock = creature.Block;
            switch (effect.Effect)
            {
                case CardEffect.Damage: creature.TakeDamage(effect.Amount); break;
                case CardEffect.Heal: creature.Heal(effect.Amount); break;
                case CardEffect.Block: creature.AddBlock(effect.Amount); break;
                case CardEffect.ModifyStats: creature.ModifyStats(effect.AttackChange, effect.HealthChange); break;
                case CardEffect.ApplyStatus: creature.ApplyStatus(effect.Status); break;
            }
            var kind = effect.Effect == CardEffect.Damage ? BattleFeedbackKind.Damage
                : effect.Effect == CardEffect.Heal ? BattleFeedbackKind.Heal
                : effect.Effect == CardEffect.Block ? BattleFeedbackKind.Block : BattleFeedbackKind.Stats;
            Observe(kind, target: creature.Id, creature: creature, isAlly: _allies.Contains(creature),
                health: creature.Health - oldHealth, block: creature.Block - oldBlock);
        }

        /// <summary>
        /// Attacks a living enemy with a ready ally, at no mana cost. Both creatures deal
        /// their attack damage before either is removed, including lethal retaliation.
        /// </summary>
        public BattleCommandResult AttackWithCreature(int allyId, int targetEnemyId)
        {
            _feedback.Clear();
            string error = GetCreatureAttackError(allyId, targetEnemyId);
            if (error != null) return Rejected(error);
            CreatureState attacker = _allies.Find(ally => ally.Id == allyId);
            CreatureState defender = _enemies.Find(enemy => enemy.Id == targetEnemyId);
            ResetAbilityResolution();
            int attackDamage = attacker.Attack;
            int retaliation = defender.Attack;
            ResolveCreatureAttack(attacker, defender, true);
            return Accepted(string.Format("{0} → {1}: {2} шкоди, {3} шкоди у відповідь.",
                attacker.Definition.DisplayName, defender.Definition.DisplayName, attackDamage, retaliation));
        }

        /// <summary>Checks the same attack and triggered-ability preflight without changing state.</summary>
        public bool CanAttackWithCreature(int allyId, int targetEnemyId, out string reason)
        {
            reason = GetCreatureAttackError(allyId, targetEnemyId);
            return reason == null;
        }

        private string GetCreatureAttackError(int allyId, int targetEnemyId)
        {
            if (!IsPlayerTurn)
                return "Бій уже завершено.";

            CreatureState attacker = _allies.Find(ally => ally.Id == allyId);
            CreatureState defender = _enemies.Find(enemy => enemy.Id == targetEnemyId);
            if (attacker == null || !attacker.IsAlive)
                return "Оберіть живу союзну істоту.";
            if (!attacker.CanAttack)
                return "Ця істота зможе атакувати наступного ходу.";
            if (defender == null || !defender.IsAlive)
                return "Оберіть живого ворога для атаки.";

            try
            {
                var preview = new BattleModel(this);
                preview.ResolveCreatureAttack(preview._allies.Find(ally => ally.Id == allyId),
                    preview._enemies.Find(enemy => enemy.Id == targetEnemyId), true);
            }
            catch (OverflowException) { return "Значення характеристик перевищує допустиму межу."; }
            catch (AbilityChainException) { return "Перевірте циклічні здібності істот."; }
            return null;
        }

        private void ResolveCreatureAttack(CreatureState attacker, CreatureState defender, bool attackerIsAlly)
        {
            Observe(BattleFeedbackKind.Attack, source: attacker.Id, target: defender.Id);
            int attackerHealth = attacker.Health, attackerBlock = attacker.Block;
            int defenderHealth = defender.Health, defenderBlock = defender.Block;
            attacker.Exhaust();
            defender.TakeDamage(attacker.Attack);
            attacker.TakeDamage(defender.Attack);
            Observe(BattleFeedbackKind.Damage, target: defender.Id, creature: defender, isAlly: !attackerIsAlly,
                health: defender.Health - defenderHealth, block: defender.Block - defenderBlock);
            Observe(BattleFeedbackKind.Damage, target: attacker.Id, creature: attacker, isAlly: attackerIsAlly,
                health: attacker.Health - attackerHealth, block: attacker.Block - attackerBlock);
            QueueAbilities(attacker, attackerIsAlly, CreatureTrigger.OnAttack, defender);
            RemoveDeadCreaturesAndResolveOutcome();
        }

        private void RemoveDeadCreaturesAndResolveOutcome(bool resolveVictory = true)
        {
            List<CreatureState> deadAllies = _allies.FindAll(ally => !ally.IsAlive);
            List<CreatureState> deadEnemies = _enemies.FindAll(enemy => !enemy.IsAlive);
            _allies.RemoveAll(ally => !ally.IsAlive);
            _enemies.RemoveAll(enemy => !enemy.IsAlive);
            foreach (CreatureState creature in deadAllies) Observe(BattleFeedbackKind.Death, target: creature.Id, creature: creature, isAlly: true);
            foreach (CreatureState creature in deadEnemies) Observe(BattleFeedbackKind.Death, target: creature.Id, creature: creature);
            foreach (CreatureState creature in deadAllies) QueueAbilities(creature, true, CreatureTrigger.OnDeath);
            foreach (CreatureState creature in deadEnemies) QueueAbilities(creature, false, CreatureTrigger.OnDeath);
            DrainAbilities();
            if (PlayerHealth == 0)
                Outcome = BattleOutcome.PlayerLost;
            else if (resolveVictory && _enemies.Count == 0)
                Outcome = BattleOutcome.PlayerWon;
        }

        private void ResetAbilityResolution()
        {
            _abilityQueue.Clear();
            _abilityLog.Clear();
            _processedAbilities = 0;
        }

        private void QueueAbilities(CreatureState source, bool isAlly, CreatureTrigger trigger,
            CreatureState attackTarget = null, bool targetsWitch = false)
        {
            foreach (CreatureAbilityDefinition ability in source.Definition.Abilities)
                if (ability.Trigger == trigger)
                    _abilityQueue.Enqueue(new AbilityInvocation { Source = source, SourceIsAlly = isAlly,
                        Ability = ability, AttackTarget = attackTarget, TargetsWitch = targetsWitch });
        }

        private void DrainAbilities()
        {
            if (_isDrainingAbilities) return;
            _isDrainingAbilities = true;
            try
            {
                while (_abilityQueue.Count > 0 && PlayerHealth > 0)
                {
                    if (++_processedAbilities > MaxAbilitiesPerAction) throw new AbilityChainException();
                    AbilityInvocation invocation = _abilityQueue.Dequeue();
                    if (!_isEffectPreview)
                        _abilityLog.Add(string.Format("{0} #{1}: {2}", invocation.SourceIsAlly ? "Союзник" : "Ворог",
                            invocation.Source.Id, invocation.Ability.DisplayName));
                    string error = ResolveEffects(invocation.Ability.Effects, null, null, invocation);
                    if (error != null) throw new InvalidOperationException(error);
                }
                if (PlayerHealth == 0) _abilityQueue.Clear();
            }
            finally { _isDrainingAbilities = false; }
        }

        /// <summary>Concedes an unfinished encounter without resolving attacks or granting rewards.</summary>
        public BattleCommandResult Surrender()
        {
            _feedback.Clear();
            if (!IsPlayerTurn) return Rejected("Здатися можна лише під час вашого ходу в незавершеному бою.");
            PlayerHealth = 0;
            Outcome = BattleOutcome.PlayerLost;
            _abilityQueue.Clear();
            return Accepted("Ви здалися. Забіг завершено поразкою.");
        }

        /// <summary>Ends the player turn, resolves the enemy attack, and draws a new hand if alive.</summary>
        public BattleCommandResult EndPlayerTurn()
        {
            _feedback.Clear();
            if (!IsPlayerTurn)
            {
                return Rejected("Дія доступна лише під час вашого ходу в незавершеному бою.");
            }

            ResetAbilityResolution();
            DiscardHand();
            _enemyTurnLog.Clear();
            foreach (CreatureState ally in _allies.ToArray()) ally.ExpireStatusesAtTurnEnd();
            RemoveDeadCreaturesAndResolveOutcome();
            if (Outcome != BattleOutcome.InProgress)
                return Accepted(Outcome == BattleOutcome.PlayerWon ? "Усі вороги переможені." : "Відьма загинула.");
            _isEnemyTurn = true;
            try
            {
                foreach (CreatureState enemy in _enemies) enemy.ClearBlock();
                // Retaliation may remove attackers. Iterate the original turn order safely.
                CreatureState[] turnOrder = _enemies.ToArray();
                for (int attackerIndex = 0; attackerIndex < turnOrder.Length; attackerIndex++)
                {
                    CreatureState enemy = turnOrder[attackerIndex];
                    if (Outcome != BattleOutcome.InProgress)
                        break;
                    if (!enemy.IsAlive)
                        continue;

                    var targetIds = new List<int>();
                    foreach (CreatureState ally in _allies)
                        targetIds.Add(ally.Id);
                    int? targetId;
                    if (_enemyTargetSelector is IEnemyTurnTargetSelector turnSelector)
                    {
                        var remaining = new int[turnOrder.Length - attackerIndex];
                        for (int i = 0; i < remaining.Length; i++) remaining[i] = turnOrder[attackerIndex + i].Id;
                        var position = new EnemyTurnSimulation(CopyForEnemySimulation(), remaining);
                        targetId = turnSelector.SelectTarget(position);
                    }
                    else targetId = _enemyTargetSelector.SelectTarget(targetIds.AsReadOnly());
                    ResolveEnemyAttack(enemy, targetId);
                }
                if (Outcome == BattleOutcome.InProgress)
                {
                    FinishEnemyAttacks();
                }
            }
            finally
            {
                _isEnemyTurn = false;
            }

            if (Outcome == BattleOutcome.PlayerLost)
                return Accepted("Атаки ворогів перемогли вас.");
            if (Outcome == BattleOutcome.PlayerWon)
                return Accepted("Усі вороги переможені під час ходу ворогів!");

            TurnNumber++;
            PlayerMaxMana = Math.Min(PlayerMaxMana + 1, ManaLimit);
            PlayerMana = PlayerMaxMana;
            PlayerBlock = 0;
            _healthCardManaUsed = false;
            foreach (CreatureState ally in _allies)
            {
                ally.ClearBlock();
                ally.ReadyForPlayerTurn();
            }
            int drawnCards = DrawCards(StartingHandSize);
            return Accepted(string.Format("Вороги атакували. Ви добрали {0} карт і почали наступний хід.", drawnCards));
        }

        private void ResolveEnemyAttack(CreatureState enemy, int? targetAllyId)
        {
            if (!_isEnemyTurn || Outcome != BattleOutcome.InProgress || !enemy.IsAlive)
                throw new InvalidOperationException("Enemy attack requested outside a valid enemy turn.");

            if (targetAllyId.HasValue)
            {
                CreatureState ally = _allies.Find(creature => creature.Id == targetAllyId.Value && creature.IsAlive);
                if (ally == null)
                    throw new InvalidOperationException("Enemy AI selected an invalid or dead ally: " + targetAllyId.Value);

                int attackDamage = enemy.Attack;
                int retaliation = ally.Attack;
                ResolveCreatureAttack(enemy, ally, false);
                _enemyTurnLog.Add(string.Format("Ворог #{0} → союзник #{1}\nШкода: {2}, відповідь: {3}",
                    enemy.Id, ally.Id, attackDamage, retaliation));
            }
            else
            {
                Observe(BattleFeedbackKind.Attack, source: enemy.Id);
                int oldHealth = PlayerHealth;
                int oldBlock = PlayerBlock;
                ApplyPlayerDamage(enemy.Attack);
                QueueAbilities(enemy, false, CreatureTrigger.OnAttack, targetsWitch: true);
                _enemyTurnLog.Add(string.Format("Ворог #{0} → відьма\nШкода: {1}, блок: {2}",
                    enemy.Id, oldHealth - PlayerHealth, oldBlock - PlayerBlock));
            }
            RemoveDeadCreaturesAndResolveOutcome();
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

            if (drawnCards > 0) Observe(BattleFeedbackKind.Draw, amount: drawnCards);
            return drawnCards;
        }

        private void DiscardHand()
        {
            if (_hand.Count > 0) Observe(BattleFeedbackKind.Discard, amount: _hand.Count);
            _discardPile.AddRange(_hand);
            _hand.Clear();
        }

        private void Shuffle(List<CardDefinition> cards)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int swapIndex = _random.Next(i + 1);
                CardDefinition current = cards[i];
                cards[i] = cards[swapIndex];
                cards[swapIndex] = current;
            }
        }

        private void ApplyPlayerDamage(int damage)
        {
            int oldHealth = PlayerHealth, oldBlock = PlayerBlock;
            int absorbedDamage = damage < PlayerBlock ? damage : PlayerBlock;
            PlayerBlock -= absorbedDamage;
            int healthDamage = damage - absorbedDamage;
            PlayerHealth -= healthDamage;
            if (PlayerHealth < 0)
            {
                PlayerHealth = 0;
            }
            Observe(BattleFeedbackKind.Damage, health: PlayerHealth - oldHealth, block: PlayerBlock - oldBlock);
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
