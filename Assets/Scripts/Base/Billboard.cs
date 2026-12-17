using UnityEngine;

public class Billboard : MonoBehaviour
{
    [SerializeField] private Transform target;

    private void Start()
    {
        if (target == null)
        {
            target = Camera.main.transform;
        }
    }
    private void FixedUpdate()
    {
        if (target != null)
        {
            if (target == Camera.main.transform)
            {
                target = Camera.main.transform;
            }
            else
            {
                transform.LookAt(target);
            }
        }
    }
}
