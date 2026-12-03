using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public sealed class TitleMenuButtonAnimation : MonoBehaviour, ISelectHandler, IDeselectHandler,
    IPointerEnterHandler
{
    [SerializeField, Range(1.0f, 1.2f)] private float selectedScale = 1.04f;
    [SerializeField] private RectTransform cursor;
    private Vector2 cursorOrigin;

    private Vector3 initialScale;
    private Button button;
    private bool isSelected;

    private void Awake()
    {
        button = GetComponent<Button>();
        initialScale = transform.localScale;
        if (cursor != null)
            cursorOrigin = cursor.anchoredPosition;
    }

    private void Update()
    {
        ApplySelectionVisual();
    }

    private void ApplySelectionVisual()
    {
        bool isHighlighted = isSelected && button.IsInteractable();
        transform.localScale = initialScale * (isHighlighted ? selectedScale : 1.0f);
        if (cursor != null)
        {
            cursor.gameObject.SetActive(isHighlighted);
            if (isHighlighted)
                cursor.anchoredPosition = cursorOrigin + Vector2.right * (6f * Mathf.Sin(Time.unscaledTime * 6f));
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        bool shouldPlaySound = !isSelected && button != null && button.IsInteractable();

        isSelected = true;
        ApplySelectionVisual();

        
        if (shouldPlaySound)
        {
            SEManager.Instance?.PlaySE("Cursor");
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        ApplySelectionVisual();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.IsInteractable() && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    private void OnDisable()
    {
        isSelected = false;
        if (button != null)
            transform.localScale = initialScale;
        if (cursor != null)
            cursor.gameObject.SetActive(false);
    }
}
