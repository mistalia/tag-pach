using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum DebugEventMode
{
    Normal,
    Command,
    Schedule
}

public enum DebugEventType
{
    RandomRemove,
    BombFever,
    Whole,
    LeftRight,
    TopBottom,
    FourSections,
    FourCycle,
    FieldReveal,
    Random
}

[Serializable]
public class DebugTurnEventConfig
{
    [Min(1)]
    public int turn = 1;

    public DebugEventType eventType;
}

public class GameSystem : MonoBehaviour
{
    public static GameSystem Instance { get; private set; }

    [Serializable]
    public struct ManagerConfig
    {
        public string managerName;
        public GameObject managerPrefab;
    }

    [Header("Manager Prefabs")]
    [SerializeField]
    private List<ManagerConfig> managerConfigs = new List<ManagerConfig>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // GameSystemとその子Managerをシーン遷移後も維持
        DontDestroyOnLoad(gameObject);

        InitializeManagers();
    }

    private void InitializeManagers()
    {
        foreach (ManagerConfig config in managerConfigs)
        {
            if (config.managerPrefab == null)
            {
                Debug.LogWarning($"Manager '{config.managerName}' のPrefabが設定されていません。");
                continue;
            }

            Instantiate(config.managerPrefab, transform);
        }
    }

    public void DestroyGameSystem()
    {
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }




    // ========================================
    // Debug Settings
    // ========================================

    [Header("Debug Event Settings")]
    [SerializeField]
    private DebugEventMode debugEventMode = DebugEventMode.Normal;

    [Header("Debug Turn Event Settings")]
    [SerializeField]
    private List<DebugTurnEventConfig> debugTurnEvents = new();

    // 実行済みイベントの管理
    private readonly HashSet<int> executedDebugEventIndices = new();

    // 現在のデバッグモード
    public DebugEventMode EventMode => debugEventMode;

    // デバッグモード判定
    public static bool IsDebugEventMode =>
        Instance != null &&
        Instance.debugEventMode != DebugEventMode.Normal;

    // コマンド実行判定
    public bool IsCommandEnabled =>
        debugEventMode == DebugEventMode.Command ||
        debugEventMode == DebugEventMode.Schedule;

    // スケジュール実行判定
    public bool IsScheduleEnabled =>
        debugEventMode == DebugEventMode.Schedule;

    // 既存コードとの互換性を維持
    public bool EnableDebugEvents =>
        debugEventMode != DebugEventMode.Normal;


    // ========================================
    // Debug Update
    // ========================================

    private void Update()
    {
        // コマンドモード・スケジュールモード
        if (IsCommandEnabled)
        {
            UpdateDebugEventInput();
        }

        // スケジュールモードのみ
        if (IsScheduleEnabled)
        {
            UpdateDebugTurnEvents();
        }
    }


    // ========================================
    // Debug Input
    // ========================================

    private void UpdateDebugEventInput()
    {
        if (!IsCommandEnabled)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        TurnManager turnManager = TurnManager.Instance;

        // バトル中のみ実行可能
        if (turnManager == null ||
            !turnManager.IsBattleStarted() ||
            turnManager.IsBattlePaused() ||
            turnManager.GetCurrentStateType() != TurnStateType.Playing ||
            Time.timeScale <= 0.0f)
        {
            return;
        }

        if (keyboard.f1Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.RandomRemove);
        }
        else if (keyboard.f2Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.BombFever);
        }
        else if (keyboard.f3Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.Whole);
        }
        else if (keyboard.f4Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.LeftRight);
        }
        else if (keyboard.f5Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.TopBottom);
        }
        else if (keyboard.f6Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.FourSections);
        }
        else if (keyboard.f7Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.FourCycle);
        }
        else if (keyboard.f8Key.wasPressedThisFrame)
        {
            ExecuteDebugEvent(DebugEventType.Random);
        }
        // F9：フィールド全体の駒色公開
        else if (keyboard.f9Key.wasPressedThisFrame)
        {
            GetComponentInChildren<FieldRevealEventManager>()?.ForceStartReveal();
        }
    }


    // ========================================
    // Debug Turn Events
    // ========================================

    private void UpdateDebugTurnEvents()
    {
        if (!IsScheduleEnabled)
            return;

        TurnManager turnManager = TurnManager.Instance;

        if (turnManager == null ||
            !turnManager.IsBattleStarted() ||
            turnManager.IsBattlePaused() ||
            turnManager.GetCurrentStateType() != TurnStateType.Playing ||
            Time.timeScale <= 0.0f)
        {
            return;
        }

        int currentTurn = turnManager.GetTurnCount();

        for (int i = 0; i < debugTurnEvents.Count; i++)
        {
            DebugTurnEventConfig config = debugTurnEvents[i];

            if (config == null)
                continue;

            // 実行済みの場合はスキップ
            if (executedDebugEventIndices.Contains(i))
                continue;

            // 指定ターンまで待機
            if (currentTurn < config.turn)
                continue;

            // イベント開始
            if (ExecuteDebugEvent(config.eventType))
            {
                executedDebugEventIndices.Add(i);

                Debug.Log(
                    $"[DebugTurnEvent] Turn:{currentTurn} " +
                    $"Event:{config.eventType}"
                );
            }

            // 1フレームに1つのスケジュールイベントのみ処理
            return;
        }
    }


    // ========================================
    // Debug Event Execution
    // ========================================

    private bool ExecuteDebugEvent(DebugEventType type)
    {
        TurnManager turnManager = TurnManager.Instance;

        if (turnManager == null)
            return false;

        switch (type)
        {
            case DebugEventType.RandomRemove:
                return turnManager.RequestDebugRemoveEvent();

            case DebugEventType.BombFever:

                BombFeverManager bombManager =
                    GetComponentInChildren<BombFeverManager>();

                return bombManager != null &&
                       bombManager.ForceStartFever();

            case DebugEventType.Whole:
                return turnManager.RequestDebugFieldEvent(
                    FieldRotationType.Whole);

            case DebugEventType.LeftRight:
                return turnManager.RequestDebugFieldEvent(
                    FieldRotationType.LeftRight);

            case DebugEventType.TopBottom:
                return turnManager.RequestDebugFieldEvent(
                    FieldRotationType.TopBottom);

            case DebugEventType.FourSections:
                return turnManager.RequestDebugFieldEvent(
                    FieldRotationType.FourSections);

            case DebugEventType.FourCycle:
                return turnManager.RequestDebugFieldEvent(
                    FieldRotationType.FourCycle);

            case DebugEventType.FieldReveal:
                FieldRevealEventManager revealManager = 
                    GetComponentInChildren<FieldRevealEventManager>();

                return revealManager != null && revealManager.ForceStartReveal();

            case DebugEventType.Random:
                return turnManager.RequestDebugFieldEvent(
                    FieldRotationType.Random);
        }

        return false;
    }


    // ========================================
    // Debug Reset
    // ========================================

    public void ResetDebugTurnEvents()
    {
        executedDebugEventIndices.Clear();
    }

    // ========================================
    // Debug Event Information
    // ========================================

    public bool TryGetNextDebugEvent(
        out DebugTurnEventConfig nextEvent,
        out int remainingTurns)
    {
        nextEvent = null;
        remainingTurns = -1;

        TurnManager turnManager = TurnManager.Instance;

        if (!IsScheduleEnabled || turnManager == null)
        {
            return false;
        }

        int currentTurn = turnManager.GetTurnCount();

        for (int i = 0; i < debugTurnEvents.Count; i++)
        {
            DebugTurnEventConfig config = debugTurnEvents[i];

            if (config == null)
                continue;

            // 実行済みイベントは除外
            if (executedDebugEventIndices.Contains(i))
                continue;

            // 最も発生ターンが近いイベントを取得
            if (nextEvent == null ||
                config.turn < nextEvent.turn)
            {
                nextEvent = config;
            }
        }

        if (nextEvent == null)
        {
            return false;
        }

        remainingTurns = Mathf.Max(
            0, nextEvent.turn - currentTurn
        );

        return true;
    }

    public int GetTurnsUntilNextDebugEvent()
    {
        if (TryGetNextDebugEvent(out _, out int remainingTurns))
        {
            return remainingTurns;
        }

        return -1;
    }

    public string GetNextDebugEventName()
    {
        if (TryGetNextDebugEvent(out var nextEvent, out _))
        {
            return nextEvent.eventType.ToString();
        }

        return "None";
    }
}
