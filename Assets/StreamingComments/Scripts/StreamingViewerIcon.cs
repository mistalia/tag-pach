using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class StreamingViewerIcon : MonoBehaviour
{
    [SerializeField] private Sprite[] icons;

    private void Awake()
    {
        if (icons == null || icons.Length == 0)
            return;

        GetComponent<Image>().sprite = icons[Random.Range(0, icons.Length)];
    }
}