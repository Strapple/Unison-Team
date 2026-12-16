using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MissionMenuManager : MonoBehaviour
{
    [System.Serializable]
    public class DayConfig
    {
        public string dayName;
        public List<MissionData> missions;
    }

    [Header("UI Menu References")]
    public GameObject missionListPanel;
    public GameObject missionDetailPanel;
    public GameObject canvasMenu;

    [Header("Gameplay References")]
    public GameObject environment3D;
    public GameObject canvasGameplay;
    public GameObject endDayButton;

    [Header("Detail UI Elements")]
    public Image detailImage;
    public Text detailTitle;
    public Text detailDescription;
    public Text detailRewardText;

    [Header("Navigation UI (Tombol Panah)")]
    public Button btnPrevMission;
    public Button btnNextMission;

    [Header("Data Misi (Atur per Hari di sini)")]
    public List<DayConfig> allDays = new List<DayConfig>();

    private List<MissionData> todaysMissions = new List<MissionData>();
    private int currentDetailIndex = 0;

    void Start()
    {
        ResetToMenu();
    }

    public void ResetToMenu()
    {
        Debug.Log(">>> MERESET UI KE MENU UTAMA <<<");

        if (canvasMenu != null) canvasMenu.SetActive(true);
        if (missionListPanel != null) missionListPanel.SetActive(true);
        if (missionDetailPanel != null) missionDetailPanel.SetActive(false);
        if (canvasGameplay != null) canvasGameplay.SetActive(false);
        if (environment3D != null) environment3D.SetActive(false);
        if (endDayButton != null) endDayButton.gameObject.SetActive(false);

        // TAMBAHAN BGM: Pastikan BGM Utama menyala di Menu & matikan ambience gameplay/toko
        if (BGMManager.Instance != null)
        {
            BGMManager.Instance.PlayMainBGM();
            BGMManager.Instance.StopAmbience();
        }
        WorldAtmosphereController.EnsureInstance().SetIndoorMode(true);

        SummaryManager summary = FindObjectOfType<SummaryManager>();
        if (summary != null)
        {
            if (summary.summaryPanel != null) summary.summaryPanel.SetActive(false);
            if (summary.tamatPanel != null) summary.tamatPanel.SetActive(false);
        }

        todaysMissions.Clear();
        int dayIndex = GameManager.Instance.currentDay - 1;

        if (dayIndex >= 0 && dayIndex < allDays.Count)
        {
            todaysMissions = new List<MissionData>(allDays[dayIndex].missions);
        }

        if (GameManager.Instance.currentDay == 1)
        {
            TutorialManager.Instance?.StartTutorial();
        }
    }

    public void OpenDetail()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(0)) return;
        if (todaysMissions.Count == 0) return;

        currentDetailIndex = 0;
        missionListPanel.SetActive(false);
        missionDetailPanel.SetActive(true);
        UpdateDetailUI();

        TutorialManager.Instance?.NextStep();
    }

    public void NextMissionDetail()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive) return;
        if (currentDetailIndex < todaysMissions.Count - 1)
        {
            currentDetailIndex++;
            UpdateDetailUI();
        }
    }

    public void PrevMissionDetail()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive) return;
        if (currentDetailIndex > 0)
        {
            currentDetailIndex--;
            UpdateDetailUI();
        }
    }

    void UpdateDetailUI()
    {
        MissionData mission = todaysMissions[currentDetailIndex];

        if (mission.missionImage != null) detailImage.sprite = mission.missionImage;
        detailTitle.text = mission.missionTitle;
        detailDescription.text = mission.description;

        detailRewardText.text = $"Reward: +{mission.rewardTrust}% Trust  ·  Estimasi Profit: ${mission.profitUang}\n" +
                                $"<color=#9E4638>Kebutuhan: {mission.correctAmount}× {mission.correctItemName}</color>";

        if (btnPrevMission != null) btnPrevMission.interactable = (currentDetailIndex > 0);
        if (btnNextMission != null) btnNextMission.interactable = (currentDetailIndex < todaysMissions.Count - 1);
    }

    public void BackToList()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive) return;
        missionDetailPanel.SetActive(false);
        missionListPanel.SetActive(true);
    }

    public void StartMission()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(1)) return;
        canvasMenu.SetActive(false);
        if (environment3D != null) environment3D.SetActive(false);
        if (canvasGameplay != null) canvasGameplay.SetActive(false);
        if (endDayButton != null) endDayButton.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetupDailyMissions(todaysMissions);
        }

        if (EventManager.Instance != null)
        {
            EventManager.Instance.RollRandomEvent();
        }

        if (MiniGameManager.Instance != null)
        {
            // BGM Toko akan otomatis menyala di dalam fungsi StartMiniGame ini
            MiniGameManager.Instance.StartMiniGame();
        }

        TutorialManager.Instance?.NextStep();
    }
}