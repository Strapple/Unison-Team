using UnityEngine;
using UnityEngine.UI;

public class HUDManager : MonoBehaviour
{
    [Header("Top Bar UI")]
    public Text txtMoney;
    public Slider sliderTrust;
    public Text txtTrustPercent;
    public Text txtDay;

    [Header("Dynamic Trust Expression & Fill")]
    public Image imgTrustFace;
    public Image imgTrustFill;
    public Sprite trustHappySprite;
    public Sprite trustSmileSprite;
    public Sprite trustNeutralSprite;
    public Sprite trustSadSprite;

    [Header("Other UI")]
    public Button endDayButton;
    public GameObject summaryPanel;
    public SummaryManager summaryManager;
    public GameObject notifRedDot;

    private int lastMoney = -1;
    private int lastTrust = -1;
    private int lastTrustTier = -1;
    private float targetTrustValue = 0f;
    private Vector3 moneyBaseScale = Vector3.one;
    private Vector3 trustBaseScale = Vector3.one;
    private Vector3 faceBaseScale = Vector3.one;
    private Color moneyBaseColor = Color.white;
    private Color trustBaseColor = Color.white;

    void Start()
    {
        if (txtMoney != null)
        {
            moneyBaseScale = txtMoney.transform.localScale;
            moneyBaseColor = txtMoney.color;
        }
        if (txtTrustPercent != null)
        {
            trustBaseScale = txtTrustPercent.transform.localScale;
            trustBaseColor = txtTrustPercent.color;
        }
        if (imgTrustFace != null)
        {
            faceBaseScale = imgTrustFace.transform.localScale;
        }
        if (imgTrustFill == null && sliderTrust != null && sliderTrust.fillRect != null)
        {
            imgTrustFill = sliderTrust.fillRect.GetComponent<Image>();
        }

        if (endDayButton != null) endDayButton.gameObject.SetActive(false);
        endDayButton.onClick.AddListener(OnEndDayClicked);
        if (summaryPanel != null) summaryPanel.SetActive(false);

        UpdateHUD();
        if (sliderTrust != null && GameManager.Instance != null)
            sliderTrust.value = GameManager.Instance.currentTrust;
        UpdateReportNotif();
    }

    void Update()
    {
        if (sliderTrust != null)
            sliderTrust.value = Mathf.Lerp(sliderTrust.value, targetTrustValue, Time.unscaledDeltaTime * 8f);

        if (txtMoney != null)
        {
            txtMoney.transform.localScale = Vector3.Lerp(txtMoney.transform.localScale, moneyBaseScale, Time.unscaledDeltaTime * 10f);
            txtMoney.color = Color.Lerp(txtMoney.color, moneyBaseColor, Time.unscaledDeltaTime * 6f);
        }

        if (txtTrustPercent != null)
        {
            txtTrustPercent.transform.localScale = Vector3.Lerp(txtTrustPercent.transform.localScale, trustBaseScale, Time.unscaledDeltaTime * 10f);
            txtTrustPercent.color = Color.Lerp(txtTrustPercent.color, trustBaseColor, Time.unscaledDeltaTime * 6f);
        }

        if (imgTrustFace != null)
        {
            imgTrustFace.transform.localScale = Vector3.Lerp(imgTrustFace.transform.localScale, faceBaseScale, Time.unscaledDeltaTime * 10f);
        }
    }

    public void UpdateHUD()
    {
        if (GameManager.Instance != null)
        {
            if (txtMoney != null)
            {
                txtMoney.text = $"${GameManager.Instance.currentMoney}";
                if (lastMoney != -1 && lastMoney != GameManager.Instance.currentMoney)
                {
                    int delta = GameManager.Instance.currentMoney - lastMoney;
                    txtMoney.transform.localScale = moneyBaseScale * 1.12f;
                    txtMoney.color = delta > 0 ? new Color(0.294f, 0.498f, 0.322f) : new Color(0.788f, 0.337f, 0.267f);
                }
                lastMoney = GameManager.Instance.currentMoney;
            }

            targetTrustValue = GameManager.Instance.currentTrust;
            UpdateTrustExpression(GameManager.Instance.currentTrust);

            if (txtTrustPercent != null)
            {
                txtTrustPercent.text = $"{GameManager.Instance.currentTrust}%";
                if (lastTrust != -1 && lastTrust != GameManager.Instance.currentTrust)
                {
                    int delta = GameManager.Instance.currentTrust - lastTrust;
                    txtTrustPercent.transform.localScale = trustBaseScale * 1.12f;
                    txtTrustPercent.color = delta > 0 ? new Color(0.294f, 0.498f, 0.322f) : new Color(0.788f, 0.337f, 0.267f);
                }
                lastTrust = GameManager.Instance.currentTrust;
            }

            if (txtDay != null) txtDay.text = $"H-{GameManager.Instance.currentDay}";
        }
    }

