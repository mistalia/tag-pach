using UnityEngine;

// •ûŒüŽw’è
public enum FieldRevealDirection
{
    TopRightToBottomLeft,
    TopLeftToBottomRight,
    BottomRightToTopLeft,
    BottomLeftToTopRight,
    LeftToRight,
    RightToLeft,
    TopToBottom,
    BottomToTop
}

// •ûŒü‚ÌŒˆ’è•û–@
public enum FieldRevealDirectionMode
{
    Fixed,
    Random
}

[CreateAssetMenu(fileName = "FieldRevealEventSettings", menuName = "Field Events/Reveal Settings")]
public class FieldRevealEventSettings : ScriptableObject
{
    [Header("Event Interval")]
    [SerializeField, Min(1)]
    private int minimumTurns = 3;

    [SerializeField, Min(1)]
    private int maximumTurns = 6;

    [Header("Reveal Animation")]
    [SerializeField, Min(0.01f)]
    private float expansionSpeed = 5.0f;

    [Header("Stone Reveal")]
    [SerializeField, Min(0.0f)]
    private float revealDuration = 2.0f;

    [SerializeField, Min(0.0f)]
    private float fadeDuration = 1.0f;

    [Header("Reveal Direction")]
    [SerializeField]
    private FieldRevealDirectionMode directionMode = FieldRevealDirectionMode.Fixed;

    [SerializeField]
    private FieldRevealDirection fixedDirection = FieldRevealDirection.TopRightToBottomLeft;

    [Header("Event Overlap")]
    [SerializeField]
    private bool allowDuringBombFever = false;

    public int MinimumTurns => minimumTurns;
    public int MaximumTurns => Mathf.Max(minimumTurns, maximumTurns);

    public float ExpansionSpeed => expansionSpeed;
    public float RevealDuration => revealDuration;
    public float FadeDuration => fadeDuration;

    public FieldRevealDirectionMode DirectionMode => directionMode;
    public FieldRevealDirection FixedDirection => fixedDirection;

    public bool AllowDuringBombFever => allowDuringBombFever;
}