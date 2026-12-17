using UnityEngine;

public class LABPDevice : MonoBehaviour
{
    [Header("Setting")]
    [SerializeField] private LABPStateList stateList;
    [SerializeField] private string initializeStateKey = "chase";
    [SerializeField] private Animator animator;
    [SerializeField] private Animator overrideAnimator;
    [SerializeField] private Player player;
    [SerializeField] private ParticleSystem MoveEffect;
    [SerializeField] private ParticleSystem AuraEffect;
    private SearchSkill searchSkill;

    [SerializeField] private string spawnEffectKey = "Spawn_";
    public string GetSpawnEffectKey() => spawnEffectKey;
    [SerializeField] private string placeEffectKey = "Place_";

    [SerializeField] private string deviceKey = "Gasha";
    public string GetPlaceEffectKey() => placeEffectKey;

    private LABPCommandPointController pointController;

    private LABPState currentState;

    public bool IsPlacing => currentState is LABP_Place;

    private void Awake()
    {
        if(!animator)
        {
            animator = GetComponentInChildren<Animator>(true);

            if (!animator)
            {
                Debug.LogError("LABPDevice: Animator is not found");
                return;
            }
        }

        if(!overrideAnimator)
        {
 
            Debug.LogError("LABPDevice: Override Animator is not found");
            return;
        }

        if (!player)
        {
            Debug.LogError("LABPDevice: Player is not found");
            return;
        }

        //------------------------------------------------------------------- 
        pointController = GetComponent<LABPCommandPointController>();

        if (pointController == null)
        {
            Debug.LogError("LABPDevice: LABPCommandPointController is not found", this);
        }
        //-------------------------------------------------------------------

        searchSkill = player.GetComponent<SearchSkill>();
        StopMoveEffect();
        StopAuraEffect();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if(player.GetLABPDevice() == null || player.GetLABPDevice() != this)
        {
            player.SetLABPDevice(this);
        }

        stateList.CreateRunTimeCopies();
        ChangeState(initializeStateKey);
    }

    // Update is called once per frame
    void Update()
    {
        currentState?.UpdateState();
    }

    private void LateUpdate()
    {
        if (AuraEffect == null)
            return;

        if (player != null && player.isActiveAndEnabled &&
            searchSkill != null && searchSkill.CanUse())
            PlayAuraEffect();
        else
            StopAuraEffect();
    }

    private void OnDisable()
    {
        StopAuraEffect();
    }

    private void FixedUpdate()
    {
        currentState?.FixedUpdateState();
    }

    private void OnDestroy()
    {
        stateList.DestroyRunTimeCopies();
    }

    public void ChangeState(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            Debug.LogError("LABPDevice: State key is null or empty");
            return;
        }
        if (!stateList.TryGetRuntimeState(key, out LABPState nextState))
        {
            Debug.LogError($"LABPDevice: State not found ({key})");
            return;
        }
        if (currentState == nextState)
        {
            return;
        }
        currentState?.ExitState();
        currentState = nextState;
        currentState.EnterState(this, player, animator, overrideAnimator);
    }

    //-------------------------------------------------------------------

    public bool IsCommanding()
    {
        return currentState is LABP_Command;
    }
    // =====================================
    // 新しい位置指定コマンド
    // =====================================

    public void OpenPointCommand()
    {
        if (IsCommanding() || IsPlacing )
        {
            return;
        }

        pointController?.OpenCommand();
    }

    public void SelectPointPosition(Vector2 input)
    {
        pointController?.SelectPosition(input);
    }

    public void ConfirmPointCommand()
    {
        if (pointController == null ||
            !pointController.IsCommandOpen ||
            IsCommanding() ||
            IsPlacing)
        {
            return;
        }

        // Pointの位置を確定
        pointController.ConfirmCommand();

        if (!HasConfirmedPoint())
        {
            return;
        }

        // Commandステートへ遷移
        ChangeState("command");

        // ステート遷移に失敗した場合の後処理
        if (!IsCommanding())
        {
            ClosePointCommand();
        }
    }

    public void ClosePointCommand()
    {
        pointController?.CloseCommand();
    }

    public void ShowCommandPin()
    {
        pointController?.ShowPin();
    }

    public bool IsPointCommandOpen()
    {
        return pointController != null &&
               pointController.IsCommandOpen;
    }

    public bool HasConfirmedPoint()
    {
        return pointController != null &&
               pointController.HasConfirmedPosition();
    }

    public Vector3 GetCommandPointPosition()
    {
        return pointController != null
            ? pointController.GetTargetPosition()
            : Vector3.zero;
    }

    public Player GetPlayer()
    {
        return player;
    }
    //-------------------------------------------------------------------

    public void PlayMoveEffect()
    {
        if (MoveEffect && !MoveEffect.isPlaying)
        {
            MoveEffect.Play();
        }
    }

    public void StopMoveEffect()
    {
        if (MoveEffect && MoveEffect.isPlaying)
        {
            MoveEffect.Stop();
        }
    }
    
    public void PlayAuraEffect()
    {
        if(AuraEffect && !AuraEffect.isPlaying)
        {
            EffectManager.Instance.PlayEffect("Recast",transform.position,Quaternion.identity);
            AuraEffect.Play();
        }
    }

    public void StopAuraEffect()
    {
        if(AuraEffect && AuraEffect.isPlaying)
        {
            AuraEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    public void PlaySearch()
    {
        animator?.SetTrigger("tSearch");
        overrideAnimator?.SetTrigger("tSearch");
        SEManager.Instance?.PlaySE("Search", player.transform.position);
        EffectManager.Instance?.PlayEffect("Search_" + deviceKey, player.transform.position);
    }
}