using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Battle-only framing, resource bars and a modal scrollable journal. Does not execute battle actions.</summary>
    public sealed class BattleHud : MonoBehaviour
    {
        private RectTransform _healthFill, _manaFill;
        private GameObject _journal;
        private Button _journalButton, _closeJournal;
        private CanvasGroup _gameInput;
        public Text PlayerStatus { get; private set; }
        public Text RunStatus { get; private set; }
        public Text TurnStatus { get; private set; }
        public Text EnemyLog { get; private set; }
        public Text AbilityLog { get; private set; }
        public bool IsJournalOpen => _journal != null && _journal.activeSelf;

        public void Initialize(Canvas canvas, string title, UnityEngine.Events.UnityAction openJournal)
        {
            Transform root = canvas.transform;
            RunScreenStyle.Background(root, "BattleBackdrop");
            var witch = RunScreenStyle.Panel("Witch Panel", root, new Vector2(.5f, 1), new Vector2(-550, -106), new Vector2(470, 166));
            var portrait = Resources.Load<Texture2D>("Presentation/WitchPortrait");
            RunScreenStyle.Art(witch, portrait, new Vector2(-164, 3), new Vector2(105, 116));
            PlayerStatus = RunScreenStyle.Label("Witch Vitals", "", witch, new Vector2(.5f, .55f), new Vector2(63, 0), new Vector2(304, 128), 22, TextAnchor.MiddleLeft);
            _healthFill = Bar(witch, "Health", 13, 7, new Color(.68f, .16f, .20f));
            _manaFill = Bar(witch, "Mana", 5, 4, new Color(.28f, .57f, .85f));

            var heading = RunScreenStyle.Panel("Encounter Panel", root, new Vector2(.5f, 1), new Vector2(0, -106), new Vector2(570, 166));
            RunScreenStyle.Label("Encounter Title", title, heading, new Vector2(.5f, .67f), Vector2.zero, new Vector2(540, 95), 26);
            TurnStatus = RunScreenStyle.Label("Turn Status", "", heading, new Vector2(.5f, .15f), Vector2.zero, new Vector2(540, 40), 26);
            TurnStatus.color = OccultTheme.Gold;
            var run = RunScreenStyle.Panel("Run Panel", root, new Vector2(.5f, 1), new Vector2(550, -106), new Vector2(470, 166));
            RunScreenStyle.Label("Run Heading", "ЗАБІГ", run, new Vector2(.5f, .89f), Vector2.zero, new Vector2(440, 30), 20).color = OccultTheme.Gold;
            RunStatus = RunScreenStyle.Label("Run Status", "", run, new Vector2(.5f, .44f), Vector2.zero, new Vector2(440, 120), 21);

            var enemy = RunScreenStyle.Panel("Enemy Board", root, new Vector2(.5f, .68f), Vector2.zero, new Vector2(1460, 196));
            enemy.GetComponent<Image>().color = new Color(.10f, .035f, .045f, .84f);
            var ally = RunScreenStyle.Panel("Allied Board", root, new Vector2(.5f, .475f), Vector2.zero, new Vector2(1460, 196));
            ally.GetComponent<Image>().color = new Color(.025f, .085f, .078f, .84f);
            RunScreenStyle.Panel("Hand Tray", root, new Vector2(.5f, .195f), Vector2.zero, new Vector2(1580, 262));
            _journalButton = RunScreenStyle.Button("Battle Journal", "ЖУРНАЛ", root, new Vector2(0, .045f), new Vector2(160, 0),
                new Vector2(240, 78), openJournal, false, 22);
            CreateJournal(root);
        }

        private static RectTransform Bar(Transform parent, string name, float y, float height, Color color)
        {
            var backgroundObject = RuntimeUIFactory.CreatePanel(name + " Bar", parent, new Color(.12f, .09f, .09f));
            var background = (RectTransform)backgroundObject.transform;
            background.anchorMin = background.anchorMax = new Vector2(.5f, 0); background.pivot = new Vector2(.5f, .5f);
            background.anchoredPosition = new Vector2(0, y); background.sizeDelta = new Vector2(438, height);
            backgroundObject.GetComponent<Image>().raycastTarget = false;
            BattleFrameStyle.Soften(backgroundObject.GetComponent<Image>(), height * .5f);
            var fill = new GameObject(name + " Fill", typeof(Image)); fill.transform.SetParent(background, false);
            var rect = (RectTransform)fill.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = color; fill.GetComponent<Image>().raycastTarget = false;
            BattleFrameStyle.Soften(fill.GetComponent<Image>(), height * .5f);
            return rect;
        }

        public void SetHealth(int health, int maximum) => _healthFill.anchorMax = new Vector2(Mathf.Clamp01((float)health / Mathf.Max(1, maximum)), 1);
        public void SetMana(int mana, int maximum) => _manaFill.anchorMax = new Vector2(Mathf.Clamp01((float)mana / Mathf.Max(1, maximum)), 1);

        private void CreateJournal(Transform root)
        {
            _journal = RuntimeUIFactory.CreatePanel("Battle Journal Overlay", root, new Color(.025f, .02f, .03f, .97f));
            var group = _journal.AddComponent<CanvasGroup>(); group.ignoreParentGroups = true;
            var panel = RunScreenStyle.Panel("Journal Reading Panel", _journal.transform, new Vector2(.5f, .53f), Vector2.zero, new Vector2(1460, 700));
            RunScreenStyle.Label("Journal Heading", "ЖУРНАЛ БОЮ ТА ПАКТИ", panel, new Vector2(.5f, .94f), Vector2.zero, new Vector2(1300, 50), 30);
            RunScreenStyle.Label("Journal Hint", "Прокручуйте списки коліщатком миші.", panel, new Vector2(.5f, .895f), Vector2.zero,
                new Vector2(1300, 18), 16).color = OccultTheme.Muted;
            AbilityLog = ScrollText(panel, "Ability Journal", -.25f);
            EnemyLog = ScrollText(panel, "Enemy Journal", .25f);
            _closeJournal = RunScreenStyle.Button("Close Battle Journal", "ПОВЕРНУТИСЯ ДО БОЮ", panel, new Vector2(.5f, .07f), Vector2.zero,
                new Vector2(480, 64), () => ShowJournal(_gameInput, false), true, 24);
            _journal.SetActive(false);
        }

        private static Text ScrollText(Transform parent, string name, float offset)
        {
            var view = RunScreenStyle.Panel(name, parent, new Vector2(.5f + offset, .51f), Vector2.zero, new Vector2(680, 510));
            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            viewportObject.transform.SetParent(view, false);
            var viewport = (RectTransform)viewportObject.transform;
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one; viewport.offsetMin = new Vector2(12, 12); viewport.offsetMax = new Vector2(-12, -12);
            viewportObject.GetComponent<Image>().color = new Color(0, 0, 0, .01f);
            var text = RunScreenStyle.Label("Journal Text", "", viewport, new Vector2(.5f, 1), Vector2.zero, new Vector2(640, 0), 21, TextAnchor.UpperLeft);
            text.rectTransform.pivot = new Vector2(.5f, 1);
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewportObject.GetComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = text.rectTransform;
            scroll.horizontal = false; scroll.vertical = true; scroll.scrollSensitivity = 40; scroll.movementType = ScrollRect.MovementType.Clamped;
            return text;
        }

        public void ShowJournal(CanvasGroup gameInput, bool show)
        {
            if (_journal == null) return;
            _gameInput = gameInput;
            if (gameInput != null) gameInput.interactable = !show;
            _journal.SetActive(show);
            if (show) _journal.transform.SetAsLastSibling();
            Button selected = show ? _closeJournal : _journalButton;
            if (EventSystem.current != null && Application.isPlaying && selected != null && selected.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(selected.gameObject);
        }
    }
}
