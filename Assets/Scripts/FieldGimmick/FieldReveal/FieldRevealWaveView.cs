using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class FieldRevealWaveView : MonoBehaviour
{
    [Header("Wave Settings")]
    [SerializeField] private Color waveColor = Color.cyan;

    [SerializeField, Min(0.01f)]
    private float waveWidth = 0.5f;

    [SerializeField, Range(8, 512)]
    private int segmentCount = 64;

    [Header("Multiple Waves")]
    [SerializeField, Min(1)]
    private int waveCount = 3;

    [SerializeField, Min(0.01f)]
    private float waveInterval = 0.3f;

    public int WaveCount => waveCount;
    public float WaveInterval => waveInterval;

    private LineRenderer line;
    private LineRenderer[] waveLines;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();

        line.useWorldSpace = true;
        line.loop = false;
        line.positionCount = segmentCount;

        line.startWidth = waveWidth;
        line.endWidth = waveWidth;

        line.startColor = waveColor;
        line.endColor = waveColor;

        line.enabled = false;

        waveLines = new LineRenderer[waveCount];

        waveLines[0] = line;

        for (int i = 1; i < waveCount; i++)
        {
            GameObject waveObject = new GameObject($"Wave_{i}");

            waveObject.transform.SetParent(transform, false);

            LineRenderer newLine = waveObject.AddComponent<LineRenderer>();

            newLine.sharedMaterial = line.sharedMaterial;
            newLine.useWorldSpace = true;
            newLine.loop = false;
            newLine.positionCount = segmentCount;

            newLine.startWidth = waveWidth;
            newLine.endWidth = waveWidth;

            newLine.startColor = waveColor;
            newLine.endColor = waveColor;

            newLine.enabled = false;

            waveLines[i] = newLine;
        }
    }

    // Ç∑Ç◊ÇƒÇÃîgÇîÒï\é¶Ç…Ç∑ÇÈ
    public void Hide()
    {
        if (waveLines == null)
            return;

        foreach (LineRenderer waveLine in waveLines)
        {
            if (waveLine != null)
                waveLine.enabled = false;
        }
    }

    // éwíËÇµÇΩîgÇâ~å èÛÇ…ï\é¶Ç∑ÇÈ
    public void ShowWave(int waveIndex, Vector3 center, float radius, float startAngle, float endAngle, Bounds fieldBounds)
    {
        if (waveLines == null || waveIndex < 0 || waveIndex >= waveLines.Length)
            return;

        LineRenderer targetLine = waveLines[waveIndex];

        Vector3[] points = new Vector3[segmentCount];
        int validCount = 0;

        Vector3 previousPoint = Vector3.zero;
        bool hasPreviousPoint = false;

        for (int i = 0; i < segmentCount; i++)
        {
            float t = (float)i / (segmentCount - 1);
            float angle = Mathf.Lerp(startAngle, endAngle, t) * Mathf.Deg2Rad;

            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

            Vector3 point = center + offset;

            bool isInside = point.x >= fieldBounds.min.x &&
                            point.x <= fieldBounds.max.x &&
                            point.z >= fieldBounds.min.z &&
                            point.z <= fieldBounds.max.z;

            if (hasPreviousPoint)
            {
                bool wasInside = previousPoint.x >= fieldBounds.min.x &&
                                 previousPoint.x <= fieldBounds.max.x &&
                                 previousPoint.z >= fieldBounds.min.z &&
                                 previousPoint.z <= fieldBounds.max.z;

                if (wasInside != isInside)
                {
                    Vector3 intersection = GetBoundaryIntersection(previousPoint, point, fieldBounds);

                    points[validCount] = intersection;
                    validCount++;
                }
            }

            if (isInside)
            {
                points[validCount] = point;
                validCount++;
            }

            previousPoint = point;
            hasPreviousPoint = true;
        }

        if (validCount < 2)
        {
            targetLine.enabled = false;
            return;
        }

        targetLine.positionCount = validCount;
        targetLine.SetPositions(points);

        targetLine.enabled = true;
    }

    // ê¸ï™Ç∆ÉtÉBÅ[ÉãÉhã´äEÇÃåì_ÇåvéZÇ∑ÇÈ
    private Vector3 GetBoundaryIntersection(Vector3 start, Vector3 end, Bounds bounds)
    {
        Vector3 direction = end - start;

        float tMin = 0.0f;
        float tMax = 1.0f;

        if (Mathf.Abs(direction.x) > 0.0001f)
        {
            float tx1 = (bounds.min.x - start.x) / direction.x;
            float tx2 = (bounds.max.x - start.x) / direction.x;

            tMin = Mathf.Max(tMin, Mathf.Min(tx1, tx2));
            tMax = Mathf.Min(tMax, Mathf.Max(tx1, tx2));
        }

        if (Mathf.Abs(direction.z) > 0.0001f)
        {
            float tz1 = (bounds.min.z - start.z) / direction.z;
            float tz2 = (bounds.max.z - start.z) / direction.z;

            tMin = Mathf.Max(tMin, Mathf.Min(tz1, tz2));
            tMax = Mathf.Min(tMax, Mathf.Max(tz1, tz2));
        }

        bool startInside = start.x >= bounds.min.x && start.x <= bounds.max.x && start.z >= bounds.min.z && start.z <= bounds.max.z;

        float t = startInside ? tMax : tMin;

        return start + direction * Mathf.Clamp01(t);
    }

    // éwíËÇµÇΩîgÇæÇØÇîÒï\é¶Ç…Ç∑ÇÈ
    public void HideWave(int waveIndex)
    {
        if (waveLines == null || waveIndex < 0 || waveIndex >= waveLines.Length)
            return;

        if (waveLines[waveIndex] != null)
            waveLines[waveIndex].enabled = false;
    }
}