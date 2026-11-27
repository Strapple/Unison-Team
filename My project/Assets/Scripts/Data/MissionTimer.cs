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

    private bool isTimerRunning = false;
    private bool isPaused = false; // <-- TAMBAHAN: Untuk fitur pause

    void Start()
    {
        if (timerContainer != null) timerContainer.SetActive(false);
    }

    void Update()
    {
        // Jika sedang di-pause (di toko), jangan kurangi waktu
        if (!isTimerRunning || isPaused) return;

        bool allFinished = true;

        for (int i = 0; i < activeMissions.Count; i++)
        {
            if (timeRemaining[i] > 0)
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

        if (allFinished) isTimerRunning = false;
    }

    // FUNGSI BARU: Untuk Pause / Resume Timer
    public void PauseAllTimers(bool pause)
    {
        isPaused = pause;
    }

    public void StartAllTimers(List<MissionData> missions)
    {
        foreach (Transform child in contentParent) Destroy(child.gameObject);

        activeSlots.Clear();
        timeRemaining.Clear();
        activeMissions = new List<MissionData>(missions);

        isTimerRunning = true;
        isPaused = false; // Pastikan tidak ter-pause saat mulai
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
                    newSlotScript.Setup(missions[i]);
                }
            }
        }
    }

    public void StopSpecificTimer(MissionData finishedMission)
    {
        int index = activeMissions.IndexOf(finishedMission);
        if (index != -1 && index < activeSlots.Count)
        {
            timeRemaining[index] = 0;
            activeSlots[index].StopAndHide();
        }
    }

    public void StopAllTimers()
    {
        isTimerRunning = false;
        if (timerContainer != null) timerContainer.SetActive(false);
    }
}