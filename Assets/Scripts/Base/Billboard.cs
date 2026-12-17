using UnityEngine;

public class Billboard : MonoBehaviour
{
    [SerializeField] private Transform target;

    private void LateUpdate()
    {
        if (target == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
                return;

            target = mainCamera.transform;
        }

        transform.rotation = target.rotation;
    }
}
