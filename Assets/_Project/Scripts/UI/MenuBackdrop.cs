using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Crops artwork to fill the viewport while preserving its aspect ratio.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class MenuBackdrop : MonoBehaviour
    {
        private void OnRectTransformDimensionsChange()
        {
            var image = GetComponent<RawImage>();
            if (image == null || image.texture == null) return;
            Rect rect = ((RectTransform)transform).rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            float textureAspect = (float)image.texture.width / image.texture.height;
            float screenAspect = rect.width / rect.height;
            if (screenAspect > textureAspect)
            {
                float height = textureAspect / screenAspect;
                image.uvRect = new Rect(0, (1 - height) * 0.5f, 1, height);
            }
            else
            {
                float width = screenAspect / textureAspect;
                // Preserve the intentionally quiet left side used by the menu.
                image.uvRect = new Rect(0, 0, width, 1);
            }
        }
        private void OnEnable() => OnRectTransformDimensionsChange();
    }
}
