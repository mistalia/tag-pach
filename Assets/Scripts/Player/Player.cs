using UnityEngine;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    [Header("Spawn Settings")]
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    [Header("Fall Respawn Settings")]
    [SerializeField] private float fallHeight = -10.0f;
    [SerializeField] private float respawnDelay = 2.0f;

    private float fallTimer;
    private bool isFalling;

    [Header("Reference")]
    [SerializeField] private PlayerInputReader input;
    [SerializeField] private Animator animator;
    [SerializeField] private Animator outlineAnimator;
    [SerializeField] private PlayerStateList stateList;
    [SerializeField] private string initializeStatekey = "idle";
    [SerializeField] private LayerMask fieldLayer; // フィールドのレイヤーマスク
    [SerializeField] private LABPDevice labpDevice;
    [SerializeField] private GameObject rootDisableObj;
    [SerializeField] private ParticleSystem runEffect;
    [SerializeField] private ParticleSystem auraEffect;
    private PlayerStateForcePlace forcePlaceState;

    [SerializeField] private string playerName = "Mag";
    public string PlayerName { get; private set; }
    [SerializeField] public ImpactFeedbackProfile impactFeedbackProfile;
    public ImpactFeedbackProfile ImpactFeedbackProfile  { get; private set; } = null;

    public readonly float moveDeadzone = 0.3f; // 移動入力のデッドゾーン

    [Header("Stun")]
    [SerializeField]
    private StunParam stunParam = new StunParam();
    [SerializeField] private Slider stunUISlider;
    [SerializeField] private Image stunUIFillImage;
    [SerializeField] private CanvasGroup stunUICanvasGroup;
    [SerializeField, Range(0.01f, 1f)] private float stunFadeThreshold = 0.05f;

    public float stunDuration = 1.0f;

    // 現在のスタン値を取得する
    public float CurrentStunValue => stunParam != null ? stunParam.CurrentStunValue : 0.0f;

    // スタンゲージの閾値を取得する
    public float StunThreshold => stunParam != null ? stunParam.StunThreshold : 0.0f;

    // 次の自然回復までの残り秒数を取得する
    public float StunRecoveryRemainingTime => stunParam != null ? stunParam.RecoveryRemainingTime : 0.0f;

    public void SetLABPDevice(LABPDevice device)
    {
        labpDevice = device;
    }
    public LABPDevice GetLABPDevice()
    {
        return labpDevice;
    }

    [Header("Player TeamColor")]
    [SerializeField] private Color teamColor = Color.red;
    public Color TeamColor => teamColor;

    private bool canPlaceStone = true;
    public void SetCanPlaceStone(bool value)
    {
        canPlaceStone = value;
    }

    private bool smashEnable = true;
    public void SetSmashEnable(bool value)
    {
        smashEnable = value;
    }

    private bool forcePlaceEnable = true;
    public void SetForcePlaceEnable(bool value)
    {
        forcePlaceEnable = value;
    }

    private PlayerState currentState;
    public FieldTile OnStandingPiece { get; private set; }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Awake()
    {
        if (!input)
        {
            input = GetComponent<PlayerInputReader>();
            if (!input)
            {
                Debug.LogError("PlayerInputReader is not found");
                return;
            }
        }

        if(animator == null)
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null)
            {
                Debug.LogError("Animator is not found");
                return;
            }
        }

        if(outlineAnimator == null)
        {
            Debug.LogError("Otline Animator is not found");
            return;
        }

        if (impactFeedbackProfile)
        {
            ImpactFeedbackProfile = impactFeedbackProfile;
        }

        if(stunUISlider != null)
        {
            stunUISlider.minValue = 0.0f;
            stunUISlider.wholeNumbers = false;
            stunUISlider.interactable = false;
        }
        RefreshStunSlider();

        // ステータスのコピーインスタンスを生成
        stateList.CreateRunTimeCopies();
        if (TryGetRuntimeState("forcePlace", out var auraState))
            forcePlaceState = auraState as PlayerStateForcePlace;

        SetCanPlaceStone(true);

        // 初期位置・初期回転を保存
        InitializeSpawnPoint();


        StopAuraEffect();

        PlayerName = playerName;
    }

    void Start()
    {
        //---------------------------------------------------------------
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.RegisterPlayer(this);
        }
        //---------------------------------------------------------------

        ChangeState(initializeStatekey);
        StopRunEffect();
    }

    // Update is called once per frame
    void Update()
    {
        // 落下・復帰処理
        if (UpdateFallRespawn())
        {
            return;
        }

        currentState?.UpdateState();

        // Result中の入力処理
        if (UpdateResultInput())
        {
            return;
        }

        AnyStateTransition();

        UpdateStunRecovery();
    }

    void FixedUpdate()
    {
        currentState?.FixedUpdateState();
    }

    private void LateUpdate()
    {
        UpdateForcePlaceAura();

        if(TryGetFieldTileBelow(-0.5f, 1.0f, fieldLayer))
        {
            OnStandingPiece.LightUpTile();
        }
    }

    void OnDestroy()
    {
        stateList.DestroyRunTimeCopies();
    }

    // Read-only access to this player's runtime state for skill UI.
    public bool TryGetRuntimeState(string key, out PlayerState state)
    {
        state = null;
        return stateList != null && stateList.TryGetRuntimeState(key, out state);
    }

    public void ChangeState(string newStateKey)
    {
        if(!stateList.TryGetRuntimeState(newStateKey, out var newState))
        {
            Debug.LogError($"State not found: {newStateKey}");
            return;
        }

        // CanUseが必要なStateだけチェック
        if (newState is PlayerStateForcePlace forcePlace &&
            !forcePlace.CanUse(this))
        {
            Debug.LogError("ForcePlace state CanUse is false ");
            return;
        }

        if (newState is PlayerStateSmash smash &&
            !smash.CanUse(this))
        {
            Debug.LogError("Smash state CanUse is false ");
            return;
        }

        if (currentState != null)
        {
            currentState.ExitState();
        }

        currentState = newState;
        currentState.EnterState(this, input, animator, outlineAnimator);
    }

    public void AddKnockback(
        Vector3 direction,
        float distance,
        float speed,
        float stunDuration)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        // スタン中の追撃では、最初の命中情報を上書きしない。
        if (currentState is PlayerStateSmashed currentSmashed &&
            currentSmashed.IsStunned)
        {
            return;
        }

        direction.y = 0f;
        float directionSqrMagnitude = direction.sqrMagnitude;

        bool isStationaryStun = directionSqrMagnitude == 0f && distance == 0f && speed == 0f && stunDuration > 0f;

        if (!IsValidKnockbackValue(directionSqrMagnitude) ||
            !IsValidKnockbackValue(distance) ||
            !IsValidKnockbackValue(speed) ||
            !IsValidKnockbackValue(stunDuration) ||
            (speed <= 0f && !isStationaryStun) || 
            (distance > 0f && directionSqrMagnitude < 0.0001f))
        {
            Debug.LogWarning(
                "ノックバック情報が不正なため、被弾を受け付けません。",
                this);
            return;
        }

        if (stateList == null ||
            !stateList.TryGetRuntimeState("knockback", out var state) ||
            state is not PlayerStateSmashed smashedState)
        {
            Debug.LogError(
                "knockbackにPlayerStateSmashedが登録されていません。",
                this);
            return;
        }

        if (!TryGetComponent<Rigidbody>(out _))
        {
            Debug.LogError(
                "ノックバックに必要なRigidbodyがありません。",
                this);
            return;
        }

        ChangeState("knockback");

        // EnterStateで初期化した後に、今回の被弾情報を渡す。
        if (currentState == smashedState)
        {
            smashedState.Setup(direction, distance, speed, stunDuration);
        }
    }

    private static bool IsValidKnockbackValue(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value) &&
               value >= 0f;
    }

    private void AnyStateTransition()
    {
        // 再配置中・被弾中・強制配置スキル中は入力で割り込まない。
        if (IsResult() || IsBattleStart())
        {
            return;
        }

        if (input == null)
        {
            return;
        }

        if (ControllerSessionManager.Instance.BindingMode == ControllerBindingMode.FourControllers)
        {
            UpdatePointCommandInput();
        }

        if(currentState is PlayerStateSmashed ||
            currentState is PlayerStateForcePlace)
        {
            return;
        }

        if (input.ForcePlace != null &&
            input.ForcePlace.Pressed && 
            forcePlaceEnable)
        {
            ChangeState("forcePlace");
            return;
        }

        if (input.Attack != null &&
            input.Attack.Pressed &&
            smashEnable)
        {

            ChangeState("smash");
            return;
        }

        if (input.Place != null 
            && input.Place.Pressed 
            && canPlaceStone)
        {
            ChangeState("place");
        }
    }

    public bool TryGetFieldTileBelow(float rayStartHeight, float rayDistance, LayerMask fieldLayer)
    {
        Vector3 origin = transform.position + Vector3.up * rayStartHeight;

        FieldTile FieldTile= null;

        if (Physics.Raycast(origin,Vector3.down,out RaycastHit hit, rayDistance, fieldLayer,QueryTriggerInteraction.Ignore))
        {
            FieldTile = hit.collider.GetComponent<FieldTile>();
            if(FieldTile != null)
            {
                OnStandingPiece?.ResetTileColor();
                OnStandingPiece = FieldTile;
                //OnStandingPiece.LightUpTile();

                Debug.DrawLine(origin, hit.point, Color.red, 1f);
                return true;
            }
        }


        if (OnStandingPiece != null)
        {
            OnStandingPiece.ResetTileColor();
            OnStandingPiece = null;
        }
        Debug.DrawLine(origin, origin + Vector3.down * rayDistance, Color.green, 1f);
        return false;
    }

    public bool TryForcePlaceStone()
    {
        TurnManager turn = TurnManager.Instance;

        if (!isActiveAndEnabled ||
            !canPlaceStone ||
            currentState is PlayerStateSmashed ||
            turn == null ||
            !turn.IsBattleStarted() ||
            turn.IsBattlePaused() ||
            turn.GetCurrentStateType() != TurnStateType.Playing ||
            !turn.IsAttackPlayer(this) ||
            Time.timeScale <= 0f)
        {
            return false;
        }

        if (stateList == null ||
            !stateList.TryGetRuntimeState("place", out var state) ||
            state is not PlayerStatePlace placeState ||
            !placeState.CanPlaceAtFoot(this))
        {
            return false;
        }
        animator?.SetTrigger("tDamage");
        outlineAnimator?.SetTrigger("tDamage");
        EffectManager.Instance?.PlayEffect("Damage", transform.position, Quaternion.identity);
        // 通常の配置と同じステートを使う。
        ChangeState("place");
        if(labpDevice != null && EffectManager.Instance != null)
        {
            EffectManager.Instance.PlayEffect("Glitch", labpDevice.transform.position, Quaternion.identity);
            SEManager.Instance?.PlaySE("Hacking_2",transform.position);
        }

        // 駒の生成はアニメーション後なので、開始できたか確認する。
        return labpDevice != null && labpDevice.IsPlacing;
    }


    //---------------------------------------------------------------
    public void StartResult()
    {
        // Result開始時は通常状態へ戻す
        ChangeState("idle");

        // 石の配置は禁止
        SetCanPlaceStone(false);
    }

    public bool IsResult()
    {
        return TurnManager.Instance != null &&
               TurnManager.Instance.GetCurrentStateType()
                   == TurnStateType.Result;
    }

    public bool IsBattleStart()
    {
        return TurnManager.Instance != null &&
               TurnManager.Instance.GetCurrentStateType()
                   == TurnStateType.BattleStart;
    }

    //プレイヤーリセット
    public void ResetBattle()
    {
        // �΂�u�����Ԃɖ߂�
        SetCanPlaceStone(true);

        Respawn();
    }

    // Result中の確認入力
    private bool UpdateResultInput()
    {
        if (!IsResult())
        {
            return false;
        }

        if (input != null &&
            input.Place != null &&
            input.Place.Pressed)
        {
            TurnManager.Instance.RequestEndResult(this);
        }

        return true;
    }

    // 初期位置・初期回転を保存
    private void InitializeSpawnPoint()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    private bool UpdateFallRespawn()
    {
        // 落下中ではない場合
        if (!isFalling)
        {
            if (transform.position.y < fallHeight)
            {
                isFalling = true;
                fallTimer = respawnDelay;
            }
            else
            {
                return false;
            }
        }

        // 落下中は復帰時間をカウント
        fallTimer -= Time.deltaTime;

        if (fallTimer <= 0.0f)
        {
            Respawn();
        }

        // このフレームは通常操作を行わない
        return true;
    }

    public void Respawn()
    {
        // 落下状態を解除
        isFalling = false;
        fallTimer = 0.0f;

        // 現在のステートを終了して通常状態へ
        ChangeState("idle");

        // Rigidbodyの速度をリセット
        if (TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // 初期位置・回転に戻す
        transform.SetPositionAndRotation(initialPosition, initialRotation);

        // 足元のTileをリセット
        if (OnStandingPiece != null)
        {
            OnStandingPiece.ResetTileColor();
            OnStandingPiece = null;
        }
    }

    // Deviceへの指示入力
    private void UpdatePointCommandInput()
    {
        if (labpDevice == null || input == null)
        {
            return;
        }

        // Command実行中・駒配置中は操作禁止
        if (labpDevice.IsCommanding() ||
            labpDevice.IsPlacing)
        {
            return;
        }

        // コマンドボタンで開閉
        if (input.Command.Pressed)
        {
            if (labpDevice.IsPointCommandOpen())
            {
                labpDevice.ConfirmPointCommand();
            }
            else
            {
                labpDevice.OpenPointCommand();
            }

            return;
        }

        if (!labpDevice.IsPointCommandOpen())
        {
            return;
        }

        // マーカーを移動
        labpDevice.SelectPointPosition(input.CommandMoveValue);

        // 確定
        if (input.Select.Pressed)
        {
            labpDevice.ClosePointCommand();
        }
    }

    //debug用に、イベントで割り込めるかどうかを確認する
    public bool CanInterruptForEvent()
    {
        // Playerが割り込み可能なステートか確認
        if (!(currentState is PlayerStateIdle ||
              currentState is PlayerStateMove))
        {
            return false;
        }

        // Deviceの状態を確認
        LABPDevice device = GetLABPDevice();

        if (device == null || !device.isActiveAndEnabled)
        {
            return false;
        }

        // Deviceが駒配置中の場合は割り込み禁止
        if (device.IsPlacing)
        {
            return false;
        }

        return true;
    }
    //---------------------------------------------------------------

    public void StartRunEffect()
    {
        if (runEffect != null && !runEffect.isPlaying)
        {
            runEffect.Play();
        }
    }

    public void StopRunEffect()
    {
        if (runEffect != null && runEffect.isPlaying)
        {
            runEffect.Stop();
        }
    }

    private void UpdateForcePlaceAura()
    {
        if (auraEffect == null)
            return;

        bool ready = forcePlaceState != null && forcePlaceEnable &&
                     input != null && input.isActiveAndEnabled && input.ForcePlace != null &&
                     !isFalling && !IsResult() && !IsBattleStart() &&
                     currentState is not PlayerStateSmashed &&
                     currentState is not PlayerStateForcePlace &&
                     forcePlaceState.CanUse(this);

        if (ready)
            StartAuraEffect();
        else
            StopAuraEffect();
    }

    private void OnDisable()
    {
        StopAuraEffect();
    }

    public void StartAuraEffect()
    {
        if(auraEffect != null && !auraEffect.isPlaying)
        {
            EffectManager.Instance.PlayEffect("Recast", transform.position, Quaternion.identity);
            auraEffect.Play();
        }
    }

    public void StopAuraEffect()
    {
        if (auraEffect != null && auraEffect.isPlaying)
        {
            auraEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    // Smash命中時にスタンゲージを加算する
    public void AddStun()
    {
        stunParam?.AddStun();
        RefreshStunSlider();
    }

    // スタンゲージが閾値以上なら消費する
    public bool TryConsumeStun()
    {
        if (stunParam == null || !stunParam.TryConsumeStun())
            return false;

        RefreshStunSlider();
        return true;
    }

    // スタンゲージを初期化する
    public void ResetStun()
    {
        stunParam?.Reset();
        RefreshStunSlider();
    }

    // Battle中にスタンゲージの自然回復を進める
    private void UpdateStunRecovery()
    {
        TurnManager turnManager = TurnManager.Instance;

        if (turnManager == null || !turnManager.IsBattleStarted())
            return;
        if (turnManager.IsBattlePaused() || Time.timeScale <= 0.0f)
            return;
        if (turnManager.GetCurrentStateType() != TurnStateType.Playing)
            return;

        float previous = CurrentStunValue;
        stunParam?.UpdateRecovery(Time.deltaTime);
        if (previous != CurrentStunValue)
            RefreshStunSlider();
    }

    private void RefreshStunSlider()
    {
        float max = Mathf.Max(0.01f, StunThreshold);
        if (stunUISlider != null)
            stunUISlider.maxValue = max;

        float ratio = Mathf.Clamp01(CurrentStunValue / max);
        SetStunSlider(CurrentStunValue, Color.Lerp(Color.yellow, Color.red, ratio));

        // スタンゲージの透明度を更新
        if (stunUICanvasGroup != null)
        {
            stunUICanvasGroup.alpha = Mathf.InverseLerp(0f, stunFadeThreshold, ratio);
        }
    }

    private void SetStunSlider(float value, Color fillColor)
    {
        if (stunUISlider != null)
        {
            stunUISlider.SetValueWithoutNotify(value);
        }

        if (stunUIFillImage != null)
        {
            stunUIFillImage.color = fillColor;
        }
    }
}
