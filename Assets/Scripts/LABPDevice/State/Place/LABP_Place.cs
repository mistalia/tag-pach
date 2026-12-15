using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "LABP_Place", menuName = "LABP/State/Place")]
public class LABP_Place : LABPState
{
    private enum PlaceState
    {
        None,
        StartUp,
        Dropping,
        EndDrop,
        EffectWait
    }

    private PlaceState currentPlaceState = PlaceState.None;

    [Header("Settings")]
    [SerializeField] private float MoveDuration = 0.5f;
    [SerializeField] private GameObject stonePrefab; // 石のプレハブ
    [SerializeField] private float waitTimeAfterDrop = 0.2f; // ドロップ後の待機時間

    private Vector3 startPosition = Vector3.zero;
    private Vector3 targetPosition = Vector3.zero;

    private FieldTile targetField = null;

    private float dropTimer = 0f;
    public override void EnterState(LABPDevice owner, Player player, Animator animator, Animator outlineAnimator)
    {
        base.EnterState(owner, player, animator, outlineAnimator);

        owner.ClosePointCommand();

        currentPlaceState = PlaceState.None;

        if (player.OnStandingPiece != null)
        {
            targetField = player.OnStandingPiece;
            targetPosition = targetField.transform.position + Vector3.up * (owner.transform.localScale.y * 0.5f);
            startPosition = targetPosition;
            startPosition.y += owner.transform.position.y;
        }
        else
        {
            Debug.LogWarning("Player is not standing on a valid field tile.");
            owner.ChangeState("chase");
        }

        if (stonePrefab == null)
            stonePrefab = Resources.Load<GameObject>("Prefabs/Stone_Komanoko");
        {
            if (stonePrefab == null)
            {
                Debug.LogError("Stone prefab is not assigned in LABP_Place.");
                owner.ChangeState("chase");
            }
        }

        TurnManager.Instance?.SetTimerStopped(true);
    }


    public override void UpdateState()
    {
        base.UpdateState();

    }

    public override void FixedUpdateState()
    {

        var inf = animator.GetCurrentAnimatorStateInfo(0);
        switch (currentPlaceState)
        {
            case PlaceState.None:

                if (Vector3.Distance(owner.transform.position, startPosition) > 0.1f)
                {
                    var movePosition = Vector3.Lerp(owner.transform.position, startPosition, Time.deltaTime / MoveDuration);
                    owner.transform.position = movePosition;
                    // Y180方向へラープさせる
                    owner.transform.rotation = Quaternion.Lerp(owner.transform.rotation, Quaternion.Euler(0f, 180f, 0f), Time.deltaTime / MoveDuration);

                }
                else
                {
                    owner.transform.position = startPosition;
                    currentPlaceState = PlaceState.StartUp;
                    animator.SetBool("bPlace", true);
                    outlineAnimator.SetBool("bPlace", true);
                }
                break;

            case PlaceState.StartUp:
                // 上昇100%ではなく、下降アニメーションへの移行を検知する
                if (inf.IsName("Place_Down"))
                {
                    currentPlaceState = PlaceState.Dropping;

                    // 同じFixedUpdate内で下降処理も実行する
                    goto case PlaceState.Dropping;
                }
                break;

            case PlaceState.Dropping:
                if (!inf.IsName("Place_Down"))
                    break;

                float progress = Mathf.Clamp01(inf.normalizedTime);

                // 毎回「現在位置」からではなく、固定の開始位置から補間する
                owner.transform.position =
                    Vector3.Lerp(startPosition, targetPosition, progress);

                if (progress >= 1f)
                {
                    owner.transform.position = targetPosition;
                    dropTimer = 0f;

                    // 先に状態を進め、着地処理の繰り返しを防ぐ
                    currentPlaceState = PlaceState.EndDrop;

                    EffectManager.Instance?.PlayEffect(
                        owner.GetPlaceEffectKey(),
                        targetPosition,
                        Quaternion.identity);

                    if (SEManager.Instance != null)
                    {
                        SEManager.Instance.PlaySE("Connect_1", targetPosition);
                        SEManager.Instance.PlaySE("Connect_2", targetPosition);
                    }
                }
                break;

            case PlaceState.EndDrop:
                dropTimer += Time.fixedDeltaTime;
                if (dropTimer >= waitTimeAfterDrop)
                {
                    currentPlaceState = PlaceState.EffectWait;
                }
                break;


            case PlaceState.EffectWait:
                Stone stone = Instantiate(stonePrefab).GetComponent<Stone>();
                stone.SetOwner(player);
                targetField.PutStone(stone,player.TeamColor.r > player.TeamColor.b ? "Red" : "Blue");
                //---------------------------------------------------------------
                if (TurnManager.Instance != null)
                    TurnManager.Instance.ConsumeTurn(player);
                //---------------------------------------------------------------


                owner.ChangeState("chase");
                break;
        }

    }

    public override void ExitState()
    {
        base.ExitState();
        animator.SetBool("bPlace", false);
        outlineAnimator.SetBool("bPlace", false);
    }

}