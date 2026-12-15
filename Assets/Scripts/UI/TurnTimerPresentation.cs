using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(TurnUI))]
public sealed class TurnTimerPresentation : MonoBehaviour
{
    [SerializeField] private Image teamColorSource;
    [SerializeField] private Image face;
    [SerializeField] private TurnTimerGraphic pulse;
    [SerializeField] private TurnTimerGraphic timeBar;
    [SerializeField] private Sprite blueFace;
    [SerializeField] private Sprite orangeFace;
    [SerializeField] private Sprite blueWin;
    [SerializeField] private Sprite blueWinInactive;
    [SerializeField] private Sprite orangeWin;
    [SerializeField] private Sprite orangeWinInactive;
    [SerializeField] private Image[] blueWins;
    [SerializeField] private Image[] orangeWins;

    private const int WarningSeconds = 5;
    private const float PulseDuration = 0.38f;
    private const float WinGlowDuration = 0.58f;

    private TurnUI turnUI;
    private int lastDisplayedSecond = -1;
    private string secondsText;
    private Outline[] blueGlows;
    private Outline[] orangeGlows;
    private TurnManager previousTurnManager;
    private int previousTurn = -1;
    private bool wasRematch;
    private float initialTime;
    private float pulseEnds;
    private int warningSecond;
    private int shownBlueWins = -1;
    private int shownOrangeWins = -1;
    private float blueGlowEnds;
    private float orangeGlowEnds;

    private void Awake()
    {
        turnUI = GetComponent<TurnUI>();
        blueGlows = CreateGlows(blueWins);
        orangeGlows = CreateGlows(orangeWins);
    }

    private void LateUpdate()
    {
        bool isOrange = IsOrange(teamColorSource.color);
        face.sprite = isOrange ? orangeFace : blueFace;
        TurnManager turn = TurnManager.Instance;
        RematchReadyManager rematch = RematchReadyManager.Instance;
        bool isRematch = rematch != null && rematch.IsReadyPhaseActive;
        if (isRematch || turn != null)
            UpdateCountdown(turn, rematch, isRematch);

        UpdatePulse(isOrange);
        UpdateWins(turn);
    }

    private void UpdateCountdown(TurnManager turn, RematchReadyManager rematch, bool isRematch)
    {
        int turnNumber = turn != null ? turn.GetTurnCount() : 0;
        float remaining = Mathf.Max(0f, isRematch ? rematch.RemainingTime : turn.GetTurnTimer());
        int second = Mathf.CeilToInt(remaining);
        if (isRematch || turn.IsBattleStarted())
        {
            if (second != lastDisplayedSecond)
            {
                lastDisplayedSecond = second;
                secondsText = second.ToString();
            }

            // The legacy countdown writes truncated seconds during Update.
            turnUI.SetTimeText(second == 0 && !isRematch ? string.Empty : secondsText);
        }

        if (previousTurnManager != turn || wasRematch != isRematch || previousTurn != turnNumber)
        {
            initialTime = remaining;
            warningSecond = 0;
            pulse.enabled = false;
            previousTurnManager = turn;
            previousTurn = turnNumber;
            wasRematch = isRematch;
        }

        // Capture the clock's starting value through its existing public interface.
        initialTime = Mathf.Max(initialTime, remaining);
        float ratio = initialTime > 0f ? Mathf.Clamp01(remaining / initialTime) : 0f;
        timeBar.SetFill(ratio);

        bool counting = isRematch || (turn != null && turn.GetCurrentStateType() == TurnStateType.Playing);
        if (!counting || second <= 0 || second > WarningSeconds)
        {
            pulse.enabled = false;
            if (second > WarningSeconds)
                warningSecond = 0;
            return;
        }

        if (warningSecond == second)
            return;

        warningSecond = second;
        pulseEnds = Time.unscaledTime + PulseDuration;
        pulse.enabled = true;
    }

