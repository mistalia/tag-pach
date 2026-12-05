using TMPro;
using UnityEngine;

// 再戦準備画面の表示とタイマー表示を管理する
public sealed class RematchReadyView : MonoBehaviour
{
    [Header("Ready")]
    [SerializeField]
    private GameObject readyView;

    [Header("Timer")]
    [SerializeField]
    private TMP_Text remainingTimeText;

    [Header("Hide During Rematch Preparation")]
    [SerializeField]
    private GameObject[] objectsToHide;

    [Header("Turn Timer")]
    [SerializeField]
    private Color rematchTimerColor = Color.white;

    private bool[] previousActiveStates;

    private RematchReadyManager manager;

    private void Start()
    {
        manager = RematchReadyManager.Instance;

        if (manager == null)
        {
            Debug.LogError("[RematchReadyView] RematchReadyManagerが存在しません。", this);
            enabled = false;
            return;
        }

        manager.RemainingTimeChanged += HandleRemainingTimeChanged;

        manager.RematchPreparationStarted += HandleRematchPreparationStarted;
        HandleRemainingTimeChanged(manager.RemainingTime);

        SetActive(readyView, manager.IsReadyPhaseActive);
    }

    private void OnDestroy()
    {
        if (manager == null)
            return;

        manager.RemainingTimeChanged -= HandleRemainingTimeChanged;
        manager.RematchPreparationStarted -= HandleRematchPreparationStarted;
    }

    private void HandleRematchPreparationStarted()
    {
        if (TurnUI.Instance != null)
            TurnUI.Instance.SetColor(rematchTimerColor);

        HideObjects();
        SetActive(readyView, true);
    }

    private void HandleRemainingTimeChanged(float remainingTime)
    {
        if (remainingTimeText != null)
            remainingTimeText.text = Mathf.CeilToInt(remainingTime).ToString();

        if (manager != null && manager.IsReadyPhaseActive && TurnUI.Instance != null)
            TurnUI.Instance.SetTimeText(Mathf.CeilToInt(remainingTime).ToString());
    }

    private static void SetActive(GameObject target, bool isActive)
    {
        if (target != null)
            target.SetActive(isActive);
    }

    public void FinishRematchView()
    {
        SetActive(readyView, false);
        RestoreHiddenObjects();
    }

    private void HideObjects()
    {
        if (previousActiveStates != null)
            return;

        previousActiveStates = new bool[objectsToHide.Length];

        for (int index = 0; index < objectsToHide.Length; index++)
        {
            GameObject target = objectsToHide[index];

            if (target == null)
                continue;

            previousActiveStates[index] = target.activeSelf;
            target.SetActive(false);
        }
    }

    private void RestoreHiddenObjects()
    {
        if (previousActiveStates == null)
            return;

        for (int index = 0; index < objectsToHide.Length; index++)
        {
            GameObject target = objectsToHide[index];

            if (target != null)
                target.SetActive(previousActiveStates[index]);
        }

        previousActiveStates = null;
    }
}