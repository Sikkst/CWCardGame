using System.Collections.Generic;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Decks;
using CardGamePrototype.UI;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.Battle
{
    /// <summary>Connects the battle model to a small runtime UI in the Battle scene.</summary>
    public sealed class BattleSceneController : MonoBehaviour
    {
        private readonly List<Button> _handButtons = new List<Button>();

        private BattleModel _battle;
        private Text _playerStatus;
        private Text _enemyStatus;
        private Text _turnStatus;
        private Text _handStatus;
        private Text _message;
        private Button _endTurnButton;
        private Button _continueButton;
        private Button _endRunButton;
        private GameObject _rewardOverlay;
        private bool _rewardClaimed;
        private Transform _canvasTransform;
        private RunFlowController _runFlow;

        /// <summary>The mutable deck for this run, including cards chosen as rewards.</summary>
        public RunDeck CurrentRunDeck { get; private set; }

        private void Awake()
        {
            _runFlow = FindAnyObjectByType<RunFlowController>();
            CurrentRunDeck = _runFlow != null && _runFlow.CurrentRunDeck != null
                ? _runFlow.CurrentRunDeck
                : new RunDeck();
            _battle = new BattleModel(CurrentRunDeck);
            CreateInterface();
            RefreshInterface();
            _message.text = "Розіграйте карти або завершіть хід.";
        }

        private void CreateInterface()
        {
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Battle Canvas", new Color(0.075f, 0.09f, 0.13f, 1f));
            _canvasTransform = canvas.transform;

            CreateLabel("ЗІТКНЕННЯ", _canvasTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -75f), new Vector2(700f, 90f), 46, TextAnchor.MiddleCenter);
            _playerStatus = CreateLabel("", _canvasTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(650f, 230f), 34, TextAnchor.MiddleLeft);
            _enemyStatus = CreateLabel("", _canvasTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-90f, 0f), new Vector2(650f, 230f), 34, TextAnchor.MiddleRight);
            _turnStatus = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(850f, 100f), 32, TextAnchor.MiddleCenter);
            _message = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(1100f, 110f), 27, TextAnchor.MiddleCenter);
            _handStatus = CreateLabel("", _canvasTransform, new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(1000f, 70f), 24, TextAnchor.MiddleCenter);

            _endTurnButton = CreateButton("End Turn", "ЗАВЕРШИТИ ХІД", _canvasTransform, new Vector2(0.5f, 0.045f), Vector2.zero,
                new Vector2(320f, 78f), EndTurn, new Color(0.35f, 0.29f, 0.2f, 1f), 22);
            _continueButton = CreateButton("Continue Run", "ДО ПІДЗЕМЕЛЛЯ", _canvasTransform, new Vector2(0.5f, 0.045f), Vector2.zero,
                new Vector2(360f, 78f), ContinueToDungeon, new Color(0.19f, 0.34f, 0.48f, 1f), 22);
            _endRunButton = CreateButton("End Run", "ЗАВЕРШИТИ ЗАБІГ", _canvasTransform, new Vector2(0.5f, 0.045f), Vector2.zero,
                new Vector2(360f, 78f), EndRun, new Color(0.35f, 0.29f, 0.2f, 1f), 22);
            _continueButton.gameObject.SetActive(false);
            _endRunButton.gameObject.SetActive(false);

            CreateRewardOverlay();

            RuntimeUIFactory.EnsureEventSystem();
        }

        private void CreateRewardOverlay()
        {
            _rewardOverlay = RuntimeUIFactory.CreatePanel("Reward Overlay", _canvasTransform, new Color(0.025f, 0.035f, 0.055f, 0.96f));

            CreateLabel("ПЕРЕМОГА!\nОберіть одну карту для колоди забігу.", _rewardOverlay.transform,
                new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f), Vector2.zero, new Vector2(1100f, 180f), 40, TextAnchor.MiddleCenter);

            CreateButton("Reward Strike", "УДАР\nДодати карту до колоди", _rewardOverlay.transform,
                new Vector2(0.5f, 0.43f), new Vector2(-175f, 0f), new Vector2(320f, 190f),
                delegate { ClaimReward(CardType.Strike); }, new Color(0.48f, 0.22f, 0.2f, 1f), 26);
            CreateButton("Reward Guard", "ЗАХИСТ\nДодати карту до колоди", _rewardOverlay.transform,
                new Vector2(0.5f, 0.43f), new Vector2(175f, 0f), new Vector2(320f, 190f),
                delegate { ClaimReward(CardType.Guard); }, new Color(0.2f, 0.34f, 0.42f, 1f), 26);

            _rewardOverlay.SetActive(false);
        }

        private void PlayCard(int handIndex)
        {
            ShowResult(_battle.PlayCard(handIndex));
        }

        private void EndTurn()
        {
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

        private void ClaimReward(CardType card)
        {
            if (_battle.Outcome != BattleOutcome.PlayerWon || _rewardClaimed)
            {
                return;
            }

            if (_runFlow != null)
            {
                _runFlow.AddReward(card);
            }
            else
            {
                CurrentRunDeck.AddCard(card);
            }
            _rewardClaimed = true;
            _message.text = string.Format("Карту «{0}» додано до колоди забігу. У колоді {1} карт.",
                card == CardType.Strike ? "Удар" : "Захист", CurrentRunDeck.Count);
            RefreshInterface();
        }

        private void ShowResult(BattleCommandResult result)
        {
            _message.text = result.Message;
            RefreshInterface();
        }

        private void RefreshInterface()
        {
            _playerStatus.text = string.Format("ГРАВЕЦЬ\nЗдоров’я: {0}/{1}\nБлок: {2}\nЕнергія: {3}/{4}",
                _battle.PlayerHealth, _battle.PlayerMaxHealth, _battle.PlayerBlock, _battle.PlayerEnergy, BattleModel.EnergyPerTurn);
            _enemyStatus.text = string.Format("ВОРОГ\nЗдоров’я: {0}/{1}", _battle.EnemyHealth, _battle.EnemyMaxHealth);
            _handStatus.text = string.Format("Рука: {0}/{1}     •     Добір: {2}     •     Скид: {3}     •     Колода забігу: {4}",
                _battle.Hand.Count, BattleModel.StartingHandSize, _battle.DrawPileCount, _battle.DiscardPileCount, CurrentRunDeck.Count);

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
                _turnStatus.text = string.Format("Хід {0}   •   Намір ворога: {1} шкоди", _battle.TurnNumber, BattleModel.EnemyAttackDamage);
            }

            ClearHandButtons();
            float spacing = 225f;
            float firstCardPosition = -(_battle.Hand.Count - 1) * spacing * 0.5f;
            for (int i = 0; i < _battle.Hand.Count; i++)
            {
                int handIndex = i;
                CardType card = _battle.Hand[i];
                bool isStrike = card == CardType.Strike;
                string title = isStrike ? "УДАР" : "ЗАХИСТ";
                string description = isStrike
                    ? string.Format("{0} енергія\n{1} шкоди", BattleModel.StrikeCost, BattleModel.StrikeDamage)
                    : string.Format("{0} енергія\n{1} блоку", BattleModel.GuardCost, BattleModel.GuardBlock);
                Color color = isStrike ? new Color(0.48f, 0.22f, 0.2f, 1f) : new Color(0.2f, 0.34f, 0.42f, 1f);

                Button handButton = CreateButton(title, title + "\n" + description, _canvasTransform,
                    new Vector2(0.5f, 0.195f), new Vector2(firstCardPosition + i * spacing, 0f),
                    new Vector2(205f, 155f), delegate { PlayCard(handIndex); }, color, 23);
                handButton.interactable = _battle.IsPlayerTurn && _battle.PlayerEnergy >= BattleModel.StrikeCost;
                _handButtons.Add(handButton);
            }

            bool battleInProgress = _battle.Outcome == BattleOutcome.InProgress;
            _endTurnButton.gameObject.SetActive(battleInProgress);
            _continueButton.gameObject.SetActive(_battle.Outcome == BattleOutcome.PlayerWon && _rewardClaimed && _runFlow != null);
            _endRunButton.gameObject.SetActive(_battle.Outcome == BattleOutcome.PlayerLost && _runFlow != null);
            bool showReward = _battle.Outcome == BattleOutcome.PlayerWon && !_rewardClaimed;
            _rewardOverlay.SetActive(showReward);
            if (showReward)
            {
                _rewardOverlay.transform.SetAsLastSibling();
            }
        }

        private void ClearHandButtons()
        {
            for (int i = 0; i < _handButtons.Count; i++)
            {
                if (_handButtons[i] != null)
                {
                    Destroy(_handButtons[i].gameObject);
                }
            }

            _handButtons.Clear();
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
            image.color = normalColor;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.22f);
            colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.2f);
            colors.disabledColor = new Color(0.2f, 0.22f, 0.25f, 0.75f);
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
