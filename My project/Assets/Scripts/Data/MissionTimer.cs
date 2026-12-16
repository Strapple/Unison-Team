using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MissionTimer : MonoBehaviour
{
    [Header("UI References")]
    public GameObject timerContainer;
    public Transform contentParent;
    public GameObject timerSlotPrefab;

    [Header("Dispatch Radial Pin Mode")]
    [Tooltip("When true, hides the legacy sidebar timer list because countdowns render radially on each map pin.")]
    public bool useRadialMapCountdown = true;

    private List<TimerSlotUI> activeSlots = new List<TimerSlotUI>();
    private List<float> timeRemaining = new List<float>();
    private List<MissionData> activeMissions = new List<MissionData>();
    private List<bool> isMissionRunning = new List<bool>(); // <-- Penanda timer aktif

    private bool isPaused = false;

    void Start()
    {
        if (timerContainer != null) timerContainer.SetActive(false);
    }

    void Update()
    {
        if (isPaused) return;

        bool allFinished = true;

        for (int i = 0; i < activeMissions.Count; i++)
        {
            // Hanya kurangi waktu jika misi ini statusnya sedang berjalan
            if (isMissionRunning[i] && timeRemaining[i] > 0)
            {
                allFinished = false;
                float drainMult = GameManager.Instance != null ? GameManager.Instance.GetTrustTimerDrainMultiplier() : 1f;
                timeRemaining[i] -= Time.deltaTime * drainMult;

                if (activeSlots.Count > i) activeSlots[i].UpdateTime(timeRemaining[i]);

                if (timeRemaining[i] <= 0)
                {
                    timeRemaining[i] = 0;
                    isMissionRunning[i] = false;
                    if (activeSlots.Count > i) activeSlots[i].UpdateTime(0);

                    GameManager.Instance.FailSpecificMission(activeMissions[i]);
                    if (activeSlots.Count > i) activeSlots[i].StopAndHide();
                }
            }
        }
    }

    public void PauseAllTimers(bool pause)
    {
        isPaused = pause;
    }

    // Fungsi untuk menyiapkan UI slot (tetapi belum berjalan)
    public void StartAllTimers(List<MissionData> missions)
    {
        foreach (Transform child in contentParent) Destroy(child.gameObject);

        activeSlots.Clear();
        timeRemaining.Clear();
        activeMissions.Clear();
        isMissionRunning.Clear();

        if (timerContainer != null) timerContainer.SetActive(!useRadialMapCountdown);

        for (int i = 0; i < missions.Count; i++)
        {
            if (missions[i].timeLimitInSeconds > 0)
            {
                GameObject newSlotObj = Instantiate(timerSlotPrefab, contentParent);
                TimerSlotUI newSlotScript = newSlotObj.GetComponent<TimerSlotUI>();

                if (newSlotScript != null)
                {
                    activeSlots.Add(newSlotScript);
                    timeRemaining.Add(missions[i].timeLimitInSeconds);
                    activeMissions.Add(missions[i]);
                    isMissionRunning.Add(false); // Default: Belum berjalan
                    newSlotScript.Setup(missions[i]);
                    newSlotScript.Hide(); // Sembunyikan dulu sampai dipanggil
                }
            }
        }
    }

    // FUNGSI BARU: Dipanggil oleh GameManager saat misi muncul
    public void StartSpecificTimer(MissionData mission)
    {
        int index = activeMissions.IndexOf(mission);
        if (index != -1 && index < activeSlots.Count)
        {
            isMissionRunning[index] = true; // Nyalakan hitungan mundur
            if (!useRadialMapCountdown) activeSlots[index].Show();
        }
    }

    public bool TryGetMissionTime(MissionData mission, out float remaining, out float total, out bool running)
    {
        remaining = 0f;
        total = 0f;
        running = false;
        if (mission == null) return false;

        int index = activeMissions.IndexOf(mission);
        if (index == -1) return false;

        remaining = timeRemaining[index];
        total = mission.timeLimitInSeconds;
        running = isMissionRunning[index];
        return true;
    }

    public void StopSpecificTimer(MissionData finishedMission)
    {
        int index = activeMissions.IndexOf(finishedMission);
        if (index != -1 && index < activeSlots.Count)
        {
            timeRemaining[index] = 0;
            isMissionRunning[index] = false;
            activeSlots[index].StopAndHide();
        }
    }

    public void StopAllTimers()
    {
        for (int i = 0; i < isMissionRunning.Count; i++)
            isMissionRunning[i] = false;

        if (timerContainer != null) timerContainer.SetActive(false);
    }
}