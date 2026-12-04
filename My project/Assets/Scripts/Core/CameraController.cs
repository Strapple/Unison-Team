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

    [Header("Follow Settings")]
    [Tooltip("Ukuran orthographic kamera saat mengikuti truk. Jika <= 0, akan memakai zoomSize.")]
    public float followSize = 0f;

    [Header("Pengaturan Geser Map (Panning)")]
    public int panMouseButton;
    public Vector2 minBounds;
    public Vector2 maxBounds;

    private Camera cam;
    private Vector3 targetPosition;
    private float targetSize;
    private bool isZoomed = false;
    private bool isPaused = false;
    private Transform followTarget;

    private Plane groundPlane;
    private Vector3 dragOrigin;
    private bool isDragging = false;
    private float tutorialPanDistance = 0f;

    private float shakeTimer = 0f;
    private float shakeDuration = 0f;
    private float shakeIntensity = 0f;
    private Vector3 lastShakeOffset = Vector3.zero;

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
        if (lastShakeOffset != Vector3.zero)
        {
            transform.position -= lastShakeOffset;
            lastShakeOffset = Vector3.zero;
        }

        if (isPaused)
        {
            isDragging = false;
            cam.orthographicSize = shopSize;
            return;
        }

        if (followTarget != null)
        {
            if (!followTarget.gameObject.activeInHierarchy)
            {
                StopFollowing();
            }
            else
            {
                isDragging = false;
                Vector3 pos = followTarget.position;
                targetPosition = new Vector3(pos.x, pos.y + yOffset, pos.z - yOffset);
                targetSize = followSize > 0f ? followSize : zoomSize;
            }
        }
        else
        {
            HandleMapPanning();
        }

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

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(shakeTimer / Mathf.Max(0.001f, shakeDuration));
            float currentMag = shakeIntensity * progress;
            Vector2 rnd = Random.insideUnitCircle * currentMag;
            lastShakeOffset = transform.right * rnd.x + transform.up * rnd.y;
            transform.position += lastShakeOffset;
        }
    }

    public void Shake(float intensity = 0.25f, float duration = 0.25f)
    {
        shakeIntensity = Mathf.Max(shakeIntensity, intensity);
        shakeDuration = duration;
        shakeTimer = duration;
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

            if (TutorialManager.Instance != null && TutorialManager.Instance.IsCameraPanStep())
            {
                tutorialPanDistance += new Vector2(moveX, moveZ).magnitude;
                if (tutorialPanDistance >= 2.0f)
                {
                    tutorialPanDistance = 0f;
                    TutorialManager.Instance.CompleteCameraPanStep();
                }
            }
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

    public void FollowTarget(Transform target)
    {
        if (target == null) return;
        followTarget = target;
        isDragging = false;
        isZoomed = true;
    }

    public void StopFollowing()
    {
        followTarget = null;
        ResetZoom();
    }

    public void ZoomTo(Vector3 regionWorldPos)
    {
        if (isPaused) return;

        followTarget = null;
        targetPosition = new Vector3(regionWorldPos.x, regionWorldPos.y + yOffset, regionWorldPos.z - yOffset);
        targetSize = zoomSize;
        isZoomed = true;
    }

    public void ResetZoom()
    {
        followTarget = null;
        targetPosition = defaultPosition;
        targetSize = defaultSize;
        isZoomed = false;
    }

    public bool IsZoomed() { return isZoomed; }
}