using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance;

    [System.Serializable]
    public class TutorialStep
    {
        [TextArea] public string instructionText;
        public Transform arrowTarget; // Transform objek yang ditunjuk panah (boleh kosong)
        public bool blockInput;       // true = layar terkunci, pemain harus tekan tombol "Lanjut"
        public bool circularCursorVisual;    // true = visual cursor bergerak melingkar (drag kamera)
        public bool clickAnywhereToContinue; // true = klik di mana saja untuk lanjut
    }

    [Header("UI References")]
    public GameObject tutorialPanel;
    public Text txtInstruction;
    public RectTransform arrowImage;
    public GameObject blockerPanel; // Panel transparan penutup layar (Image + Raycast Target ON)
    public Button btnNext;          // Tombol "Lanjut" untuk step yang input-nya terkunci

    [Header("Arrow Settings")]
    public float arrowOffset = 60f; // Jarak panah dari target (pixel), panah diletakkan di atas target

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
    private Vector2 baseArrowLocalPos = Vector2.zero;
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
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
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

    public bool IsCameraPanStep()
    {
        return isTutorialActive && currentStepIndex >= 0 && currentStepIndex < steps.Count
            && steps[currentStepIndex].circularCursorVisual;
    }

    public void CompleteCameraPanStep()
    {
        if (IsCameraPanStep())
        {
            NextStep();
        }
    }

    public bool IsTutorialActive => isTutorialActive;
    public int CurrentStepIndex => currentStepIndex;

    public bool AllowOnlyStep(int requiredStep)
    {
        return !isTutorialActive || currentStepIndex == requiredStep;
    }

    public void GoToStep(int stepIndex)
    {
        if (!isTutorialActive) return;
        currentStepIndex = stepIndex - 1;
        NextStep();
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

    // Fungsi untuk memulai tutorial (dipanggil dari GameManager/Menu)
    public void StartTutorial()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.currentDay != 1) return;      // Hanya di Day 1
        if (GameManager.Instance.tutorialCompleted) return;     // Jika sudah pernah tamat

        isTutorialActive = true;
        currentStepIndex = -1;
        if (tutorialPanel != null) tutorialPanel.SetActive(true);
        NextStep();
    }

    // Fungsi untuk maju ke langkah berikutnya
    // Bisa dipanggil dari event gameplay ATAU tombol "Lanjut"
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

        // 1. Set Teks
        if (txtInstruction != null) txtInstruction.text = step.instructionText;

        // 2. Blocker + tombol "Lanjut" (tampil hanya saat input diblok & bukan clickAnywhere)
        if (blockerPanel != null) blockerPanel.SetActive(step.blockInput);
        if (btnNext != null) btnNext.gameObject.SetActive(step.blockInput && !step.clickAnywhereToContinue);

        // 3. Kunci / buka gerak pemain
        if (playerMovement != null) playerMovement.canMove = !step.blockInput;

        // 4. Atur Panah / Visual Cursor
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

        // Kalau panah bukan bagian dari Canvas, pakai posisi world langsung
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

        // Konversi ke koordinat lokal canvas (gunakan root canvas agar akurat)
        Canvas rootCanvas = canvas.rootCanvas;
        RectTransform canvasRect = (RectTransform)rootCanvas.transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, arrowCam, out Vector2 localPoint))
        {
            arrowImage.gameObject.SetActive(true);
            float bob = animate ? Mathf.Sin(Time.unscaledTime * 5f) * 8f : 0f;
            // Letakkan panah di atas target, arahkan ke bawah (menunjuk target)
            // Asumsi: sprite panah menghadap ke ATAS saat rotasi 0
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
        Debug.Log("Tutorial Selesai!");
    }

    [ContextMenu("Reset Tutorial Progress")]
    public void ResetTutorialProgress()
    {
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerPrefs.Save();
        if (GameManager.Instance != null)
            GameManager.Instance.tutorialCompleted = false;
        Debug.Log("Tutorial progress di-reset!");
    }

    // ---- Simpan status agar tutorial tidak main ulang tiap app dibuka ----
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
