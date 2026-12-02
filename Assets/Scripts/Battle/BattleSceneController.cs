using System.Collections.Generic;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Decks;
using CardGamePrototype.Rewards;
using CardGamePrototype.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.Battle
{
    /// <summary>Connects the battle model to a small runtime UI in the Battle scene.</summary>
    public sealed class BattleSceneController : MonoBehaviour
    {
        private readonly List<Button> _handButtons = new List<Button>();
        private readonly List<Button> _enemyButtons = new List<Button>();
        private readonly List<Button> _allyButtons = new List<Button>();
        private int? _selectedHandIndex;
        private int? _selectedAllyId;
        private int? _cardEnemyTargetId;
        private int? _cardAllyTargetId;
        private RectTransform _handContent;
        private const float HandViewportWidth = 1540f;

        private CardDefinition SelectedCard => _selectedHandIndex.HasValue
            && _selectedHandIndex.Value < _battle.Hand.Count ? _battle.Hand[_selectedHandIndex.Value] : null;

        private BattleModel _battle;
        private Text _playerStatus;
        private Text _enemyStatus;
        private Text _turnStatus;
        private Text _handStatus;
        private Text _message;
        private Text _enemyTurnLog;
        private Text _abilityLog;
        private Button _endTurnButton;
        private Button _continueButton;
        private Button _endRunButton;
        private Button _cancelTargetButton;
        private Button _surrenderButton;
        private GameObject _surrenderOverlay;
        private GameObject _rewardOverlay;
        private bool _rewardClaimed;
        private bool _rewardOfferDisplayed;
        private IReadOnlyList<RewardOption> _displayedRewardOffer;
        private Text _rewardTitle;
        private RunState _standaloneRun;
        private bool _standaloneBattleRecorded;
        private int _standaloneGoldAward;
        private Transform _canvasTransform;
        private RunFlowController _runFlow;

        /// <summary>The mutable deck for this run, including cards chosen as rewards.</summary>
        public RunDeck CurrentRunDeck { get; private set; }

        private void Awake()
        {
            SceneFailureHandler.Execute(gameObject.scene, Initialize);
        }

        private void Initialize()
        {
            _runFlow = FindAnyObjectByType<RunFlowController>();
            if (_runFlow != null && _runFlow.CurrentRun == null) _runFlow = null;
            CurrentRunDeck = _runFlow != null && _runFlow.CurrentRunDeck != null
                ? _runFlow.CurrentRunDeck
                : new RunDeck();
            if (_runFlow == null) _standaloneRun = new RunState(CurrentRunDeck);
            _battle = _runFlow != null && _runFlow.CurrentRun != null
                ? _runFlow.CreateBattle() : new BattleModel(CurrentRunDeck, PrototypeContent.LoadEnemyFormation(),
                    enemyTargetSelector: PrototypeContent.EnemyAI.CreateSelector());
            CreateInterface();
            RefreshInterface();
            _message.text = "Оберіть карту; за потреби — ціль. Готовою істотою можна атакувати ворога.";
            string encounterIntro = _runFlow?.CurrentRun?.Dungeon.CurrentRoom?.Encounter?.Description;
            if (!string.IsNullOrEmpty(encounterIntro)) _message.text = encounterIntro;
        }

        private void CreateInterface()
        {
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Battle Canvas", new Color(0.075f, 0.09f, 0.13f, 1f));
            _canvasTransform = canvas.transform;

            var room = _runFlow != null ? _runFlow.CurrentRun.Dungeon.CurrentRoom : null;
            string battleTitle = room == null ? "ЗІТКНЕННЯ"
                : string.Format("ПОВЕРХ {0} • КІМНАТА {1} • {2}", room.FloorNumber, room.RoomNumber,
                    room.IsFinalBoss ? "ФІНАЛЬНИЙ БОС" : room.Type == CardGamePrototype.Dungeon.DungeonRoomType.Boss ? "БОС" : "БІЙ");
            if (room != null && room.Encounter != null) battleTitle += "\n" + room.Encounter.DisplayName;
            CreateLabel(battleTitle, _canvasTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(1400f, 100f), 32, TextAnchor.MiddleCenter);
            _playerStatus = CreateLabel("", _canvasTransform, new Vector2(0f, 0.85f), new Vector2(0f, 0.85f), new Vector2(60f, 0f), new Vector2(400f, 200f), 24, TextAnchor.MiddleLeft);
            _enemyStatus = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.79f), new Vector2(0.5f, 0.79f), Vector2.zero, new Vector2(850f, 60f), 28, TextAnchor.MiddleCenter);
            _turnStatus = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(850f, 60f), 32, TextAnchor.MiddleCenter);
            _message = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f), Vector2.zero, new Vector2(1400f, 60f), 25, TextAnchor.MiddleCenter);
            _handStatus = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0.26f), Vector2.zero, new Vector2(1300f, 50f), 24, TextAnchor.MiddleCenter);
            _enemyTurnLog = CreateLabel("", _canvasTransform, new Vector2(1f, 0.52f), new Vector2(1f, 0.52f),
                new Vector2(-20f, 0f), new Vector2(245f, 570f), 17, TextAnchor.UpperLeft);
            _abilityLog = CreateLabel("", _canvasTransform, new Vector2(0f, 0.51f), new Vector2(0f, 0.51f),
                new Vector2(20f, 0f), new Vector2(245f, 500f), 17, TextAnchor.UpperLeft);
            CreateLabel("ВАШЕ ПОЛЕ", _canvasTransform, new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(850f, 40f), 24, TextAnchor.MiddleCenter);
            _cancelTargetButton = CreateButton("Cancel Target", "СКАСУВАТИ ВИБІР", _canvasTransform,
                new Vector2(1f, 0.86f), new Vector2(-220f, 0f), new Vector2(330f, 70f),
                CancelTarget, new Color(0.2f, 0.3f, 0.4f, 1f), 22);
            CreateHandArea();

            _endTurnButton = CreateButton("End Turn", "ЗАВЕРШИТИ ХІД", _canvasTransform, new Vector2(0.5f, 0.045f), Vector2.zero,
                new Vector2(320f, 78f), EndTurn, new Color(0.35f, 0.29f, 0.2f, 1f), 22);
            _continueButton = CreateButton("Continue Run", room != null && room.IsFinalBoss ? "ПІДСУМОК ЗАБІГУ" : "ДО ПІДЗЕМЕЛЛЯ", _canvasTransform, new Vector2(0.5f, 0.045f), Vector2.zero,
                new Vector2(360f, 78f), ContinueToDungeon, new Color(0.19f, 0.34f, 0.48f, 1f), 22);
            _endRunButton = CreateButton("End Run", "ЗАВЕРШИТИ ЗАБІГ", _canvasTransform, new Vector2(0.5f, 0.045f), Vector2.zero,
                new Vector2(360f, 78f), EndRun, new Color(0.35f, 0.29f, 0.2f, 1f), 22);
            _continueButton.gameObject.SetActive(false);
            _endRunButton.gameObject.SetActive(false);

            _surrenderButton = CreateButton("Surrender", "ЗДАТИСЯ", _canvasTransform,
                new Vector2(1f, 0.045f), new Vector2(-200f, 0f), new Vector2(300f, 78f),
                () => { ClearSelection(); _surrenderOverlay.SetActive(true); _surrenderOverlay.transform.SetAsLastSibling(); },
                new Color(0.42f, 0.18f, 0.24f), 22);
            _surrenderOverlay = RuntimeUIFactory.CreatePanel("Surrender Confirmation", _canvasTransform, new Color(0.03f, 0.025f, 0.05f, 0.98f));
            CreateLabel("ЗДАТИСЯ?\nЦе завершить забіг поразкою. Нагороди за цей бій не буде.", _surrenderOverlay.transform,
                new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(1300f, 180f), 36, TextAnchor.MiddleCenter);
            CreateButton("Confirm Surrender", "ТАК, ЗДАТИСЯ", _surrenderOverlay.transform, new Vector2(0.37f, 0.4f), Vector2.zero,
                new Vector2(400f, 80f), Surrender, new Color(0.42f, 0.18f, 0.24f), 26);
            CreateButton("Cancel Surrender", "ПРОДОВЖИТИ БІЙ", _surrenderOverlay.transform, new Vector2(0.63f, 0.4f), Vector2.zero,
                new Vector2(400f, 80f), () => _surrenderOverlay.SetActive(false), new Color(0.2f, 0.32f, 0.4f), 26);
            _surrenderOverlay.SetActive(false);

            CreateRewardOverlay();

            RuntimeUIFactory.EnsureEventSystem();
        }

        private void CreateHandArea()
        {
            GameObject area = new GameObject("Hand Viewport", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
            area.transform.SetParent(_canvasTransform, false);
            RectTransform viewport = area.GetComponent<RectTransform>();
            viewport.anchorMin = viewport.anchorMax = new Vector2(0.5f, 0.155f);
            viewport.sizeDelta = new Vector2(HandViewportWidth, 175f);
            GameObject content = new GameObject("Hand Content", typeof(RectTransform));
            content.transform.SetParent(area.transform, false);
            _handContent = content.GetComponent<RectTransform>();
            _handContent.anchorMin = _handContent.anchorMax = new Vector2(0f, 0.5f);
            _handContent.pivot = new Vector2(0f, 0.5f);
            ScrollRect scroll = area.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = _handContent;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
        }

        private void CreateRewardOverlay()
        {
            _rewardOverlay = RuntimeUIFactory.CreatePanel("Reward Overlay", _canvasTransform, new Color(0.025f, 0.035f, 0.055f, 0.96f));

            _rewardTitle = CreateLabel("ПЕРЕМОГА!", _rewardOverlay.transform,
                new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), Vector2.zero, new Vector2(1100f, 180f), 40, TextAnchor.MiddleCenter);

            _rewardOverlay.SetActive(false);
        }

        private void PopulateRewardOffer()
        {
            if (_rewardOfferDisplayed)
                return;
            if (_runFlow != null) _displayedRewardOffer = _runFlow.RewardOffer;
            else RecordStandaloneBattle();
            int gold = _runFlow != null ? _runFlow.LastVictoryGold : _standaloneGoldAward;
            _rewardTitle.text = string.Format("ПЕРЕМОГА! Зараховано {0} золота.\nОберіть одну карту або пакт. Пропуск зберігає золото.", gold);
            for (int i = 0; i < _displayedRewardOffer.Count; i++)
            {
                RewardOption option = _displayedRewardOffer[i];
                CardDefinition card = option.Card;
                string label = option.IsPact
                    ? string.Format("{0}\nПАКТ • {1}\n{2}", option.DisplayName,
                        RarityPresentation.GetName(option.Rarity), option.Description)
                    : string.Format("{0}\n{1} • {2}\n{3} {4}\n{5}", card.DisplayName,
                    GetCardTypeName(card.Category), RarityPresentation.GetName(card.Rarity), card.Cost,
                    card.CostResource == CardCostResource.Mana ? "мани" : "здоров’я", (card.Description + (card.Exhausts ? "\nВиснаження." : string.Empty)));
                CreateButton("Reward " + i, label, _rewardOverlay.transform,
                    new Vector2(0.5f, 0.43f), new Vector2((i - (_displayedRewardOffer.Count - 1) * 0.5f) * 360f, 0f),
                    new Vector2(320f, 230f), delegate { ClaimReward(option); }, RarityPresentation.GetCardColor(option.Rarity), 25);
            }
            if (_displayedRewardOffer.Count == 0)
                CreateLabel("Немає доступних карт чи пактів. Золото вже зараховано.", _rewardOverlay.transform,
                    new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), Vector2.zero, new Vector2(1100f, 100f), 28, TextAnchor.MiddleCenter);
            CreateButton("Skip Reward", "ПРОПУСТИТИ ВИБІР", _rewardOverlay.transform,
                new Vector2(0.5f, 0.18f), Vector2.zero, new Vector2(390f, 80f), SkipReward,
                new Color(0.35f, 0.29f, 0.2f, 1f), 25);
            _rewardOfferDisplayed = true;
        }

        private void PlayCard(int handIndex)
        {
            if (!_battle.IsPlayerTurn || handIndex < 0 || handIndex >= _battle.Hand.Count)
                return;
            ClearSelection();
            if (_battle.Hand[handIndex].RequiresEnemyTarget || _battle.Hand[handIndex].RequiresAllyTarget)
            {
                _selectedHandIndex = handIndex;
                TryResolveSelectedCard();
                return;
            }
            ShowResult(_battle.PlayCard(handIndex));
        }

        private void SelectEnemy(int enemyId)
        {
            if (SelectedCard != null)
            {
                if (SelectedCard.RequiresEnemyTarget)
                {
                    _cardEnemyTargetId = enemyId;
                    TryResolveSelectedCard();
                }
                return;
            }
            int? allyId = _selectedAllyId;
            ClearSelection();
            if (allyId.HasValue)
                ShowResult(_battle.AttackWithCreature(allyId.Value, enemyId));
        }

        private void TryResolveSelectedCard()
        {
            CardDefinition card = SelectedCard;
            if (card == null) return;
            if (card.RequiresEnemyTarget && !_cardEnemyTargetId.HasValue)
                _message.text = "Оберіть ворога для карти «" + card.DisplayName + "».";
            else if (card.RequiresAllyTarget && !_cardAllyTargetId.HasValue)
                _message.text = "Оберіть союзника для карти «" + card.DisplayName + "».";
            else
            {
                int handIndex = _selectedHandIndex.Value;
                int? enemyId = _cardEnemyTargetId;
                int? allyId = _cardAllyTargetId;
                ClearSelection();
                ShowResult(_battle.PlayCard(handIndex, enemyId, allyId));
                return;
            }
            RefreshInterface();
        }

        private void SelectAlly(int allyId)
        {
            if (!_battle.IsPlayerTurn)
                return;
            if (SelectedCard != null && SelectedCard.RequiresAllyTarget)
            {
                _cardAllyTargetId = allyId;
                TryResolveSelectedCard();
                return;
            }
            ClearSelection();
            _selectedAllyId = allyId;
            _message.text = "Оберіть ворога для атаки союзною істотою.";
            RefreshInterface();
        }

        private void ClearSelection()
        {
            _selectedHandIndex = null;
            _selectedAllyId = null;
            _cardEnemyTargetId = null;
            _cardAllyTargetId = null;
        }

        private void CancelTarget()
        {
            ClearSelection();
            _message.text = "Вибір скасовано. Ресурси не витрачено.";
            RefreshInterface();
        }

        private void EndTurn()
        {
            ClearSelection();
            ShowResult(_battle.EndPlayerTurn());
        }

        private void ContinueToDungeon()
        {
            if (_runFlow != null)
            {
                _runFlow.ReturnToDungeon();
            }
        }

        private void EndRun()
        {
            if (_runFlow != null)
            {
                _runFlow.EndRun();
            }
        }

        private void Surrender()
        {
            BattleCommandResult result = _battle.Surrender();
            if (!result.Succeeded) return;
            ClearSelection();
            if (_runFlow != null)
            {
                _runFlow.CompleteBattle(_battle);
                _runFlow.EndRun();
            }
            else UnityEngine.SceneManagement.SceneManager.LoadScene(RunFlowController.MainMenuScene);
        }

        private void ClaimReward(RewardOption reward)
        {
            if (_battle.Outcome != BattleOutcome.PlayerWon || _rewardClaimed)
            {
                return;
            }

            if (_runFlow != null)
            {
                if (!_runFlow.ClaimReward(reward))
                    return;
            }
            else
            {
                bool offered = false;
                if (_displayedRewardOffer != null)
                    foreach (RewardOption option in _displayedRewardOffer)
                        offered |= ReferenceEquals(option, reward);
                if (!offered)
                    return;
                if (reward.IsPact)
                {
                    if (!_standaloneRun.TryAddPact(reward.Pact)) return;
                }
                else CurrentRunDeck.AddCard(reward.Card);
            }
            _rewardClaimed = true;
            _message.text = reward.IsPact ? string.Format("Отримано пакт «{0}».", reward.DisplayName)
                : string.Format("Карту «{0}» додано до колоди забігу. У колоді {1} карт.", reward.DisplayName, CurrentRunDeck.Count);
            RefreshInterface();
        }

        private void SkipReward()
        {
            if (_battle.Outcome != BattleOutcome.PlayerWon || _rewardClaimed)
                return;
            if (_runFlow != null && !_runFlow.SkipReward())
                return;
            _rewardClaimed = true;
            _message.text = "Вибір нагороди пропущено. Золото збережено.";
            RefreshInterface();
        }

        private void ShowResult(BattleCommandResult result)
        {
            if (_runFlow != null && _battle.Outcome != BattleOutcome.InProgress)
                _runFlow.CompleteBattle(_battle);
            else if (_runFlow == null) RecordStandaloneBattle();
            _message.text = result.Message;
            RefreshInterface();
        }

        private void RecordStandaloneBattle()
        {
            if (_standaloneBattleRecorded || _battle.Outcome == BattleOutcome.InProgress) return;
            CardRewardPool pool = PrototypeContent.RewardPool;
            bool won = _battle.Outcome == BattleOutcome.PlayerWon;
            _displayedRewardOffer = won ? pool.CreateRewards(new System.Random(), _standaloneRun.Pacts)
                : System.Array.Empty<RewardOption>();
            _standaloneRun.RecordBattleHealth(_battle.PlayerHealth);
            _standaloneGoldAward = won ? pool.GuaranteedGold : 0;
            _standaloneRun.AddGold(_standaloneGoldAward);
            _standaloneBattleRecorded = true;
        }

        private void RefreshInterface()
        {
            RunState run = _runFlow != null ? _runFlow.CurrentRun : _standaloneRun;
            bool finished = _battle.Outcome != BattleOutcome.InProgress;
            _playerStatus.text = string.Format("ВІДЬМА\nЗдоров’я: {0}/{1}\nБлок: {2}\nМана: {3}/{4}",
                finished ? run.Health : _battle.PlayerHealth, finished ? run.MaxHealth : _battle.PlayerMaxHealth,
                _battle.PlayerBlock, _battle.PlayerMana, _battle.PlayerMaxMana);
            if (run != null)
                _playerStatus.text += string.Format("\nЗолото: {0}\nПакти: {1} • Шкода істот: +{2}",
                    run.Gold, run.Pacts.Count, run.AlliedCreatureDamageBonus);
            _enemyStatus.text = string.Format("ВОРОЖЕ ПОЛЕ: {0}/{1}", _battle.Enemies.Count, BattleModel.MaxCreaturesPerSide);
            _enemyTurnLog.text = "ОСТАННІЙ ХІД ВОРОГІВ\n\n" + string.Join("\n\n", _battle.LastEnemyTurnLog);
            RefreshAbilityDetails();
            _handStatus.text = string.Format("Рука: {0}     •     Добір: {1}     •     Скид: {2}     •     Виснажено: {4}     •     Колода забігу: {3}",
                _battle.Hand.Count, _battle.DrawPileCount, _battle.DiscardPileCount, CurrentRunDeck.Count, _battle.ExhaustedCardCount);

            if (_battle.Outcome == BattleOutcome.PlayerWon)
            {
                _turnStatus.text = "ПЕРЕМОГА";
            }
            else if (_battle.Outcome == BattleOutcome.PlayerLost)
            {
                _turnStatus.text = "ПОРАЗКА";
            }
            else
            {
                _turnStatus.text = string.Format("Ваш хід {0}", _battle.TurnNumber);
            }

            RefreshEnemyBoard();
            RefreshAllyBoard();
            _cancelTargetButton.gameObject.SetActive((_selectedHandIndex.HasValue || _selectedAllyId.HasValue) && _battle.IsPlayerTurn);
            ClearButtons(_handButtons);
            float spacing = 225f;
            float contentWidth = Mathf.Max(HandViewportWidth, _battle.Hand.Count * spacing);
            _handContent.sizeDelta = new Vector2(contentWidth, 155f);
            _handContent.anchoredPosition = new Vector2(
                Mathf.Clamp(_handContent.anchoredPosition.x, HandViewportWidth - contentWidth, 0f), 0f);
            float firstCardPosition = -(_battle.Hand.Count - 1) * spacing * 0.5f;
            for (int i = 0; i < _battle.Hand.Count; i++)
            {
                int handIndex = i;
                CardDefinition card = _battle.Hand[i];
                string title = card.DisplayName;
                string description = string.Format("{0}\n{1} {2}\n{3}", GetCardTypeName(card.Category), card.Cost,
                    card.CostResource == CardCostResource.Mana ? "мани" : "здоров’я", (card.Description + (card.Exhausts ? "\nВиснаження." : string.Empty)));
                Color color = RarityPresentation.GetCardColor(card.Rarity);
                Button handButton = CreateButton(title, title + "\n" + description, _handContent,
                    new Vector2(0f, 0.5f), new Vector2(contentWidth * 0.5f + firstCardPosition + i * spacing, 0f),
                    new Vector2(205f, 155f), delegate { PlayCard(handIndex); }, color, 21);
                handButton.interactable = _battle.IsPlayerTurn
                    && (!card.RequiresAllyTarget || _battle.Allies.Count > 0)
                    && (!card.RequiresEnemyTarget || _battle.Enemies.Count > 0)
                    && (card.CostResource == CardCostResource.Mana ? _battle.PlayerMana >= card.Cost : _battle.PlayerHealth >= card.Cost);
                _handButtons.Add(handButton);
                if (_selectedHandIndex == handIndex)
                {
                    Outline selection = handButton.gameObject.AddComponent<Outline>();
                    selection.effectColor = new Color(1f, 0.9f, 0.45f, 1f);
                    selection.effectDistance = new Vector2(3f, -3f);
                    selection.useGraphicAlpha = false;
                }
            }

            bool battleInProgress = _battle.Outcome == BattleOutcome.InProgress;
            _endTurnButton.gameObject.SetActive(battleInProgress);
            _surrenderButton.gameObject.SetActive(battleInProgress);
            _surrenderButton.interactable = _battle.IsPlayerTurn;
            _continueButton.gameObject.SetActive(_battle.Outcome == BattleOutcome.PlayerWon && _rewardClaimed && _runFlow != null);
            _endRunButton.gameObject.SetActive(_battle.Outcome == BattleOutcome.PlayerLost && _runFlow != null);
            bool showReward = _battle.Outcome == BattleOutcome.PlayerWon && !_rewardClaimed;
            _rewardOverlay.SetActive(showReward);
            if (showReward)
            {
                PopulateRewardOffer();
                _rewardOverlay.transform.SetAsLastSibling();
            }
        }

        private void RefreshEnemyBoard()
        {
            ClearButtons(_enemyButtons);

            for (int i = 0; i < BattleModel.MaxCreaturesPerSide; i++)
            {
                CreatureState enemy = i < _battle.Enemies.Count ? _battle.Enemies[i] : null;
                string label = enemy == null ? "Порожньо" : string.Format("#{0} {1}\nАтака: {2}\nЗдоров’я: {3}/{4}\nБлок: {5} • Статуси: {6}",
                    enemy.Id, enemy.Definition.DisplayName, enemy.Attack, enemy.Health, enemy.MaxHealth, enemy.Block, enemy.Statuses.Count);
                int enemyId = enemy == null ? -1 : enemy.Id;
                Button button = CreateButton("Enemy Slot " + i, label, _canvasTransform,
                    new Vector2(0.5f, 0.66f), new Vector2((i - 3) * 190f, 0f), new Vector2(175f, 165f),
                    delegate { SelectEnemy(enemyId); }, new Color(0.38f, 0.21f, 0.26f, 1f), 20);
                button.interactable = enemy != null && ((SelectedCard != null && SelectedCard.RequiresEnemyTarget)
                    || _selectedAllyId.HasValue) && _battle.IsPlayerTurn;
                _enemyButtons.Add(button);
            }
        }

        private void RefreshAllyBoard()
        {
            ClearButtons(_allyButtons);
            for (int i = 0; i < BattleModel.MaxCreaturesPerSide; i++)
            {
                CreatureState ally = i < _battle.Allies.Count ? _battle.Allies[i] : null;
                string label = ally == null ? "Порожньо" : string.Format("#{0} {1}\nАтака: {2} • Здоров’я: {3}/{4}\nБлок: {6} • Статуси: {7}\n{5}",
                    ally.Id, ally.Definition.DisplayName, ally.Attack, ally.Health, ally.MaxHealth,
                    ally.CanAttack && _battle.IsPlayerTurn ? "Готова атакувати" : "Очікує наступного ходу", ally.Block, ally.Statuses.Count);
                int allyId = ally == null ? -1 : ally.Id;
                Color color = _selectedAllyId == allyId || _cardAllyTargetId == allyId
                    ? new Color(0.6f, 0.47f, 0.15f, 1f) : new Color(0.18f, 0.34f, 0.3f, 1f);
                Button button = CreateButton("Ally Slot " + i, label, _canvasTransform,
                    new Vector2(0.5f, 0.44f), new Vector2((i - 3) * 190f, 0f), new Vector2(175f, 170f),
                    delegate { SelectAlly(allyId); }, color, 19);
                button.interactable = ally != null && _battle.IsPlayerTurn
                    && ((SelectedCard != null && SelectedCard.RequiresAllyTarget)
                        || (SelectedCard == null && ally.CanAttack));
                _allyButtons.Add(button);
            }
        }

        private void RefreshAbilityDetails()
        {
            string details = "ЗДІБНОСТІ ВОРОГІВ\n";
            int shown = 0;
            foreach (CreatureState enemy in _battle.Enemies)
                foreach (CreatureAbilityDefinition ability in enemy.Definition.Abilities)
                    if (shown++ < 3) details += "\n" + enemy.Definition.DisplayName + ": " + ability.DisplayName + "\n";
            if (shown == 0) details += "\nНемає особливих здібностей.\n";
            details += "\nОСТАННІ ЗДІБНОСТІ\n";
            int first = System.Math.Max(0, _battle.LastAbilityLog.Count - 3);
            for (int i = first; i < _battle.LastAbilityLog.Count; i++)
                details += "\n" + _battle.LastAbilityLog[i];
            CreatureState selected = null;
            foreach (CreatureState ally in _battle.Allies)
                if (ally.Id == _selectedAllyId || ally.Id == _cardAllyTargetId) selected = ally;
            foreach (CreatureState enemy in _battle.Enemies)
                if (enemy.Id == _cardEnemyTargetId) selected = enemy;
            if (selected != null && selected.Statuses.Count > 0)
            {
                details += "\n\nСТАТУСИ #" + selected.Id;
                for (int i = 0; i < System.Math.Min(3, selected.Statuses.Count); i++)
                    details += "\n" + selected.Statuses[i].Definition.DisplayName + ": " + selected.Statuses[i].RemainingTurns + " ход.";
            }
            _abilityLog.text = details;
        }

        private void ClearButtons(List<Button> buttons)
        {
            foreach (Button button in buttons)
            {
                if (button != null)
                {
                    button.gameObject.SetActive(false);
                    Destroy(button.gameObject);
                }
            }
            buttons.Clear();
        }

        private static string GetCardTypeName(CardCategory category)
        {
            switch (category)
            {
                case CardCategory.PhysicalAction: return "Фізична дія";
                case CardCategory.Spell: return "Заклинання";
                case CardCategory.Summon: return "Прикликання";
                default: throw new System.ArgumentOutOfRangeException(nameof(category));
            }
        }

        private static Text CreateLabel(string value, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject labelObject = CreateUIObject("Text", parent, typeof(Text));
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Text label = labelObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = new Color(0.93f, 0.95f, 0.98f, 1f);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        private static Button CreateButton(string name, string label, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction onClick, Color normalColor, int fontSize)
        {
            GameObject buttonObject = CreateUIObject(name, parent, typeof(Image), typeof(Button));
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            // Button transitions tint this white image; avoid multiplying the palette twice.
            image.color = Color.white;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => SceneFailureHandler.Execute(buttonObject.scene, () => onClick()));
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.22f);
            colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.2f);
            colors.disabledColor = Color.Lerp(normalColor, Color.black, 0.35f);
            button.colors = colors;

            Text buttonLabel = CreateLabel(label, buttonObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, fontSize, TextAnchor.MiddleCenter);
            StretchToParent(buttonLabel.rectTransform);
            return button;
        }

        private static GameObject CreateUIObject(string name, Transform parent, params System.Type[] components)
        {
            GameObject uiObject = new GameObject(name, components);
            uiObject.transform.SetParent(parent, false);
            return uiObject;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
