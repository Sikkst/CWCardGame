using System.Collections.Generic;
using System.Text;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using CardGamePrototype.Decks;
using CardGamePrototype.Rewards;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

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
        private GameObject _mainPanel;
        private GameObject _deckPanel;
        private GameObject _canvasObject;
        private Text _activeDeck;

        private void Awake()
        {
            SceneFailureHandler.Execute(gameObject.scene, Initialize);
        }

        private void Initialize()
        {
            _runFlow = GetComponent<RunFlowController>();
            if (_runFlow == null) throw new System.InvalidOperationException("Main menu requires a RunFlowController.");
            _decks = _runFlow.AvailableStartingDecks;
            StartingDeckDefinition selected = _runFlow.StartingDeck;
            for (int i = 0; i < _decks.Count; i++)
                if (_decks[i] == selected) _selectedIndex = i;
            Canvas canvas = RuntimeUIFactory.CreateCanvas("Main Menu Canvas", OccultTheme.Ink);
            _canvasObject = canvas.gameObject;
            MenuAtmosphere atmosphere = canvas.gameObject.AddComponent<MenuAtmosphere>();
            atmosphere.Initialize();
            CreateBackdrop(canvas.transform);
            CreateMainPanel(canvas.transform);
            CreateVolumeControls(_mainPanel.transform, atmosphere);
            _deckPanel = RuntimeUIFactory.CreatePanel("Deck Selection Panel", canvas.transform, OccultTheme.Ink);
            _deckPanel.AddComponent<CanvasGroup>();
            _deckPanel.AddComponent<MenuEntrance>();
            Transform deckParent = _deckPanel.transform;
            RuntimeUIFactory.CreateLabel("Title", "ОБЕРІТЬ ШЛЯХ ВІДЬМИ", deckParent,
                new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(1500f, 80f), 46, TextAnchor.MiddleCenter).color = OccultTheme.Paper;
            _selectionStatus = RuntimeUIFactory.CreateLabel("Deck Selection", "", deckParent,
                new Vector2(0.24f, 0.84f), Vector2.zero, new Vector2(350f, 65f), 28, TextAnchor.MiddleCenter);
            _previousButton = RuntimeUIFactory.CreateButton("Previous Deck", "НАЗАД", deckParent,
                new Vector2(0.08f, 0.84f), Vector2.zero, new Vector2(170f, 65f), delegate { SelectOffset(-1); },
                new Color(0.25f, 0.23f, 0.35f, 1f), 24);
            _nextButton = RuntimeUIFactory.CreateButton("Next Deck", "ДАЛІ", deckParent,
                new Vector2(0.40f, 0.84f), Vector2.zero, new Vector2(170f, 65f), delegate { SelectOffset(1); },
                new Color(0.25f, 0.23f, 0.35f, 1f), 24);
            RuntimeUIFactory.CreateLabel("Cards Title", "СКЛАД КОЛОДИ", deckParent,
                new Vector2(0.73f, 0.84f), Vector2.zero, new Vector2(850f, 65f), 30, TextAnchor.MiddleCenter);
            _summaryScroll = CreateScrollText("Deck Summary", deckParent, new Vector2(0.24f, 0.48f),
                new Vector2(740f, 650f), out _summary);
            _cardsScroll = CreateScrollText("Deck Cards", deckParent, new Vector2(0.73f, 0.48f),
                new Vector2(890f, 650f), out _cards);
            RuntimeUIFactory.CreateButton("Confirm Deck", "ПІДТВЕРДИТИ ВИБІР", deckParent,
                new Vector2(0.5f, 0.075f), Vector2.zero, new Vector2(520f, 85f), ShowMainPanel,
                new Color(0.19f, 0.34f, 0.48f, 1f), 30);
            foreach (Button button in _deckPanel.GetComponentsInChildren<Button>())
            {
                OccultTheme.MenuButton(button, button.name == "Confirm Deck");
                button.gameObject.AddComponent<MenuButtonFeedback>();
            }
            RefreshPreview();
            RuntimeUIFactory.EnsureEventSystem();
            ShowMainPanel();
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void CreateMainPanel(Transform parent)
        {
            _mainPanel = RuntimeUIFactory.CreatePanel("Main Menu Panel", parent, Color.clear);
            _mainPanel.AddComponent<CanvasGroup>();
            _mainPanel.AddComponent<MenuEntrance>();
            Transform root = _mainPanel.transform;
            RuntimeUIFactory.CreateLabel("Eyebrow", "ОКУЛЬТНА КАРТКОВА ПРИГОДА", root, new Vector2(0.22f, 0.91f),
                Vector2.zero, new Vector2(640f, 40f), 19, TextAnchor.MiddleCenter).color = OccultTheme.Gold;
            Text title = RuntimeUIFactory.CreateLabel("Main Title", "ГОЛОВНЕ\nМЕНЮ", root, new Vector2(0.22f, 0.80f),
                Vector2.zero, new Vector2(640f, 170f), 66, TextAnchor.MiddleCenter);
            title.color = OccultTheme.Paper; title.fontStyle = FontStyle.Bold;
            _activeDeck = RuntimeUIFactory.CreateLabel("Active Deck", "", root, new Vector2(0.22f, 0.65f),
                Vector2.zero, new Vector2(620f, 90f), 24, TextAnchor.MiddleCenter);
            _activeDeck.color = OccultTheme.Paper;
            Color color = OccultTheme.Ink;
            _startButton = RuntimeUIFactory.CreateButton("Start Run", "РОЗПОЧАТИ ГРУ", root,
                new Vector2(0.22f, 0.54f), Vector2.zero, new Vector2(560f, 78f), _runFlow.StartNewRun, color, 27);
            RuntimeUIFactory.CreateButton("Choose Deck", "ОБРАТИ КОЛОДУ", root,
                new Vector2(0.22f, 0.44f), Vector2.zero, new Vector2(560f, 78f), delegate
                { _mainPanel.SetActive(false); _deckPanel.SetActive(true); RefreshPreview(); }, color, 27);
            RuntimeUIFactory.CreateButton("Balance Card", "БАЛАНСУВАННЯ КАРТИ", root,
                new Vector2(0.22f, 0.34f), Vector2.zero, new Vector2(560f, 78f), OpenBalancing, color, 27);
            RuntimeUIFactory.CreateButton("Quit", "ВИЙТИ З ГРИ", root,
                new Vector2(0.22f, 0.24f), Vector2.zero, new Vector2(560f, 78f), Quit, color, 27);
            foreach (Button button in _mainPanel.GetComponentsInChildren<Button>())
            {
                OccultTheme.MenuButton(button, button == _startButton);
                button.gameObject.AddComponent<MenuButtonFeedback>();
            }
            RuntimeUIFactory.CreateLabel("Motto", "Кожен пакт має свою ціну.", root, new Vector2(0.22f, 0.025f),
                Vector2.zero, new Vector2(620f, 32f), 19, TextAnchor.MiddleCenter).color = OccultTheme.Muted;
            foreach (Text text in _mainPanel.GetComponentsInChildren<Text>())
                text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        private static void CreateBackdrop(Transform parent)
        {
            var go = new GameObject("Painted Menu Background", typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Presentation/MenuBackdrop");
            image.raycastTarget = false;
            image.color = image.texture != null ? Color.white : Color.clear;
            go.AddComponent<MenuBackdrop>();
        }

        private static void CreateVolumeControls(Transform parent, MenuAtmosphere atmosphere)
        {
            VolumeSlider("АТМОСФЕРА", parent, 0.14f, atmosphere.AmbienceVolume, atmosphere.SetAmbienceVolume);
            VolumeSlider("ЕФЕКТИ", parent, 0.30f, atmosphere.EffectsVolume, atmosphere.SetEffectsVolume);
        }

        private static void VolumeSlider(string label, Transform parent, float x, float value,
            UnityEngine.Events.UnityAction<float> changed)
        {
            Text caption = RuntimeUIFactory.CreateLabel(label + " Label", label, parent, new Vector2(x, 0.125f),
                Vector2.zero, new Vector2(240f, 30f), 18, TextAnchor.MiddleCenter);
            caption.color = OccultTheme.Muted;
            caption.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var go = new GameObject(label + " Volume", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(x, 0.09f);
            rect.sizeDelta = new Vector2(230f, 40f);
            GameObject track = RuntimeUIFactory.CreatePanel("Track", rect, new Color(0.22f, 0.18f, 0.14f));
            var trackRect = (RectTransform)track.transform;
            trackRect.anchorMin = new Vector2(0, 0.42f); trackRect.anchorMax = new Vector2(1, 0.58f);
            GameObject fill = RuntimeUIFactory.CreatePanel("Fill", track.transform, OccultTheme.Gold);
            GameObject area = new GameObject("Handle Area", typeof(RectTransform));
            area.transform.SetParent(rect, false);
            var areaRect = (RectTransform)area.transform;
            areaRect.anchorMin = new Vector2(0, 0.5f); areaRect.anchorMax = new Vector2(1, 0.5f);
            areaRect.offsetMin = new Vector2(7, -11); areaRect.offsetMax = new Vector2(-7, 11);
            GameObject handle = RuntimeUIFactory.CreatePanel("Handle", area.transform, OccultTheme.Paper);
            var handleRect = (RectTransform)handle.transform;
            handleRect.anchorMin = handleRect.anchorMax = new Vector2(0, 0.5f);
            handleRect.sizeDelta = new Vector2(14, 0);
            Slider slider = go.GetComponent<Slider>();
            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = handleRect; slider.targetGraphic = handle.GetComponent<Image>();
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(changed);
            go.AddComponent<VolumePreferenceCommit>();
        }

        private void ShowMainPanel()
        {
            _activeDeck.text = "АКТИВНА КОЛОДА\n" + _runFlow.StartingDeck.DisplayName;
            _deckPanel.SetActive(false);
            _mainPanel.SetActive(true);
        }

        private void OpenBalancing()
        {
            // Retain the menu and its selected template while the separate tool scene is open.
            SceneManager.LoadScene("CardBalance", LoadSceneMode.Additive);
            _canvasObject.SetActive(false);
        }

        private void OnSceneUnloaded(Scene scene)
        {
            if (scene.name != "CardBalance") return;
            _canvasObject.SetActive(true);
            ShowMainPanel();
        }

        private void OnDestroy() => SceneManager.sceneUnloaded -= OnSceneUnloaded;

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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
            viewportObject.GetComponent<Image>().color = new Color(0.085f, 0.070f, 0.063f, 1f);
            OccultTheme.Frame(viewport, OccultTheme.Gold);
            text = RuntimeUIFactory.CreateLabel("Content", "", viewport, new Vector2(0.5f, 1f),
                new Vector2(0f, -16f), new Vector2(size.x - 40f, 0f), 25, TextAnchor.UpperLeft);
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            text.color = OccultTheme.Paper;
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
