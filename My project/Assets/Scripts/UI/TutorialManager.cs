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
    public float arrowOffset = 14f;
    public float arrowEdgeMargin = 64f;
    public Vector2 arrowVisualSize = new Vector2(52f, 52f);
    public bool useDirectionalArrowSprite = true;

    [Header("Circular Cursor Settings (Camera Drag)")]
    public float cursorCircleRadius = 85f;
    public float cursorCircleSpeed = 2.4f;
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
    private bool uiStyled = false;

    private static Sprite cachedDirectionalArrowSprite;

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
        EnsureTutorialUIStyle();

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
        if (!isTutorialActive || txtInstruction == null) return;
        string header = BuildStepHeader(currentStepIndex);
        txtInstruction.text = string.IsNullOrEmpty(header) ? text : $"{header}\n{text}";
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

        EnsureTutorialUIStyle();

        isTutorialActive = true;
        currentStepIndex = -1;
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
            tutorialPanel.transform.SetAsLastSibling();
        }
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

        EnsureTutorialUIStyle();

        TutorialStep step = steps[currentStepIndex];
        stepEnterTime = Time.unscaledTime;

        if (txtInstruction != null)
            txtInstruction.text = FormatStepInstruction(currentStepIndex, step);

        PositionTutorialBarSmart(step);

        if (tutorialPanel != null)
            tutorialPanel.transform.SetAsLastSibling();

        if (blockerPanel != null) blockerPanel.SetActive(step.blockInput);
        if (btnNext != null) btnNext.gameObject.SetActive(step.blockInput && !step.clickAnywhereToContinue);

        if (playerMovement != null) playerMovement.canMove = !step.blockInput;

        currentArrowTarget = step.arrowTarget;
        if (step.circularCursorVisual)
            UpdateCircularCursorVisual();
        else
            UpdateArrow(currentArrowTarget, false);

        if (arrowImage != null && arrowImage.gameObject.activeSelf)
            arrowImage.SetAsLastSibling();
    }

    // =========================================================================
    // STYLING PANEL & PANAH BERGAYA COZY ARTCRAFT (RINGKAS & TIDAK MENUTUPI GAME)
    // =========================================================================
    private void EnsureTutorialUIStyle()
    {
        if (uiStyled) return;
        uiStyled = true;

        // 1. Slim Cozy Cream Pill Card (selaras dengan HUD Saldo Posko & Struk Belanja)
        if (tutorialPanel != null)
        {
            RectTransform panelRt = tutorialPanel.GetComponent<RectTransform>();
            if (panelRt != null)
            {
                panelRt.anchorMin = new Vector2(0.5f, 1f);
                panelRt.anchorMax = new Vector2(0.5f, 1f);
                panelRt.pivot = new Vector2(0.5f, 1f);
                panelRt.anchoredPosition = new Vector2(0f, -14f);
                panelRt.sizeDelta = new Vector2(500f, 64f);
            }

            Image bg = tutorialPanel.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.99f, 0.97f, 0.92f, 0.97f); // Warm Cream Paper
                bg.raycastTarget = false;
            }

            Outline border = tutorialPanel.GetComponent<Outline>();
            if (border == null) border = tutorialPanel.AddComponent<Outline>();
            border.effectColor = new Color(0.24f, 0.17f, 0.12f, 0.95f); // Crisp Dark Espresso Border
            border.effectDistance = new Vector2(2.5f, -2.5f);

            Shadow panelShadow = tutorialPanel.GetComponent<Shadow>();
            if (panelShadow == null) panelShadow = tutorialPanel.AddComponent<Shadow>();
            panelShadow.effectColor = new Color(0.12f, 0.08f, 0.05f, 0.28f);
            panelShadow.effectDistance = new Vector2(0f, -4f);
        }

        // 2. Teks gelap kontras tinggi di atas kertas krem (tajam & mudah dibaca sekilas)
        if (txtInstruction != null)
        {
            txtInstruction.color = new Color(0.18f, 0.13f, 0.09f, 1f); // Dark Espresso Ink
            txtInstruction.fontStyle = FontStyle.Bold;
            txtInstruction.supportRichText = true;
            txtInstruction.alignment = TextAnchor.MiddleCenter;
            txtInstruction.resizeTextForBestFit = true;
            txtInstruction.resizeTextMinSize = 13;
            txtInstruction.resizeTextMaxSize = 18;
            txtInstruction.horizontalOverflow = HorizontalWrapMode.Wrap;
            txtInstruction.verticalOverflow = VerticalWrapMode.Overflow;
            txtInstruction.lineSpacing = 1.1f;
            txtInstruction.raycastTarget = false;

            RectTransform txtRt = txtInstruction.GetComponent<RectTransform>();
            if (txtRt != null && tutorialPanel != null && txtRt.parent == tutorialPanel.transform)
            {
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(18f, 6f);
                txtRt.offsetMax = new Vector2(-18f, -6f);
            }

            Shadow oldShadow = txtInstruction.GetComponent<Shadow>();
            if (oldShadow != null) oldShadow.enabled = false;
        }

        // 3. Panah arah ramping & tajam (tidak menutupi teks tombol)
        if (arrowImage != null && useDirectionalArrowSprite)
        {
            Image img = arrowImage.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = GetDirectionalArrowSprite();
                img.color = Color.white;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            arrowImage.sizeDelta = arrowVisualSize;
            arrowImage.pivot = new Vector2(0.5f, 0.5f);
        }
    }

    private void PositionTutorialBarSmart(TutorialStep step)
    {
        if (tutorialPanel == null) return;
        RectTransform panelRt = tutorialPanel.GetComponent<RectTransform>();
        if (panelRt == null) return;

        // Di Shop (step 2..7 & 15) taruh tipis di strip atas-tengah (sejajar Saldo Posko, tidak nutupin lantai toko).
        // Di Peta / Menu (saat top-center dipakai Jam/Trust Bar), taruh rapi di bawah-tengah!
        bool inShop = step.requiredAction == TutorialActionType.MovePlayer
            || step.requiredAction == TutorialActionType.TakeTrolley
            || step.requiredAction == TutorialActionType.PickUpBangunan
            || step.requiredAction == TutorialActionType.DepositToCashier
            || step.requiredAction == TutorialActionType.ClickBuyButton
            || step.requiredAction == TutorialActionType.ClickNextToMap
            || step.requiredAction == TutorialActionType.CloseShopToMap;

        float targetHeight = step.clickAnywhereToContinue ? 74f : 60f;
        panelRt.sizeDelta = new Vector2(490f, targetHeight);

        if (inShop)
        {
            panelRt.anchorMin = new Vector2(0.5f, 1f);
            panelRt.anchorMax = new Vector2(0.5f, 1f);
            panelRt.pivot = new Vector2(0.5f, 1f);
            panelRt.anchoredPosition = new Vector2(0f, -14f);
        }
        else
        {
            panelRt.anchorMin = new Vector2(0.5f, 0f);
            panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = new Vector2(0f, 18f);
        }
    }

    private string BuildStepHeader(int index)
    {
        if (steps == null || steps.Count == 0 || index < 0) return "";
        return $"<color=#B45309>[{index + 1}/{steps.Count}]</color>";
    }

    private string FormatStepInstruction(int index, TutorialStep step)
    {
        string body = GetFriendlyInstruction(index, step);
        string badge = BuildStepHeader(index);
        string line = string.IsNullOrEmpty(badge) ? body : $"{badge}  {body}";

        if (step.clickAnywhereToContinue)
        {
            line += "\n<color=#8C5A2B><i>(Klik di mana saja untuk lanjut ▸)</i></color>";
        }

        return line;
    }

    private string GetFriendlyInstruction(int index, TutorialStep step)
    {
        bool mobile = GameManager.IsMobileMode;

        switch (step.requiredAction)
        {
            case TutorialActionType.MovePlayer:
                return mobile
                    ? "Geser <b>Joystick</b> di kiri bawah untuk berjalan di dalam toko."
                    : "Gunakan tombol <b>W, A, S, D</b> (atau Panah) untuk berjalan di dalam toko.";

            case TutorialActionType.TakeTrolley:
                return mobile
                    ? "Ikuti arah panah menuju <b>Troli</b>, lalu tekan tombol <b>Ambil</b>."
                    : "Ikuti arah panah menuju <b>Troli</b>, dekati lalu tekan <b>E</b> untuk mendorongnya.";

            case TutorialActionType.PickUpBangunan:
                return mobile
                    ? "Ikuti panah ke <b>Krat Bangunan</b>, lalu ambil <b>3x Bangunan</b> ke troli."
                    : "Ikuti panah ke <b>Krat Bangunan</b>, dekati lalu tekan <b>E</b> untuk mengambil <b>3x Bangunan</b>.";

            case TutorialActionType.DepositToCashier:
                return "Dorong troli ke <b>Meja Kasir</b> (ikuti arah panah) untuk menghitung belanjaan.";

            case TutorialActionType.ClickBuyButton:
                return "Stok sudah 3 Bangunan! Klik tombol <b>BELI</b> di kanan untuk membayar.";

            case TutorialActionType.ClickNextToMap:
                return "Belanja selesai! Klik tombol <b>Kembali ke Peta</b> di kiri atas.";

            case TutorialActionType.OpenGuidebook:
                return "Klik <b>Guidebook</b> di kanan atas untuk melihat barang yang tepat bagi tiap bencana.";

            case TutorialActionType.CloseGuidebook:
                return "Pelajari panduan logistiknya, lalu klik tombol <b>Tutup (X)</b> untuk lanjut.";

            case TutorialActionType.OpenShopFromMap:
                return "Kehabisan stok? Klik tombol <b>Toko</b> untuk belanja tambahan langsung dari peta.";

            case TutorialActionType.CloseShopToMap:
                return "Di sini kamu bisa menambah stok kapan saja. Klik tombol <b>Kembali ke Peta</b>.";

            case TutorialActionType.OpenReport:
                return "Klik tombol <b>Report</b> untuk memeriksa detail misi yang sedang aktif.";

            case TutorialActionType.CloseReport:
                return "Di sini tertera jenis bencana, lokasi, dan hadiahnya. Klik <b>Tutup</b> untuk lanjut.";

            case TutorialActionType.OpenTruck:
                return "Ikuti panah ke <b>Tanda Seru (!) Merah</b> di peta, lalu klik untuk mengirim bantuan.";

            case TutorialActionType.SendTruckItems:
                return "Klik <b>Card Bangunan 3x</b> untuk mengisi muatan, lalu tekan tombol <b>KIRIM</b>.";
        }

        if (step.circularCursorVisual)
        {
            return mobile
                ? "Sentuh dan geser layar bebas untuk melihat seluruh area peta."
                : "Tahan <b>Klik Kiri Mouse</b> lalu geser bebas untuk melihat seluruh area peta.";
        }

        // Step-step berbasis urutan (None)
        if (index == 0)
            return "Selamat datang! Klik <b>kartu misi di tengah</b> untuk melihat bencana hari ini.";
        if (index == 1)
            return "Baca kebutuhan logistiknya, lalu klik tombol <b>Mulai Belanja</b>.";
        if (index == steps.Count - 1)
            return "Tunggu truk selesai mengantar bantuan, lalu klik <b>END DAY</b> untuk menutup hari.";

        // Perjelas step info (Timer / Jam Kerja / Trust Bar) bila pakai teks singkat dari scene
        string raw = step.instructionText ?? "";
        string lower = raw.ToLowerInvariant();
        if (lower.Contains("timer misi"))
            return "Ini <b>Timer Misi</b> — kirim bantuan sebelum waktu habis agar Trust tidak turun.";
        if (lower.Contains("jam kerja"))
            return "Ini <b>Jam Kerja (1 PM – 7 PM)</b> — selesaikan semua misi sebelum hari berakhir.";
        if (lower.Contains("trust bar"))
            return "Ini <b>Trust Bar</b> — jaga kepercayaan warga tetap tinggi untuk bonus profit & bantuan.";

        return raw;
    }

    // =========================================================================
    // PANAH ARAH DINAMIS (On-Screen & Off-Screen Edge Indicator)
    // =========================================================================
    private void UpdateCircularCursorVisual()
    {
        if (arrowImage == null) return;
        arrowImage.gameObject.SetActive(true);

        float angle = Time.unscaledTime * cursorCircleSpeed;
        Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * cursorCircleRadius;
        arrowImage.localPosition = cursorCircleCenterOffset + offset;

        // Arahkan ujung panah mengikuti arah gerak melingkar (tangent)
        Vector2 tangent = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
        float deg = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg + 90f;
        arrowImage.localRotation = Quaternion.Euler(0f, 0f, deg);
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

        bool isBehindCamera = false;
        Vector2 screenPos;
        Vector2 targetHalfSizeLocal = new Vector2(36f, 36f);

        Canvas rootCanvas = canvas.rootCanvas;
        RectTransform canvasRect = (RectTransform)rootCanvas.transform;
        Camera arrowCam = (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera ?? Camera.main
            : null;

        bool isScreenSpaceUI = false;
        if (target is RectTransform targetRect)
        {
            Canvas targetCanvas = targetRect.GetComponentInParent<Canvas>();
            if (targetCanvas != null && targetCanvas.renderMode != RenderMode.WorldSpace)
            {
                isScreenSpaceUI = true;
                Camera targetCam = (targetCanvas.renderMode == RenderMode.ScreenSpaceCamera)
                    ? targetCanvas.worldCamera ?? Camera.main
                    : null;

                Vector3[] corners = new Vector3[4];
                targetRect.GetWorldCorners(corners);
                Vector2 minS = RectTransformUtility.WorldToScreenPoint(targetCam, corners[0]);
                Vector2 maxS = RectTransformUtility.WorldToScreenPoint(targetCam, corners[2]);
                screenPos = (minS + maxS) * 0.5f;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, minS, arrowCam, out Vector2 localMin)
                    && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, maxS, arrowCam, out Vector2 localMax))
                {
                    targetHalfSizeLocal = new Vector2(
                        Mathf.Abs(localMax.x - localMin.x) * 0.5f,
                        Mathf.Abs(localMax.y - localMin.y) * 0.5f
                    );
                }
            }
            else
            {
                screenPos = Vector2.zero;
            }
        }
        else
        {
            screenPos = Vector2.zero;
        }

        if (!isScreenSpaceUI)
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
                isBehindCamera = true;
                worldToScreen.x = Screen.width - worldToScreen.x;
                worldToScreen.y = Screen.height - worldToScreen.y;
            }
            screenPos = new Vector2(worldToScreen.x, worldToScreen.y);
            targetHalfSizeLocal = new Vector2(40f, 40f);
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, arrowCam, out Vector2 targetLocal))
            return;

        arrowImage.gameObject.SetActive(true);

        Vector2 halfCanvas = canvasRect.rect.size * 0.5f;
        float maxX = Mathf.Max(40f, halfCanvas.x - arrowEdgeMargin);
        float maxY = Mathf.Max(40f, halfCanvas.y - arrowEdgeMargin);
        float bob = animate ? Mathf.Sin(Time.unscaledTime * 6f) * 7f : 0f;

        bool isOffScreen = isBehindCamera
            || Mathf.Abs(targetLocal.x) > halfCanvas.x - 24f
            || Mathf.Abs(targetLocal.y) > halfCanvas.y - 24f;

        if (isOffScreen)
        {
            // Target di luar layar: tempelkan panah di tepi layar & arahkan langsung menuju target
            Vector2 dir = targetLocal.normalized;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;

            float scaleX = Mathf.Abs(dir.x) > 0.001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue;
            float scaleY = Mathf.Abs(dir.y) > 0.001f ? maxY / Mathf.Abs(dir.y) : float.MaxValue;
            float edgeDist = Mathf.Min(scaleX, scaleY);

            Vector2 edgePos = dir * edgeDist;
            arrowImage.localPosition = edgePos - dir * (bob * 0.6f);

            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
            arrowImage.localRotation = Quaternion.Euler(0f, 0f, deg);
        }
        else
        {
            // Target di dalam layar: tempatkan panah TEPAT DI LUAR batas tombol agar tidak menutupi teks tombol
            Vector2 placeDir;
            float axisExtent;
            float arrowHalf = Mathf.Max(arrowVisualSize.x, arrowVisualSize.y) * 0.5f;

            if (targetLocal.y > halfCanvas.y - 165f)
            {
                placeDir = Vector2.down;
                axisExtent = targetHalfSizeLocal.y;
            }
            else if (targetLocal.y < -halfCanvas.y + 135f)
            {
                placeDir = Vector2.up;
                axisExtent = targetHalfSizeLocal.y;
            }
            else if (targetLocal.x > halfCanvas.x - 160f)
            {
                placeDir = Vector2.left;
                axisExtent = targetHalfSizeLocal.x;
            }
            else if (targetLocal.x < -halfCanvas.x + 160f)
            {
                placeDir = Vector2.right;
                axisExtent = targetHalfSizeLocal.x;
            }
            else
            {
                placeDir = Vector2.up;
                axisExtent = targetHalfSizeLocal.y;
            }

            Vector2 pointDir = -placeDir;
            float cleanGap = Mathf.Clamp(arrowOffset, 8f, 18f);
            float distFromCenter = axisExtent + arrowHalf + cleanGap + bob;
            Vector2 pos = targetLocal + placeDir * distFromCenter;
            pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
            pos.y = Mathf.Clamp(pos.y, -maxY, maxY);

            arrowImage.localPosition = pos;
            float deg = Mathf.Atan2(pointDir.y, pointDir.x) * Mathf.Rad2Deg + 90f;
            arrowImage.localRotation = Quaternion.Euler(0f, 0f, deg);
        }
    }

    // Membuat sprite panah arah beresolusi tajam (menunjuk ke BAWAH pada rotasi 0°)
    private static Sprite GetDirectionalArrowSprite()
    {
        if (cachedDirectionalArrowSprite != null) return cachedDirectionalArrowSprite;

        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color outlineCol = new Color(0.18f, 0.11f, 0.05f, 1f);
        Color fillTop = new Color(1f, 0.90f, 0.30f, 1f);
        Color fillBot = new Color(0.98f, 0.62f, 0.12f, 1f);
        Color highlight = new Color(1f, 0.98f, 0.78f, 1f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y + 0.5f) / size; // 0 = bawah (ujung panah), 1 = atas (ekor panah)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size;
                float dx = Mathf.Abs(nx - 0.5f);

                bool inOuter = IsInsideArrow(dx, ny, 0.055f);
                if (!inOuter)
                {
                    tex.SetPixel(x, y, clear);
                    continue;
                }

                bool inInner = IsInsideArrow(dx, ny, 0f);
                if (!inInner)
                {
                    tex.SetPixel(x, y, outlineCol);
                    continue;
                }

                Color c = Color.Lerp(fillBot, fillTop, ny);
                // Kilau halus di sisi kiri-tengah batang panah
                if (nx < 0.5f && dx < 0.09f && ny > 0.25f && ny < 0.86f)
                    c = Color.Lerp(c, highlight, 0.32f);

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        cachedDirectionalArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return cachedDirectionalArrowSprite;
    }

    private static bool IsInsideArrow(float dx, float ny, float pad)
    {
        // Ujung kepala panah di bawah: ny dari 0.08 sampai 0.54
        float tipY = 0.08f - pad;
        float headBaseY = 0.54f + pad * 0.5f;
        float shaftTopY = 0.90f + pad;

        if (ny < tipY || ny > shaftTopY) return false;

        if (ny <= headBaseY)
        {
            float t = Mathf.Clamp01((ny - tipY) / Mathf.Max(0.001f, headBaseY - tipY));
            float halfW = t * (0.37f + pad);
            return dx <= halfW;
        }
        else
        {
            // Batang panah di atas kepala: lebar 0.14 tiap sisi
            return dx <= (0.145f + pad);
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
