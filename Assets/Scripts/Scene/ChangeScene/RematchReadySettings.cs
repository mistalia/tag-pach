using UnityEngine;

// Äí€”õ‚Ì§ŒÀŽžŠÔ‚ðÝ’è‚·‚é
[CreateAssetMenu(fileName = "RematchReadySettings", menuName = "Rematch/Ready Settings")]
public sealed class RematchReadySettings : ScriptableObject
{
    [Header("Ready")]
    [SerializeField, Min(0.1f)]
    private float timeLimit = 15.0f;

    public float TimeLimit => timeLimit;
    public bool IsValid => IsPositiveFinite(timeLimit);

    private static bool IsPositiveFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0.0f;
    }
}