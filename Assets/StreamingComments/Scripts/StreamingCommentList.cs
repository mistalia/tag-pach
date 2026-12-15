using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 通常コメントと赤スパを同じ一覧に追加し、古い行から取り除く
/// 表示する内容やタイミングは呼び出し元が決める
/// </summary>
public class StreamingCommentList : MonoBehaviour
{
    [SerializeField] private RectTransform commentContent;
    [SerializeField] private GameObject commentRowPrefab;
    [SerializeField] private GameObject superChatRowPrefab;

    [Tooltip("通常コメントと赤スパを合わせて保持する最大件数。")]
    [SerializeField, Min(1)] private int maxVisibleComments = 6;

    // 種類に関係なく、追加した順番で管理する
    private readonly Queue<GameObject> rows = new Queue<GameObject>();

    [Tooltip("上限を超えた行が上に流れて消えるまでの秒数。")]
    [SerializeField, Min(0f)] private float fadeDuration = 0.25f;

    [Tooltip("時間停止中もスクロール・フェードを進める。")]
    [SerializeField] private bool useUnscaledTime;

    private GameObject leavingRow;
    private CanvasGroup fadingGroup;
    private Vector2 restingPosition;
    private float slideDistance;
    private float elapsed;

    public void AddComment(string message)
    {
        AddRow(commentRowPrefab, "MessageText", message);
    }

    public void AddSuperChat(string message)
    {
        AddRow(superChatRowPrefab, "SuperChatBody/MessageText", message);
    }

    public void AddSuperChat(StreamingSuperChatData.Card card)
    {
        AddRow(superChatRowPrefab, "SuperChatBody/MessageText", card.message, card);
    }

    private void AddRow(GameObject prefab, string messagePath, string message, StreamingSuperChatData.Card card = null)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (commentContent == null || prefab == null)
        {
            Debug.LogError("Comment Contentと、使用する行のPrefabを設定してください。", this);
            return;
        }

        // 通常行と赤スパ行では、本文がある階層が違う
        Transform messageObject = prefab.transform.Find(messagePath);
        if (messageObject == null || !messageObject.TryGetComponent<TMP_Text>(out _))
        {
            Debug.LogError($"{prefab.name}に本文「{messagePath}」が見つかりません。", this);
            return;
        }

        FinishTransition();
        int limit = Mathf.Max(1, maxVisibleComments);
        while (rows.Count > limit)
        {
            RemoveRow(rows.Dequeue());
        }

        bool overflow = rows.Count == limit;
        float oldHeight = 0f;
        bool animate = overflow && isActiveAndEnabled && fadeDuration > 0f;
        if (animate)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(commentContent);
            oldHeight = commentContent.rect.height;
        }

        GameObject row = Instantiate(prefab, commentContent, false);
        row.transform.Find(messagePath).GetComponent<TMP_Text>().text = message;
        if (card != null)
        {
            Transform header = row.transform.Find("SuperChatHeader");
            if (header != null)
            {
                TMP_Text label = header.Find("SuperChatLabel")?.GetComponent<TMP_Text>();
                if (label != null)
                    label.text = $"{card.sender}   ¥{card.amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)}";
                Image icon = header.Find("UserIcon")?.GetComponent<Image>();
                if (icon != null && card.icon != null) icon.sprite = card.icon;
            }
        }
        rows.Enqueue(row);
        if (!overflow) return;

        GameObject oldest = rows.Dequeue();
        if (!animate || oldest == null)
        {
            RemoveRow(oldest);
            return;
        }

        // 下揃えの一覧が伸びる分だけ開始位置を戻し、各行を元の位置から滑らせる
        LayoutRebuilder.ForceRebuildLayoutImmediate(commentContent);
        slideDistance = Mathf.Max(0f, commentContent.rect.height - oldHeight);
        restingPosition = commentContent.anchoredPosition;
        commentContent.anchoredPosition = restingPosition + Vector2.down * slideDistance;
        leavingRow = oldest;
        if (!oldest.TryGetComponent(out fadingGroup))
            fadingGroup = oldest.AddComponent<CanvasGroup>();
        elapsed = 0f;
    }

    private void Update()
    {
        if (leavingRow == null) return;

        elapsed += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        float progress = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
        float remaining = 1f - Mathf.SmoothStep(0f, 1f, progress);
        commentContent.anchoredPosition = restingPosition + Vector2.down * (slideDistance * remaining);
        fadingGroup.alpha = remaining;
        if (progress >= 1f) FinishTransition();
    }

    private void OnDisable()
    {
        FinishTransition();
    }

    private void FinishTransition()
    {
        if (leavingRow == null) return;

        commentContent.anchoredPosition = restingPosition;
        RemoveRow(leavingRow);
        leavingRow = null;
        fadingGroup = null;
    }

    private static void RemoveRow(GameObject row)
    {
        if (row == null) return;
        row.SetActive(false);
        Destroy(row);
    }
}