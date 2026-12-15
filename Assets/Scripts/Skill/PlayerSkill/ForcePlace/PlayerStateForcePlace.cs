using UnityEngine;

[CreateAssetMenu(
    fileName = "PlayerStateForcePlace",
    menuName = "PlayerState/ForcePlace")]
public class PlayerStateForcePlace : PlayerState
{
    private enum ForcePlaceState
    {
        Charge,
        Activate,
        End
    }

    private ForcePlaceState currentPhase;
    private float phaseTimer;

    [Header("スキル設定")]
    [SerializeField]
    private ForcePlaceSettings settings;

    private SC_ForcePlaceRangeCircle rangeCircle;

    private float nextUseTime;
    private int lastUseFrame = -1;
    private bool resolvingHit;
    private bool skillActive;
    private GameObject skillVisual;

    private float originalAnimatorSpeed = 1.0f;
    private float chargeAnimationSpeed = 1.0f;
    private float endAnimationSpeed = 1.0f;

    public float CooldownTime => settings != null ? settings.CooldownTime : 0f;

    public float RemainingCooldown => 
        Mathf.Max(0f, nextUseTime - Time.time);

    public bool CanUse(Player player)
    {
        // 共通条件
        if (player == null ||
            !player.isActiveAndEnabled ||
            settings == null ||
            !settings.IsValid ||
            Time.timeScale <= 0f ||
            Time.time < nextUseTime ||
            lastUseFrame == Time.frameCount)
        {
            return false;
        }

        // チュートリアル
        if (TutorialManager.Instance != null)
        {
            return true;
        }

        // 通常戦闘
        TurnManager turn = TurnManager.Instance;

        return turn != null &&
               turn.IsBattleStarted() &&
               !turn.IsBattlePaused() &&
               turn.GetCurrentStateType() == TurnStateType.Playing &&
               turn.GetDefendPlayer() == player &&
               turn.GetAttackPlayer() != null;
    }

    public override void EnterState(Player owner,PlayerInputReader input, Animator animator, Animator outlineAnimator)
    {
        base.EnterState(owner, input, animator, outlineAnimator);
        Debug.Log("強制配置ステートに入った", owner);

        // ステート終了後も再使用時刻を保持する。
        nextUseTime = Time.time + settings.CooldownTime;
        lastUseFrame = Time.frameCount;

        resolvingHit = false;
        skillActive = true;

        // チャージ開始
        currentPhase = ForcePlaceState.Charge;
        phaseTimer = settings.ChargeDuration;

        Transform visual = owner.transform.Find("ForcePlaceVisual");

        skillVisual = visual != null ? visual.gameObject : null;

        if (skillVisual != null)
        {
            skillVisual.SetActive(true);
        }

        // 円形の攻撃範囲を取得
        rangeCircle = owner.GetComponentInChildren<SC_ForcePlaceRangeCircle>(true);

        if (rangeCircle != null)
        {
            rangeCircle.gameObject.SetActive(true);

            rangeCircle.Init(settings.HitRadius, settings.HitForwardOffset);
        }

        // Settingsに合わせてアニメーション速度を調整
        SetupAnimationSpeed();

        if (animator != null)
        {
            // チャージ用の再生速度
            animator.speed = chargeAnimationSpeed;

            animator.ResetTrigger("tForcePlace");
            animator.SetTrigger("tCharge");
        }

        if(outlineAnimator != null)
        {
            outlineAnimator.speed = chargeAnimationSpeed;

            outlineAnimator.ResetTrigger("tForcePlace");
            outlineAnimator.SetTrigger("tCharge");
        }

    }

    public override void UpdateState()
    {
        if (!skillActive)
        {
            return;
        }

        if (Time.timeScale <= 0f)
        {
            return;
        }

        switch (currentPhase)
        {
            case ForcePlaceState.Charge:
                UpdateCharge();
                break;

            case ForcePlaceState.Activate:
                ActivateSkill();
                break;

            case ForcePlaceState.End:
                UpdateEnd();
                break;
        }
    }

    private void UpdateCharge()
    {
        phaseTimer -= Time.deltaTime;

        if (phaseTimer > 0f)
        {
            return;
        }

        currentPhase = ForcePlaceState.Activate;

        Debug.Log("ForcePlace：Activate", owner);

        // チャージ終了後、直ちに攻撃判定
        ActivateSkill();
    }

    private void ActivateSkill()
    {
        if (!skillActive ||
            currentPhase != ForcePlaceState.Activate)
        {
            return;
        }

        // 攻撃アニメーション開始
        if (animator != null)
        {
            animator.speed = endAnimationSpeed;
            animator.SetTrigger("tForcePlace");
        }

        if (outlineAnimator != null)
        {
            outlineAnimator.speed = endAnimationSpeed;
            outlineAnimator.SetTrigger("tForcePlace");
        }

        Debug.Log("ForcePlace_" + owner.PlayerName);
        var effectOffset = owner.transform.position + owner.transform.forward * settings.HitForwardOffset;
        EffectManager.Instance?.PlayEffect("ForcePlace_" + owner.PlayerName, effectOffset, owner.transform.rotation);
        SEManager.Instance?.PlaySE("ForcePlace_" + owner.PlayerName, owner.transform.position);

        // 攻撃判定を1回だけ実行
        if (TurnManager.Instance != null) 
        {
            ExecuteHit();
        }

        if (TutorialManager.Instance != null)
        {
            ExecuteDummyAttack();
        }

        // 命中・空振りにかかわらずENDへ移行
        currentPhase = ForcePlaceState.End;
        phaseTimer = settings.EndDuration;

        Debug.Log("ForcePlace：End開始", owner);
    }

