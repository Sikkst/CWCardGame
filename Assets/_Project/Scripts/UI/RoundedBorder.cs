using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Soft thin rounded rim with a faint inner engraving and small seal-shaped finials.</summary>
    public sealed class RoundedBorder : MaskableGraphic
    {
        private float _radius;
        private bool _ornament;
        public void Configure(float radius, Color tint, bool ornament)
        {
            _radius = radius; color = tint; _ornament = ornament; raycastTarget = false; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect rect = rectTransform.rect;
            if (rect.width < 4 || rect.height < 4) return;
            Ring(mesh, rect, _radius, 1.6f, color);
            if (_ornament)
            {
                Color faint = color; faint.a *= .22f;
                Ring(mesh, RoundedGeometry.Inset(rect, 4), Mathf.Max(0, _radius - 4), 1.1f, faint);
                Diamond(mesh, new Vector2(rect.center.x, rect.yMax - 1), 4, color);
                Diamond(mesh, new Vector2(rect.center.x, rect.yMin + 1), 3, faint);
            }
        }
        private static void Ring(VertexHelper mesh, Rect rect, float radius, float thickness, Color tint)
        {
            int start = mesh.currentVertCount;
            float[] insets = { 0, .55f, thickness - .55f, thickness };
            for (int ring = 0; ring < 4; ring++)
            {
                Color32 color = tint; if (ring == 0 || ring == 3) color.a = 0;
                for (int i = 0; i < RoundedGeometry.Count; i++)
                    mesh.AddVert(RoundedGeometry.Point(RoundedGeometry.Inset(rect, insets[ring]), Mathf.Max(0, radius - insets[ring]), i), color, Vector2.zero);
            }
            for (int ring = 0; ring < 3; ring++) RoundedGeometry.Connect(mesh, start + ring * RoundedGeometry.Count, start + (ring + 1) * RoundedGeometry.Count);
        }
        private static void Diamond(VertexHelper mesh, Vector2 center, float radius, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center + Vector2.up * radius, color, Vector2.zero);
            mesh.AddVert(center + Vector2.right * radius * 1.5f, color, Vector2.zero);
            mesh.AddVert(center + Vector2.down * radius, color, Vector2.zero);
            mesh.AddVert(center + Vector2.left * radius * 1.5f, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
