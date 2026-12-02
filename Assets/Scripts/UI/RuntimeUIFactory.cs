using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Creates the small runtime UI elements shared by prototype scenes.</summary>
    public static class RuntimeUIFactory
    {
        /// <summary>Creates an overlay canvas and a full-screen background.</summary>
        public static Canvas CreateCanvas(string name, Color backgroundColor)
        {
            GameObject canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            CreatePanel("Background", canvas.transform, backgroundColor);
            return canvas;
        }

        /// <summary>Creates a full-screen image panel.</summary>
        public static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject panel = new GameObject(name, typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        /// <summary>Creates a screen-anchored text label.</summary>
        public static Text CreateLabel(string name, string value, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, int fontSize, TextAnchor alignment)
        {
            GameObject labelObject = new GameObject(name, typeof(Text));
            labelObject.transform.SetParent(parent, false);

            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, 0.5f);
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

        /// <summary>Creates a button with centered text and color states.</summary>
        public static Button CreateButton(string name, string label, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, UnityEngine.Events.UnityAction onClick, Color normalColor, int fontSize)
        {
            GameObject buttonObject = new GameObject(name, typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = buttonObject.GetComponent<Image>();
            // Selectable applies its color block to this image; do not tint it twice.
            image.color = Color.white;
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => SceneFailureHandler.Execute(buttonObject.scene, () => onClick()));

            ColorBlock colors = button.colors;
            colors.normalColor = normalColor;
            colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.22f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.2f);
            colors.disabledColor = new Color(0.2f, 0.22f, 0.25f, 0.75f);
            button.colors = colors;

            Text buttonLabel = CreateLabel("Label", label, buttonObject.transform, new Vector2(0.5f, 0.5f), Vector2.zero,
                Vector2.zero, fontSize, TextAnchor.MiddleCenter);
            buttonLabel.rectTransform.anchorMin = Vector2.zero;
            buttonLabel.rectTransform.anchorMax = Vector2.one;
            buttonLabel.rectTransform.offsetMin = Vector2.zero;
            buttonLabel.rectTransform.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Creates the event system used by UI buttons when one is not present.</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
