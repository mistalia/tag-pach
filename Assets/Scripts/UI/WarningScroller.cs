using System.Drawing;
using TMPro;
using UnityEngine;

public class WarningScroller : MonoBehaviour
{
    [SerializeField] private TMP_Text warningText_1;
    [SerializeField] private TMP_Text warningText_2;

    [SerializeField] private string warningMessage = "WARNING: Hacking!!!";

    [SerializeField] private float ScrollSpeed = -128f;
    [SerializeField] private float Gap = 32f;

    private RectTransform bandRect;
    private float segmentWidth;
    private float offset;
    private float previousWidth;
    private bool initialized;


    private void Awake()
    {
        bandRect = GetComponent<RectTransform>();
        previousWidth = -1f;
    }

    private void OnEnable()
    {
        offset = 0f;
    }
    private void LateUpdate()
    {
        if(warningText_1 == null || warningText_2 == null)
        {
            return;
        }

        if(bandRect == null)
        {
            bandRect = this.GetComponent<RectTransform>();
        }

        float width = bandRect.rect.width;

        if(width <= 0f)
        {
            return;
        }

        if(!initialized || width != previousWidth)
        {
            BuildText(width);

            if (!initialized || segmentWidth <= 0f)
                return;
        }

        offset = Mathf.Repeat(offset + (ScrollSpeed * Time.deltaTime), segmentWidth);
        
        warningText_1.rectTransform.anchoredPosition = new Vector2(offset - segmentWidth, 0f);
        warningText_2.rectTransform.anchoredPosition = new Vector2(offset, 0f);

    }

    private void BuildText(float bandWidth)
    {
        ConfigureText(warningText_1);
        ConfigureText(warningText_2);

        string unit = string.IsNullOrEmpty(warningMessage)
            ? "WARNING!!!"
            : warningMessage;

        unit += " ";

        // 1セット分の文字幅を取得
        float unitWidth =
            warningText_1.GetPreferredValues(unit).x;

        if (unitWidth <= 0f)
            return;

        // 必要な繰り返し回数を算出
        int repeatCount =
            Mathf.CeilToInt(bandWidth / unitWidth) + 1;

        // 文字列をまとめて生成
        System.Text.StringBuilder builder =
            new System.Text.StringBuilder();

        for (int i = 0; i < repeatCount; i++)
        {
            builder.Append(unit);
        }

        string content = builder.ToString();

        float textWidth =
            warningText_1.GetPreferredValues(content).x;

        segmentWidth = Mathf.Max(textWidth, bandWidth + Gap);

        warningText_1.text = content;
        warningText_2.text = content;

        warningText_1.rectTransform.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal, segmentWidth);

        warningText_2.rectTransform.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal, segmentWidth);

        offset = 0f;
        previousWidth = bandWidth;
        initialized = true;
    }

    private void ConfigureText(TMP_Text label)
    {
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        RectTransform rect = label.rectTransform;

        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = Vector2.zero;
    }

}
