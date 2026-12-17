using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using CardGamePrototype.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Standalone runtime form for temporary cards and cancellable automated balance batches.</summary>
    public sealed class CardBalanceSceneController : MonoBehaviour
    {
        [SerializeField] private CardBalanceConfiguration _configuration;
        private readonly List<Selectable> _controls = new List<Selectable>();
        private readonly Dictionary<string, InputField> _fields = new Dictionary<string, InputField>();
        private readonly Dictionary<string, GameObject> _rows = new Dictionary<string, GameObject>();
        private CardBalanceCandidate _candidate = new CardBalanceCandidate();
        private Text _deckLabel;
        private Text _progress;
        private Text _report;
        private Button _categoryButton;
        private Button _resourceButton;
        private Button _rarityButton;
        private Button _exhaustButton;
        private Button _cancelButton;
        private ScrollRect _scroll;
        private IEnumerator _work;
        private Coroutine _coroutine;
        private bool _hasReport;
        private CardBalanceSaveData _savedResult;
        private Button _saveButton;
        private string ResultDirectory => Path.Combine(Application.persistentDataPath, "CardBalanceResults");

        private void Awake()
        {
            SceneFailureHandler.Execute(gameObject.scene, Initialize);
        }

        private void Initialize()
        {
            if (_configuration == null) _configuration = Resources.Load<CardBalanceConfiguration>("Prototype/Configuration/CardBalance");
            if (_configuration == null) throw new InvalidOperationException("Missing CardBalance configuration.");
            _configuration.Validate();
            var canvas = RuntimeUIFactory.CreateCanvas("Card Balance Canvas", new Color(0.10f, 0.075f, 0.16f, 1f));
            // Additive loading leaves MainMenu active; this canvas must unload with the tool scene.
            SceneManager.MoveGameObjectToScene(canvas.gameObject, gameObject.scene);
            Transform root = canvas.transform;
            RuntimeUIFactory.CreateLabel("Title", "БАЛАНСУВАННЯ КАРТИ", root, new Vector2(0.5f, 0.94f),
                Vector2.zero, new Vector2(1600f, 80f), 44, TextAnchor.MiddleCenter);
            RuntimeUIFactory.CreateLabel("Explanation", "Одна нова карта додається до відповідної стартової колоди. Порівнюємо із колодою без цієї карти.",
                root, new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(1760f, 75f), 25, TextAnchor.MiddleCenter);
            _categoryButton = FormButton("Category", root, 0.23f, 0.76f, 690f, delegate
            { _candidate.Category = (CardCategory)(((int)_candidate.Category + 1) % 3); RefreshType(); });
            _resourceButton = FormButton("Resource", root, 0.13f, 0.68f, 315f, delegate
            { _candidate.Resource = _candidate.Resource == CardCostResource.Mana ? CardCostResource.Health : CardCostResource.Mana; RefreshType(); });
            _rarityButton = FormButton("Rarity", root, 0.33f, 0.68f, 315f, delegate
            { _candidate.Rarity = (ContentRarity)(((int)_candidate.Rarity + 1) % 4); RefreshType(); });
            _deckLabel = RuntimeUIFactory.CreateLabel("Test Deck", "", root, new Vector2(0.23f, 0.60f),
                Vector2.zero, new Vector2(710f, 65f), 25, TextAnchor.MiddleCenter);
            _deckLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _deckLabel.rectTransform.anchoredPosition = Vector2.zero;
            CreateNumber(root, "Cost", "Ціна розігрування", 0.52f, "1");
            CreateNumber(root, "Damage", "Шкода одному ворогу", 0.44f, "6");
            CreateNumber(root, "Block", "Блок відьми", 0.36f, "0");
            CreateNumber(root, "Healing", "Лікування відьми", 0.28f, "0");
            CreateNumber(root, "Attack", "Атака істоти", 0.44f, "2");
            CreateNumber(root, "Health", "Здоров’я істоти", 0.36f, "3");
            _exhaustButton = FormButton("Exhaust", root, 0.23f, 0.20f, 690f, delegate
            { _candidate.Exhausts = !_candidate.Exhausts; RefreshType(); });
            FormButton("Run Balance", root, 0.23f, 0.10f, 690f, Begin, "ПЕРЕВІРИТИ Й ЗА ПОТРЕБИ ПІДІБРАТИ");
            _cancelButton = RuntimeUIFactory.CreateButton("Cancel", "СКАСУВАТИ", root, new Vector2(0.60f, 0.10f),
                Vector2.zero, new Vector2(330f, 70f), Cancel, new Color(0.45f, 0.20f, 0.28f), 25);
            _cancelButton.interactable = false;
            RuntimeUIFactory.CreateButton("Back", "ДО МЕНЮ", root, new Vector2(0.84f, 0.10f), Vector2.zero,
                new Vector2(330f, 70f), Back, new Color(0.30f, 0.23f, 0.43f), 25);
            _progress = RuntimeUIFactory.CreateLabel("Progress", "Готово до тестування", root, new Vector2(0.5f, 0.035f),
                Vector2.zero, new Vector2(1780f, 50f), 22, TextAnchor.MiddleCenter);
            CreateReport(root);
            _saveButton = RuntimeUIFactory.CreateButton("Save Balance", "ЗБЕРЕГТИ РЕЗУЛЬТАТ", root, new Vector2(0.60f, 0.805f),
                Vector2.zero, new Vector2(370f, 55f), SaveResult, new Color(0.24f, 0.35f, 0.30f), 22);
            _saveButton.interactable = false;
            Button loadButton = RuntimeUIFactory.CreateButton("Load Balance", "ЗАВАНТАЖИТИ ОСТАННІЙ", root, new Vector2(0.84f, 0.805f),
                Vector2.zero, new Vector2(390f, 55f), LoadResult, new Color(0.30f, 0.23f, 0.43f), 22);
            _controls.Add(loadButton);
            _report.text = "Введіть характеристики та запустіть перевірку.\n\nМежі: ціна 0–10 мани або 0–29 здоров’я; шкода, блок, лікування 0–50; атака 0–30; здоров’я істоти 1–50.\n\nДля дій і заклять можна поєднувати шкоду, блок та лікування (у такому порядку). Нуль означає відсутність ефекту. Прикликання створює одну істоту без здібностей.\n\nСпочатку перевіряємо початкову карту на навчальних і незалежних зернах. Якщо вона проходить обидві перевірки, характеристики залишаються без змін. Інакше пошук змінює ціну та значення наявних ефектів. Рідкість, ресурс і виснаження зберігаються.\n\nПісля пошуку рекомендація перевіряється на новій незалежній вибірці, окремій від перевірки початкової карти. Автоматична оцінка не замінює ручного тестування синергій.\n\nФорма працює з тимчасовими даними: каталог, нагороди й файли карт не змінюються.";
            RefreshType();
            RuntimeUIFactory.EnsureEventSystem();
        }

        private Button FormButton(string name, Transform parent, float x, float y, float width, UnityEngine.Events.UnityAction action, string label = "")
        {
            var button = RuntimeUIFactory.CreateButton(name, label, parent, new Vector2(x, y), Vector2.zero,
                new Vector2(width, 65f), action, new Color(0.32f, 0.24f, 0.46f), 24);
            _controls.Add(button); return button;
        }

        private void RefreshType()
        {
            string type = _candidate.Category == CardCategory.PhysicalAction ? "Фізична дія" : _candidate.Category == CardCategory.Spell ? "Заклинання" : "Прикликання";
            _categoryButton.GetComponentInChildren<Text>().text = "Тип: " + type + "  ▸";
            _resourceButton.GetComponentInChildren<Text>().text = "Ціна: " + (_candidate.Resource == CardCostResource.Mana ? "мана" : "здоров’я") + "  ▸";
            _rarityButton.GetComponentInChildren<Text>().text = RarityPresentation.GetName(_candidate.Rarity) + "  ▸";
            _exhaustButton.GetComponentInChildren<Text>().text = "Виснаження: " + (_candidate.Exhausts ? "так" : "ні") + "  ▸";
            _deckLabel.text = "Тестова колода: " + _configuration.DeckFor(_candidate.Category).DisplayName;
            bool summon = _candidate.Category == CardCategory.Summon;
            foreach (string name in new[] { "Damage", "Block", "Healing" }) _rows[name].SetActive(!summon);
            foreach (string name in new[] { "Attack", "Health" }) _rows[name].SetActive(summon);
            InvalidateReport();
        }

        private void InvalidateReport()
        {
            if (!_hasReport) return;
            _hasReport = false;
            _savedResult = null;
            _saveButton.interactable = false;
            _progress.text = "Характеристики змінено. Запустіть нову перевірку.";
            _report.text = "Попередній результат стосувався інших характеристик. Для цієї карти потрібна нова перевірка.";
        }

        private void CreateNumber(Transform parent, string key, string label, float y, string value)
        {
            var row = new GameObject(key + " Row", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.23f, y);
            rect.sizeDelta = new Vector2(690f, 65f);
            RuntimeUIFactory.CreateLabel("Label", label, row.transform, new Vector2(0f, 0.5f), new Vector2(12f, 0f),
                new Vector2(475f, 60f), 26, TextAnchor.MiddleLeft);
            var go = new GameObject(key + " Input", typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(row.transform, false);
            var inputRect = go.GetComponent<RectTransform>(); inputRect.anchorMin = inputRect.anchorMax = new Vector2(0.87f, 0.5f);
            inputRect.sizeDelta = new Vector2(155f, 58f);
            go.GetComponent<Image>().color = new Color(0.93f, 0.90f, 0.97f);
            var text = RuntimeUIFactory.CreateLabel("Value", value, go.transform, new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(130f, 54f), 28, TextAnchor.MiddleCenter); text.color = new Color(0.12f, 0.08f, 0.18f);
            var input = go.GetComponent<InputField>(); input.textComponent = text; input.targetGraphic = go.GetComponent<Image>();
            input.contentType = InputField.ContentType.IntegerNumber; input.characterLimit = 3; input.text = value;
            input.onValueChanged.AddListener(delegate { InvalidateReport(); });
            _fields.Add(key, input); _rows.Add(key, row); _controls.Add(input);
        }

        private void CreateReport(Transform parent)
        {
            var go = new GameObject("Report Viewport", typeof(RectTransform), typeof(Image), typeof(ScrollRect), typeof(RectMask2D));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.73f, 0.475f);
            rect.sizeDelta = new Vector2(920f, 620f);
            go.GetComponent<Image>().color = new Color(0.055f, 0.04f, 0.09f);
            _report = RuntimeUIFactory.CreateLabel("Report", "", rect, new Vector2(0.5f, 1f), new Vector2(0f, -20f),
                new Vector2(865f, 0f), 24, TextAnchor.UpperLeft);
            _report.rectTransform.pivot = new Vector2(0.5f, 1f);
            _report.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll = go.GetComponent<ScrollRect>(); _scroll.viewport = rect; _scroll.content = _report.rectTransform;
            _scroll.horizontal = false; _scroll.scrollSensitivity = 40; _scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        private int Number(string key)
        {
            if (!int.TryParse(_fields[key].text, out int value)) throw new ArgumentException("Введіть ціле число: " + key);
            return value;
        }

        private void Begin()
        {
            if (_work != null) return;
            try
            {
                var candidate = _candidate.Copy(); candidate.Cost = Number("Cost");
                if (candidate.Category == CardCategory.Summon) { candidate.Attack = Number("Attack"); candidate.Health = Number("Health"); }
                else { candidate.Damage = Number("Damage"); candidate.Block = Number("Block"); candidate.Healing = Number("Healing"); }
                var session = new CardBalanceSession(_configuration, candidate);
                _work = session.Execute().GetEnumerator(); SetBusy(true);
                _hasReport = false;
                _savedResult = null;
                _saveButton.interactable = false;
                _report.text = "Тестування… Попередній результат очищено.\nНавчання: " + _configuration.TrainingSeeds
                    + " зерен; незалежна перевірка: " + _configuration.ValidationSeeds + "; до " + _configuration.CandidateBudget + " варіантів.";
                _coroutine = StartCoroutine(Drive(session));
            }
            catch (ArgumentException exception) { _progress.text = exception.Message; }
            catch (Exception exception) { _progress.text = "Помилка конфігурації: " + exception.Message; Debug.LogException(exception); }
        }

        private IEnumerator Drive(CardBalanceSession session)
        {
            yield return null;
            var slice = System.Diagnostics.Stopwatch.StartNew();
            while (_work != null)
            {
                bool more;
                try { more = _work.MoveNext(); }
                catch (Exception exception)
                {
                    _report.text = "Перевірку зупинено через помилку. Рекомендації немає.\n\n" + exception;
                    _progress.text = "Помилка симуляції"; Debug.LogException(exception); Finish(); yield break;
                }
                _progress.text = session.Progress;
                if (!more)
                {
                    SceneFailureHandler.Execute(gameObject.scene, () =>
                    {
                        _savedResult = session.CreateSaveData();
                        _report.text = session.Report;
                        _hasReport = true;
                        // Keep user inputs intact; a failed criterion is never silently applied to the form.
                        Canvas.ForceUpdateCanvases(); _scroll.verticalNormalizedPosition = 1;
                        Finish();
                    });
                    yield break;
                }
                // Process cheap simulations within one frame; expensive battles still yield immediately afterwards.
                if (slice.Elapsed.TotalMilliseconds >= 8)
                {
                    yield return null;
                    slice.Restart();
                }
            }
        }

        private void SetBusy(bool busy)
        {
            foreach (var control in _controls) control.interactable = !busy;
            _cancelButton.interactable = busy;
            _saveButton.interactable = !busy && _hasReport && _savedResult != null;
        }

        private void SaveResult()
        {
            if (_work != null || !_hasReport || _savedResult == null) return;
            try
            {
                string path = CardBalanceResultStore.Save(ResultDirectory, _savedResult);
                _progress.text = "Збережено: " + path;
            }
            catch (IOException exception) { _progress.text = "Не вдалося зберегти: " + exception.Message; Debug.LogException(exception); }
            catch (UnauthorizedAccessException exception) { _progress.text = "Немає доступу до папки результатів: " + exception.Message; Debug.LogException(exception); }
        }

        private void LoadResult()
        {
            if (_work != null) return;
            CardBalanceSaveData data;
            string path;
            try { data = CardBalanceResultStore.LoadLatest(ResultDirectory, out path); }
            catch (IOException exception) { _progress.text = "Не вдалося завантажити: " + exception.Message; Debug.LogException(exception); return; }
            catch (UnauthorizedAccessException exception) { _progress.text = "Немає доступу: " + exception.Message; Debug.LogException(exception); return; }
            catch (ArgumentException exception) { _progress.text = exception.Message; Debug.LogException(exception); return; }
            // Validation finished before changing any field. Restore inputs; recommendations remain separate.
            _candidate = data.Original.Copy();
            _fields["Cost"].SetTextWithoutNotify(_candidate.Cost.ToString());
            _fields["Damage"].SetTextWithoutNotify(_candidate.Damage.ToString());
            _fields["Block"].SetTextWithoutNotify(_candidate.Block.ToString());
            _fields["Healing"].SetTextWithoutNotify(_candidate.Healing.ToString());
            _fields["Attack"].SetTextWithoutNotify(_candidate.Attack.ToString());
            _fields["Health"].SetTextWithoutNotify(_candidate.Health.ToString());
            RefreshType();
            _savedResult = data;
            _hasReport = true;
            _report.text = "ЗБЕРЕЖЕНИЙ ДОСЛІД • " + data.SavedAtUtc
                + "\nАлгоритм: " + (data.AlgorithmRevision == 3 ? "перевірка початкової карти перед пошуком v3"
                    : data.AlgorithmRevision == 0 ? "попередній пошук" : "розширений пошук v2")
                + "\nВведена початкова карта: " + data.Original
                + "\nРекомендована карта: " + data.Recommendation
                + (data.AlgorithmRevision == 3 && !data.SearchPerformed
                    ? "\nПочаткова карта пройшла обидві перевірки. Рекомендація — залишити її без змін."
                    : "\nФінальний висновок стосується рекомендованої карти. Початкові характеристики показано окремо.")
                + "\nУ форму відновлено початкові параметри; рекомендація показана окремо."
                + "\nЦе історичний результат. Після змін контенту або правил потрібна нова перевірка.\n\n" + data.Report;
            _progress.text = "Завантажено: " + path;
            SetBusy(false);
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1;
        }
        private void Finish()
        { (_work as IDisposable)?.Dispose(); _work = null; _coroutine = null; SetBusy(false); }
        private void Cancel()
        {
            if (_work == null) return;
            if (_coroutine != null) StopCoroutine(_coroutine);
            Finish(); _progress.text = "Скасовано. Рекомендації немає.";
            _report.text = "Тестування скасовано. Неповна вибірка не використовується для висновку про баланс.";
        }
        private void Back()
        {
            Cancel();
            if (SceneManager.GetSceneByName(RunFlowController.MainMenuScene).isLoaded)
                SceneManager.UnloadSceneAsync(gameObject.scene);
            else SceneManager.LoadScene(RunFlowController.MainMenuScene);
        }
        private void OnDisable() => Cancel();
    }
}
