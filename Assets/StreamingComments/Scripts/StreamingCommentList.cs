using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// コメントを下に追加し、上限を超えたら古い行から取り除く。
/// 何を、いつ表示するかは呼び出し元が決める。
/// </summary>
public class StreamingCommentList : MonoBehaviour
{
    [SerializeField] private RectTransform commentContent;
    [SerializeField] private GameObject commentRowPrefab;

    [Tooltip("残しておくコメントの最大件数。")]
    [SerializeField, Min(1)] private int maxVisibleComments = 6;

    // 先に追加した行を先に取り出せるよう、追加順に保存する。
    private readonly Queue<GameObject> rows = new Queue<GameObject>();

    public void AddComment(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (commentContent == null || commentRowPrefab == null)
        {
            Debug.LogError("Comment ContentとComment Row Prefabを設定してください。", this);
            return;
        }

        // Prefabの直下にあるMessageTextへ、受け取った文章を設定する。
        Transform messageObject = commentRowPrefab.transform.Find("MessageText");
        if (messageObject == null || !messageObject.TryGetComponent<TMP_Text>(out _))
        {
            Debug.LogError("CommentRow PrefabにMessageTextが見つかりません。", this);
            return;
        }

        GameObject row = Instantiate(commentRowPrefab, commentContent, false);
        row.transform.Find("MessageText").GetComponent<TMP_Text>().text = message;
        rows.Enqueue(row);

        // Destroyはフレームの終わりに行われるので、先に表示を止める。
        while (rows.Count > Mathf.Max(1, maxVisibleComments))
        {
            GameObject oldestRow = rows.Dequeue();
            oldestRow.SetActive(false);
            Destroy(oldestRow);
        }
    }
}