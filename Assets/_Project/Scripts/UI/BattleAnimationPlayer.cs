using System;
using System.Collections;
using System.Collections.Generic;
using CardGamePrototype.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Plays resolved feedback against the previous board. Owns temporary graphics, never battle commands.</summary>
    public sealed class BattleAnimationPlayer : MonoBehaviour
    {
        // A loading/render hitch must not erase an entire short effect in one frame.
        private static float StepDelta => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        private sealed class View
        {
            public Button Button;
            public int Seat;
            public bool Ally;
        }
        private sealed class Number
        {
            public Text Text;
            public Vector2 Origin;
            public float Age;
        }
        private readonly Dictionary<int, View> _views = new Dictionary<int, View>();
        private readonly List<Number> _numbers = new List<Number>();
        private readonly List<GameObject> _temporary = new List<GameObject>();
        private readonly List<Button> _oldHand = new List<Button>();
        private readonly List<CardGamePrototype.Cards.CardDefinition> _oldCards = new List<CardGamePrototype.Cards.CardDefinition>();
        private RectTransform _layer;
        private RectTransform _canvas;
        private Text _witch;
        private Color _witchColor;
        private int _shownHealth;
        private int _shownBlock;
        private int _maxHealth;
        private Vector2 _witchOrigin;
        private GameAudio _audio;
        private BattleHud _hud;

        public void BindAudio(GameAudio audio) => _audio = audio;
        public void BindHud(BattleHud hud) => _hud = hud;

        public void Initialize(RectTransform canvas, Text witch)
        {
            _canvas = canvas; _witch = witch; _witchColor = witch.color;
            _witchOrigin = witch.rectTransform.anchoredPosition;
            var go = new GameObject("Battle Effects", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(canvas, false);
            _layer = (RectTransform)go.transform;
            _layer.anchorMin = Vector2.zero; _layer.anchorMax = Vector2.one;
            _layer.offsetMin = _layer.offsetMax = Vector2.zero;
            var group = go.GetComponent<CanvasGroup>(); group.blocksRaycasts = false; group.interactable = false;
        }

        public void CaptureViews(BattleModel battle, IReadOnlyList<Button> enemies, IReadOnlyList<Button> allies, IReadOnlyList<Button> hand)
        {
            _views.Clear();
            _shownHealth = battle.PlayerHealth; _shownBlock = battle.PlayerBlock; _maxHealth = battle.PlayerMaxHealth;
            _witchOrigin = _witch.rectTransform.anchoredPosition;
            _oldHand.Clear(); _oldCards.Clear();
            for (int i = 0; i < hand.Count; i++) { _oldHand.Add(hand[i]); _oldCards.Add(battle.Hand[i]); }
            for (int i = 0; i < battle.Enemies.Count; i++) _views.Add(battle.Enemies[i].Id, new View { Button = enemies[i], Seat = i });
            for (int i = 0; i < battle.Allies.Count; i++) _views.Add(battle.Allies[i].Id, new View { Button = allies[i], Seat = i, Ally = true });
        }

        public Vector2 Position(RectTransform rect) => _canvas.InverseTransformPoint(rect.position);

        /// <summary>Flat coroutine: errors are propagated to the controller's failure boundary.</summary>
        public IEnumerator Play(IReadOnlyList<BattleFeedbackEvent> events, Vector2 cardOrigin)
        {
            _layer.SetAsLastSibling();
            float total = 0;
            foreach (BattleFeedbackEvent item in events) total += Duration(item.Kind);
            float pace = Mathf.Min(1, 2.5f / Mathf.Max(.01f, total));
            foreach (BattleFeedbackEvent item in events)
            {
                if (_audio != null) _audio.PlayFeedback(item);
                RectTransform moving = null;
                CanvasGroup fading = null;
                Vector2 from = Vector2.zero, to = Vector2.zero;
                Vector3 baseScale = Vector3.one;
                Image flash = null;
                RectTransform shaken = null;
                Vector2 shakeOrigin = Vector2.zero;
                var discarded = new List<RectTransform>();
                var discardOrigins = new List<Vector2>();
                var motes = new List<RectTransform>();
                Vector2 target = TargetPosition(item.TargetId);
                if (item.Kind == BattleFeedbackKind.CardPlayed && item.Card != null)
                {
                    var ghost = RuntimeUIFactory.CreatePanel("Played Card", _layer, OccultTheme.Ink);
                    _temporary.Add(ghost); moving = (RectTransform)ghost.transform;
                    moving.anchorMin = moving.anchorMax = moving.pivot = new Vector2(.5f, .5f);
                    moving.sizeDelta = new Vector2(205, 238);
                    CardFaceView.BuildCard(moving, item.Card, false);
                    fading = ghost.AddComponent<CanvasGroup>();
                    fading.blocksRaycasts = false;
                    from = cardOrigin; to = new Vector2(item.Card.Exhausts ? -700 : 700, -430);
                }
                else if (item.Kind == BattleFeedbackKind.Attack && _views.TryGetValue(item.SourceId, out View attacker))
                {
                    moving = (RectTransform)attacker.Button.transform;
                    from = moving.anchoredPosition;
                    Vector2 direction = target - Position(moving);
                    to = from + Vector2.ClampMagnitude(direction, 100);
                }
                else if (item.Kind == BattleFeedbackKind.Summon && item.Creature != null)
                {
                    int seat = FreeSeat(item.IsAlly);
                    var button = RuntimeUIFactory.CreateButton("Summoned Creature", "", _canvas,
                        new Vector2(.5f, item.IsAlly ? .475f : .68f), new Vector2((seat - 3) * 190, 0),
                        new Vector2(175, 190), delegate { }, OccultTheme.Ink, 18);
                    button.interactable = false;
                    CardFaceView.ApplyCreature(button, item.Creature, !item.IsAlly);
                    _temporary.Add(button.gameObject);
                    _views[item.TargetId] = new View { Button = button, Seat = seat, Ally = item.IsAlly };
                    moving = (RectTransform)button.transform; from = to = moving.anchoredPosition;
                    fading = button.gameObject.AddComponent<CanvasGroup>(); fading.blocksRaycasts = false;
                    target = Position(moving);
                    NumberAt(target, "ПРИКЛИКАННЯ", new Color(.45f, .95f, .78f), 22);
                }
                else if (item.Kind == BattleFeedbackKind.Death && _views.TryGetValue(item.TargetId, out View victim))
                {
                    moving = (RectTransform)victim.Button.transform; from = moving.anchoredPosition; to = from + Vector2.down * 32;
                    fading = victim.Button.GetComponent<CanvasGroup>();
                    if (fading == null) fading = victim.Button.gameObject.AddComponent<CanvasGroup>();
                }
                else if (item.Kind == BattleFeedbackKind.Draw || item.Kind == BattleFeedbackKind.Discard)
                {
                    if (item.Kind == BattleFeedbackKind.Discard)
                        for (int i = 0; i < _oldHand.Count; i++)
                        {
                            if (_oldHand[i] == null || !_oldHand[i].gameObject.activeInHierarchy) continue;
                            var ghost = RuntimeUIFactory.CreatePanel("Discarded Card", _layer, OccultTheme.Ink);
                            _temporary.Add(ghost);
                            var rect = (RectTransform)ghost.transform;
                            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                            rect.sizeDelta = new Vector2(205, 238);
                            CardFaceView.BuildCard(rect, _oldCards[i], false);
                            ghost.AddComponent<CanvasGroup>().blocksRaycasts = false;
                            discarded.Add(rect); discardOrigins.Add(Position((RectTransform)_oldHand[i].transform));
                            _oldHand[i].gameObject.SetActive(false);
                        }
                    NumberAt(new Vector2(item.Kind == BattleFeedbackKind.Draw ? -700 : 700, -400),
                        (item.Kind == BattleFeedbackKind.Draw ? "ДОБІР +" : "СКИД ") + item.Amount, OccultTheme.Paper, 24);
                }
                else
                {
                    UpdateStats(item);
                    Color color = item.Kind == BattleFeedbackKind.Heal ? new Color(.40f, 1, .58f)
                        : item.Kind == BattleFeedbackKind.Damage && item.HealthChange < 0 ? new Color(1, .38f, .35f)
                        : item.Kind == BattleFeedbackKind.Stats ? new Color(.87f, .67f, 1) : new Color(.45f, .78f, 1);
                    string value = item.HealthChange != 0 ? Signed(item.HealthChange) + " ОЗ" : "";
                    if (item.BlockChange != 0) value += (value.Length > 0 ? "  " : "") + Signed(item.BlockChange) + " БЛОК";
                    if (item.Kind == BattleFeedbackKind.Stats && value.Length == 0) value = "ЕФЕКТ";
                    if (value.Length > 0)
                    {
                        NumberAt(item.TargetId == 0 && _hud != null ? target + Vector2.right * 130 : target, value, color, 28);
                        flash = FlashAt(item.TargetId, color);
                        if (item.Kind == BattleFeedbackKind.Damage)
                        {
                            shaken = item.TargetId == 0 ? _witch.rectTransform
                                : _views.TryGetValue(item.TargetId, out View hit) ? (RectTransform)hit.Button.transform : null;
                            if (shaken != null) shakeOrigin = shaken.anchoredPosition;
                        }
                    }
                }
                if (item.Kind == BattleFeedbackKind.Summon || item.Kind == BattleFeedbackKind.Death || item.Kind == BattleFeedbackKind.Stats)
                {
                    Color color = item.Kind == BattleFeedbackKind.Death ? OccultTheme.Muted : new Color(.55f, .85f, .75f);
                    for (int i = 0; i < 8; i++)
                    {
                        var mote = new GameObject("Ritual Ember", typeof(Image));
                        mote.transform.SetParent(_layer, false); _temporary.Add(mote);
                        var rect = (RectTransform)mote.transform;
                        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(5, 5);
                        rect.localRotation = Quaternion.Euler(0, 0, 45);
                        var image = mote.GetComponent<Image>(); image.raycastTarget = false; image.color = color;
                        motes.Add(rect);
                    }
                }
                if (moving != null) baseScale = moving.localScale;
                float duration = Duration(item.Kind) * pace;
                for (float t = 0; t < 1; t += StepDelta / Mathf.Max(.01f, duration))
                {
                    float smooth = Mathf.SmoothStep(0, 1, t);
                    if (shaken != null) shaken.anchoredPosition = shakeOrigin + Vector2.right * (Mathf.Sin(t * 35) * 5 * (1 - t));
                    for (int i = 0; i < motes.Count; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        motes[i].anchoredPosition = target + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (20 + t * 80);
                        Image image = motes[i].GetComponent<Image>(); Color color = image.color; color.a = 1 - t; image.color = color;
                    }
                    for (int i = 0; i < discarded.Count; i++)
                    {
                        discarded[i].anchoredPosition = Vector2.Lerp(discardOrigins[i], new Vector2(700, -430), smooth);
                        discarded[i].localScale = Vector3.one * (1 - .35f * smooth);
                        discarded[i].GetComponent<CanvasGroup>().alpha = 1 - smooth;
                    }
                    if (moving != null)
                    {
                        if (item.Kind == BattleFeedbackKind.CardPlayed)
                        {
                            moving.anchoredPosition = t < .55f ? Vector2.Lerp(from, new Vector2(0, -70), smooth / .575f)
                                : Vector2.Lerp(new Vector2(0, -70), to, (t - .55f) / .45f);
                            moving.localScale = Vector3.one * (1 + .12f * Mathf.Sin(t * Mathf.PI));
                            fading.alpha = t < .55f ? 1 : 1 - (t - .55f) / .45f;
                        }
                        else if (item.Kind == BattleFeedbackKind.Attack)
                            moving.anchoredPosition = Vector2.Lerp(from, to, Mathf.Sin(t * Mathf.PI));
                        else if (item.Kind == BattleFeedbackKind.Summon)
                        { moving.localScale = Vector3.one * Mathf.Lerp(.65f, 1, smooth); fading.alpha = smooth; }
                        else if (item.Kind == BattleFeedbackKind.Death)
                        { moving.anchoredPosition = Vector2.Lerp(from, to, smooth); moving.localScale = baseScale * (1 - .2f * smooth); fading.alpha = 1 - smooth; }
                    }
                    if (flash != null) flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, .5f * Mathf.Sin(t * Mathf.PI));
                    AdvanceNumbers(StepDelta);
                    yield return null;
                }
                if (moving != null && item.Kind == BattleFeedbackKind.Attack) moving.anchoredPosition = from;
                if (shaken != null) shaken.anchoredPosition = shakeOrigin;
                foreach (RectTransform mote in motes) mote.gameObject.SetActive(false);
                if (moving != null && item.Kind == BattleFeedbackKind.Summon) { moving.localScale = Vector3.one; fading.alpha = 1; }
                if (item.Kind == BattleFeedbackKind.Death)
                {
                    if (moving != null) moving.gameObject.SetActive(false);
                    _views.Remove(item.TargetId);
                }
                if (item.Kind == BattleFeedbackKind.CardPlayed && moving != null) moving.gameObject.SetActive(false);
                foreach (RectTransform rect in discarded) rect.gameObject.SetActive(false);
                if (flash != null) Destroy(flash.gameObject);
            }
            for (float time = 0; time < .3f; time += StepDelta) { AdvanceNumbers(StepDelta); yield return null; }
            ClearEffects();
        }

        private static float Duration(BattleFeedbackKind kind) => kind == BattleFeedbackKind.CardPlayed ? .28f
            : kind == BattleFeedbackKind.Attack || kind == BattleFeedbackKind.Discard ? .22f
            : kind == BattleFeedbackKind.Summon || kind == BattleFeedbackKind.Death ? .16f : .10f;

        public IEnumerator DealHand(IReadOnlyList<Button> hand)
        {
            var positions = new List<Vector2>();
            var groups = new List<CanvasGroup>();
            foreach (Button button in hand)
            {
                positions.Add(((RectTransform)button.transform).anchoredPosition);
                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
                groups.Add(group);
            }
            for (float t = 0; t < .36f; t += StepDelta)
            {
                for (int i = 0; i < hand.Count; i++)
                {
                    float progress = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - i * .015f) / .18f));
                    ((RectTransform)hand[i].transform).anchoredPosition = positions[i] + Vector2.down * (24 * (1 - progress));
                    groups[i].alpha = progress;
                }
                yield return null;
            }
            for (int i = 0; i < hand.Count; i++)
            { ((RectTransform)hand[i].transform).anchoredPosition = positions[i]; groups[i].alpha = 1; }
        }
        private static string Signed(int amount) => amount > 0 ? "+" + amount : "−" + Math.Abs((long)amount);
        private Vector2 TargetPosition(int id) => id == 0 ? (Vector2)_canvas.InverseTransformPoint(_witch.rectTransform.TransformPoint(_witch.rectTransform.rect.center))
            : _views.TryGetValue(id, out View view) ? Position((RectTransform)view.Button.transform) : Vector2.zero;
        private int FreeSeat(bool ally)
        {
            for (int seat = 0; seat < BattleModel.MaxCreaturesPerSide; seat++)
            {
                bool used = false;
                foreach (View view in _views.Values) used |= view.Ally == ally && view.Seat == seat;
                if (!used) return seat;
            }
            return 0;
        }
        private void UpdateStats(BattleFeedbackEvent item)
        {
            if (item.TargetId == 0)
            {
                _shownHealth += item.HealthChange; _shownBlock += item.BlockChange;
                string[] lines = _witch.text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("Здоров’я:")) lines[i] = "Здоров’я: " + _shownHealth + "/" + _maxHealth;
                    if (lines[i].StartsWith("Блок:")) lines[i] = "Блок: " + _shownBlock;
                }
                _witch.text = string.Join("\n", lines);
                if (_hud != null) _hud.SetHealth(_shownHealth, _maxHealth);
                return;
            }
            if (item.Creature == null || !_views.TryGetValue(item.TargetId, out View view)) return;
            Transform stats = view.Button.transform.Find("Creature Stats");
            if (stats != null) stats.GetComponent<Text>().text = item.Creature.Attack + " АТК     " + item.Creature.Health + "/" + item.Creature.MaxHealth + " ОЗ";
            Transform defence = view.Button.transform.Find("Creature Defence");
            if (defence != null) defence.GetComponent<Text>().text = "Блок " + item.Creature.Block + " • Статуси " + item.Creature.Statuses.Count;
        }
        private Image FlashAt(int id, Color color)
        {
            RectTransform parent = id == 0 ? _witch.rectTransform : _views.TryGetValue(id, out View view) ? (RectTransform)view.Button.transform : null;
            if (parent == null) return null;
            var go = RuntimeUIFactory.CreatePanel("Impact Flash", parent, new Color(color.r, color.g, color.b, 0));
            _temporary.Add(go); var image = go.GetComponent<Image>(); image.raycastTarget = false;
            BattleFrameStyle.Soften(image, 18); return image;
        }
        private void NumberAt(Vector2 position, string value, Color color, int size)
        {
            Text text = RuntimeUIFactory.CreateLabel("Combat Number", value, _layer, new Vector2(.5f, .5f), position,
                new Vector2(340, 60), size, TextAnchor.MiddleCenter);
            text.color = color; text.fontStyle = FontStyle.Bold;
            var outline = text.gameObject.AddComponent<Outline>(); outline.effectColor = Color.black; outline.effectDistance = new Vector2(1, -1);
            _numbers.Add(new Number { Text = text, Origin = position });
        }
        private void AdvanceNumbers(float delta)
        {
            foreach (Number item in _numbers)
            {
                if (item.Text == null) continue;
                item.Age += delta;
                Vector2 position = item.Origin + Vector2.up * (item.Age * 80);
                position.y = Mathf.Min(position.y, _canvas.rect.yMax - 46);
                item.Text.rectTransform.anchoredPosition = position;
                Color color = item.Text.color; color.a = Mathf.Clamp01(1.3f - item.Age * 1.8f); item.Text.color = color;
            }
        }
        public void ClearEffects()
        {
            foreach (Number item in _numbers) if (item.Text != null) { item.Text.gameObject.SetActive(false); Destroy(item.Text.gameObject); }
            foreach (GameObject item in _temporary) if (item != null) { item.SetActive(false); Destroy(item); }
            _numbers.Clear(); _temporary.Clear();
            if (_witch != null) { _witch.color = _witchColor; _witch.rectTransform.anchoredPosition = _witchOrigin; }
        }
        private void OnDisable() { StopAllCoroutines(); ClearEffects(); }
    }
}
