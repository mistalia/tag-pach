using UnityEngine;
using static Joycon;

public class TurnFieldEventState : TurnBaseState
{
    private bool eventStarted;
    private bool isWaitingForWinSequence;

    public override void Enter(TurnManager manager)
    {
        isWaitingForWinSequence = false;
        eventStarted = false;

        FieldEventManager eventManager = FieldEventManager.Instance;

        FieldRotationType? debugType = manager.ConsumeDebugFieldEventRequest();

        if (eventManager == null)
        {
            return;
        }

        manager.GetAttackPlayer().SetCanPlaceStone(false);


        // デバッグイベント
        if (debugType.HasValue)
        {
            eventStarted = eventManager.ForceStartEvent(debugType.Value);
        }
        // 通常のターンイベント
        else
        {
            eventStarted = eventManager.StartTurnEvent(manager.GetTurnCount());
        }

    }

    public override void UpdateState(TurnManager manager)
    {
        if (isWaitingForWinSequence)
            return;

        FieldEventManager eventManager = FieldEventManager.Instance;

        // イベントが開始できなければ通常ターンへ
        if (!eventStarted || eventManager == null)
        {
            manager.ChangeState(TurnStateType.Playing);
            return;
        }

        // 演出が終了するまで待機
        if (eventManager.IsEventPlaying)
        {
            return;
        }

        // 回転後の勝利判定
        int matchCount = MatchStorage.Instance.GetMatchCount();
        if (matchCount > 0)
        {
            MatchStorage.Instance.SortMatchData();
        }
        for (int i = 0; i < matchCount; i++)
        {
            MatchData matchData = MatchStorage.Instance.PopMatchData();
            int num = matchData.Num;
            num = Mathf.Clamp(num, 0, 6);
            switch (num)
            {
                //6以上
                case 6:
                    // 6ライン以上
                    Debug.Log($"6ライン以上を検知(所有者:{matchData.Owner}): 起点位置:{matchData.Coordinate} / ライン方向{matchData.Direction}]");
                    manager.SetBattleWinner(matchData.Owner);
                    StartWinSequence(manager, matchData);
                    return;

                case 5:
                    // 5ライン
                    Debug.Log($"5ラインを検知(所有者:{matchData.Owner}): 起点位置:{matchData.Coordinate} / ライン方向{matchData.Direction}]");
                    manager.SetBattleWinner(matchData.Owner);
                    StartWinSequence(manager, matchData);
                    return;

                case 4:
                    // 4ライン
                    Debug.Log($"4ラインを検知(所有者:{matchData.Owner}): 起点位置:{matchData.Coordinate} / ライン方向{matchData.Direction}]");
                    break;

                case 3:
                    // 3ライン
                    Debug.Log($"3ラインを検知(所有者:{matchData.Owner}): 起点位置:{matchData.Coordinate} / ライン方向{matchData.Direction}]");
                    break;
            }
        }
        MatchStorage.Instance.ClearMatchData();

        manager.ChangeState(TurnStateType.Playing);
    }

    public override void Exit(TurnManager manager)
    {
        manager.GetAttackPlayer().SetCanPlaceStone(true);
    }

    private void StartWinSequence(TurnManager manager, MatchData matchData)
    {
        WinCameraSequence winCameraSequence = Object.FindAnyObjectByType<WinCameraSequence>();

        if (winCameraSequence == null || !winCameraSequence.StartSequence(matchData, () =>
        {
            if (manager.GetCurrentStateType() == TurnStateType.FieldEvent)
                manager.ChangeState(TurnStateType.Result);
        }))
        {
            manager.ChangeState(TurnStateType.Result);
            return;
        }

        isWaitingForWinSequence = true;
    }
}
