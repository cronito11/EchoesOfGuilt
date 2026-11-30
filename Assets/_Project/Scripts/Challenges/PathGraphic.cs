using UnityEngine;
using UnityEngine.UI;

/// <summary>A Canvas graphic drawing the corridor and completed trail, with optional chalk texture.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PathGraphic : MaskableGraphic
{
    [Header("Stroke appearance")]
    [Tooltip("Optional standalone white chalk strip with transparent edges. Wrap Mode: Repeat.")]
    [SerializeField] private Texture2D strokeTexture;
    [SerializeField, Min(1f)] private float textureTileLength = 64f;
    [SerializeField, Min(1f)] private float borderThickness = 4f;
    [SerializeField, Min(1f)] private float trailThickness = 7f;
    [SerializeField] private Color borderColor = new Color32(232, 225, 211, 255);
    [SerializeField] private Color trailColor = new Color32(242, 212, 155, 255);
    [SerializeField] private Color errorColor = new Color32(182, 83, 83, 255);
    private PathGeometry geometry;
    private float progressDistance;
    private bool error;
    public override Texture mainTexture => strokeTexture != null ? strokeTexture : Texture2D.whiteTexture;

    public void SetPath(PathGeometry path)
    {
        geometry = path;
        progressDistance = 0f;
        error = false;
        SetVerticesDirty();
    }
    public void SetProgress(float distance)
    {
        float value = geometry == null ? 0f : Mathf.Clamp(distance, 0f, geometry.Length);
        if (Mathf.Approximately(progressDistance, value)) return;
        progressDistance = value;
        SetVerticesDirty();
    }
    public void SetError(bool value)
    {
        if (error == value) return;
        error = value;
        SetVerticesDirty();
    }
    public void ClearPath()
    {
        geometry = null;
        progressDistance = 0f;
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (geometry == null) return;
        Color stroke = (error ? errorColor : borderColor) * color;
        float distance = 0f;
        for (int i = 0; i < geometry.Border.Length; i++)
        {
            Vector2 a = geometry.Border[i];
            Vector2 b = geometry.Border[(i + 1) % geometry.Border.Length];
            AddStrip(vh, a, b, borderThickness, stroke, distance);
            AddJoin(vh, a, borderThickness * 0.5f, stroke);
            distance += Vector2.Distance(a, b);
        }
        stroke = (error ? errorColor : trailColor) * color;
        for (int i = 0; i < geometry.Points.Length - 1; i++)
        {
            float startDistance = geometry.Distances[i];
            if (progressDistance <= startDistance) break;
            float segmentLength = geometry.Distances[i + 1] - startDistance;
            float t = Mathf.Clamp01((progressDistance - startDistance) / segmentLength);
            Vector2 a = geometry.Points[i];
            Vector2 b = Vector2.Lerp(a, geometry.Points[i + 1], t);
            AddStrip(vh, a, b, trailThickness, stroke, startDistance);
            AddJoin(vh, a, trailThickness * 0.5f, stroke);
            AddJoin(vh, b, trailThickness * 0.5f, stroke);
        }
    }
    private void AddStrip(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint, float distance)
    {
        Vector2 direction = b - a;
        float length = direction.magnitude;
        if (length < 0.001f) return;
        Vector2 normal = new Vector2(-direction.y, direction.x) / length * width * 0.5f;
        float tile = Mathf.Max(1f, textureTileLength);
        float u0 = distance / tile;
        float u1 = (distance + length) / tile;
        int index = vh.currentVertCount;
        vh.AddVert(a - normal, tint, new Vector2(u0, 0f));
        vh.AddVert(a + normal, tint, new Vector2(u0, 1f));
        vh.AddVert(b + normal, tint, new Vector2(u1, 1f));
        vh.AddVert(b - normal, tint, new Vector2(u1, 0f));
        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index, index + 2, index + 3);
    }
    private static void AddJoin(VertexHelper vh, Vector2 center, float radius, Color tint)
    {
        const int sides = 10;
        int index = vh.currentVertCount;
        vh.AddVert(center, tint, new Vector2(0.5f, 0.5f));
        for (int i = 0; i <= sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            vh.AddVert(center + offset * radius, tint, offset * 0.5f + Vector2.one * 0.5f);
            if (i > 0) vh.AddTriangle(index, index + i, index + i + 1);
        }
    }
}
