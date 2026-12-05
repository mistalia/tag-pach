using UnityEngine;

public class TurnResultState : TurnBaseState
{
    private bool player1Ready;
    private bool player2Ready;

    private bool resultFinished;
    private bool isUIFinished;

    private bool rematchPreparationStarted;
    private Player winner;
    private GameEndUI gameEndUI;

    private RematchReadyManager rematchReadyManager;
    private ResultProgressPhase progressPhase;

    private int confirmationStartFrame;

    public override void Enter(TurnManager manager)
    {
        player1Ready = false;
        player2Ready = false;
        resultFinished = false;
        isUIFinished = false;

        rematchPreparationStarted = false;
        confirmationStartFrame = 0;

        winner = manager.GetBattleWinner();

        if (winner == null)
        {
            Debug.LogWarning("TurnResultState : Battle Winner が設定されていません。");

            return;
        }

        BattleManager.Instance.SetBattleResult(winner);

        progressPhase = GetInitialProgressPhase();

        manager.GetPlayer1().StartResult();
        manager.GetPlayer2().StartResult();

        // UI取得
        gameEndUI = Object.FindAnyObjectByType<GameEndUI>();

        if (gameEndUI == null)
        {
            Debug.LogWarning("GameEndUIが見つかりません。");

            isUIFinished = true;
            return;
        }

        // ② 更新された勝利数を取得
        int player1Wins = BattleManager.Instance.GetPlayer1Wins();
        int player2Wins = BattleManager.Instance.GetPlayer2Wins();

        // ③ 勝者名を取得
        string winnerName = manager.GetPlayerName(winner);

        // 結果UI表示
        gameEndUI.Show(winner, manager.GetPlayer1(), manager.GetPlayer2(), player1Wins, player2Wins, () => { isUIFinished = true; });
        gameEndUI.SetPlayerConfirmationVisible(progressPhase == ResultProgressPhase.PlayerConfirmation);
    }


    public override void UpdateState(TurnManager manager)
    {        
        FieldManager.Instance.HighlightAllStoneColor();

        if (progressPhase == ResultProgressPhase.RematchPreparation && isUIFinished && !rematchPreparationStarted)
        {
            StartRematchPreparation();
        }

        // 両Playerが確認完了
        if (player1Ready && player2Ready)
        {
            FinishResult();
        }
    }


    public override void Exit(TurnManager manager)
    {
        if (rematchReadyManager != null)
            rematchReadyManager.RematchPreparationCompleted -= HandleRematchPreparationCompleted;

        gameEndUI?.Hide();
        gameEndUI = null;
    }

    private ResultProgressPhase GetInitialProgressPhase()
    {
        BattleManager battleManager = BattleManager.Instance;

        if (battleManager != null && battleManager.GetBattleWinner() != null)
            return ResultProgressPhase.PlayerConfirmation;

        ControllerSessionManager session = ControllerSessionManager.Instance;

        if (session != null && session.BindingMode == ControllerBindingMode.FourControllers)
            return ResultProgressPhase.RematchPreparation;

        return ResultProgressPhase.PlayerConfirmation;
    }

    private void StartRematchPreparation()
    {
        rematchReadyManager = RematchReadyManager.Instance;

        if (rematchReadyManager == null)
        {
            Debug.LogError("[TurnResultState] RematchReadyManagerが存在しません。");
            return;
        }

        rematchPreparationStarted = true;
        rematchReadyManager.RematchPreparationCompleted += HandleRematchPreparationCompleted;

        if (!rematchReadyManager.StartRematchPreparation())
        {
            rematchReadyManager.RematchPreparationCompleted -= HandleRematchPreparationCompleted;
            
            rematchReadyManager = null;
            rematchPreparationStarted = false;
        }
    }

    private void HandleRematchPreparationCompleted()
    {
        CompleteRematchPreparation();
    }

    public void CompleteRematchPreparation()
    {
        if (progressPhase != ResultProgressPhase.RematchPreparation)
            return;

        confirmationStartFrame = Time.frameCount + 1;

        progressPhase = ResultProgressPhase.PlayerConfirmation;

        gameEndUI?.SetPlayerConfirmationVisible(true);
    }

    // ========================================
    // Playerから確認通知
    // ========================================

    public void RequestEnd(Player player, TurnManager manager)
    {
        if (progressPhase != ResultProgressPhase.PlayerConfirmation)
            return;

        if (Time.frameCount < confirmationStartFrame)
            return;

        if (resultFinished)
        {
            return;
        }

        if (player == manager.GetPlayer1())
        {
            gameEndUI.SetPlayerButtonColor(true, 1, player.TeamColor);
            player1Ready = true;
        }
        else if (player == manager.GetPlayer2())
        {
            gameEndUI.SetPlayerButtonColor(true, 2, player.TeamColor);
            player2Ready = true;
        }
    }

    // ========================================
    // Result終了
    // ========================================
    private void FinishResult()
    {
        if (resultFinished)
        {
            return;
        }

        resultFinished = true;
        progressPhase = ResultProgressPhase.Finished;

        RematchReadyView rematchView = Object.FindAnyObjectByType<RematchReadyView>();

        if (rematchView != null)
            rematchView.FinishRematchView();

        // UIを閉じる
        gameEndUI?.Hide();

        BattleManager.Instance.OnBattleFinished();
    }
}