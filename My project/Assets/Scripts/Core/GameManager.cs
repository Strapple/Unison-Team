using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Player Stats")]
    public int currentMoney = 300;
    public int currentTrust = 50;
    public int currentDay = 1;
    public bool tutorialCompleted = false;

    [Header("Inventory (Gudang Barang)")]
    public int inventoryPangan = 0;
    public int inventoryBangunan = 0;
    public int inventoryKesehatan = 0;
    public int inventoryDarurat = 0;

    [Header("Summary Data")]
    public int lastMissionCost = 0;
    public int lastMissionProfit = 0;
    public int lastMissionTrustGained = 0;
    public string lastMissionTitle = "";

    [Header("Active Missions (Multi-Misi)")]
    public List<MissionData> dailyMissions = new List<MissionData>();
    public int currentMissionIndex = 0;

    [Header("Random Event Data")]
    public int bonusDonasi = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void AdvanceToNextDay()
    {
        currentDay++;
        dailyMissions.Clear();
        currentMissionIndex = 0;
        lastMissionCost = 0;
        lastMissionProfit = 0;
        lastMissionTrustGained = 0;
        bonusDonasi = 0;
        DeactivateAllMarkers();
        Debug.Log("Selamat datang di Hari ke-" + currentDay);
    }

    public MissionData GetCurrentMission()
    {
        if (dailyMissions != null && currentMissionIndex < dailyMissions.Count)
            return dailyMissions[currentMissionIndex];
        return null;
    }

    public bool IsAllMissionsCompleted()
    {
        return currentMissionIndex >= dailyMissions.Count;
    }

    public void SetupDailyMissions(List<MissionData> missions)
    {
        dailyMissions = new List<MissionData>(missions);
        currentMissionIndex = 0;
        DeactivateAllMarkers();
        ActivateMarkerForMission(GetCurrentMission());
    }

    public void ProcessMissionOutcome(bool isCorrect)
    {
        MissionData current = GetCurrentMission();
        if (current == null) return;

        lastMissionTitle = current.missionTitle;

        if (isCorrect)
        {
            lastMissionProfit += current.profitUang;
            int targetTrust = current.rewardTrust;
            int actualGain = Mathf.Min(targetTrust, 100 - currentTrust);

            lastMissionTrustGained += actualGain;
            AddTrust(targetTrust);
            currentMoney += current.profitUang;
        }
        else
        {
            lastMissionTrustGained -= 10;
            AddTrust(-10);
        }

        currentMissionIndex++;

        MissionData nextMission = GetCurrentMission();
        if (nextMission != null)
        {
            ActivateMarkerForMission(nextMission);
        }
    }

    private void ActivateMarkerForMission(MissionData mission)
    {
        if (mission == null) return;
        QuestMarker[] allMarkers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        foreach (QuestMarker marker in allMarkers)
        {
            if (marker.missionToComplete == mission)
            {
                marker.gameObject.SetActive(true);
            }
        }
    }

    private void DeactivateAllMarkers()
    {
        QuestMarker[] allMarkers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        foreach (QuestMarker marker in allMarkers)
        {
            marker.ResetMarker();
            marker.gameObject.SetActive(false);
        }
    }

    public void AddItem(string itemName, int amount)
    {
        if (itemName.Contains("Pangan")) inventoryPangan += amount;
        else if (itemName.Contains("Bangunan")) inventoryBangunan += amount;
        else if (itemName.Contains("Kesehatan")) inventoryKesehatan += amount;
        else if (itemName.Contains("Darurat")) inventoryDarurat += amount;
    }

    public bool RemoveItem(string itemName, int amount)
    {
        if (itemName.Contains("Pangan"))
        {
            if (inventoryPangan >= amount) { inventoryPangan -= amount; return true; }
        }
        else if (itemName.Contains("Bangunan"))
        {
            if (inventoryBangunan >= amount) { inventoryBangunan -= amount; return true; }
        }
        else if (itemName.Contains("Kesehatan"))
        {
            if (inventoryKesehatan >= amount) { inventoryKesehatan -= amount; return true; }
        }
        else if (itemName.Contains("Darurat"))
        {
            if (inventoryDarurat >= amount) { inventoryDarurat -= amount; return true; }
        }
        return false;
    }

    public void AddTrust(int amount)
    {
        currentTrust = Mathf.Clamp(currentTrust + amount, 0, 100);
    }

    public void FailSpecificMission(MissionData failedMission)
    {
        Debug.Log("Misi Gagal karena waktu habis: " + failedMission.missionTitle);

        lastMissionTrustGained -= 20;
        AddTrust(-20);

        QuestMarker[] allMarkers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        foreach (QuestMarker marker in allMarkers)
        {
            if (marker.missionToComplete == failedMission && marker.gameObject.activeInHierarchy)
            {
                marker.gameObject.SetActive(false);
                break;
            }
        }

        QuestPopupManager questPopup = FindFirstObjectByType<QuestPopupManager>();
        if (questPopup != null && questPopup.logText != null)
        {
            questPopup.logText.text = $"Warga: 'Misi {failedMission.missionTitle} gagal karena telat!' (Trust -20%)";
        }

        dailyMissions.Remove(failedMission);
        if (currentMissionIndex >= dailyMissions.Count)
            currentMissionIndex = Mathf.Max(0, dailyMissions.Count - 1);

        HUDManager hud = FindFirstObjectByType<HUDManager>();
        if (hud != null)
        {
            hud.UpdateHUD();
            hud.CheckEndDayCondition();
        }
    }
}