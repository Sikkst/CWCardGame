using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Cosmetic focus motion and sound; never owns a button's gameplay action.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        private Button _button;
        private MenuAtmosphere _audio;
        private Coroutine _motion;
        private bool _hovered;
        private bool _focused;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _audio = GetComponentInParent<MenuAtmosphere>();
        }

        public void OnPointerEnter(PointerEventData data) { _hovered = true; Focus(); }
        public void OnPointerExit(PointerEventData data) { _hovered = false; Rest(); }
        public void OnSelect(BaseEventData data) { _focused = true; Focus(); }
        public void OnDeselect(BaseEventData data) { _focused = false; Rest(); }
        public void OnPointerDown(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left && _button.IsInteractable())
            { _audio?.PlayClick(); Animate(0.99f); }
        }
        public void OnPointerUp(PointerEventData data) => Rest();
        public void OnSubmit(BaseEventData data)
        {
            if (_button.IsInteractable()) _audio?.PlayClick();
        }

        private void Focus()
        {
            if (!_button.IsInteractable()) return;
            _audio?.PlayHover(); Animate(1.015f);
        }
        private void Rest() => Animate(_button.IsInteractable() && (_hovered || _focused) ? 1.015f : 1);

        private void Animate(float scale)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (_motion != null) StopCoroutine(_motion);
            _motion = StartCoroutine(Move(scale));
        }
        private IEnumerator Move(float scale)
        {
            Vector3 from = transform.localScale;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.12f)
            {
                transform.localScale = Vector3.Lerp(from, Vector3.one * scale, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            transform.localScale = Vector3.one * scale;
            _motion = null;
        }
        private void OnDisable()
        {
            StopAllCoroutines(); _motion = null; _hovered = _focused = false;
            transform.localScale = Vector3.one;
        }
    }
}
