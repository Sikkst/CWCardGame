using CardGamePrototype.Cards;
using CardGamePrototype.Decks;
using CardGamePrototype.Battle;
using CardGamePrototype.Rewards;
using CardGamePrototype.Dungeon;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CardGamePrototype.Core
{
    /// <summary>Owns in-memory run progress and routes the player between scenes.</summary>
    public sealed class RunFlowController : MonoBehaviour
    {
        public const string MainMenuScene = "MainMenu";
        public const string DungeonScene = "Dungeon";
        public const string BattleScene = "Battle";

        /// <summary>Cards owned in the current run, or null before a run starts.</summary>
        public RunDeck CurrentRunDeck => CurrentRun?.Deck;

        public RunState CurrentRun { get; private set; }

        [SerializeField] private PactDefinition[] _startingPacts = Array.Empty<PactDefinition>();
        [SerializeField] private StartingDeckDefinition _startingDeck = null;
        [SerializeField] private StartingDeckListDefinition _startingDeckList = null;
        [SerializeField] private CardRewardPool _rewardPool = null;
        [SerializeField] private DungeonDefinition _dungeonDefinition = null;
        private StartingDeckDefinition _selectedStartingDeck;
        public StartingDeckDefinition ActiveStartingDeck { get; private set; }

        /// <summary>Configured ordered menu roster; the legacy single-template override remains supported.</summary>
        public IReadOnlyList<StartingDeckDefinition> AvailableStartingDecks
        {
            get
            {
                if (_startingDeckList == null && _startingDeck != null)
                {
                    _startingDeck.Validate();
                    return Array.AsReadOnly(new[] { _startingDeck });
                }
                StartingDeckListDefinition list = _startingDeckList != null ? _startingDeckList : PrototypeContent.StartingDecks;
                list.Validate();
                return list.Decks;
            }
        }

        public StartingDeckDefinition StartingDeck
        {
            get
            {
                IReadOnlyList<StartingDeckDefinition> decks = AvailableStartingDecks;
                foreach (StartingDeckDefinition deck in decks)
                    if (deck == _selectedStartingDeck) return deck;
                return decks[0];
            }
        }

        /// <summary>Selects an exact listed template before a run starts, never altering a live run.</summary>
        public bool SelectStartingDeck(StartingDeckDefinition definition)
        {
            if (CurrentRun != null || definition == null) return false;
            foreach (StartingDeckDefinition deck in AvailableStartingDecks)
                if (ReferenceEquals(deck, definition)) { _selectedStartingDeck = deck; return true; }
            return false;
        }

        /// <summary>Effective starting pacts, including legacy Inspector additions, deduplicated by Id.</summary>
        public IReadOnlyList<PactDefinition> GetStartingPacts(StartingDeckDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            if (_startingPacts == null) throw new InvalidOperationException("Starting pact additions cannot be null.");
            var pacts = new List<PactDefinition>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (PactDefinition pact in definition.StartingPacts)
                if (ids.Add(pact.Id)) pacts.Add(pact);
            foreach (PactDefinition pact in _startingPacts)
            {
                if (pact == null) throw new InvalidOperationException("Empty additional starting pact.");
                pact.Validate();
                if (ids.Add(pact.Id)) pacts.Add(pact);
            }
            return pacts.AsReadOnly();
        }
        private CardRewardPool _activeRewardPool;
        private readonly System.Random _rewardRandom = new System.Random();
        private IReadOnlyList<RewardOption> _rewardOffer = Array.Empty<RewardOption>();
        public IReadOnlyList<RewardOption> RewardOffer => _rewardOffer;
        public int LastVictoryGold { get; private set; }
        private bool _rewardResolved;
        private BattleModel _activeBattle;
        private bool _battleResultRecorded;
        private DungeonRoom _resolvedEventRoom;
        public string LastEventResult { get; private set; } = string.Empty;
        public ShopVisit CurrentShop { get; private set; }
        public string LastShopMessage { get; private set; } = string.Empty;

        /// <summary>Resolution belongs to a room instance, even if another room shares its event asset.</summary>
        public bool IsEventResolved(DungeonRoom room) => room != null && ReferenceEquals(room, _resolvedEventRoom);

        /// <summary>Number of the current or most recently started encounter.</summary>
        public int EncounterNumber { get; private set; }

        /// <summary>Short name of the last selected reward or skipped choice.</summary>
        public string LastRewardName { get; private set; }

        /// <summary>Starts a new run and opens the dungeon route.</summary>
        public void StartNewRun()
        {
            StartingDeckDefinition definition = StartingDeck;
            CardRewardPool pool = _rewardPool != null ? _rewardPool : PrototypeContent.RewardPool;
            pool.Validate();
            if (pool.Catalog != definition.Catalog)
                throw new InvalidOperationException("The starting deck and reward pool must use the same card catalog.");
            DungeonDefinition dungeon = _dungeonDefinition != null ? _dungeonDefinition : PrototypeContent.Dungeon;
            dungeon.ValidateCards(definition.Catalog);
            var run = new RunState(definition.CreateRunDeck(), DungeonProgress.Generate(new System.Random(), dungeon));
            foreach (PactDefinition pact in GetStartingPacts(definition))
                run.TryAddPact(pact);
            CurrentRun = run;
            ActiveStartingDeck = definition;
            _activeRewardPool = pool;
            _rewardOffer = Array.Empty<RewardOption>();
            LastVictoryGold = 0;
            _rewardResolved = false;
            // A new run starts at full health after its starting pacts are applied.
            CurrentRun.Heal(CurrentRun.MaxHealth);
            _activeBattle = null;
            _battleResultRecorded = false;
            EncounterNumber = 0;
            LastRewardName = string.Empty;
            _resolvedEventRoom = null;
            LastEventResult = string.Empty;
            CurrentShop = null;
            LastShopMessage = string.Empty;
            DontDestroyOnLoad(gameObject);
            SceneManager.LoadScene(DungeonScene);
        }

        /// <summary>Enters the next room in order; no route selection or skipping is allowed.</summary>
        public void EnterCurrentRoom()
        {
            if (CurrentRun == null || !CurrentRun.IsAlive || CurrentRun.Dungeon.IsCompleted) return;
            DungeonRoom room = CurrentRun.Dungeon.CurrentRoom;
            if (room.IsBattle) StartBattle();
            else if (_activeBattle == null && !CurrentRun.Dungeon.IsRoomEntered)
            {
                ShopVisit visit = room.Type == DungeonRoomType.Shop ? new ShopVisit(room, CurrentRun, new System.Random()) : null;
                if (!CurrentRun.Dungeon.TryEnterRoom(room)) return;
                CurrentShop = visit;
                LastShopMessage = string.Empty;
                LastEventResult = string.Empty;
                SceneManager.LoadScene(DungeonScene);
            }
        }

        /// <summary>Buys only an offer from this entered shop room; stale UI callbacks cannot buy elsewhere.</summary>
        public bool BuyShopOffer(DungeonRoom room, ShopOffer offer)
        {
            if (CurrentRun == null || !CurrentRun.IsAlive || _activeBattle != null || room == null
                || !ReferenceEquals(CurrentRun.Dungeon.CurrentRoom, room) || room.Type != DungeonRoomType.Shop
                || CurrentShop == null || !ReferenceEquals(CurrentShop.Room, room)) return false;
            if (!CurrentShop.TryBuy(CurrentRun, offer, out string reason))
            {
                LastShopMessage = reason;
                return false;
            }
            LastShopMessage = "Придбано: «" + offer.DisplayName + "» за " + offer.Price + " золота.";
            SceneManager.LoadScene(DungeonScene);
            return true;
        }

        /// <summary>Applies one choice from the current entered event; stale callbacks cannot resolve another room.</summary>
        public bool ChooseEventOption(DungeonRoom room, EventChoiceDefinition choice)
        {
            if (CurrentRun == null || !CurrentRun.IsAlive || _activeBattle != null || room == null || choice == null
                || !ReferenceEquals(CurrentRun.Dungeon.CurrentRoom, room) || !CurrentRun.Dungeon.IsRoomEntered
                || room.Type != DungeonRoomType.Event || room.Event == null || IsEventResolved(room)) return false;
            bool offered = false;
            foreach (EventChoiceDefinition option in room.Event.Choices) offered |= ReferenceEquals(option, choice);
            if (!offered) return false;
            if (!EventResolver.TryApply(CurrentRun, choice, out _)) return false;
            _resolvedEventRoom = room;
            LastEventResult = choice.ResultText;
            SceneManager.LoadScene(DungeonScene);
            return true;
        }

        /// <summary>Completes a shop visit or a resolved event. An unresolved event cannot be bypassed.</summary>
        public void CompleteNonCombatRoom()
        {
            if (CurrentRun == null || !CurrentRun.IsAlive || _activeBattle != null) return;
            DungeonRoom room = CurrentRun.Dungeon.CurrentRoom;
            if (room != null && room.Type == DungeonRoomType.Event && !IsEventResolved(room)) return;
            if (room == null || room.IsBattle || !CurrentRun.Dungeon.TryCompleteRoom(room)) return;
            _resolvedEventRoom = null;
            LastEventResult = string.Empty;
            CurrentShop = null;
            LastShopMessage = string.Empty;
            SceneManager.LoadScene(DungeonScene);
        }

        /// <summary>Starts a battle only when the current room is a not-yet-entered combat room.</summary>
        public void StartBattle()
        {
            if (CurrentRun == null || !CurrentRun.IsAlive || _activeBattle != null)
            {
                return;
            }
            DungeonRoom room = CurrentRun.Dungeon.CurrentRoom;
            if (room == null || !room.IsBattle || !CurrentRun.Dungeon.TryEnterRoom(room)) return;

            EncounterNumber++;
            _rewardOffer = Array.Empty<RewardOption>();
            LastVictoryGold = 0;
            _rewardResolved = false;
            _activeBattle = null;
            _battleResultRecorded = false;
            SceneManager.LoadScene(BattleScene);
        }

        /// <summary>Creates one encounter from a snapshot of run health and passive bonuses.</summary>
        public BattleModel CreateBattle()
        {
            if (CurrentRun == null || !CurrentRun.IsAlive || _activeBattle != null
                || !CurrentRun.Dungeon.IsRoomEntered || CurrentRun.Dungeon.CurrentRoom == null
                || !CurrentRun.Dungeon.CurrentRoom.IsBattle)
                throw new InvalidOperationException("An entered combat room in a living run with no active battle is required.");
            EncounterDefinition encounter = CurrentRun.Dungeon.CurrentRoom.Encounter;
            if (encounter == null) throw new InvalidOperationException("Combat room has no configured encounter.");
            _activeBattle = new BattleModel(CurrentRun.Deck, encounter.CreateFormation(),
                enemyTargetSelector: PrototypeContent.EnemyAI.CreateSelector(),
                playerHealth: CurrentRun.Health, playerMaxHealth: CurrentRun.MaxHealth,
                alliedCreatureDamageBonus: CurrentRun.AlliedCreatureDamageBonus,
                physicalActionBlockBonus: CurrentRun.PhysicalActionBlockBonus,
                firstHealthCardManaBonus: CurrentRun.FirstHealthCardManaBonus);
            return _activeBattle;
        }

        /// <summary>Records health, grants victory gold and generates choices once per encounter.</summary>
        public bool CompleteBattle(BattleModel battle)
        {
            if (battle == null || !ReferenceEquals(battle, _activeBattle) || _battleResultRecorded
                || battle.Outcome == BattleOutcome.InProgress)
                return false;
            int gold = battle.Outcome == BattleOutcome.PlayerWon ? _activeRewardPool.GuaranteedGold : 0;
            // Check overflow before recording any part of the result.
            _ = checked(CurrentRun.Gold + gold);
            IReadOnlyList<RewardOption> offer = battle.Outcome == BattleOutcome.PlayerWon
                ? _activeRewardPool.CreateRewards(_rewardRandom, CurrentRun.Pacts) : Array.Empty<RewardOption>();
            CurrentRun.RecordBattleHealth(battle.PlayerHealth);
            CurrentRun.AddGold(gold);
            LastVictoryGold = gold;
            _rewardOffer = offer;
            _battleResultRecorded = true;
            return true;
        }

        /// <summary>Acquires a passive pact between battles, without modifying shared assets.</summary>
        public bool TryAddPact(PactDefinition pact)
        {
            return CurrentRun != null && (_activeBattle == null || _battleResultRecorded)
                && CurrentRun.TryAddPact(pact);
        }

        /// <summary>Adds a victory reward to the current run deck.</summary>
        public bool AddReward(CardDefinition card)
        {
            foreach (RewardOption offered in _rewardOffer)
                if (offered.Card == card && card != null) return ClaimReward(offered);
            return false;
        }

        /// <summary>Claims exactly one offered card or passive pact; gold was already granted.</summary>
        public bool ClaimReward(RewardOption option)
        {
            if (!CanResolveReward() || option == null) return false;
            foreach (RewardOption offered in _rewardOffer)
                if (ReferenceEquals(offered, option))
                {
                    if (option.IsPact)
                    {
                        if (!CurrentRun.TryAddPact(option.Pact)) return false;
                    }
                    else CurrentRunDeck.AddCard(option.Card);
                    LastRewardName = option.DisplayName;
                    _rewardResolved = true;
                    return true;
                }
            return false;
        }

        /// <summary>Finalizes the victory offer without a card or pact, retaining guaranteed gold.</summary>
        public bool SkipReward()
        {
            if (!CanResolveReward())
                return false;
            _rewardResolved = true;
            LastRewardName = "Вибір нагороди пропущено";
            return true;
        }

        private bool CanResolveReward()
        {
            return CurrentRun != null && CurrentRun.IsAlive && _battleResultRecorded && !_rewardResolved
                && _activeBattle != null && _activeBattle.Outcome == BattleOutcome.PlayerWon;
        }

        /// <summary>Returns to the dungeon without discarding the run deck.</summary>
        public void ReturnToDungeon()
        {
            if (CurrentRun != null && CurrentRun.IsAlive && _battleResultRecorded && _rewardResolved
                && _activeBattle != null && _activeBattle.Outcome == BattleOutcome.PlayerWon
                && CurrentRun.Dungeon.TryCompleteRoom(CurrentRun.Dungeon.CurrentRoom))
            {
                _activeBattle = null;
                _battleResultRecorded = false;
                SceneManager.LoadScene(DungeonScene);
            }
        }

        /// <summary>Ends the current run and returns to the main menu.</summary>
        public void EndRun()
        {
            AbortRunAfterError();
            Destroy(gameObject);
            SceneManager.LoadScene(MainMenuScene);
        }

        /// <summary>Discards an unsafe run immediately, without completing its room or granting any reward.</summary>
        public void AbortRunAfterError()
        {
            CurrentRun = null;
            ActiveStartingDeck = null;
            _activeBattle = null;
            _rewardOffer = Array.Empty<RewardOption>();
            LastVictoryGold = 0;
            _resolvedEventRoom = null;
            LastEventResult = string.Empty;
            CurrentShop = null;
            LastShopMessage = string.Empty;
            _battleResultRecorded = false;
            _rewardResolved = false;
            _activeRewardPool = null;
            EncounterNumber = 0;
            LastRewardName = string.Empty;
        }
    }
}
