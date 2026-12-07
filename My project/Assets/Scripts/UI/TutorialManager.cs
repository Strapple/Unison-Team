using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance;

    public enum TutorialActionType
    {
        None,
        MovePlayer,
        TakeTrolley,
        PickUpBangunan,
        DepositToCashier,
        ClickBuyButton,
        ClickNextToMap,
        OpenGuidebook,
        CloseGuidebook,
        OpenShopFromMap,
        CloseShopToMap,
        OpenReport,
        CloseReport,
        OpenTruck,
        SendTruckItems
    }

    [System.Serializable]
    public class TutorialStep
    {
        [TextArea] public string instructionText;
        public TutorialActionType requiredAction = TutorialActionType.None;
        public Transform arrowTarget;
        public bool blockInput;
        public bool circularCursorVisual;
        public bool clickAnywhereToContinue;
    }

    [Header("UI References")]
    public GameObject tutorialPanel;
    public Text txtInstruction;
    public RectTransform arrowImage;
    public GameObject blockerPanel;
    public Button btnNext;

    [Header("Arrow Settings")]
    public float arrowOffset = 60f;

    [Header("Circular Cursor Settings (Camera Drag)")]
    public float cursorCircleRadius = 80f;
    public float cursorCircleSpeed = 2.5f;
    public Vector2 cursorCircleCenterOffset = new Vector2(0f, -20f);

    [Header("Optional: Kunci Gerak Pemain saat Input Diblok")]
    public PlayerMovement playerMovement;

    [Header("Testing")]
    public bool alwaysShowInEditor = false;

    [Header("Steps")]
    public List<TutorialStep> steps = new List<TutorialStep>();

    private int currentStepIndex = -1;
    private bool isTutorialActive = false;
    private Transform currentArrowTarget = null;
    private float stepEnterTime = 0f;

    private const string PrefKey = "tutorial_completed";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        LoadCompletedState();

        if (!isTutorialActive)
        {
            if (tutorialPanel != null) tutorialPanel.SetActive(false);
            if (arrowImage != null) arrowImage.gameObject.SetActive(false);
            if (blockerPanel != null) blockerPanel.SetActive(false);
            if (btnNext != null) btnNext.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (!isTutorialActive || currentStepIndex < 0 || currentStepIndex >= steps.Count) return;

        TutorialStep step = steps[currentStepIndex];
        if (step.clickAnywhereToContinue && Time.unscaledTime - stepEnterTime > 0.2f)
        {
            bool clicked = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                           (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
                           (Pointer.current != null && Pointer.current.press.wasPressedThisFrame);
            if (clicked)
            {
                NextStep();
            }
        }
    }

    void LateUpdate()
    {
        if (!isTutorialActive) return;

        if (currentStepIndex >= 0 && currentStepIndex < steps.Count && steps[currentStepIndex].circularCursorVisual)
        {
            UpdateCircularCursorVisual();
        }
        else if (currentArrowTarget != null)
        {
            UpdateArrow(currentArrowTarget, true);
        }
    }

    public bool IsTutorialActive => isTutorialActive;
    public int CurrentStepIndex => currentStepIndex;

    public TutorialStep CurrentStep
    {
        get
        {
            if (!isTutorialActive || currentStepIndex < 0 || currentStepIndex >= steps.Count) return null;
            return steps[currentStepIndex];
        }
    }

    public bool IsInputBlocked
    {
        get
        {
            if (!isTutorialActive) return false;
            TutorialStep step = CurrentStep;
            return step != null && step.blockInput;
        }
    }

    public bool IsActionAllowed(TutorialActionType action)
    {
        if (!isTutorialActive) return true;
        if (IsInputBlocked) return false;
        TutorialStep step = CurrentStep;
        return step != null && step.requiredAction == action;
    }

    public bool AllowOnlyStep(int requiredStep)
    {
        if (!isTutorialActive) return true;
        if (IsInputBlocked) return false;

        TutorialStep step = CurrentStep;
        if (step != null && step.requiredAction == TutorialActionType.None && currentStepIndex == steps.Count - 1)
        {
            return true;
        }

        return currentStepIndex == requiredStep || currentStepIndex == requiredStep + 1;
    }

    public bool IsCameraPanStep()
    {
        return isTutorialActive && CurrentStep != null && CurrentStep.circularCursorVisual;
    }

    public void CompleteCameraPanStep()
    {
        if (IsCameraPanStep())
        {
            NextStep();
        }
    }

    public void GoToStep(int stepIndex)
    {
        if (!isTutorialActive) return;
        currentStepIndex = stepIndex - 1;
        NextStep();
    }

    public void GoToActionStep(TutorialActionType action)
    {
        if (!isTutorialActive) return;
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].requiredAction == action)
            {
                currentStepIndex = i - 1;
                NextStep();
                return;
            }
        }
    }

    public void SetInstructionText(string text)
    {
        if (isTutorialActive && txtInstruction != null)
            txtInstruction.text = text;
    }

    public void SetArrowTargetOverride(Transform target)
    {
        if (!isTutorialActive) return;
        currentArrowTarget = target;
        UpdateArrow(currentArrowTarget, false);
    }

    public void StartTutorial()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.currentDay != 1) return;
        if (GameManager.Instance.tutorialCompleted) return;

        isTutorialActive = true;
        currentStepIndex = -1;
        if (tutorialPanel != null) tutorialPanel.SetActive(true);
        NextStep();
    }

    public void NextStep()
    {
        if (!isTutorialActive) return;

        currentStepIndex++;

        if (currentStepIndex >= steps.Count)
        {
            EndTutorial();
            return;
        }

        TutorialStep step = steps[currentStepIndex];
        stepEnterTime = Time.unscaledTime;

        if (txtInstruction != null) txtInstruction.text = step.instructionText;

        if (blockerPanel != null) blockerPanel.SetActive(step.blockInput);
        if (btnNext != null) btnNext.gameObject.SetActive(step.blockInput && !step.clickAnywhereToContinue);

        if (playerMovement != null) playerMovement.canMove = !step.blockInput;

        currentArrowTarget = step.arrowTarget;
        if (step.circularCursorVisual)
            UpdateCircularCursorVisual();
        else
            UpdateArrow(currentArrowTarget, false);
    }

    private void UpdateCircularCursorVisual()
    {
        if (arrowImage == null) return;
        arrowImage.gameObject.SetActive(true);
        float angle = Time.unscaledTime * cursorCircleSpeed;
        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * cursorCircleRadius;
        arrowImage.localPosition = cursorCircleCenterOffset + offset;
        arrowImage.localRotation = Quaternion.identity;
    }

    private void UpdateArrow(Transform target, bool animate)
    {
        if (arrowImage == null) return;

        if (target == null || !target.gameObject.activeInHierarchy)
        {
            arrowImage.gameObject.SetActive(false);
            return;
        }

        Canvas canvas = arrowImage.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            arrowImage.gameObject.SetActive(true);
            arrowImage.position = target.position;
            return;
        }

        Vector2 screenPos;
        if (target is RectTransform targetRect)
        {
            Canvas targetCanvas = targetRect.GetComponentInParent<Canvas>();
            Camera targetCam = (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? targetCanvas.worldCamera ?? Camera.main
                : null;
            screenPos = RectTransformUtility.WorldToScreenPoint(targetCam, targetRect.position);
        }
        else
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                arrowImage.gameObject.SetActive(false);
                return;
            }
            Vector3 worldToScreen = mainCam.WorldToScreenPoint(target.position);
            if (worldToScreen.z < 0f)
            {
                arrowImage.gameObject.SetActive(false);
                return;
            }
            screenPos = new Vector2(worldToScreen.x, worldToScreen.y);
        }

        Camera arrowCam = (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera ?? Camera.main
            : null;

        Canvas rootCanvas = canvas.rootCanvas;
        RectTransform canvasRect = (RectTransform)rootCanvas.transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, arrowCam, out Vector2 localPoint))
        {
            arrowImage.gameObject.SetActive(true);
            float bob = animate ? Mathf.Sin(Time.unscaledTime * 5f) * 8f : 0f;
            arrowImage.localPosition = localPoint + new Vector2(0f, arrowOffset + bob);
            arrowImage.localRotation = Quaternion.Euler(0f, 0f, 180f);
        }
    }

    public void EndTutorial()
    {
        isTutorialActive = false;
        currentArrowTarget = null;
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
        if (arrowImage != null) arrowImage.gameObject.SetActive(false);
        if (blockerPanel != null) blockerPanel.SetActive(false);
        if (btnNext != null) btnNext.gameObject.SetActive(false);
        if (playerMovement != null) playerMovement.canMove = true;

        if (GameManager.Instance != null)
            GameManager.Instance.tutorialCompleted = true;

        SaveCompletedState();
    }

    [ContextMenu("Reset Tutorial Progress")]
    public void ResetTutorialProgress()
    {
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerPrefs.Save();
        if (GameManager.Instance != null)
            GameManager.Instance.tutorialCompleted = false;
    }

    private void LoadCompletedState()
    {
#if UNITY_EDITOR
        if (alwaysShowInEditor)
        {
            if (GameManager.Instance != null) GameManager.Instance.tutorialCompleted = false;
            return;
        }
#endif
        if (PlayerPrefs.GetInt(PrefKey, 0) == 1 && GameManager.Instance != null)
            GameManager.Instance.tutorialCompleted = true;
    }

    private void SaveCompletedState()
    {
        PlayerPrefs.SetInt(PrefKey, 1);
        PlayerPrefs.Save();
    }
}