using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Presentation palette and small reusable decorations for the occult UI.</summary>
    public static class OccultTheme
    {
        public static readonly Color Ink = new Color(0.055f, 0.045f, 0.045f);
        public static readonly Color Paper = new Color(0.92f, 0.87f, 0.75f);
        public static readonly Color Gold = new Color(0.69f, 0.53f, 0.31f);
        public static readonly Color Muted = new Color(0.64f, 0.59f, 0.50f);
        public static readonly Color Burgundy = new Color(0.28f, 0.10f, 0.12f);

        /// <summary>Adds an inset, non-interactive frame without affecting layout or raycasts.</summary>
        public static void Frame(RectTransform parent, Color color, float inset = 0f)
        {
            if (BattleFrameStyle.AppliesTo(parent)) { BattleFrameStyle.Frame(parent, color, inset); return; }
            Edge(parent, "Top Border", color, new Vector2(0, 1), Vector2.one,
                new Vector2(inset, -inset - 2), new Vector2(-inset, -inset));
            Edge(parent, "Bottom Border", color, Vector2.zero, new Vector2(1, 0),
                new Vector2(inset, inset), new Vector2(-inset, inset + 2));
            Edge(parent, "Left Border", color, Vector2.zero, new Vector2(0, 1),
                new Vector2(inset, inset), new Vector2(inset + 2, -inset));
            Edge(parent, "Right Border", color, new Vector2(1, 0), Vector2.one,
                new Vector2(-inset - 2, inset), new Vector2(-inset, -inset));
        }

        private static void Edge(Transform parent, string name, Color color, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            var image = go.GetComponent<Image>();
            image.color = color; image.raycastTarget = false;
        }

        /// <summary>Applies menu styling; card rarity colors elsewhere are left to their views.</summary>
        public static void MenuButton(Button button, bool primary = false)
        {
            Color normal = primary ? Burgundy : new Color(0.075f, 0.060f, 0.053f, 0.94f);
            button.image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Gold, 0.30f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = Color.Lerp(normal, Gold, 0.48f);
            colors.disabledColor = new Color(0.08f, 0.07f, 0.06f, 0.45f);
            colors.fadeDuration = 0.14f;
            button.colors = colors;
            Frame((RectTransform)button.transform, Gold, 0);
            Text label = button.GetComponentInChildren<Text>();
            label.color = Paper;
            label.rectTransform.offsetMin = new Vector2(20, 6);
            label.rectTransform.offsetMax = new Vector2(-20, -6);
        }
    }
}
