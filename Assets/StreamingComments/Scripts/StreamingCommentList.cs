using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 通常コメントと赤スパを同じ一覧に追加し、古い行から取り除く。
/// 表示する内容やタイミングは呼び出し元が決める。
/// </summary>
public class StreamingCommentList : MonoBehaviour
{
    [SerializeField] private RectTransform commentContent;
    [SerializeField] private GameObject commentRowPrefab;
    [SerializeField] private GameObject superChatRowPrefab;

    [Tooltip("通常コメントと赤スパを合わせて保持する最大件数。")]
    [SerializeField, Min(1)] private int maxVisibleComments = 6;

    // 種類に関係なく、追加した順番で管理する。
    private readonly Queue<GameObject> rows = new Queue<GameObject>();

    public void AddComment(string message)
    {
        AddRow(commentRowPrefab, "MessageText", message);
    }

    public void AddSuperChat(string message)
    {
        AddRow(superChatRowPrefab, "SuperChatBody/MessageText", message);
    }

    private void AddRow(GameObject prefab, string messagePath, string message)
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

        // 通常行と赤スパ行では、本文がある階層が違う。
        Transform messageObject = prefab.transform.Find(messagePath);
        if (messageObject == null || !messageObject.TryGetComponent<TMP_Text>(out _))
        {
            Debug.LogError($"{prefab.name}に本文「{messagePath}」が見つかりません。", this);
            return;
        }

        GameObject row = Instantiate(prefab, commentContent, false);
        row.transform.Find(messagePath).GetComponent<TMP_Text>().text = message;
        rows.Enqueue(row);

        while (rows.Count > Mathf.Max(1, maxVisibleComments))
        {
            GameObject oldestRow = rows.Dequeue();
            if (oldestRow != null)
            {
                // Destroyを待たずに、レイアウトから外す。
                oldestRow.SetActive(false);
                Destroy(oldestRow);
            }
        }
    }
}