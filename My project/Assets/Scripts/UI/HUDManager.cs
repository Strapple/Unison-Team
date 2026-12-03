using UnityEngine;
using UnityEngine.UI;

public class HUDManager : MonoBehaviour
{
    [Header("Top Bar UI")]
    public Text txtMoney;
    public Slider sliderTrust;
    public Text txtTrustPercent;
    public Text txtDay;

    [Header("Other UI")]
    public Button endDayButton;
    public GameObject summaryPanel;
    public SummaryManager summaryManager;
    public GameObject notifRedDot;

    private int lastMoney = -1;
    private int lastTrust = -1;
    private float targetTrustValue = 0f;
    private Vector3 moneyBaseScale = Vector3.one;
    private Vector3 trustBaseScale = Vector3.one;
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
                    txtMoney.transform.localScale = moneyBaseScale * 1.25f;
                    txtMoney.color = delta > 0 ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.35f, 0.35f);
                }
                lastMoney = GameManager.Instance.currentMoney;
            }

            targetTrustValue = GameManager.Instance.currentTrust;

            if (txtTrustPercent != null)
            {
                txtTrustPercent.text = $"{GameManager.Instance.currentTrust}%";
                if (lastTrust != -1 && lastTrust != GameManager.Instance.currentTrust)
                {
                    int delta = GameManager.Instance.currentTrust - lastTrust;
                    txtTrustPercent.transform.localScale = trustBaseScale * 1.25f;
                    txtTrustPercent.color = delta > 0 ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.35f, 0.35f);
                }
                lastTrust = GameManager.Instance.currentTrust;
            }

            if (txtDay != null) txtDay.text = $"DAY {GameManager.Instance.currentDay}";
        }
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