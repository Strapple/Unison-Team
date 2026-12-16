using UnityEngine;
using UnityEngine.EventSystems;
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
    private bool isTouchDragging = false;
    private bool isMouseDragging = false;
    private bool isPointerDragging = false;
    private Vector2 lastPanPosition;
    private float tutorialPanDistance = 0f;
    private float focusLockTimer = 0f;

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
            // Izinkan pemain melepas kamera dari truk kapan saja dengan menggeser peta
            bool userWantsToPan = (Mouse.current != null && GetMouseButtonState(panMouseButton, true))
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);

            if (!followTarget.gameObject.activeInHierarchy || userWantsToPan)
            {
                StopFollowing();
                HandleMapPanning();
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

        if (float.IsNaN(targetPosition.x) || float.IsNaN(targetPosition.y) || float.IsNaN(targetPosition.z))
            targetPosition = defaultPosition;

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
        if (focusLockTimer > 0f)
        {
            focusLockTimer -= Time.unscaledDeltaTime;
            isDragging = false;
            isMouseDragging = false;
            isTouchDragging = false;
            isPointerDragging = false;
            return;
        }
        // 1. Touch input (Android / Mobile & Device Simulator)
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            isMouseDragging = false;
            isPointerDragging = false;

            Vector2 currentPos = Touchscreen.current.primaryTouch.position.ReadValue();
            if (!IsFinite(currentPos)) return;

            if (!isTouchDragging)
            {
                isTouchDragging = true;
                lastPanPosition = currentPos;
            }
            else
            {
                Vector2 touchDelta = currentPos - lastPanPosition;
                lastPanPosition = currentPos;
                ApplyPanDelta(touchDelta);
            }
            isDragging = true;
            return;
        }
        isTouchDragging = false;

        // 2. Mouse input (PC)
        if (Mouse.current != null && GetMouseButtonState(panMouseButton, false))
        {
            isPointerDragging = false;

            Vector2 currentPos = Mouse.current.position.ReadValue();
            if (!IsFinite(currentPos)) return;

            if (!isMouseDragging)
            {
                isMouseDragging = true;
                lastPanPosition = currentPos;
            }
            else
            {
                Vector2 mouseDelta = currentPos - lastPanPosition;
                lastPanPosition = currentPos;
                ApplyPanDelta(mouseDelta);
            }
            isDragging = true;
            return;
        }
        isMouseDragging = false;

        // 3. Fallback unified Pointer (Device Simulator / Pen / Touch-Pointer)
        if (Pointer.current != null && Pointer.current.press.isPressed)
        {
            Vector2 currentPos = Pointer.current.position.ReadValue();
            if (!IsFinite(currentPos)) return;

            if (!isPointerDragging)
            {
                isPointerDragging = true;
                lastPanPosition = currentPos;
            }
            else
            {
                Vector2 delta = currentPos - lastPanPosition;
                lastPanPosition = currentPos;
                ApplyPanDelta(delta);
            }
            isDragging = true;
            return;
        }
        isPointerDragging = false;
        isDragging = false;
    }

    static bool IsFinite(Vector2 v)
    {
        return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.x) && !float.IsInfinity(v.y);
    }

    void ApplyPanDelta(Vector2 screenDelta)
    {
        if (screenDelta == Vector2.zero || Screen.height <= 0 || cam == null) return;
        if (float.IsNaN(screenDelta.x) || float.IsNaN(screenDelta.y) ||
            float.IsInfinity(screenDelta.x) || float.IsInfinity(screenDelta.y)) return;
        if (float.IsNaN(cam.orthographicSize) || float.IsInfinity(cam.orthographicSize)) return;

        float unitsPerPixel = (cam.orthographicSize * 2f) / Screen.height;

        float moveX = -screenDelta.x * unitsPerPixel;
        float moveZ = -screenDelta.y * unitsPerPixel;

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

    public void FocusOn(Vector3 regionWorldPos, float focusZoomBlend = 0.45f)
    {
        if (isPaused) return;

        followTarget = null;
        isDragging = false;
        isMouseDragging = false;
        isTouchDragging = false;
        isPointerDragging = false;
        focusLockTimer = 0.25f;

        targetPosition = new Vector3(regionWorldPos.x, regionWorldPos.y + yOffset, regionWorldPos.z - yOffset);
        targetPosition.x = Mathf.Clamp(targetPosition.x, minBounds.x, maxBounds.x);
        targetPosition.z = Mathf.Clamp(targetPosition.z, minBounds.y, maxBounds.y);

        float desiredSize = (zoomSize > 0f && defaultSize > 0f)
            ? Mathf.Lerp(defaultSize, zoomSize, Mathf.Clamp01(focusZoomBlend))
            : (zoomSize > 0f ? zoomSize : defaultSize);
        targetSize = desiredSize;
        isZoomed = true;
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