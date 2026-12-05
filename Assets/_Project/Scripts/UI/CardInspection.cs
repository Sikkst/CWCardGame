using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Non-blocking, enlarged card details on hover or keyboard focus, including unplayable cards.</summary>
    public sealed class CardInspection : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private CardDefinition _card;
        private CreatureState _creature;
        private bool _enemy;
        private GameObject _preview;
        private bool _hover;
        private bool _focus;
        private bool _suppressed;
        public void SetSuppressed(bool value) { _suppressed = value; if (value) { _hover = _focus = false; Hide(); } }

        public void Bind(CardDefinition card) => _card = card;
        public void Bind(CreatureState creature, bool enemy) { _creature = creature; _enemy = enemy; }
        public void OnPointerEnter(PointerEventData data) { _hover = true; Show(); }
        public void OnPointerExit(PointerEventData data) { _hover = false; HideIfUnfocused(); }
        public void OnSelect(BaseEventData data) { _focus = true; Show(); }
        public void OnDeselect(BaseEventData data) { _focus = false; HideIfUnfocused(); }

        private void Show()
        {
            if (_suppressed || _preview != null || (_card == null && _creature == null)) return;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            _preview = RuntimeUIFactory.CreatePanel("Card Inspection", canvas.transform, OccultTheme.Ink);
            _preview.GetComponent<Image>().raycastTarget = false;
            var rect = (RectTransform)_preview.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-18, -120);
            rect.sizeDelta = new Vector2(370, _card != null ? 650 : 850);
            if (_card != null) CardFaceView.BuildCard(rect, _card, true);
            else CardFaceView.BuildCreatureDetails(rect, _creature, _enemy);
        }

        private void HideIfUnfocused() { if (!_hover && !_focus) Hide(); }
        private void Hide()
        {
            if (_preview == null) return;
            _preview.SetActive(false);
            if (Application.isPlaying) Destroy(_preview); else DestroyImmediate(_preview);
            _preview = null;
        }
        private void OnDisable() { _hover = _focus = false; Hide(); }
        private void OnDestroy() => Hide();
    }
}
