using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 1Team分のOK・Cancel・CHANGE・最終確認入力を管理する
public sealed class RematchReadyInput : MonoBehaviour
{
    // 1台分の複製したInput Actionと各Actionをまとめて保持する
    private sealed class ControllerActions
    {
        public InputActionAsset Asset { get; }
        public InputAction Submit { get; }
        public InputAction Cancel { get; }
        public InputAction Change { get; }

        public ControllerActions(InputActionAsset asset, InputAction submit, InputAction cancel, InputAction change)
        {
            Asset = asset;
            Submit = submit;
            Cancel = cancel;
            Change = change;
        }
    }

    [Header("Team")]
    [SerializeField, Range(0, ControllerSessionManager.TeamCount - 1)]
    private int teamIndex;

    [Header("Input Actions")]
    [SerializeField]
    private InputActionAsset inputActions;

    [SerializeField]
    private string submitActionName = "ControllerSelection/Submit";

    [SerializeField]
    private string cancelActionName = "ControllerSelection/Cancel";

    [SerializeField]
    private string changeActionName = "ControllerSelection/Change";

    private ControllerActions firstControllerActions;
    private ControllerActions secondControllerActions;

    private bool isInitialized;

    private RematchReadyManager manager;

    private void Start()
    {
        ControllerSessionManager session = ControllerSessionManager.Instance;

        if (session == null)
        {
            Debug.LogError("[RematchReadyInput] ControllerSessionManagerが存在しません。", this);
            return;
        }

        manager = RematchReadyManager.Instance;

        if (manager == null)
        {
            Debug.LogError("[RematchReadyInput] RematchReadyManagerが存在しません。", this);
            return;
        }

        manager.RematchPreparationStarted += HandleRematchPreparationStarted;
        manager.RematchPreparationCompleted += HandleRematchPreparationCompleted;

        // Controller登録がScene開始後の場合も、登録完了後に入力を初期化する
        session.ControllerRegistered += HandleControllerRegistered;

        TryInitialize();
    }

    private void OnDestroy()
    {
        ControllerSessionManager session = ControllerSessionManager.Instance;

        if (session != null)
            session.ControllerRegistered -= HandleControllerRegistered;

        if (manager != null)
        {
            manager.RematchPreparationStarted -= HandleRematchPreparationStarted;
            manager.RematchPreparationCompleted -= HandleRematchPreparationCompleted;
        }

        ReleaseActions();
    }

    private void HandleControllerRegistered(int registeredTeamIndex, RegisteredController controller)
    {
        if (registeredTeamIndex != teamIndex)
            return;

        TryInitialize();
    }

    // Team内の2台が登録された時点で、それぞれの入力を初期化する
    private void TryInitialize()
    {
        if (isInitialized)
            return;

        ControllerSessionManager session = ControllerSessionManager.Instance;

        if (session == null || session.BindingMode != ControllerBindingMode.FourControllers)
            return;

        if (inputActions == null)
        {
            Debug.LogError("[RematchReadyInput] Input Action Assetが設定されていません。", this);
            return;
        }

        ControllerTeam team = session.GetTeam(teamIndex);

        if (team == null || !team.HasBothControllers)
            return;

        firstControllerActions = CreateControllerActions(team.FirstController, HandleFirstSubmit, HandleFirstCancel, HandleFirstChange);
        secondControllerActions = CreateControllerActions(team.SecondController, HandleSecondSubmit, HandleSecondCancel, HandleSecondChange);

        isInitialized = true;

        SetInputsEnabled(manager != null && manager.IsReadyPhaseActive);
    }

    // Action Assetを複製し、指定されたControllerのDeviceだけを受け付けるように制限する
    private ControllerActions CreateControllerActions(RegisteredController controller, Action<InputAction.CallbackContext> submitHandler, Action<InputAction.CallbackContext> cancelHandler, Action<InputAction.CallbackContext> changeHandler)
    {
        InputActionAsset asset = Instantiate(inputActions);
        asset.devices = new[] { controller.Device };

        InputAction submitAction = asset.FindAction(submitActionName, true);
        InputAction cancelAction = asset.FindAction(cancelActionName, true);
        InputAction changeAction = asset.FindAction(changeActionName, true);

        submitAction.performed += submitHandler;
        cancelAction.performed += cancelHandler;
        changeAction.performed += changeHandler;
        
        return new ControllerActions(asset, submitAction, cancelAction, changeAction);
    }

    private void HandleRematchPreparationStarted()
    {
        SetInputsEnabled(true);
    }

    private void HandleRematchPreparationCompleted()
    {
        SetInputsEnabled(false);
    }

    private void SetInputsEnabled(bool isEnabled)
    {
        if (firstControllerActions != null)
        {
            if (isEnabled)
                firstControllerActions.Asset.Enable();
            else
                firstControllerActions.Asset.Disable();
        }

        if (secondControllerActions != null)
        {
            if (isEnabled)
                secondControllerActions.Asset.Enable();
            else
                secondControllerActions.Asset.Disable();
        }
    }

    private void HandleFirstSubmit(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
            return;

        RematchReadyManager.Instance?.SetPlayerReady(GetFirstControllerNumber(), context.control.device);
    }

    private void HandleFirstCancel(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
            return;

        RematchReadyManager.Instance?.CancelPlayerReady(GetFirstControllerNumber(), context.control.device);
    }

    private void HandleFirstChange(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
            return;

        RematchReadyManager.Instance?.ChangeTeamRoles(teamIndex, context.control.device);
    }

    private void HandleSecondSubmit(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
            return;

        RematchReadyManager.Instance?.SetPlayerReady(GetSecondControllerNumber(), context.control.device);
    }

    private void HandleSecondCancel(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
            return;

        RematchReadyManager.Instance?.CancelPlayerReady(GetSecondControllerNumber(), context.control.device);
    }

    private void HandleSecondChange(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
            return;

        RematchReadyManager.Instance?.ChangeTeamRoles(teamIndex, context.control.device);
    }

    private int GetFirstControllerNumber()
    {
        ControllerTeam team = ControllerSessionManager.Instance?.GetTeam(teamIndex);

        return team?.FirstController?.ControllerNumber ?? -1;
    }

    private int GetSecondControllerNumber()
    {
        ControllerTeam team = ControllerSessionManager.Instance?.GetTeam(teamIndex);

        return team?.SecondController?.ControllerNumber ?? -1;
    }

    // 複製したActionの購読を解除してAssetを破棄する
    private void ReleaseControllerActions(ControllerActions actions, Action<InputAction.CallbackContext> submitHandler, Action<InputAction.CallbackContext> cancelHandler, Action<InputAction.CallbackContext> changeHandler)
    {
        if (actions == null)
            return;

        actions.Submit.performed -= submitHandler;
        actions.Cancel.performed -= cancelHandler;
        actions.Change.performed -= changeHandler;

        actions.Asset.Disable();
        Destroy(actions.Asset);
    }

    private void ReleaseActions()
    {
        ReleaseControllerActions(firstControllerActions, HandleFirstSubmit, HandleFirstCancel, HandleFirstChange);
        ReleaseControllerActions(secondControllerActions, HandleSecondSubmit, HandleSecondCancel, HandleSecondChange);

        firstControllerActions = null;
        secondControllerActions = null;
        isInitialized = false;
    }
}