    private void UpdateEnd()
    {
        phaseTimer -= Time.deltaTime;

        if (phaseTimer > 0f)
        {
            return;
        }

        owner.ChangeState("idle");
    }

    public override void ExitState()
    {
        skillActive = false;
        resolvingHit = false;
        phaseTimer = 0f;

        if (animator != null)
        {
            // 元のアニメーション速度に戻す
            animator.speed = originalAnimatorSpeed;

            animator.ResetTrigger("tCharge");
            animator.ResetTrigger("tForcePlace");
        }

        if (outlineAnimator != null)
        {
            // 元のアニメーション速度に戻す
            outlineAnimator.speed = originalAnimatorSpeed;
            outlineAnimator.ResetTrigger("tCharge");
            outlineAnimator.ResetTrigger("tForcePlace");
        }

        if (skillVisual != null)
        {
            skillVisual.SetActive(false);
        }

        if (rangeCircle != null)
        {
            rangeCircle.gameObject.SetActive(false);
        }
    }

    public bool TryHit(Player opponent)
    {
        if (resolvingHit ||
            opponent == null ||
            opponent == owner ||
            !opponent.isActiveAndEnabled ||
            !IsInHitRange(opponent.gameObject))
        {
            return false;
        }

        resolvingHit = true;

        try
        {
            if (!opponent.TryForcePlaceStone())
            {
                return false;
            }
            opponent.AddKnockback(owner.transform.forward, settings.KnockbackDistance, settings.KnockbackSpeed, settings.KnockbackStunDuration);
            Debug.Log("ForcePlace命中：相手の駒を強制配置", owner);

            return true;
        }
        finally
        {
            resolvingHit = false;
        }
    }

    private bool IsInHitRange(GameObject opponent)
    {
        if (opponent == null || owner == null)
        {
            return false;
        }

        // 相手のCapsuleColliderを取得
        CapsuleCollider capsule =
            opponent.GetComponentInChildren<CapsuleCollider>();

        if (capsule == null || !capsule.enabled)
        {
            return false;
        }

        // 攻撃方向
        Vector3 forward = owner.transform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }

        forward.Normalize();

        // 攻撃範囲の中心
        Vector3 center = owner.transform.position
            + forward * settings.HitForwardOffset;

        // CapsuleColliderのワールド座標上の中心
        Vector3 capsuleCenter =
            capsule.transform.TransformPoint(capsule.center);

        // スケールを考慮したColliderの半径
        Vector3 scale = capsule.transform.lossyScale;

        float capsuleRadius = capsule.radius * Mathf.Max(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.z)
        );

        // 水平方向の距離
        Vector3 direction = capsuleCenter - center;
        direction.y = 0f;

        // 攻撃半径 + 相手のCollider半径
        float hitRadius = settings.HitRadius + capsuleRadius;

        return direction.sqrMagnitude <= hitRadius * hitRadius;
    }

    // 攻撃判定を実行
    public void ExecuteHit()
    {
        TurnManager turn = TurnManager.Instance;

        if (turn == null)
        {
            return;
        }

        Player opponent = turn.GetAttackPlayer();

        TryHit(opponent);
    }

    private void ExecuteDummyAttack()
    {
        // ダミーの探索
        Dummy_Player[] dummies = GameObject.FindObjectsByType<Dummy_Player>();

        foreach(var target in dummies)
        {
            var playerScript = target.GetPlayer();
            if (IsInHitRange(target.gameObject))
            {
                target.HitAttack(owner);
                playerScript.ChangeState("place");
                playerScript.AddKnockback(owner.transform.forward, settings.KnockbackDistance, settings.KnockbackSpeed, settings.KnockbackStunDuration);
            }
        }

    }

    
    //アニメション管理
    private float GetAnimationLength(string clipName)
    {
        if (animator == null ||
            animator.runtimeAnimatorController == null)
        {
            return 0f;
        }

        foreach (AnimationClip clip in
            animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == clipName)
            {
                return clip.length;
            }
        }

        return 0f;
    }

    private void SetupAnimationSpeed()
    {
        if (animator == null)
        {
            return;
        }

        originalAnimatorSpeed = animator.speed;

        chargeAnimationSpeed = originalAnimatorSpeed;
        endAnimationSpeed = originalAnimatorSpeed;


        // チャージアニメーション
        float chargeLength =
            GetAnimationLength("ForcePlaceCharge");

        if (chargeLength > 0f &&
            settings.ChargeDuration > 0f)
        {
            chargeAnimationSpeed =
                chargeLength / settings.ChargeDuration;
        }

        // 攻撃・復帰アニメーション
        float attackLength =
            GetAnimationLength("ForcePlace");

        float backLength =
            GetAnimationLength("ForcePlaceBack");

        if (attackLength > 0f &&
            backLength > 0f &&
            settings.EndDuration > 0f)
        {
            endAnimationSpeed =
                (attackLength + backLength) /
                settings.EndDuration;
        }
    }
}