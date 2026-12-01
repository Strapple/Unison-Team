using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Memberikan efek hover dan tekan (squish &amp; stretch) yang responsif pada tombol UI.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale Settings")]
    public float hoverScale = 1.06f;
    public float pressedScale = 0.93f;
    public float animSpeed = 16f;

    private Button button;
    private Vector3 baseScale;
    private bool isHovered = false;
    private bool isPressed = false;
    private bool initialized = false;

    void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        initialized = true;
    }

    void OnEnable()
    {
        if (!initialized) return;
        isHovered = false;
        isPressed = false;
        transform.localScale = baseScale;
    }

    void OnDisable()
    {
        if (!initialized) return;
        isHovered = false;
        isPressed = false;
        transform.localScale = baseScale;
    }

    void Update()
    {
        float multiplier = 1f;
        if (button == null || button.interactable)
        {
            if (isPressed) multiplier = pressedScale;
            else if (isHovered) multiplier = hoverScale;
        }

        Vector3 target = baseScale * multiplier;
        transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * animSpeed);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button != null && !button.interactable) return;
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }
}
