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

    void Start()
    {
        if (endDayButton != null) endDayButton.gameObject.SetActive(false);
        endDayButton.onClick.AddListener(OnEndDayClicked);
        if (summaryPanel != null) summaryPanel.SetActive(false);

        UpdateHUD();
        UpdateReportNotif();
    }

    public void UpdateHUD()
    {
        if (GameManager.Instance != null)
        {
            if (txtMoney != null) txtMoney.text = $"${GameManager.Instance.currentMoney}";
            if (sliderTrust != null) sliderTrust.value = GameManager.Instance.currentTrust;
            if (txtTrustPercent != null) txtTrustPercent.text = $"{GameManager.Instance.currentTrust}%";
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

        // Jika tutorial masih di step Peta (7..10) saat waktu misi habis, langsung arahkan ke End Day (Step 11)
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive && TutorialManager.Instance.CurrentStepIndex < 11)
        {
            GuidebookManager guidebook = FindFirstObjectByType<GuidebookManager>();
            if (guidebook != null && guidebook.guidebookPanel != null)
                guidebook.guidebookPanel.SetActive(false);

            QuestPopupManager questPopup = FindFirstObjectByType<QuestPopupManager>();
            if (questPopup != null && questPopup.popupPanel != null)
                questPopup.popupPanel.SetActive(false);

            TutorialManager.Instance.GoToStep(11);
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
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(11)) return;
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