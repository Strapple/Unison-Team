using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Joystick References")]
    public RectTransform background;
    public RectTransform handle;

    [Header("Settings")]
    [Range(0f, 0.5f)] public float deadZone = 0.1f;
    public float handleRange = 1f;

    public Vector2 Direction { get; private set; } = Vector2.zero;
    public float Horizontal => Direction.x;
    public float Vertical => Direction.y;
    public bool IsHeld { get; private set; } = false;

    private Canvas parentCanvas;
    private Camera uiCamera;

    void Awake()
    {
        if (background == null) background = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCamera = parentCanvas.worldCamera;
    }

    void OnDisable()
    {
        ResetJoystick();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        IsHeld = true;
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (background == null) return;

        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        Camera cam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? (eventData.pressEventCamera != null ? eventData.pressEventCamera : uiCamera)
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, cam, out Vector2 localPoint))
        {
            Vector2 radius = background.sizeDelta * 0.5f;
            if (radius.x <= 0f || radius.y <= 0f) return;

            Vector2 normalized = new Vector2(localPoint.x / radius.x, localPoint.y / radius.y);
            if (normalized.magnitude > 1f)
                normalized = normalized.normalized;

            Direction = normalized.magnitude < deadZone ? Vector2.zero : normalized;

            if (handle != null)
                handle.anchoredPosition = normalized * radius * handleRange;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ResetJoystick();
    }

    public void ResetJoystick()
    {
        IsHeld = false;
        Direction = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }
}
