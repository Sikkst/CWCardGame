using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Rounded, engraved battle frames built from UI geometry; keeps existing controls and hit rectangles.</summary>
    public static class BattleFrameStyle
    {
        public static bool AppliesTo(Transform parent) => parent.GetComponentInParent<BattleHud>() != null;

        public static void Soften(Graphic graphic, float radius = -1)
        {
            if (graphic == null || !AppliesTo(graphic.transform)) return;
            var surface = graphic.GetComponent<RoundedSurface>();
            if (surface == null) surface = graphic.gameObject.AddComponent<RoundedSurface>();
            surface.SetRadius(radius < 0 ? Radius(graphic.rectTransform) : radius);
        }

        private static float Radius(RectTransform rect)
        {
            Vector2 size = rect.rect.size;
            if (rect.GetComponent<Button>() != null) return size.y < 110 ? Mathf.Min(28, size.y * .4f) : 18;
            return size.x > 600 ? 32 : Mathf.Min(24, Mathf.Min(size.x, size.y) * .18f);
        }

        public static void Frame(RectTransform parent, Color accent, float inset)
        {
            // One frame per face, even when the menu face is then replaced by a card or pact face.
            Transform old = parent.Find("Rounded Frame");
            RoundedBorder border;
            if (old == null)
            {
                var go = new GameObject("Rounded Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(RoundedBorder));
                go.transform.SetParent(parent, false); border = go.GetComponent<RoundedBorder>();
            }
            else border = old.GetComponent<RoundedBorder>();
            var rect = (RectTransform)border.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset;
            float radius = Radius(parent);
            border.Configure(Mathf.Max(3, radius - inset), new Color(accent.r, accent.g, accent.b, accent.a * .72f),
                parent.rect.width > 400 && parent.rect.height > 110);
            if (inset == 0) Soften(parent.GetComponent<Graphic>(), radius);
        }
    }

    internal static class RoundedGeometry
    {
        internal const int Count = 36;
        internal static Vector2 Point(Rect rect, float radius, int index)
        {
            radius = Mathf.Clamp(radius, 0, Mathf.Min(rect.width, rect.height) * .5f);
            int corner = index / 9; float angle = (corner * 90 + index % 9 * 90f / 8) * Mathf.Deg2Rad;
            Vector2 center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                corner < 2 ? rect.yMax - radius : rect.yMin + radius);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        internal static Rect Inset(Rect rect, float inset) => new Rect(rect.x + inset, rect.y + inset,
            Mathf.Max(0, rect.width - inset * 2), Mathf.Max(0, rect.height - inset * 2));
        internal static void Connect(VertexHelper mesh, int first, int second)
        {
            for (int i = 0; i < Count; i++)
            {
                int next = (i + 1) % Count;
                mesh.AddTriangle(first + i, first + next, second + i);
                mesh.AddTriangle(first + next, second + next, second + i);
            }
        }
    }
}
