using System.Collections;
using UnityEngine;

/// <summary>
/// レイアウト確認用に、Inspectorの仮コメントを順番に流す。
/// </summary>
public class StreamingCommentPreview : MonoBehaviour
{
    [SerializeField] private StreamingCommentList commentList;

    [Tooltip("次の仮コメントを追加するまでの秒数。")]
    [SerializeField, Min(0.1f)] private float interval = 2f;

    [Tooltip("オンにすると、通常コメントと赤スパを交互に表示する。")]
    [SerializeField] private bool previewMixedRows;

    [SerializeField]
    private string[] messages =
    {
        "ナイス連携！",
        "がんばれー！",
        "今の連携うまい！ 最後までどちらが勝つか分からなくて楽しみ！",
        "いい試合だ！"
    };

    private Coroutine playback;

    private void OnEnable()
    {
        if (commentList == null || messages == null || messages.Length == 0)
        {
            Debug.LogWarning("Comment Listと仮コメントを設定してください。", this);
            return;
        }

        playback = StartCoroutine(ShowComments());
    }

    private void OnDisable()
    {
        if (playback != null)
        {
            StopCoroutine(playback);
            playback = null;
        }
    }

    private IEnumerator ShowComments()
    {
        int index = 0;

        while (true)
        {
            // 交互表示がオンなら、2件目・4件目を赤スパとして追加する。
            if (previewMixedRows && index % 2 == 1)
            {
                commentList.AddSuperChat(messages[index]);
            }
            else
            {
                commentList.AddComment(messages[index]);
            }

            index = (index + 1) % messages.Length;

            yield return new WaitForSeconds(Mathf.Max(0.1f, interval));
        }
    }
}