using System.Collections;
using UnityEngine;

/// <summary>
/// 通常コメントと赤スパ連投を切り替える。
/// 開始・停止のタイミングは呼び出し元が決める。
/// </summary>
public class StreamingCommentFeed : MonoBehaviour
{
    [SerializeField] private StreamingCommentList commentList;

    [Header("通常コメント")]
    [Tooltip("通常コメントを追加する間隔（秒）。")]
    [SerializeField, Min(0.1f)] private float normalInterval = 2f;

    [SerializeField]
    private string[] normalMessages =
    {
        "いい試合だ！",
        "最後まで分からないぞ",
        "がんばれー！"
    };

    [Header("赤スパ連投")]
    [Tooltip("赤スパを追加する間隔（秒）。")]
    [SerializeField, Min(0.1f)] private float rushInterval = 0.5f;

    [SerializeField]
    private string[] rushMessages =
    {
        "ここアツい！",
        "うおおお！",
        "この展開すごい！"
    };

    private Coroutine playback;
    private bool isRushing;
    private int normalIndex;
    private bool postsStopped;

    public void StopAllPosts()
    {
        postsStopped = true;
        isRushing = false;
        StopPlayback();
    }

    public void ResumeNormalPosts()
    {
        if (!postsStopped)
        {
            return;
        }

        postsStopped = false;
        if (isActiveAndEnabled)
        {
            RestartPlayback();
        }
    }

    private void OnEnable()
    {
        RestartPlayback();
    }

    private void OnDisable()
    {
        StopPlayback();
        isRushing = false;
    }

    // Inspectorのコンポーネントメニューと、ゲーム側のコードから呼べる。
    [ContextMenu("Start Super Chat Rush")]
    public void StartSuperChatRush()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || postsStopped || isRushing)
        {
            return;
        }

        isRushing = true;
        RestartPlayback();
    }

    [ContextMenu("Stop Super Chat Rush")]
    public void StopSuperChatRush()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || !isRushing)
        {
            return;
        }

        isRushing = false;
        RestartPlayback();
    }

    private void RestartPlayback()
    {
        // 切り替え時に、前のモードで待機していたコメントの追加を止める。
        StopPlayback();

        if (postsStopped)
        {
            return;
        }

        if (commentList == null)
        {
            Debug.LogWarning("Comment Listを設定してください。", this);
            return;
        }

        string[] messages = isRushing ? rushMessages : normalMessages;
        if (messages == null || messages.Length == 0)
        {
            return;
        }

        playback = StartCoroutine(ShowComments(messages, isRushing));
    }

    private void StopPlayback()
    {
        if (playback == null)
        {
            return;
        }

        StopCoroutine(playback);
        playback = null;
    }

    private IEnumerator ShowComments(string[] messages, bool rush)
    {
        int rushIndex = 0;

        while (true)
        {
            if (rush)
            {
                commentList.AddSuperChat(messages[rushIndex]);
                rushIndex = (rushIndex + 1) % messages.Length;
            }
            else
            {
                // 連投が終わったら、通常コメントは中断した続きから流す。
                normalIndex %= messages.Length;
                commentList.AddComment(messages[normalIndex]);
                normalIndex = (normalIndex + 1) % messages.Length;
            }

            float interval = rush ? rushInterval : normalInterval;
            yield return new WaitForSeconds(Mathf.Max(0.1f, interval));
        }
    }
}