    private void UpdateTrustExpression(int trustValue)
    {
        int tier;
        Sprite chosenSprite;
        Color semanticColor;

        if (trustValue >= 70)
        {
            tier = 3;
            chosenSprite = trustHappySprite != null ? trustHappySprite : trustSmileSprite;
            semanticColor = new Color(0.247f, 0.557f, 0.345f); // #3F8E58 Happy Green
        }
        else if (trustValue >= 40)
        {
            tier = 2;
            chosenSprite = trustSmileSprite;
            semanticColor = new Color(0.294f, 0.498f, 0.322f); // #4B7F52 Calm Moss Green
        }
        else if (trustValue >= 20)
        {
            tier = 1;
            chosenSprite = trustNeutralSprite != null ? trustNeutralSprite : trustSmileSprite;
            semanticColor = new Color(0.851f, 0.580f, 0.165f); // #D9942A Warm Amber
        }
        else
        {
            tier = 0;
            chosenSprite = trustSadSprite != null ? trustSadSprite : trustNeutralSprite;
            semanticColor = new Color(0.788f, 0.337f, 0.267f); // #C95644 Terracotta Alert
        }

        if (imgTrustFace != null && chosenSprite != null)
        {
            imgTrustFace.sprite = chosenSprite;
            imgTrustFace.color = Color.white;
            if (lastTrustTier != -1 && lastTrustTier != tier)
                imgTrustFace.transform.localScale = faceBaseScale * 1.14f;
        }

        if (imgTrustFill != null)
            imgTrustFill.color = semanticColor;

        trustBaseColor = semanticColor;
        lastTrustTier = tier;
    }

    public void UpdateReportNotif()
    {
        if (notifRedDot != null && GameManager.Instance != null)
        {
            bool shouldShow = (GameManager.Instance.GetCurrentMission() != null);
            notifRedDot.SetActive(shouldShow);
        }
    }

    public void ShowEndDayButton()
    {
        if (endDayButton != null) endDayButton.gameObject.SetActive(true);

        // Jika tutorial masih di step Peta sebelum End Day saat waktu misi habis, langsung arahkan ke End Day (Step 19)
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive && TutorialManager.Instance.CurrentStepIndex < 19)
        {
            GuidebookManager guidebook = FindFirstObjectByType<GuidebookManager>();
            if (guidebook != null && guidebook.guidebookPanel != null)
                guidebook.guidebookPanel.SetActive(false);

            ReportManager report = FindFirstObjectByType<ReportManager>();
            if (report != null && report.reportPopupPanel != null)
                report.reportPopupPanel.SetActive(false);

            QuestPopupManager questPopup = FindFirstObjectByType<QuestPopupManager>();
            if (questPopup != null && questPopup.popupPanel != null)
                questPopup.popupPanel.SetActive(false);

            TutorialManager.Instance.GoToStep(19);
            TutorialManager.Instance.SetInstructionText("Waktu misi habis! Klik END DAY untuk mengakhiri hari.");
        }
    }

    public void CheckEndDayCondition()
    {
        if (GameManager.Instance.IsAllMissionsCompleted()) ShowEndDayButton();
        else Debug.Log("Masih ada misi yang tersisa. Tombol End Day belum muncul.");
    }

    void OnEndDayClicked()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(19)) return;
        if (!GameManager.Instance.IsAllMissionsCompleted())
        {
            Debug.Log("Misi belum selesai semua!");
            return;
        }

        endDayButton.gameObject.SetActive(false);

        if (summaryManager != null) summaryManager.ShowSummary();

        // TAMBAHAN TUTORIAL
        TutorialManager.Instance?.NextStep();
    }
}