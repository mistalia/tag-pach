using UnityEngine;
using UnityEngine.UI;

public sealed class TurnTimerGraphic : MaskableGraphic
{
    [SerializeField] private bool warningOutline;

    private float fill = 1f;

    public void SetFill(float ratio)
    {
        if (fill == ratio)
            return;

        fill = ratio;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (warningOutline)
        {
            DrawWarning(mesh, rect);
            return;
        }

        DrawCapsule(mesh, rect.center, rect.width, rect.height, color);
        if (fill > 0f)
            DrawCapsule(mesh, rect.center, rect.width * fill, rect.height, Color.white);
    }

    private static void DrawCapsule(VertexHelper mesh, Vector2 center, float width, float height, Color32 tint)
    {
        const int arcSteps = 12;
        float radius = Mathf.Min(width, height) * 0.5f;
        float straightWidth = width * 0.5f - radius;
        float arcHeight = height * 0.5f;
        int start = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector2.zero);

        for (int side = 0; side < 2; side++)
        {
            float offset = side == 0 ? straightWidth : -straightWidth;
            for (int step = 0; step <= arcSteps; step++)
            {
                float angle = Mathf.PI * (side - 0.5f + (float)step / arcSteps);
                Vector2 point = center + new Vector2(offset + Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * arcHeight);
                mesh.AddVert(point, tint, Vector2.zero);
            }
        }

        int perimeter = 2 * (arcSteps + 1);
        for (int index = 0; index < perimeter; index++)
            mesh.AddTriangle(start, start + (index + 1) % perimeter + 1, start + index + 1);
    }

    private void DrawWarning(VertexHelper mesh, Rect rect)
    {
        // The four corner accents leave gaps at the top, bottom, and both tips.
        for (int side = -1; side <= 1; side += 2)
        {
            for (int vertical = -1; vertical <= 1; vertical += 2)
            {
                Vector2 end = rect.center + new Vector2(rect.width * 0.15f * side, rect.height * 0.5f * vertical);
                Vector2 corner = rect.center + new Vector2(rect.width * 0.36f * side, rect.height * 0.5f * vertical);
                Vector2 tip = rect.center + new Vector2(rect.width * 0.46f * side, rect.height * 0.17f * vertical);
                DrawLine(mesh, end, corner);
                DrawLine(mesh, corner, tip);
            }
        }
    }

    private void DrawLine(VertexHelper mesh, Vector2 from, Vector2 to)
    {
        Vector2 direction = (to - from).normalized;
        Vector2 normal = new Vector2(-direction.y, direction.x) * 2.2f;
        from -= direction * 0.8f;
        to += direction * 0.8f;
        int start = mesh.currentVertCount;
        mesh.AddVert(from - normal, color, Vector2.zero);
        mesh.AddVert(from + normal, color, Vector2.zero);
        mesh.AddVert(to + normal, color, Vector2.zero);
        mesh.AddVert(to - normal, color, Vector2.zero);
        mesh.AddTriangle(start, start + 1, start + 2);
        mesh.AddTriangle(start, start + 2, start + 3);
    }
}
