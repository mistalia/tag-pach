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

    [System.Serializable]
    private class Candidate
    {
        public string message;
        [Min(0)] public int center;
        [Min(1)] public int leftWidth;
        [Min(1)] public int rightWidth;

        public Candidate(string message, int center, int leftWidth, int rightWidth)
        {
            this.message = message;
            this.center = center;
            this.leftWidth = leftWidth;
            this.rightWidth = rightWidth;
        }

        public float Weight(int score)
        {
            if (string.IsNullOrWhiteSpace(message)) return 0f;
            float offset = (float)score - center;
            int width = offset < 0 ? leftWidth : rightWidth;
            return Mathf.Clamp01(1f - Mathf.Abs(offset) / Mathf.Max(1, width));
        }
    }

    [Header("盛り上がりスコア連動")]
    [Tooltip("同じオブジェクトにスコアがある場合、通常コメントを重み付きで抽選する。")]
    [SerializeField] private Candidate[] candidates =
    {
        new Candidate("始まった！", 0, 1, 3),
        new Candidate("どっちが先に仕掛けるかな", 1, 3, 4),
        new Candidate("いい勝負になってきた", 4, 3, 4),
        new Candidate("次の一手が気になる", 5, 3, 4),
        new Candidate("ここ大事だぞ！", 8, 4, 5),
        new Candidate("うおおお！", 10, 4, 6)
    };

    [SerializeField, Min(1)] private int middleScore = 3;
    [SerializeField, Min(2)] private int lateScore = 7;
    [SerializeField, Min(0.1f)] private float middleInterval = 1.5f;
    [SerializeField, Min(0.1f)] private float lateInterval = 1f;
    private StreamingExcitementScore excitement;

    private string PickMessage(int score)
    {
        // 一覧を一巡し、各候補をその重みに比例する確率で選ぶ。
        string selected = null;
        float total = 0f;
        foreach (Candidate candidate in candidates)
        {
            float weight = candidate == null ? 0f : candidate.Weight(score);
            if (weight <= 0f) continue;
            total += weight;
            if (selected == null || Random.value * total < weight)
            {
                selected = candidate.message;
            }
        }
        return selected;
    }

    private IEnumerator ShowScoreComments()
    {
        yield return null;
        while (true)
        {
            int score = excitement.Score;
            // 長期戦でも終盤の候補を使う。実際のスコアはそのまま記録する。
            int peak = Mathf.Max(middleScore + 1, lateScore);
            if (candidates != null)
            {
                foreach (Candidate candidate in candidates)
                {
                    if (candidate != null && !string.IsNullOrWhiteSpace(candidate.message))
                        peak = Mathf.Max(peak, candidate.center);
                }
                string message = PickMessage(Mathf.Min(score, peak));
                if (message != null)
                    commentList.AddComment(message);
                else
                    PostFallback();
            }
            else
            {
                PostFallback();
            }

            float seconds = normalInterval;
            if (score >= Mathf.Max(middleScore + 1, lateScore)) seconds = lateInterval;
            else if (score >= middleScore) seconds = middleInterval;
            yield return new WaitForSeconds(Mathf.Max(0.1f, seconds));
        }
    }

    private void PostFallback()
    {
        if (normalMessages == null || normalMessages.Length == 0) return;
        normalIndex %= normalMessages.Length;
        commentList.AddComment(normalMessages[normalIndex]);
        normalIndex = (normalIndex + 1) % normalMessages.Length;
    }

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
        excitement = GetComponent<StreamingExcitementScore>();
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
        if (!Application.isPlaying || !isActiveAndEnabled || postsStopped || isRushing || excitement != null)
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

        if (excitement != null)
        {
            playback = StartCoroutine(ShowScoreComments());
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