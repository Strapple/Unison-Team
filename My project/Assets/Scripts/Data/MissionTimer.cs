using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MissionTimer : MonoBehaviour
{
    [Header("UI References")]
    public GameObject timerContainer;
    public Transform contentParent;
    public GameObject timerSlotPrefab;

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
                timeRemaining[i] -= Time.deltaTime;

                if (activeSlots.Count > i) activeSlots[i].UpdateTime(timeRemaining[i]);

                if (timeRemaining[i] <= 0)
                {
                    timeRemaining[i] = 0;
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
        activeMissions = new List<MissionData>(missions);
        isMissionRunning.Clear();

        if (timerContainer != null) timerContainer.SetActive(true);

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
            activeSlots[index].Show();      // Tampilkan UI Bar
        }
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