using UnityEngine;

/// <summary>一本の中で終了したターン数を、観客の盛り上がりの仮スコアにする。</summary>
public class StreamingExcitementScore : MonoBehaviour
{
    public int Score { get; private set; }

    private int observedBattle;
    private int lastScoredTurn;

    private void LateUpdate()
    {
        BattleManager battles = BattleManager.Instance;
        TurnManager turns = TurnManager.Instance;
        if (battles == null || turns == null || !turns.IsBattleStarted())
        {
            return;
        }

        int battle = battles.GetBattleCount();
        if (battle != observedBattle)
        {
            observedBattle = battle;
            lastScoredTurn = 0;
            Score = 0;
            Debug.Log($"[盛り上がり] {battle}本目 開始　スコア 0", this);
        }

        int turn = turns.GetTurnCount();
        TurnStateType state = turns.GetCurrentStateType();
        // 手番は1から始まる。終了・決着に入った手番は完了済みに含める。
        int finishedTurns = state == TurnStateType.TurnEnd || state == TurnStateType.Result
            ? turn
            : turn - 1;
        if (finishedTurns > lastScoredTurn)
        {
            int points = finishedTurns - lastScoredTurn;
            lastScoredTurn = finishedTurns;
            AddScore(points, $"{finishedTurns}ターン終了");
        }
    }

    private void AddScore(int points, string reason)
    {
        Score += points;
        Debug.Log($"[盛り上がり] {observedBattle}本目　{reason}　+{points}　スコア {Score}", this);
    }
}
