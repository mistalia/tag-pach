using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
    private bool enableDebugEvents = false;

    public bool EnableDebugEvents => enableDebugEvents;

    public static bool IsDebugEventMode => Instance != null && Instance.enableDebugEvents;

    // ========================================
    // Debug Input
    // ========================================

    private void Update()
    {
        UpdateDebugEventInput();
    }

    private void UpdateDebugEventInput()
    {
        if (!enableDebugEvents)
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

        FieldEventManager fieldEventManager =
            FieldEventManager.Instance;

        // F1：ランダム削除
        if (keyboard.f1Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugRemoveEvent();
        }

        // F2：Bomb Fever
        else if (keyboard.f2Key.wasPressedThisFrame)
        {
            GetComponentInChildren<BombFeverManager>()
                ?.ForceStartFever();
        }

        // F3：全体回転
        else if (keyboard.f3Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugFieldEvent(FieldRotationType.Whole);
        }

        // F4：左右分割回転
        else if (keyboard.f4Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugFieldEvent(FieldRotationType.LeftRight);
        }

        // F5：上下分割回転
        else if (keyboard.f5Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugFieldEvent(FieldRotationType.TopBottom);
        }

        // F6：4分割回転
        else if (keyboard.f6Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugFieldEvent(FieldRotationType.FourSections);
        }

        // F7：4領域循環移動
        else if (keyboard.f7Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugFieldEvent(FieldRotationType.FourCycle);
        }

        // F8：ランダム回転
        else if (keyboard.f8Key.wasPressedThisFrame)
        {
            turnManager.RequestDebugFieldEvent(FieldRotationType.Random);
        }
    }


}
