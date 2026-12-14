using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// リザルト表示中、専用の通常コメントを実時間で投稿する。
/// </summary>
[DisallowMultipleComponent]
public sealed class ResultCommentFeed : MonoBehaviour
{
    [SerializeField] private StreamingCommentList commentList;

    [Header("リザルトコメント")]
    [SerializeField, Min(0.1f)] private float interval = 1.2f;
    [SerializeField] private string[] messages =
    {
        "GG", "gg", "乙", "おつ",
        "おつかれさま！", "いい試合だった", "ナイスファイト！", "88888",
        "もう一戦！", "おつぱっち！", "アツかった！", "アンコール！",
        "勝負あり", "惜しい", "面白かった", "ありゃま",
        "ばたんきゅー", "完璧", "おつー", "おつおつ",
        "対あり！", "おめでとう！", "ナイスGG", "うおおお！",
        "つよい", "うまかったなー", "次こそ勝とう！", "リベンジだ！",
        "どっちもナイス！", "見応えあった", "いい勝負だった", "大満足",
        "次も楽しみ！"
    };

    private Coroutine playback;

    private void OnEnable()
    {
        if (commentList == null)
        {
            Debug.LogWarning("Comment Listを設定してください。", this);
            return;
        }

        var candidates = new List<string>();
        if (messages != null)
        {
            foreach (string message in messages)
                if (!string.IsNullOrWhiteSpace(message) && !candidates.Contains(message))
                    candidates.Add(message);
        }

        if (candidates.Count > 0)
            playback = StartCoroutine(ShowComments(candidates));
    }

    private void OnDisable()
    {
        if (playback != null)
            StopCoroutine(playback);
        playback = null;
    }

    private IEnumerator ShowComments(List<string> candidates)
    {
        int previous = -1;
        while (true)
        {
            int index;
            if (previous >= 0 && candidates.Count > 1)
            {
                index = Random.Range(0, candidates.Count - 1);
                if (index >= previous)
                    index++;
            }
            else
            {
                index = Random.Range(0, candidates.Count);
            }

            commentList.AddComment(candidates[index]);
            previous = index;
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, interval));
        }
    }
}
