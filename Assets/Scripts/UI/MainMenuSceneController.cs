using System.Collections.Generic;
using System.Text;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Decks;
using CardGamePrototype.Rewards;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Browses the configured starter roster and previews exactly the template used to begin a run.</summary>
    public sealed class MainMenuSceneController : MonoBehaviour
    {
        private RunFlowController _runFlow;
        private IReadOnlyList<StartingDeckDefinition> _decks;
        private int _selectedIndex;
        private Text _selectionStatus;
        private Text _summary;
        private Text _cards;
        private ScrollRect _summaryScroll;
        private ScrollRect _cardsScroll;
        private Button _previousButton;
        private Button _nextButton;
        private Button _startButton;

        private void Awake()
        {
            _runFlow = GetComponent<RunFlowController>();
            if (_runFlow == null) throw new System.InvalidOperationException("Main menu requires a RunFlowController.");
            _decks = _runFlow.AvailableStartingDecks;
            StartingDeckDefinition selected = _runFlow.StartingDeck;
            for (int i = 0; i < _decks.Count; i++)
                if (_decks[i] == selected) _selectedIndex = i;
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Main Menu Canvas", new Color(0.075f, 0.09f, 0.13f, 1f));
            RuntimeUIFactory.CreateLabel("Title", "ОБЕРІТЬ ШЛЯХ ВІДЬМИ", canvas.transform,
                new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(1500f, 80f), 46, TextAnchor.MiddleCenter);
            _selectionStatus = RuntimeUIFactory.CreateLabel("Deck Selection", "", canvas.transform,
                new Vector2(0.24f, 0.84f), Vector2.zero, new Vector2(350f, 65f), 28, TextAnchor.MiddleCenter);
            _previousButton = RuntimeUIFactory.CreateButton("Previous Deck", "НАЗАД", canvas.transform,
                new Vector2(0.08f, 0.84f), Vector2.zero, new Vector2(170f, 65f), delegate { SelectOffset(-1); },
                new Color(0.25f, 0.23f, 0.35f, 1f), 24);
            _nextButton = RuntimeUIFactory.CreateButton("Next Deck", "ДАЛІ", canvas.transform,
                new Vector2(0.40f, 0.84f), Vector2.zero, new Vector2(170f, 65f), delegate { SelectOffset(1); },
                new Color(0.25f, 0.23f, 0.35f, 1f), 24);
            RuntimeUIFactory.CreateLabel("Cards Title", "СКЛАД КОЛОДИ", canvas.transform,
                new Vector2(0.73f, 0.84f), Vector2.zero, new Vector2(850f, 65f), 30, TextAnchor.MiddleCenter);
            _summaryScroll = CreateScrollText("Deck Summary", canvas.transform, new Vector2(0.24f, 0.48f),
                new Vector2(740f, 650f), out _summary);
            _cardsScroll = CreateScrollText("Deck Cards", canvas.transform, new Vector2(0.73f, 0.48f),
                new Vector2(890f, 650f), out _cards);
            _startButton = RuntimeUIFactory.CreateButton("Start Run", "ПОЧАТИ ЗАБІГ", canvas.transform,
                new Vector2(0.5f, 0.075f), Vector2.zero, new Vector2(520f, 85f), _runFlow.StartNewRun,
                new Color(0.19f, 0.34f, 0.48f, 1f), 30);
            RefreshPreview();
            RuntimeUIFactory.EnsureEventSystem();
        }

        private void SelectOffset(int offset)
        {
            int index = (_selectedIndex + offset + _decks.Count) % _decks.Count;
            if (!_runFlow.SelectStartingDeck(_decks[index])) return;
            _selectedIndex = index;
            RefreshPreview();
        }

        private void RefreshPreview()
        {
            StartingDeckDefinition deck = _decks[_selectedIndex];
            IReadOnlyList<PactDefinition> pacts = _runFlow.GetStartingPacts(deck);
            int cardCount = 0;
            foreach (DeckCardEntry entry in deck.Cards) cardCount = checked(cardCount + entry.Copies);
            int maxHealth = RunState.StartingHealth;
            int creatureBonus = 0;
            foreach (PactDefinition pact in pacts)
            {
                if (pact.Bonus == PactBonus.MaxHealth) maxHealth = checked(maxHealth + pact.Amount);
                if (pact.Bonus == PactBonus.AlliedCreatureDamage) creatureBonus = checked(creatureBonus + pact.Amount);
            }
            _selectionStatus.text = string.Format("Колода {0} / {1}", _selectedIndex + 1, _decks.Count);
            var summary = new StringBuilder();
            summary.Append(deck.DisplayName).Append("\n\n").Append(deck.Description)
                .Append("\n\nКарт у колоді: ").Append(cardCount)
                .Append("\nПочаткове здоров’я: ").Append(maxHealth).Append('/').Append(maxHealth)
                .Append("\nМана на початку бою: ").Append(BattleModel.StartingMana)
                .Append("\nПідсилення атаки істот: +").Append(creatureBonus)
                .Append("\n\nСТАРТОВІ ПАКТИ\n");
            if (pacts.Count == 0) summary.Append("Немає стартового пакту.");
            foreach (PactDefinition pact in pacts)
                summary.Append('\n').Append(RarityPresentation.Colorize(pact.DisplayName, pact.Rarity))
                    .Append(" • ").Append(RarityPresentation.GetName(pact.Rarity)).Append('\n')
                    .Append(pact.Description).Append('\n');
            _summary.text = summary.ToString();
            var cards = new StringBuilder();
            foreach (DeckCardEntry entry in deck.Cards)
            {
                CardDefinition card = entry.Card;
                cards.Append(entry.Copies).Append(" × ").Append(RarityPresentation.Colorize(card.DisplayName, card.Rarity))
                    .Append("\n").Append(GetCardTypeName(card.Category)).Append(" • ")
                    .Append(RarityPresentation.GetName(card.Rarity)).Append(" • ")
                    .Append(card.Cost).Append(card.CostResource == CardCostResource.Mana ? " мани" : " здоров’я")
                    .Append('\n').Append(card.Description).Append(card.Exhausts ? "\nВиснаження." : string.Empty).Append("\n\n");
            }
            _cards.text = cards.ToString();
            bool canSelect = _runFlow.CurrentRun == null;
            _previousButton.interactable = canSelect && _decks.Count > 1;
            _nextButton.interactable = canSelect && _decks.Count > 1;
            _startButton.interactable = canSelect;
            Canvas.ForceUpdateCanvases();
            _summaryScroll.verticalNormalizedPosition = 1f;
            _cardsScroll.verticalNormalizedPosition = 1f;
        }

        private static ScrollRect CreateScrollText(string name, Transform parent, Vector2 anchor, Vector2 size, out Text text)
        {
            GameObject viewportObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            viewportObject.transform.SetParent(parent, false);
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = viewport.anchorMax = anchor;
            viewport.sizeDelta = size;
            viewportObject.GetComponent<Image>().color = new Color(0.045f, 0.055f, 0.085f, 1f);
            text = RuntimeUIFactory.CreateLabel("Content", "", viewport, new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(size.x - 40f, 0f), 25, TextAnchor.UpperLeft);
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            ContentSizeFitter fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect scroll = viewportObject.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = text.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            return scroll;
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
    }
}
