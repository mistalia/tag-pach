using UnityEngine;

public sealed class ReleaseControllerSessionOnTitle : MonoBehaviour
{
    private void Awake()
    {
        // A new title selection must use its own mode's registration settings.
        ControllerSessionManager previousSession = ControllerSessionManager.Instance;
        if (previousSession != null)
            Destroy(previousSession.gameObject);
    }
}