    private void UpdatePulse(bool isOrange)
    {
        float elapsed = 1f - (pulseEnds - Time.unscaledTime) / PulseDuration;
        if (!pulse.enabled || elapsed >= 1f)
        {
            pulse.enabled = false;
            face.rectTransform.localScale = Vector3.one;
            return;
        }

        float bump = 1f - Mathf.Clamp01(Mathf.Abs(elapsed - 0.19f) / 0.34f);
        face.rectTransform.localScale = Vector3.one * (1f + 0.07f * bump);
        float spread = 1f - (1f - elapsed) * (1f - elapsed);
        pulse.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.05f, 1.29f, spread);
        float opacity = Mathf.Clamp01(elapsed / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, elapsed));
        pulse.color = isOrange ? new Color(1f, 0.65f, 0.2f, opacity) : new Color(0.36f, 0.8f, 1f, opacity);
    }

    private void UpdateWins(TurnManager turn)
    {
        BattleManager battle = BattleManager.Instance;
        Player player1 = turn != null ? turn.GetPlayer1() : null;
        Player player2 = turn != null ? turn.GetPlayer2() : null;
        if (battle == null || player1 == null || player2 == null)
            return;

        bool firstIsOrange = IsOrange(player1.TeamColor);
        int first = battle.GetPlayer1Wins();
        int second = battle.GetPlayer2Wins();
        UpdateWinTeam(orangeWins, orangeGlows, firstIsOrange ? first : second, orangeWin, orangeWinInactive,
            new Color(1f, 0.65f, 0.2f), ref shownOrangeWins, ref orangeGlowEnds);
        UpdateWinTeam(blueWins, blueGlows, firstIsOrange ? second : first, blueWin, blueWinInactive,
            new Color(0.25f, 0.8f, 1f), ref shownBlueWins, ref blueGlowEnds);
    }

    private static bool IsOrange(Color color) => color.r > color.b;

    private static Outline[] CreateGlows(Image[] icons)
    {
        var glows = new Outline[icons.Length];
        for (int index = 0; index < icons.Length; index++)
        {
            var glow = icons[index].gameObject.AddComponent<Outline>();
            glow.effectDistance = new Vector2(2.5f, 2.5f);
            glow.enabled = false;
            glows[index] = glow;
        }
        return glows;
    }

    private static void UpdateWinTeam(Image[] icons, Outline[] glows, int wins, Sprite active, Sprite inactive,
        Color glowColor, ref int shownWins, ref float glowEnds)
    {
        float now = Time.unscaledTime;
        if (shownWins != wins)
        {
            bool earnedWin = shownWins >= 0 && wins > shownWins && wins <= icons.Length;
            glowEnds = earnedWin ? now + WinGlowDuration : 0f;
            shownWins = wins;
            for (int index = 0; index < icons.Length; index++)
            {
                bool animating = earnedWin && index == wins - 1;
                icons[index].sprite = index < wins && !animating ? active : inactive;
                icons[index].rectTransform.localScale = Vector3.one;
                glows[index].enabled = false;
            }
        }

        if (glowEnds == 0f)
            return;

        int slot = wins - 1;
        Image icon = icons[slot];
        Outline glow = glows[slot];
        float elapsed = now - (glowEnds - WinGlowDuration);
        const float flipMidpoint = 0.13f;
        const float flipEnd = 0.25f;
        if (elapsed < flipMidpoint)
        {
            float closing = Mathf.Clamp01(elapsed / flipMidpoint);
            icon.rectTransform.localScale = new Vector3(Mathf.Cos(closing * Mathf.PI * 0.5f), 1f, 1f);
            return;
        }

        icon.sprite = active;
        if (now >= glowEnds)
        {
            icon.rectTransform.localScale = Vector3.one;
            glow.enabled = false;
            glowEnds = 0f;
            return;
        }

        float opening = Mathf.Clamp01((elapsed - flipMidpoint) / (flipEnd - flipMidpoint));
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (elapsed - flipEnd) / (WinGlowDuration - flipEnd));
        float scale = 1f + 0.24f * opening * fade;
        icon.rectTransform.localScale = new Vector3(Mathf.Sin(opening * Mathf.PI * 0.5f) * scale, scale, 1f);
        glowColor.a = opening * fade;
        glow.effectColor = glowColor;
        glow.enabled = true;
    }
}
