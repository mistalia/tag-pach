using UnityEngine;
using UnityEngine.SceneManagement;

public class TurnEndState : TurnBaseState
{
    private bool isWaitingForWinSequence;

    private bool isDebugRemove;
    private bool isWaitingForRemoveWarning;
    private float removeWarningTimer;

    private const float DebugRemoveWarningDuration = 1.0f;

    public override void Enter(TurnManager manager)
    {
        isWaitingForWinSequence = false;

        isWaitingForRemoveWarning = false;
        removeWarningTimer = 0.0f;

        isDebugRemove = manager.ConsumeDebugRemoveRequest();

        // デバッグ用ランダム削除
        if (isDebugRemove)
        {
            Player attackPlayer = manager.GetAttackPlayer();

            if (attackPlayer != null)
            {
                attackPlayer.SetCanPlaceStone(false);
            }

            if (WarningEvent.Instance != null)
            {
                WarningEvent.Instance.SetWarningEventActive(true);
            }

            removeWarningTimer = DebugRemoveWarningDuration;
            isWaitingForRemoveWarning = true;

            return;
        }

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

                    if(RandomRemoveEvent.Instance != null)
                    {
                        RandomRemoveEvent.Instance.IncreaseEventProbability();
                        RandomRemoveEvent.Instance.ExecuteRandomRemoveEvent();
                    }
                    break;

                case 3:
                    // 3ライン
                    Debug.Log($"3ラインを検知(所有者:{matchData.Owner}): 起点位置:{matchData.Coordinate} / ライン方向{matchData.Direction}]");
                    break;
            }
        }
        MatchStorage.Instance.ClearMatchData();

        var fieldManager = FieldManager.Instance;
        var capacity = fieldManager.GetFieldTileCount();

        // ランダム削除イベントの実行条件をチェック
        if (fieldManager.GetStoneCount() >= capacity * 0.9f)
        {
            // 石の数がフィールドの90％以上の場合、ランダム削除イベントを実行
            if(RandomRemoveEvent.Instance != null)
            {
                RandomRemoveEvent.Instance.ExecuteSaturationRemoveEvent();
            }
        }

        if(fieldManager.IsRemoveing)
        {
            WarningEvent.Instance.SetWarningEventActive(true);
        }
    }


    public override void UpdateState(TurnManager manager)
    {
        if (isWaitingForWinSequence)
            return;

        // デバッグ用警告演出
        if (isWaitingForRemoveWarning)
        {
            removeWarningTimer -= Time.deltaTime;

            if (removeWarningTimer > 0.0f)
            {
                return;
            }

            isWaitingForRemoveWarning = false;

            // 警告演出終了後に駒削除
            if (RandomRemoveEvent.Instance != null)
            {
                RandomRemoveEvent.Instance.ForceRandomRemoveEvent();
            }

            return;
        }

        // 駒削除完了まで待機
        if (FieldManager.Instance != null &&
            FieldManager.Instance.IsRemoveing)
        {
            return;
        }

        // デバッグイベントの場合は同じターンへ復帰
        if (isDebugRemove)
        {
            manager.ChangeState(TurnStateType.Playing);
            return;
        }

        // 通常のターン終了処理
        manager.ProceedNextTurn();
    }


    public override void Exit(TurnManager manager)
    {
        if(WarningEvent.Instance != null)
            WarningEvent.Instance.SetWarningEventActive(false);

        if (isDebugRemove)
        {
            Player attackPlayer = manager.GetAttackPlayer();

            if (attackPlayer != null)
            {
                attackPlayer.SetCanPlaceStone(true);
            }
        }

        isDebugRemove = false;
        isWaitingForRemoveWarning = false;
        removeWarningTimer = 0.0f;
    }

    // 勝利カメラ演出を開始し、終了後にResultへ移行する
    private void StartWinSequence(TurnManager manager, MatchData matchData)
    {
        WinCameraSequence winCameraSequence = Object.FindAnyObjectByType<WinCameraSequence>();

        if (winCameraSequence == null || !winCameraSequence.StartSequence(matchData, () =>
        {
            if (manager.GetCurrentStateType() == TurnStateType.TurnEnd)
                manager.ChangeState(TurnStateType.Result);
        }))
        {
            manager.ChangeState(TurnStateType.Result);
            return;
        }

        isWaitingForWinSequence = true;
    }
}
