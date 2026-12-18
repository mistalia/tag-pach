using UnityEngine;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    // ========================================
    // Turn Settings
    // ========================================
    [Header("Turn Settings")]

    // 1ターンの制限時間
    [Tooltip("1ターンの制限時間")]
    [SerializeField]
    private float turnTimeLimit = 20.0f;

    // 現在のターン数
    private int turnCount = 0;

    // ========================================
    // Player
    // ========================================

    // Player1の参照
    private Player player1;

    // Player2の参照
    private Player player2;

    // 現在Attack側になっているPlayer
    private Player currentAttackPlayer;

    private Player battleWinner;

    // ========================================
    // Turn
    // ========================================

    // 現在のターン残り時間
    private float turnTimer;

    // Battleが開始されているか
    private bool isBattleStarted = false;

    // Battleが一時停止中か
    private bool isBattlePaused = false;

    // 先攻Playerが決定済みかfalseの場合はBattle開始時にランダムで決定する
    private bool hasFirstPlayer = false;

    // ========================================
    // State Machine
    // ========================================

    // 現在のTurn State
    private TurnBaseState currentState;

    // 現在のTurn State種類
    private TurnStateType currentStateType;

    // Battle開始State
    private TurnBattleStartState battleStartState;

    // Turn開始State
    private TurnStartState turnStartState;
    
    private TurnFieldEventState fieldEventState;

    // Player操作中State
    private TurnPlayingState playingState;

    // Turn終了State
    private TurnEndState turnEndState;

    // Battle結果State
    private TurnResultState resultState;

    private bool timerStopped = false;
    public void SetTimerStopped(bool stopped)
    {
        timerStopped = stopped;
    }

    // ========================================
    // Debug Event
    // ========================================

    private bool debugRemoveRequested;

    private FieldRotationType? debugFieldEventType;

    private void Awake()
    {
        // Singleton重複防止
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Turn State生成
        battleStartState = new TurnBattleStartState();
        turnStartState = new TurnStartState();
        fieldEventState = new TurnFieldEventState();
        playingState = new TurnPlayingState();
        turnEndState = new TurnEndState();
        resultState = new TurnResultState();
    }

    private void Update()
    {
        // Battle中ではない
        if (!isBattleStarted)
        {
            return;
        }

        // Battle一時停止中
        if (isBattlePaused)
        {
            return;
        }

        // 現在Stateを更新
        currentState?.UpdateState(this);
    }

    // ========================================
    // Player Register
    // ========================================

    // PlayerをTurnManagerへ登録する
    public void RegisterPlayer(Player player)
    {
        if (player == null)
        {
            Debug.LogWarning("TurnManager : 登録Playerがnullです。");
            return;
        }

        // 登録済みの場合は処理しない
        if (player1 == player || player2 == player)
        {
            return;
        }

        switch (player.PlayerName)
        {
            case "Mag":

                if (player1 != null)
                {
                    Debug.LogWarning("TurnManager : Player1は登録済みです。");
                    return;
                }

                player1 = player;
                break;

            case "Osh":

                if (player2 != null)
                {
                    Debug.LogWarning("TurnManager : Player2は登録済みです。");
                    return;
                }

                player2 = player;
                break;

            default:

                Debug.LogWarning(
                    $"TurnManager : 未対応のPlayerNameです。({player.PlayerName})"
                );
                return;
        }

        // バトル開始条件を確認
        CheckBattleReady();
    }

    // Playerの登録を解除する
    public void UnregisterPlayer(Player player)
    {
        if (player == null)
        {
            return;
        }

        if (player1 == player)
        {
            player1 = null;

            return;
        }

        if (player2 == player)
        {
            player2 = null;
        }
    }

    // ========================================
    // Battle
    // ========================================

    // Playerが2人揃ったか確認する
    private void CheckBattleReady()
    {
        // Battle開始済み
        if (isBattleStarted)
        {
            return;
        }

        // Playerが揃っていない
        if (player1 == null || player2 == null)
        {
            return;
        }

        StartBattle();
    }

    // Battle開始
    private void StartBattle()
    {
        SetAllOutLineVisible(true);

        if (isBattleStarted)
        {
            return;
        }

        // 先攻が外部指定されていなければランダムで決定
        if (!hasFirstPlayer)
        {
            DecideRandomFirstPlayer();
        }
        else
        {
            SetFirstPlayer(currentAttackPlayer);
        }

        turnCount = 1;

        // イベントの実行履歴をリセット
        FieldEventManager.Instance?.ResetTurnEvent();

        isBattleStarted = true;
        isBattlePaused = false;
        hasFirstPlayer = false;

        player1?.ResetStun();
        player2?.ResetStun();

        // BattleStart演出Stateへ
        ChangeState(TurnStateType.BattleStart);
    }

    // Battle終了
    public void EndBattle()
    {
        isBattleStarted = false;
        isBattlePaused = false;

        turnTimer = 0.0f;
    }

    // Battleを一時停止する
    public void PauseBattle()
    {
        if (!isBattleStarted)
        {
            return;
        }

        isBattlePaused = true;
    }

    // Battleの一時停止を解除する
    public void ResumeBattle()
    {
        if (!isBattleStarted)
        {
            return;
        }

        isBattlePaused = false;
    }

    // Battleをリセットする
    public void ResetBattle()
    {
        isBattleStarted = false;
        isBattlePaused = false;

        turnTimer = 0.0f;
        turnCount = 0;

        currentAttackPlayer = null;

        hasFirstPlayer = false;

        battleWinner = null;

        currentState = null;

        debugRemoveRequested = false;
        debugFieldEventType = null;
    }

    public void StartNextBattle(Player firstPlayer)
    {
        // ========================================
        // 前Battle終了
        // ========================================

        ResetBattle();

        // ========================================
        // 先攻設定
        // ========================================

        if (firstPlayer != player1 && firstPlayer != player2) 
        {
            Debug.LogWarning("TurnManager : " + "先攻Playerが不正です。");

            return;
        }

        PlayerSetup playerSetup = FindAnyObjectByType<PlayerSetup>();

        if (playerSetup == null)
        {
            Debug.LogError("[TurnManager] PlayerSetupが見つかりません。");
            return;
        }

        playerSetup.RefreshControllerAssignments();

        SetFirstPlayer(firstPlayer);

        // ========================================
        // 次Battle開始
        // ========================================

        StartBattle();
    }

    // ========================================
    // First Player
    // ========================================

    // ランダムで先攻Playerを決定する
    private void DecideRandomFirstPlayer()
    {
        Player temp =
            Random.Range(0, 2) == 0
                ? player1
                : player2;

        SetCurrentAttackPlayer(temp);

        hasFirstPlayer = true;
    }

    // 外部から先攻Playerを指定するBattle開始前のみ使用可能
    public void SetFirstPlayer(Player player)
    {
        if (isBattleStarted)
        {
            Debug.LogWarning("Battle開始後は先攻Playerを変更できません。");

            return;
        }

        // 登録されているPlayerのみ指定可能
        if (player != player1 && player != player2)
        {
            Debug.LogWarning("TurnManagerに登録されていないPlayerです。");

            return;
        }

        SetCurrentAttackPlayer(player);

        hasFirstPlayer = true;
    }

    // 先攻指定を解除する次回Battle開始時はランダムになる
    public void ClearFirstPlayer()
    {
        if (isBattleStarted)
        {
            return;
        }

        currentAttackPlayer = null;

        hasFirstPlayer = false;
    }

    // ========================================
    // State Machine
    // ========================================

    // TurnManagerのStateを変更する
    public void ChangeState(TurnStateType stateType)
    {
        // 現在State終了
        currentState?.Exit(this);

        // 次Stateを設定
        switch (stateType)
        {
            case TurnStateType.BattleStart:
                currentState = battleStartState;
                break;

            case TurnStateType.TurnStart:
                currentState = turnStartState;
                break;

            case TurnStateType.FieldEvent:
                currentState = fieldEventState;
                break;

            case TurnStateType.Playing:
                currentState = playingState;
                break;

            case TurnStateType.TurnEnd:
                currentState = turnEndState;
                break;

            case TurnStateType.Result:
                currentState = resultState;
                break;
        }

        currentStateType = stateType;

        // 次State開始
        currentState?.Enter(this);
    }

    // ========================================
    // Turn
    // ========================================

    // Turnタイマーを初期化する
    public void ResetTurnTimer()
    {
        turnTimer = turnTimeLimit;
    }

    // Turnタイマーを更新する
    public void UpdateTurnTimer()
    {
        if(timerStopped)
        {
            return;
        }

        turnTimer -= Time.deltaTime;

        if (turnTimer < 0.0f)
        {
            turnTimer = 0.0f;
        }

        TurnUI.Instance.SetTimeText(((int)turnTimer).ToString());
    }

    // Attack側Playerが行動を完了した時に呼ぶ
    public void ConsumeTurn(Player player)
    {
        if (!isBattleStarted)
        {
            return;
        }

        // Playing State以外ではTurn終了しない
        if (currentStateType != TurnStateType.Playing)
        {
            return;
        }

        // Attack側以外からの要求は無視
        if (player != currentAttackPlayer)
        {
            return;
        }

        ChangeState(TurnStateType.TurnEnd);
    }

    // 次のTurnへ進める
    public void NextTurn()
    {
        // TurnManager側のAttack Player交代
        ChangeAttackPlayer();

        // Turn数を増やす
        turnCount++;
    }

    // Attack切り替え
    private void ChangeAttackPlayer()
    {
        if (currentAttackPlayer == player1)
        {
            SetCurrentAttackPlayer(player2);
        }
        else
        {
            SetCurrentAttackPlayer(player1);
        }
    }

    public void ProceedNextTurn()
    {
        // Attack Player交代 + Turn数加算
        NextTurn();

        // 通常のTurn開始
        ChangeState(TurnStateType.TurnStart);
    }

    public void RequestEndResult(Player player)
    {
        if (currentStateType != TurnStateType.Result)
        {
            return;
        }

        if (player == null)
        {
            return;
        }

        resultState.RequestEnd(player, this);
    }

    // ========================================
    // Getter / Check
    // ========================================

    // 現在のTurn Stateを取得する
    public TurnStateType GetCurrentStateType()
    {
        return currentStateType;
    }

    // 現在のTurn残り時間を取得する
    public float GetTurnTimer()
    {
        return turnTimer;
    }

    // Turnタイマーを指定時間に設定する
    public void SetTurnTimer(float time)
    {
        turnTimer = time;
    }

    // 現在のターン数を取得する
    public int GetTurnCount()
    {
        return turnCount;
    }

    // Battle中か
    public bool IsBattleStarted()
    {
        return isBattleStarted;
    }

    // Battleが一時停止中か
    public bool IsBattlePaused()
    {
        return isBattlePaused;
    }

    // 指定PlayerがAttack側か
    public bool IsAttackPlayer(Player player)
    {
        if (!isBattleStarted)
        {
            return false;
        }

        if (currentStateType != TurnStateType.Playing)
        {
            return false;
        }

        return currentAttackPlayer == player;
    }

    // Player1を取得する
    public Player GetPlayer1()
    {
        return player1;
    }

    // Player2を取得する
    public Player GetPlayer2()
    {
        return player2;
    }

    // 現在Attack側のPlayerを取得する
    public Player GetAttackPlayer()
    {
        return currentAttackPlayer;
    }

    // 現在Defend側のPlayerを取得する
    public Player GetDefendPlayer()
    {
        if (currentAttackPlayer == player1)
        {
            return player2;
        }
        if (currentAttackPlayer == player2)
        {
            return player1;
        }
        return null;
    }

    // Debug表示用Player名を取得する
    public string GetPlayerName(Player player)
    {
        if (player == player1)
        {
            return "Player1";
        }

        if (player == player2)
        {
            return "Player2";
        }

        return "None";
    }

    public void SetBattleWinner(Player player)
    {
        battleWinner = player;

        SetAllOutLineVisible(false);
    }

    public Player GetBattleWinner()
    {
        return battleWinner;
    }

    private void SetCurrentAttackPlayer(Player player)
    {
        currentAttackPlayer?.SetCanPlaceStone(false);
        currentAttackPlayer = player;
        currentAttackPlayer.SetCanPlaceStone(true);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool RequestDebugRemoveEvent()
    {
        if (!CanRequestDebugEvent())
            return false;

        if (RandomRemoveEvent.Instance == null ||
            FieldManager.Instance.GetStoneCount() <= 0)
        {
            return false;
        }

        debugRemoveRequested = true;

        ChangeState(TurnStateType.TurnEnd);

        return true;
    }

    public bool RequestDebugFieldEvent(FieldRotationType type)
    {
        if (!CanRequestDebugEvent() ||
            FieldEventManager.Instance == null)
        {
            return false;
        }

        debugFieldEventType = type;

        ChangeState(TurnStateType.FieldEvent);

        return true;
    }

    private bool CanRequestDebugEvent()
    {
        if (FieldRevealEventManager.Instance != null && FieldRevealEventManager.Instance.IsEventPlaying)
            return false;

        if (!GameSystem.IsDebugEventMode ||
            !IsBattleStarted() ||
            IsBattlePaused() ||
            GetCurrentStateType() != TurnStateType.Playing ||
            Time.timeScale <= 0.0f)
        {
            return false;
        }

        // プレイヤーの行動中はイベントを禁止
        Player player1 = GetPlayer1();
        Player player2 = GetPlayer2();

        if (player1 == null || player2 == null)
        {
            return false;
        }

        if (!player1.CanInterruptForEvent() ||
            !player2.CanInterruptForEvent())
        {
            return false;
        }

        if (FieldManager.Instance == null ||
            FieldManager.Instance.IsRemoveing)
        {
            return false;
        }

        FieldEventManager eventManager = FieldEventManager.Instance;

        if (eventManager != null &&
            (eventManager.IsEventPlaying || eventManager.IsRotating))
        {
            return false;
        }

        return true;
    }

    public bool ConsumeDebugRemoveRequest()
    {
        bool requested = debugRemoveRequested;

        debugRemoveRequested = false;

        return requested;
    }

    public FieldRotationType? ConsumeDebugFieldEventRequest()
    {
        FieldRotationType? type = debugFieldEventType;

        debugFieldEventType = null;

        return type;
    }

    private void SetAllOutLineVisible(bool visible)
    {
        OutlineContoroler[] outlineControllers = FindObjectsByType<OutlineContoroler>();

        foreach (OutlineContoroler controller in outlineControllers)
        {
            if (controller == null)
                continue;

            controller.SetVisible(visible);
        }
    }

#if UNITY_EDITOR

    private void OnGUI()
    {
        GUI.color = Color.black;

        float timeLimit = 0.0f;

        switch (currentStateType)
        {
            case TurnStateType.Playing:
                timeLimit = turnTimeLimit;
                break;
        }

        GUI.Label(new Rect(10, 10, 300, 30), $"TURN : {turnCount}");
        GUI.Label(new Rect(10, 40, 300, 30), $"TIME : {turnTimer:F1} / {timeLimit:F1}");
        GUI.Label(new Rect(10, 70, 300, 30), $"ATTACK : {GetPlayerName(currentAttackPlayer)}");
        GUI.Label(new Rect(10, 100, 300, 30), $"STATE : {currentStateType}");

        GameSystem gameSystem = GameSystem.Instance;

        if (gameSystem != null)
        {
            GUI.Label(new Rect(10, 130, 300, 30), $"EVENT MODE : {gameSystem.EventMode}");
        }

        // 次のフィールドイベント情報
        FieldEventManager eventManager = FieldEventManager.Instance;

        if (eventManager != null)
        {
            int remainingTurns = eventManager.GetTurnsUntilNextEvent();
            string eventName = eventManager.GetNextEventName();

            // 残り1ターンの場合は赤色で表示
            GUI.color = remainingTurns == 1 ? Color.red : Color.black;

            GUI.Label(new Rect(10, 160, 300, 30), $"NEXT EVENT : {eventName}");

            GUI.Label(new Rect(10, 190, 300, 30), $"EVENT IN : {(remainingTurns >= 0 ? remainingTurns.ToString() : "None")}");
        }

        GUI.color = Color.black;
    }

#endif
}
