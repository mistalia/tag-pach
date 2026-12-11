using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class TitleSceneWipe : MonoBehaviour
{
    private const float SweepDuration = 0.75f;
    private const float RevealDuration = 0.9f;
    private static readonly float[] EdgeSteps =
    {
        0.10f, -0.04f, 0.05f, -0.16f, 0.02f, 0.12f, -0.03f, -0.14f,
        0.07f, -0.06f, 0.16f, 0.01f, -0.10f, 0.08f, -0.05f
    };

    // 帯の幅を変え、太い塊と細い切れ込みを交互に作る。
    private static readonly int[] StripWidths = { 2, 1, 4, 1, 2, 5, 1, 3, 1, 4, 2, 1, 4, 2, 1 };

    private static readonly Color32 Dark = new Color32(18, 9, 11, 255);
    private static readonly Color32 LogoGreen = new Color32(167, 255, 57, 255);

    public static void Load(string sceneName)
    {
        var overlay = new GameObject(nameof(TitleSceneWipe), typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(overlay);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;

        var wipe = overlay.AddComponent<TitleSceneWipe>();
        wipe.StartCoroutine(wipe.Play(sceneName, (RectTransform)canvas.transform));
    }

    private IEnumerator Play(string sceneName, RectTransform canvas)
    {
        Image blocker = CreateImage("Input Blocker", canvas, Color.clear);
        blocker.raycastTarget = true;
        blocker.rectTransform.anchorMin = Vector2.zero;
        blocker.rectTransform.anchorMax = Vector2.one;
        blocker.rectTransform.sizeDelta = Vector2.zero;

        var surface = new GameObject("Diagonal Strips", typeof(RectTransform)).GetComponent<RectTransform>();
        surface.SetParent(canvas, false);
        surface.localRotation = Quaternion.Euler(0f, 0f, 45f);

        var edges = new RectTransform[EdgeSteps.Length];
        var fills = new RectTransform[EdgeSteps.Length];
        for (int row = 0; row < edges.Length; row++)
            edges[row] = CreateImage("Green Edge", surface, LogoGreen).rectTransform;
        for (int row = 0; row < fills.Length; row++)
            fills[row] = CreateImage("Black Fill", surface, Dark).rectTransform;

        var fragments = new RectTransform[EdgeSteps.Length * 2];
        for (int index = 0; index < fragments.Length; index++)
            fragments[index] = CreateImage("Fragment", surface, index % 2 == 0 ? LogoGreen : Dark).rectTransform;

        yield return Sweep(canvas, edges, fills, fragments, SweepDuration, opening: false);
        yield return SceneManager.LoadSceneAsync(sceneName);
        yield return Sweep(canvas, edges, fills, fragments, RevealDuration, opening: true);
        Destroy(gameObject);
    }

    private static IEnumerator Sweep(RectTransform canvas, RectTransform[] edges, RectTransform[] fills, RectTransform[] fragments, float duration, bool opening)
    {
        int totalWidth = 0;
        foreach (int width in StripWidths)
            totalWidth += width;

        float elapsed = 0f;
        while (true)
        {
            float time = Mathf.Clamp01(elapsed / duration);
            float span = Mathf.Max(1f, canvas.rect.size.magnitude);
            float stripBottom = -span * 0.5f;
            float unit = span / totalWidth;
            for (int row = 0; row < edges.Length; row++)
            {
                float height = unit * StripWidths[row];
                float y = stripBottom + height * 0.5f;
                stripBottom += height;

                int wave = row / 3;
                float direction = wave % 2 == 0 ? 1f : -1f;
                float stagger = wave * 0.055f + (row % 3) * 0.025f;
                float edge = SweepPosition(time, stagger, span) + span * EdgeSteps[row];
                float fill = SweepPosition(time, stagger + 0.15f, span)
                    + span * (EdgeSteps[row] + (opening ? 0.22f : -0.04f));
                fill = opening ? Mathf.Max(fill, edge) : Mathf.Min(fill, edge);

                PlaceStrip(edges[row], edge, span, y, height, opening, direction);
                PlaceStrip(fills[row], fill, span, y, height, opening, direction);

                float edgeSize = unit * (0.45f + (row % 3) * 0.30f);
                float fillSize = unit * (0.30f + (row % 4) * 0.27f);
                if (opening)
                {
                    // 背後のシーンが見えたあとも、破片を少し遅れて流す。
                    float edgeTrail = SweepPosition(time, stagger + 0.18f, span, 0.82f) + span * EdgeSteps[row];
                    float fillTrail = SweepPosition(time, stagger + 0.31f, span, 0.96f) + span * EdgeSteps[row];
                    PlaceFragment(fragments[row * 2], direction * (edgeTrail - span * 0.12f),
                        y - height * 0.30f * time, edgeSize, time);
                    PlaceFragment(fragments[row * 2 + 1], direction * (fillTrail - span * 0.22f),
                        y + height * 0.45f * time, fillSize, time);
                }
                else
                {
                    PlaceFragment(fragments[row * 2], direction * (edge + span * 0.10f),
                        y - height * 0.22f, edgeSize, time);
                    PlaceFragment(fragments[row * 2 + 1], direction * (edge + span * 0.19f),
                        y + height * 0.25f, fillSize, time);
                }
            }

            if (elapsed >= duration)
                yield break;
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
    }

    private static float SweepPosition(float time, float delay, float span, float end = 1f)
    {
        float progress = Mathf.InverseLerp(delay, end, time);
        // 帯は短く加速し、端まで勢いを保って抜ける。
        float travel = progress * progress * (2f - progress);
        return span * Mathf.Lerp(-0.98f, 0.98f, travel);
    }

    private static void PlaceFragment(RectTransform fragment, float x, float y, float size, float time)
    {
        float visibility = time > 0f && time < 1f ? 1f : 0f;
        fragment.anchoredPosition = new Vector2(x, y);
        fragment.sizeDelta = new Vector2(size * 1.7f, size) * visibility;
    }

    private static void PlaceStrip(RectTransform strip, float boundary, float span, float y, float height, bool opening, float direction)
    {
        float fixedEdge = opening ? span : -span;
        boundary = Mathf.Clamp(boundary, -span, span);
        strip.anchoredPosition = new Vector2(direction * (boundary + fixedEdge) * 0.5f, y);
        strip.sizeDelta = new Vector2(Mathf.Abs(boundary - fixedEdge), height + 1f);
    }

    private static Image CreateImage(string name, RectTransform parent, Color color)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
