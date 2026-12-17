using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class WarningEvent : MonoBehaviour
{
    public static WarningEvent Instance { get; private set; }

    [SerializeField] private CanvasGroup warningEventObjTop;
    [SerializeField] private CanvasGroup warningEventObjBottom;
    [SerializeField] private Image warunokoIcon;

    [Header("Warning Event Settings")]
    [SerializeField] private int blinkCount = 2;
    [SerializeField] private float blinkInterval = 0.5f;

    private Coroutine blinkCoroutine;

    void Start()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        SetWarningEventActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetWarningEventActive(bool isActive)
    {
        if (warningEventObjTop != null)
            warningEventObjTop.alpha = isActive ? 1f : 0f;

        if (warningEventObjBottom != null)
            warningEventObjBottom.alpha = isActive ? 1f : 0f;
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        if (warunokoIcon == null)
        {
            return;
        }

        warunokoIcon.gameObject.SetActive(isActive);

        if (isActive)
        {
            blinkCoroutine = StartCoroutine(BlinkIcon());
        }
    }

    private IEnumerator BlinkIcon()
    {
        warunokoIcon.enabled = true;

        for (int i = 0; i < blinkCount; i++)
        {
            // フェードイン
            yield return FadeIcon(0f, 1f);

            // フェードアウト
            yield return FadeIcon(1f, 0f);
        }

        // 指定回数終了後は非表示
        warunokoIcon.gameObject.SetActive(false);
        blinkCoroutine = null;
    }

    private IEnumerator FadeIcon(float startAlpha, float endAlpha)
    {
        float elapsed = 0f;
        Color color = warunokoIcon.color;

        while (elapsed < blinkInterval)
        {
            float t = elapsed / blinkInterval;

            color.a = Mathf.SmoothStep(startAlpha, endAlpha, t);
            warunokoIcon.color = color;

            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        // 最終値を保証
        color.a = endAlpha;
        warunokoIcon.color = color;
    }
}
