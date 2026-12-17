using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FieldRevealEventManager : MonoBehaviour
{
    public static FieldRevealEventManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField]
    private FieldRevealEventSettings settings;

    [SerializeField]
    private FieldRevealWaveView waveView;

    [Header("Warning")]
    [SerializeField, Min(0.0f)]
    private float warningDuration = 1.0f;

    private FieldManager fieldManager;
    private Transform fieldRoot;

    private bool isEventPlaying;
    public bool IsEventPlaying => isEventPlaying;
    public bool AllowDuringBombFever =>
    settings != null && settings.AllowDuringBombFever;

    private FieldRevealDirection currentDirection;
    private FieldTile[] tiles;
    private readonly HashSet<Stone> revealedStones = new();
    private int nextRevealTurn;
    private int lastObservedTurn;
    private bool wasBattleStarted;
    private bool isBattlePrepared;
    private bool isRevealPending;
    private TurnManager observedTurnManager;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        TurnManager turnManager = TurnManager.Instance;

        if (turnManager == null || settings == null)
            return;

        if (observedTurnManager != turnManager)
        {
            observedTurnManager = turnManager;
            ResetBattleSchedule();
            return;
        }

        bool isBattleStarted = turnManager.IsBattleStarted();
        int currentTurn = turnManager.GetTurnCount();

        if ((isBattleStarted && !wasBattleStarted) || (isBattleStarted && lastObservedTurn > 0 && currentTurn < lastObservedTurn))
            ResetBattleSchedule();
        else if (!isBattleStarted && wasBattleStarted)
            ResetBattleSchedule();

        wasBattleStarted = isBattleStarted;
        lastObservedTurn = currentTurn;

        if (!isBattleStarted)
            return;

        if (!isBattlePrepared)
        {
            ScheduleNextReveal(currentTurn);
            isBattlePrepared = true;
        }

        if (GameSystem.IsDebugEventMode)
            return;

        if (turnManager.IsBattlePaused() || Time.timeScale <= 0.0f)
            return;

        if (turnManager.GetCurrentStateType() != TurnStateType.Playing)
            return;

        if (!isEventPlaying && !isRevealPending && currentTurn >= nextRevealTurn)
            isRevealPending = true;

        if (isRevealPending && CanStartRevealEvent())
        {
            if (StartRevealEvent())
                isRevealPending = false;
        }
    }

    // 次回の全体公開イベント発生ターンを決定する
    private void ScheduleNextReveal(int currentTurn)
    {
        int minimumTurns = Mathf.Max(1, settings.MinimumTurns);
        int maximumTurns = Mathf.Max(minimumTurns, settings.MaximumTurns);

        int interval = Random.Range(minimumTurns, maximumTurns + 1);

        nextRevealTurn = currentTurn + interval;
        isRevealPending = false;

        Debug.Log($"[FieldRevealEvent] Next Turn : {nextRevealTurn}");
    }

    // Battle開始・再開始時にイベント予定を初期化する
    private void ResetBattleSchedule()
    {
        if (WarningEvent.Instance != null)
            WarningEvent.Instance.SetWarningEventActive(false);

        waveView?.Hide();

        if (isEventPlaying)
        {
            StopAllCoroutines();
            isEventPlaying = false;
        }

        foreach (Stone stone in revealedStones)
        {
            if (stone != null)
                stone.ResetColor();
        }

        nextRevealTurn = 0;
        lastObservedTurn = 0;
        wasBattleStarted = false;
        isBattlePrepared = false;
        isRevealPending = false;

        revealedStones.Clear();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnDisable()
    {
        if (WarningEvent.Instance != null)
            WarningEvent.Instance.SetWarningEventActive(false);

        waveView?.Hide();

        if (isEventPlaying)
        {
            StopAllCoroutines();
            isEventPlaying = false;
        }

        isRevealPending = false;
        revealedStones.Clear();
    }

    // フィールドの参照を取得する
    private bool FindFieldReference()
    {
        if (fieldManager == null)
            fieldManager = FindAnyObjectByType<FieldManager>();

        if (fieldManager == null)
        {
            Debug.LogError("FieldManagerが見つかりません。", this);
            return false;
        }

        fieldRoot = fieldManager.transform.Find("Generated Fields");

        if (fieldRoot == null)
        {
            Debug.LogError("Generated Fieldsが見つかりません。", this);
            return false;
        }

        return true;
    }

    // 公開方向を決定する
    private FieldRevealDirection SelectDirection()
    {
        if (settings.DirectionMode == FieldRevealDirectionMode.Fixed)
            return settings.FixedDirection;

        FieldRevealDirection[] directions =
        {
            FieldRevealDirection.TopRightToBottomLeft,
            FieldRevealDirection.TopLeftToBottomRight,
            FieldRevealDirection.BottomRightToTopLeft,
            FieldRevealDirection.BottomLeftToTopRight,
            FieldRevealDirection.LeftToRight,
            FieldRevealDirection.RightToLeft,
            FieldRevealDirection.TopToBottom,
            FieldRevealDirection.BottomToTop
        };

        return directions[Random.Range(0, directions.Length)];
    }

    // イベント開始
    public bool StartRevealEvent()
    {
        if (isEventPlaying || settings == null || !CanStartRevealEvent())
            return false;

        if (!FindFieldReference())
            return false;

        tiles = fieldRoot.GetComponentsInChildren<FieldTile>();
        revealedStones.Clear();

        currentDirection = SelectDirection();
        isEventPlaying = true;

        Debug.Log($"[FieldRevealEvent] Start : {currentDirection}");

        StartCoroutine(RevealEventSequence());

        return true;
    }

    // 指定方向に沿って駒の色を順番に公開する
    private IEnumerator RevealFieldCoroutine()
    {
        if (tiles == null || tiles.Length == 0)
        {
            FinishRevealEvent();
            yield break;
        }

        Vector2Int fieldSize = fieldManager.GetFieldSize();
        Vector2 direction = GetRevealDirection(currentDirection);

        FieldMaker fieldMaker = fieldManager.GetComponent<FieldMaker>();

        if (fieldMaker == null || settings.ExpansionSpeed <= 0f)
        {
            FinishRevealEvent();
            yield break;
        }

        float spacing = fieldMaker.GetFieldSpacing();

        if (spacing <= 0f)
        {
            FinishRevealEvent();
            yield break;
        }

        Bounds fieldBounds = GetFieldBounds();

        Vector3 center = GetWaveCenter(fieldSize, direction, spacing);

        float maxX = Mathf.Max(Mathf.Abs(fieldBounds.min.x - center.x), Mathf.Abs(fieldBounds.max.x - center.x));
        float maxZ = Mathf.Max(Mathf.Abs(fieldBounds.min.z - center.z), Mathf.Abs(fieldBounds.max.z - center.z));

        float maxRadius = Mathf.Sqrt(maxX * maxX + maxZ * maxZ);

        // 波の表示終了距離を方向ごとに決定する
        float waveEndRadius;

        if (direction.x != 0f && direction.y != 0f)
        {
            waveEndRadius = maxRadius;
        }
        else if (direction.x != 0f)
        {
            waveEndRadius = maxX;
        }
        else
        {
            waveEndRadius = maxZ;
        }


        GetWaveAngles(direction, out float startAngle, out float endAngle);

        float elapsedTime = 0.0f;

        int waveCount = waveView != null ? waveView.WaveCount : 1;
        float waveInterval = waveView != null ? waveView.WaveInterval : 0.0f;

        float totalDuration = maxRadius / settings.ExpansionSpeed + (waveCount - 1) * waveInterval;

        while (elapsedTime < totalDuration)
        {
            for (int i = 0; i < waveCount; i++)
            {
                float waveElapsedTime = elapsedTime - i * waveInterval;

                if (waveElapsedTime < 0.0f)
                    continue;

                float radius = Mathf.Min(maxRadius, waveElapsedTime * settings.ExpansionSpeed);

                if (waveView != null)
                {
                    if (radius < waveEndRadius)
                    {
                        waveView.ShowWave(i, center, radius, startAngle, endAngle, fieldBounds);
                    }
                    else
                    {
                        waveView.HideWave(i);
                    }
                }

                // 最初の波だけが駒の色を公開する
                if (i != 0)
                    continue;

                foreach (FieldTile tile in tiles)
                {
                    if (tile == null || !tile.isActiveAndEnabled)
                        continue;

                    Stone stone = tile.PutedStone;

                    if (stone == null || !stone.isActiveAndEnabled ||
                        stone.Owner == null || revealedStones.Contains(stone))
                        continue;

                    Vector3 offset = stone.transform.position - center;
                    offset.y = 0f;

                    if (offset.sqrMagnitude > radius * radius)
                        continue;

                    stone.RevealColor(stone.Owner.TeamColor, settings.RevealDuration, settings.FadeDuration);

                    revealedStones.Add(stone);
                }
            }

            elapsedTime += Time.deltaTime;

            yield return null;
        }

        waveView?.HideWave(waveCount - 1);

        yield return null;

        FinishRevealEvent();
    }


    // 公開方向を2次元ベクトルへ変換する
    private Vector2 GetRevealDirection(FieldRevealDirection direction)
    {
        return direction switch
        {
            FieldRevealDirection.TopRightToBottomLeft => new Vector2(-1, -1),
            FieldRevealDirection.TopLeftToBottomRight => new Vector2(1, -1),
            FieldRevealDirection.BottomRightToTopLeft => new Vector2(-1, 1),
            FieldRevealDirection.BottomLeftToTopRight => new Vector2(1, 1),
            FieldRevealDirection.LeftToRight => new Vector2(1, 0),
            FieldRevealDirection.RightToLeft => new Vector2(-1, 0),
            FieldRevealDirection.TopToBottom => new Vector2(0, -1),
            FieldRevealDirection.BottomToTop => new Vector2(0, 1),
            _ => new Vector2(-1, -1)
        };
    }

    // 公開方向に応じた波の中心を取得する
    private Vector3 GetWaveCenter(Vector2Int fieldSize, Vector2 direction, float spacing)
    {
        Bounds bounds = GetFieldBounds();

        float x = direction.x > 0f ? bounds.min.x : direction.x < 0f ? bounds.max.x : bounds.center.x;
        float z = direction.y > 0f ? bounds.min.z : direction.y < 0f ? bounds.max.z : bounds.center.z;

        return new Vector3(x, bounds.center.y, z);
    }

    // 公開方向に応じた円弧の角度を取得する
    private void GetWaveAngles(Vector2 direction, out float startAngle, out float endAngle)
    {
        if (direction.x > 0f && direction.y > 0f)
        {
            startAngle = 0f;
            endAngle = 90f;
        }
        else if (direction.x < 0f && direction.y > 0f)
        {
            startAngle = 90f;
            endAngle = 180f;
        }
        else if (direction.x < 0f && direction.y < 0f)
        {
            startAngle = 180f;
            endAngle = 270f;
        }
        else if (direction.x > 0f && direction.y < 0f)
        {
            startAngle = 270f;
            endAngle = 360f;
        }
        else if (direction.x > 0f)
        {
            startAngle = -90f;
            endAngle = 90f;
        }
        else if (direction.x < 0f)
        {
            startAngle = 90f;
            endAngle = 270f;
        }
        else if (direction.y > 0f)
        {
            startAngle = 0f;
            endAngle = 180f;
        }
        else
        {
            startAngle = 180f;
            endAngle = 360f;
        }
    }

    // フィールド全体の外縁を含む境界を取得する
    private Bounds GetFieldBounds()
    {
        Bounds bounds = new Bounds();
        bool initialized = false;

        float halfTileSize = 1.0f;

        foreach (FieldTile tile in tiles)
        {
            if (tile == null)
                continue;

            Vector3 tilePosition = tile.transform.position;

            Bounds tileBounds = new Bounds(tilePosition, new Vector3( halfTileSize * 2.0f, 0.0f, halfTileSize * 2.0f));

            if (!initialized)
            {
                bounds = tileBounds;
                initialized = true;
            }
            else
            {
                bounds.Encapsulate(tileBounds);
            }
        }

        return bounds;
    }

    // イベント終了
    private void FinishRevealEvent()
    {
        waveView?.Hide();

        isEventPlaying = false;

        TurnManager turnManager = TurnManager.Instance;

        if (turnManager != null && turnManager.IsBattleStarted() && isBattlePrepared)
            ScheduleNextReveal(turnManager.GetTurnCount());

        Debug.Log("[FieldRevealEvent] Finished");
    }

    // デバッグ用イベント開始
    public bool ForceStartReveal()
    {
        return StartRevealEvent();
    }

    // 他イベントと重複せずに全体公開イベントを開始できるか確認する
    private bool CanStartRevealEvent()
    {
        TurnManager turnManager = TurnManager.Instance;

        if (turnManager == null || !turnManager.IsBattleStarted() || turnManager.IsBattlePaused() || turnManager.GetCurrentStateType() != TurnStateType.Playing || Time.timeScale <= 0.0f)
            return false;

        FieldEventManager fieldEventManager = FieldEventManager.Instance;

        if (fieldEventManager != null && (fieldEventManager.IsEventPlaying || fieldEventManager.IsRotating))
            return false;

        if (FieldManager.Instance != null && FieldManager.Instance.IsRemoveing)
            return false;

        BombFeverManager bombFeverManager = FindAnyObjectByType<BombFeverManager>();

        if (!settings.AllowDuringBombFever && bombFeverManager != null && bombFeverManager.IsFeverActive)
            return false;

        return true;
    }

    // 全体公開イベント開始前の警告演出
    private IEnumerator PlayWarningAnimation()
    {
        if (WarningEvent.Instance != null)
            WarningEvent.Instance.SetWarningEventActive(true);

        if (warningDuration > 0.0f)
            yield return new WaitForSeconds(warningDuration);

        if (WarningEvent.Instance != null)
            WarningEvent.Instance.SetWarningEventActive(false);
    }

    // 警告演出終了後に全体公開を開始する
    private IEnumerator RevealEventSequence()
    {
        yield return StartCoroutine(PlayWarningAnimation());

        yield return StartCoroutine(RevealFieldCoroutine());
    }
}
