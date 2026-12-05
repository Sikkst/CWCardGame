using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Rounds an existing Image or RawImage while preserving its cropped UVs and button tint.</summary>
    [DisallowMultipleComponent]
    public sealed class RoundedSurface : BaseMeshEffect
    {
        [SerializeField] private float _radius = 18;
        public void SetRadius(float radius) { _radius = radius; if (graphic != null) graphic.SetVerticesDirty(); }
        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            Rect rect = graphic.rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return;
            var vertex = new UIVertex(); mesh.PopulateUIVertex(ref vertex, 0); Color32 tint = vertex.color;
            Vector2 uvMin = new Vector2(vertex.uv0.x, vertex.uv0.y), uvMax = uvMin;
            for (int i = 1; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i); var uv = new Vector2(vertex.uv0.x, vertex.uv0.y);
                uvMin = Vector2.Min(uvMin, uv); uvMax = Vector2.Max(uvMax, uv);
            }
            mesh.Clear();
            mesh.AddVert(rect.center, tint, (uvMin + uvMax) * .5f);
            float radius = Mathf.Clamp(_radius, 0, Mathf.Min(rect.width, rect.height) * .5f);
            float feather = Mathf.Min(.75f, Mathf.Min(rect.width, rect.height) * .2f);
            for (int ring = 0; ring < 2; ring++)
            {
                Rect bounds = RoundedGeometry.Inset(rect, ring == 0 ? feather : 0);
                Color32 color = tint; if (ring == 1) color.a = 0;
                for (int i = 0; i < RoundedGeometry.Count; i++)
                {
                    Vector2 point = RoundedGeometry.Point(bounds, Mathf.Max(0, radius - (ring == 0 ? feather : 0)), i);
                    Vector2 uv = new Vector2(Mathf.Lerp(uvMin.x, uvMax.x, (point.x - rect.xMin) / rect.width),
                        Mathf.Lerp(uvMin.y, uvMax.y, (point.y - rect.yMin) / rect.height));
                    mesh.AddVert(point, color, uv);
                }
            }
            for (int i = 0; i < RoundedGeometry.Count; i++) mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % RoundedGeometry.Count);
            RoundedGeometry.Connect(mesh, 1, 1 + RoundedGeometry.Count);
        }
    }
}
