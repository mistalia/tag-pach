using UnityEngine;

[System.Serializable]
public sealed class WinCameraPoint
{
    [SerializeField, Tooltip("‚±‚Ì‰æŠp‚ÅMainCamera‚ð”z’u‚·‚éTransform")]
    private Transform point;

    [SerializeField, Min(0.0f), Tooltip("Individual•ûŽ®‚ÅA‚±‚ÌCameraPoint‚É“ž’…‚µ‚Ä‚©‚ç•\Ž¦‚ðˆÛŽ‚·‚éŽžŠÔ(•b)")]
    private float duration = 1.0f;

    public Transform Point => point;
    public float Duration => duration;
}