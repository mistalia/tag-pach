using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TitleSceneController : MonoBehaviour
{
    [Header("Menu")]
    [SerializeField] private Button twoPlayerButton;
    [SerializeField] private Button fourPlayerButton;
    [SerializeField] private CanvasGroup menuCanvasGroup;
    [SerializeField] private Text statusText;

    [Header("Controller Registration")]
    [SerializeField] private string registrationSceneName = "BindScene";
    [SerializeField] private ControllerSessionManager twoPlayerSessionPrefab;
    [SerializeField] private ControllerSessionManager fourPlayerSessionPrefab;

    [Header("Presentation")]
    [SerializeField] private TitleEntranceAnimation entranceAnimation;
    [SerializeField, Min(0.0f)] private float entranceDuration = 0.65f;

    private enum QuitKey { Up, Down, Left, Right, B, A }

    private static readonly QuitKey[] QuitSequence =
    {
        QuitKey.Up, QuitKey.Up, QuitKey.Down, QuitKey.Down,
        QuitKey.Left, QuitKey.Right, QuitKey.Left, QuitKey.Right, QuitKey.B, QuitKey.A
    };

    private bool isTransitioning;
    private int quitSequenceIndex;
    private float lastQuitKeyTime;

    private void OnEnable()
    {
        InputSystem.onAfterUpdate += CheckQuitSequence;
        if (twoPlayerButton != null)
            twoPlayerButton.onClick.AddListener(StartTwoPlayerGame);
        if (fourPlayerButton != null)
            fourPlayerButton.onClick.AddListener(StartFourPlayerGame);
    }

    private IEnumerator Start()
    {
        if (twoPlayerButton == null || fourPlayerButton == null || menuCanvasGroup == null)
        {
            Debug.LogError("[TitleSceneController] Menu references are not configured.", this);
            enabled = false;
            yield break;
        }

        menuCanvasGroup.interactable = false;
        if (entranceAnimation != null && entranceAnimation.isActiveAndEnabled)
            yield return entranceAnimation.Play();
        else
            yield return FadeMenu(0.0f, 1.0f, entranceDuration);
        menuCanvasGroup.interactable = true;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(twoPlayerButton.gameObject);
    }

    private void OnDisable()
    {
        InputSystem.onAfterUpdate -= CheckQuitSequence;
        quitSequenceIndex = 0;
        if (twoPlayerButton != null)
            twoPlayerButton.onClick.RemoveListener(StartTwoPlayerGame);
        if (fourPlayerButton != null)
            fourPlayerButton.onClick.RemoveListener(StartFourPlayerGame);
    }

    private void CheckQuitSequence()
    {
        if (isTransitioning || menuCanvasGroup == null || !menuCanvasGroup.interactable)
            return;

        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        QuitKey key;
        if (keyboard?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true)
            key = QuitKey.Up;
        else if (keyboard?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true)
            key = QuitKey.Down;
        else if (keyboard?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true)
            key = QuitKey.Left;
        else if (keyboard?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true)
            key = QuitKey.Right;
        else if (keyboard?.bKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
            key = QuitKey.B;
        else if (keyboard?.aKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            key = QuitKey.A;
        else
            return;

        float now = Time.unscaledTime;
        if (now - lastQuitKeyTime > 2f)
            quitSequenceIndex = 0;
        lastQuitKeyTime = now;

        if (key == QuitSequence[quitSequenceIndex])
            quitSequenceIndex++;
        else
            quitSequenceIndex = key == QuitKey.Up ? 1 : 0;

        if (quitSequenceIndex != QuitSequence.Length)
            return;

        quitSequenceIndex = 0;
        isTransitioning = true;
        menuCanvasGroup.interactable = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void StartTwoPlayerGame()
    {
        StartGame(twoPlayerSessionPrefab, ControllerBindingMode.TwoControllers);
    }

    public void StartFourPlayerGame()
    {
        StartGame(fourPlayerSessionPrefab, ControllerBindingMode.FourControllers);
    }

    private void StartGame(ControllerSessionManager sessionPrefab, ControllerBindingMode bindingMode)
    {
        if (isTransitioning || menuCanvasGroup == null || !menuCanvasGroup.interactable)
            return;

        if (sessionPrefab == null || sessionPrefab.BindingMode != bindingMode)
        {
            ShowError("コントローラー設定を確認してください。");
            return;
        }

        if (string.IsNullOrWhiteSpace(registrationSceneName) ||
            !Application.CanStreamedLevelBeLoaded(registrationSceneName))
        {
            ShowError("コントローラー登録シーンがビルド設定にありません。");
            return;
        }

        isTransitioning = true;
        menuCanvasGroup.interactable = false;
        SEManager.Instance?.PlaySE("Submit");
        LoadRegistrationScene(sessionPrefab);
    }

    private void LoadRegistrationScene(ControllerSessionManager sessionPrefab)
    {
        ControllerSessionManager session = ControllerSessionManager.Instance;
        if (session == null)
            session = Instantiate(sessionPrefab);

        if (session.BindingMode != sessionPrefab.BindingMode)
            session.SetBindingMode(sessionPrefab.BindingMode);
        else
            session.AutoRegisterConnectedDevices();
        session.ResetAllReadyStates();
        if (TeamPlayerAssignmentManager.Instance != null)
            TeamPlayerAssignmentManager.Instance.ResetAssignments();

        TitleSceneWipe.Load(registrationSceneName);
    }

    private IEnumerator FadeMenu(float fromAlpha, float toAlpha, float duration)
    {
        menuCanvasGroup.alpha = fromAlpha;
        float elapsed = 0.0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            menuCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        menuCanvasGroup.alpha = toAlpha;
    }

    private void ShowError(string message)
    {
        if (statusText != null)
            statusText.text = message;
        Debug.LogError($"[TitleSceneController] {message}", this);
    }
}
