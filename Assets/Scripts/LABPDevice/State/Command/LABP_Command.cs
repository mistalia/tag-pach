using UnityEngine;

[CreateAssetMenu(fileName = "LABP_Command", menuName = "LABPState/Command")]
public class LABP_Command : LABPState
{
    private enum CommandPhase
    {
        Rotate,
        Wait
    }

    [Header("指示設定")]
    [SerializeField, Min(0f)]
    private float commandDuration = 3.0f;

    [SerializeField, Min(1f)]
    private float rotationSpeed = 360.0f;

    private CommandPhase currentPhase;

    private float commandTimer;

    private Quaternion targetRotation;

    public override void EnterState(
        LABPDevice owner,
        Player player,
        Animator animator,
        Animator outlineAnimator)
    {
        base.EnterState(owner, player, animator, outlineAnimator);

        commandTimer = 0f;
        currentPhase = CommandPhase.Rotate;

        owner.StopMoveEffect();

        // 選択したPointの位置を取得
        Vector3 targetPosition = owner.GetCommandPointPosition();

        // DeviceからPointへの方向を計算
        Vector3 direction = targetPosition - owner.transform.position;

        // 水平方向のみ回転
        direction.y = 0f;

        targetRotation = owner.transform.rotation;

        if (direction.sqrMagnitude > 0.0001f)
        {
            targetRotation =
                Quaternion.LookRotation(direction.normalized);
        }

    }

    public override void UpdateState()
    {
        base.UpdateState();

        switch (currentPhase)
        {
            case CommandPhase.Rotate:
                UpdateRotate();
                break;

            case CommandPhase.Wait:
                UpdateWait();
                break;
        }
    }

    private void UpdateRotate()
    {
        // Pointの方向へ回転
        owner.transform.rotation = Quaternion.RotateTowards(
            owner.transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );

        float angle = Quaternion.Angle(
            owner.transform.rotation,
            targetRotation
        );

        // 回転完了
        if (angle <= 0.1f)
        {
            owner.transform.rotation = targetRotation;

            // アニメーション再生
            animator?.SetTrigger("tPing");
            outlineAnimator?.SetTrigger("tPing");

            // ピン表示
            owner.ShowCommandPin();

            commandTimer = 0f;
            currentPhase = CommandPhase.Wait;
        }
    }

    private void UpdateWait()
    {
        commandTimer += Time.deltaTime;

        if (commandTimer >= commandDuration)
        {
            owner.ChangeState("chase");
        }
    }

    public override void FixedUpdateState()
    {
        // Command中は追従移動しない
    }

    public override void ExitState()
    {
        // ピンとマーカーを非表示
        owner.ClosePointCommand();

        commandTimer = 0f;

        base.ExitState();
    }
}

