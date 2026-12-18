using UnityEngine;

public class OutlineContoroler : MonoBehaviour
{
    private Renderer[] outlineRenderers;

    private void Awake()
    {
        outlineRenderers =
            GetComponentsInChildren<Renderer>(true);
    }

    public void SetVisible(bool visible)
    {
        foreach (Renderer target in outlineRenderers)
        {
            if (target == null)
                continue;

            target.forceRenderingOff = !visible;
        }
    }
}
