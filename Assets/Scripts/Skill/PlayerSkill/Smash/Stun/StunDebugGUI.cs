using UnityEngine;

public class StunDebugGUI : MonoBehaviour
{
    [SerializeField] private Player Magnifica;
    [SerializeField] private Player Oshiro;

    [SerializeField] private Color textColor = Color.white;

#if UNITY_EDITOR
    private void OnGUI()
    {
        GUI.color = textColor;

        float x = Screen.width - 250.0f;

        if (Magnifica != null)
        {
            DrawLabelWithShadow(new Rect(x, 10, 300, 30), $"MAGNIFICA STUN : {Magnifica.CurrentStunValue:F1} / {Magnifica.StunThreshold:F1}");

            string recoveryText = Magnifica.CurrentStunValue > 0.0f
                ? $"{Magnifica.StunRecoveryRemainingTime:F1}s"
                : "Stopped";

            DrawLabelWithShadow(new Rect(x, 40, 300, 30), $"MAGNIFICA RECOVERY : {recoveryText}");
        }

        if (Oshiro != null)
        {
            DrawLabelWithShadow(new Rect(x, 80, 300, 30), $"OSHIRO STUN : {Oshiro.CurrentStunValue:F1} / {Oshiro.StunThreshold:F1}");

            string recoveryText = Oshiro.CurrentStunValue > 0.0f
                ? $"{Oshiro.StunRecoveryRemainingTime:F1}s"
                : "Stopped";

            DrawLabelWithShadow(new Rect(x, 110, 300, 30), $"OSHIRO RECOVERY : {recoveryText}");
        }

        GUI.color = Color.white;
    }

    // •¶Žš‚É‰e‚ð•t‚¯‚Ä•\Ž¦‚·‚é
    private void DrawLabelWithShadow(Rect rect, string text)
    {
        Color originalColor = GUI.color;

        GUI.color = Color.black;
        GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text);

        GUI.color = textColor;
        GUI.Label(rect, text);

        GUI.color = originalColor;
    }
#endif
}