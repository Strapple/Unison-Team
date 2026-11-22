using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("View")]
    public Vector3 defaultPosition;
    public float defaultSize;
    public float shopSize;

    [Header("Zoom Settings")]
    public float zoomSize;
    public float yOffset;
    public float moveSpeed;

    [Header("Pengaturan Geser Map (Panning)")]
    public int panMouseButton;
    public Vector2 minBounds;
    public Vector2 maxBounds;

    private Camera cam;
    private Vector3 targetPosition;
    private float targetSize;
    private bool isZoomed = false;
    private bool isPaused = false;

    private Plane groundPlane;
    private Vector3 dragOrigin;
    private bool isDragging = false;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;

        defaultPosition = transform.position;
        cam.orthographicSize = defaultSize;

        targetPosition = defaultPosition;
        targetSize = defaultSize;

        groundPlane = new Plane(Vector3.up, Vector3.zero);
    }

    void Update()
    {
        if (isPaused)
        {
            isDragging = false;
            cam.orthographicSize = shopSize;
            return;
        }

        HandleMapPanning();

        targetPosition.x = Mathf.Clamp(targetPosition.x, minBounds.x, maxBounds.x);
        targetPosition.z = Mathf.Clamp(targetPosition.z, minBounds.y, maxBounds.y);

        if (isDragging)
        {
            transform.position = targetPosition;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSpeed);
        }

        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, Time.deltaTime * moveSpeed);
    }

    void HandleMapPanning()
    {
        if (Mouse.current == null) return;

        bool isPressed = GetMouseButtonState(panMouseButton, true);
        bool isHeld = GetMouseButtonState(panMouseButton, false);

        if (isPressed)
        {
            isDragging = true;
        }

        if (isHeld && isDragging)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            float unitsPerPixel = (cam.orthographicSize * 2f) / Screen.height;

            float moveX = -mouseDelta.x * unitsPerPixel;
            float moveZ = -mouseDelta.y * unitsPerPixel;

            targetPosition += new Vector3(moveX, 0f, moveZ);
        }
        else if (!isHeld)
        {
            isDragging = false;
        }
    }

    bool GetMouseButtonState(int buttonIndex, bool justPressed)
    {
        if (buttonIndex == 0)
            return justPressed ? Mouse.current.leftButton.wasPressedThisFrame : Mouse.current.leftButton.isPressed;
        if (buttonIndex == 1)
            return justPressed ? Mouse.current.rightButton.wasPressedThisFrame : Mouse.current.rightButton.isPressed;
        if (buttonIndex == 2)
            return justPressed ? Mouse.current.middleButton.wasPressedThisFrame : Mouse.current.middleButton.isPressed;
        return false;
    }

    public void SetPause(bool pauseState)
    {
        isPaused = pauseState;

        if (isPaused)
        {
            if (cam != null) cam.orthographicSize = shopSize;
        }
        else
        {
            targetPosition = defaultPosition;
            targetSize = defaultSize;
        }
    }

    public void ZoomTo(Vector3 regionWorldPos)
    {
        if (isPaused) return;

        targetPosition = new Vector3(regionWorldPos.x, yOffset, regionWorldPos.z - yOffset);
        targetSize = zoomSize;
        isZoomed = true;
    }

    public void ResetZoom()
    {
        targetPosition = defaultPosition;
        targetSize = defaultSize;
        isZoomed = false;
    }

    public bool IsZoomed() { return isZoomed; }
}