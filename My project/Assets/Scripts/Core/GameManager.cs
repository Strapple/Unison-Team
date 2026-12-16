using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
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
    public int dayStartTrust = 50;
    public int dayStartMoney = 300;
    public string lastMissionTitle = "";
    public int dailySuccessCount = 0;
    public int dailyFailCount = 0;

    [Header("Total Playthrough Stats (Tamat)")]
    public int totalQuestSuccess = 0;
    public int totalQuestWrong = 0;
    public int totalQuestAbandoned = 0;

    [Header("Active Missions (Multi-Misi)")]
    public List<MissionData> dailyMissions = new List<MissionData>();
    public int currentMissionIndex = 0;

    [Header("Mission Spawn Settings")]
    [Tooltip("Jeda waktu (detik) antar misi muncul di peta")]
    public float missionSpawnDelay = 10f;

    [Header("Random Event Data")]
    public int bonusDonasi = 0;

    [Header("Streak & Respon Kilat")]
    public int currentStreak = 0;
    public int bestDailyStreak = 0;
    public int dailyQuickResponseCount = 0;
    [HideInInspector] public bool lastOutcomeWasQuickResponse = false;
    [HideInInspector] public int lastStreakBonusMoney = 0;
    [HideInInspector] public bool isGameOver = false;

    [HideInInspector] public bool isMapInitialized = false;

    public const string DeviceModePrefKey = "device_mode_mobile";

    public static bool IsMobileMode
    {
        get
        {
            if (PlayerPrefs.HasKey(DeviceModePrefKey))
                return PlayerPrefs.GetInt(DeviceModePrefKey, 0) == 1;
            return Application.isMobilePlatform;
        }
        set
        {
            PlayerPrefs.SetInt(DeviceModePrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private Coroutine spawnRoutine;
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            dayStartTrust = currentTrust;
            dayStartMoney = currentMoney;
            transform.SetParent(null);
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
        dayStartTrust = currentTrust;
        dayStartMoney = currentMoney;
        lastMissionTitle = "";
        dailySuccessCount = 0;
        dailyFailCount = 0;
        bonusDonasi = 0;
        bestDailyStreak = 0;
        dailyQuickResponseCount = 0;
        lastOutcomeWasQuickResponse = false;
        lastStreakBonusMoney = 0;

        isMapInitialized = false;

        PoskoUpgradeSystem.EnsureInstance().RollDailyDiscount();
        DisasterAlertBanner.Instance?.ResetForNewDay();
        DeactivateAllMarkers();
        Debug.Log("Selamat datang di Hari ke-" + currentDay);
    }

    /// <summary>
    /// Mereset seluruh progres permainan kembali ke hari pertama.
    /// </summary>
    public void ResetGame()
    {
        StopAllCoroutines();
        spawnRoutine = null;

        MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
        if (timer != null)
            timer.StopAllTimers();

        currentMoney = 300;
        currentTrust = 50;
        currentDay = 1;
        dayStartTrust = currentTrust;
        dayStartMoney = currentMoney;

        inventoryPangan = 0;
        inventoryBangunan = 0;
        inventoryKesehatan = 0;
        inventoryDarurat = 0;

        lastMissionCost = 0;
        lastMissionProfit = 0;
        lastMissionTrustGained = 0;
        dayStartTrust = currentTrust;
        dayStartMoney = currentMoney;
        lastMissionTitle = "";
        dailySuccessCount = 0;
        dailyFailCount = 0;
        bonusDonasi = 0;
        currentStreak = 0;
        bestDailyStreak = 0;
        dailyQuickResponseCount = 0;
        lastOutcomeWasQuickResponse = false;
        lastStreakBonusMoney = 0;
        isGameOver = false;

        totalQuestSuccess = 0;
        totalQuestWrong = 0;
        totalQuestAbandoned = 0;

        dailyMissions.Clear();
        currentMissionIndex = 0;
        isMapInitialized = false;

        PoskoUpgradeSystem.EnsureInstance().ResetUpgrades();
        DisasterAlertBanner.Instance?.ResetForNewDay();
        DeactivateAllMarkers();
        Debug.Log("Game telah di-reset ke Hari ke-1.");
    }

    public MissionData GetCurrentMission()
    {
        if (dailyMissions != null && dailyMissions.Count > 0)
        {
            int idx = Mathf.Clamp(currentMissionIndex, 0, dailyMissions.Count - 1);
            return dailyMissions[idx];
        }
        return null;
    }

    public bool IsAllMissionsCompleted()
    {
        return dailyMissions == null || dailyMissions.Count == 0;
    }

    public void SetupDailyMissions(List<MissionData> missions)
    {
        dailyMissions = new List<MissionData>(missions);
        currentMissionIndex = 0;
        dailySuccessCount = 0;
        dailyFailCount = 0;
        dayStartTrust = currentTrust;
        dayStartMoney = currentMoney;
        DisasterAlertBanner.Instance?.ResetForNewDay();
        DeactivateAllMarkers();
    }

    // FUNGSI BARU: Dipanggil saat masuk ke Peta untuk memunculkan misi bergantian
    public void StartSpawningMissions()
    {
        // Hentikan coroutine sebelumnya jika ada (mencegah dobel)
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);

        spawnRoutine = StartCoroutine(SpawnMissionsRoutine());
    }

    IEnumerator SpawnMissionsRoutine()
    {
        MissionTimer timer = FindFirstObjectByType<MissionTimer>();

        // Simpan salinan list agar aman jika list asli berubah (misal misi gagal)
        List<MissionData> missionsToSpawn = new List<MissionData>(dailyMissions);

        for (int i = 0; i < missionsToSpawn.Count; i++)
        {
            // Hentikan segera jika pemain sudah kembali ke Main Menu atau semua misi selesai
            if (SceneManager.GetActiveScene().name != "Gameplay" || IsAllMissionsCompleted()) yield break;

            // Cek apakah misi ini sudah dihapus/gagal atau sudah diselesaikan sebelumnya
            int liveIdx = dailyMissions.IndexOf(missionsToSpawn[i]);
            if (liveIdx == -1 || liveIdx < currentMissionIndex) continue;

            // 1. Nyalakan Marker (!)
            ActivateMarkerForMission(missionsToSpawn[i]);

            // 2. Nyalakan Timer
            if (timer != null) timer.StartSpecificTimer(missionsToSpawn[i]);

            // 3. Tunggu jeda (jika bukan misi terakhir)
            if (i < missionsToSpawn.Count - 1)
            {
                yield return new WaitForSeconds(missionSpawnDelay);
            }
        }
    }

    public float GetTrustRewardBonusMultiplier()
    {
        if (currentTrust >= 80) return 0.25f;
        if (currentTrust <= 25) return 0.00f;
        return 0.12f;
    }

    public float GetTrustUnloadSpeedMultiplier()
    {
        return currentTrust >= 80 ? 0.65f : 1f;
    }

    public float GetTrustTimerDrainMultiplier()
    {
        return currentTrust <= 25 ? 1.15f : 1f;
    }

    public string GetDailyGrade()
    {
        int total = dailySuccessCount + dailyFailCount;
        if (total == 0) return "B";
        if (dailyFailCount == 0 && dailyQuickResponseCount >= Mathf.Max(1, total / 2)) return "S";
        if (dailyFailCount == 0) return "A";
        float ratio = (float)dailySuccessCount / total;
        if (ratio >= 0.65f) return "B";
        return "C";
    }

    public void ProcessMissionOutcome(bool isCorrect)
    {
        ProcessSpecificMissionOutcome(GetCurrentMission(), isCorrect);
    }

    public void ProcessSpecificMissionOutcome(MissionData targetMission, bool isCorrect)
    {
        MissionData current = targetMission != null ? targetMission : GetCurrentMission();
        if (current == null) return;

        lastMissionTitle = current.missionTitle;
        lastOutcomeWasQuickResponse = false;
        lastStreakBonusMoney = 0;

        if (isCorrect)
        {
            dailySuccessCount++;
            totalQuestSuccess++;
            currentStreak++;
            if (currentStreak > bestDailyStreak) bestDailyStreak = currentStreak;

            // Cek Respon Kilat (sisa timer >= 50%)
            bool quickResponse = false;
            MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
            if (timer != null && timer.TryGetMissionTime(current, out float rem, out float tot, out bool running))
            {
                if (tot > 0f && (rem / tot) >= 0.5f)
                    quickResponse = true;
            }

            float bonusMultiplier = GetTrustRewardBonusMultiplier();
            int trustBonusMoney = Mathf.RoundToInt(current.profitUang * bonusMultiplier);
            int speedBonusMoney = quickResponse ? Mathf.RoundToInt(current.profitUang * 0.20f) : 0;
            int streakBonusMoney = currentStreak >= 2 ? Mathf.Min(60, (currentStreak - 1) * 15) : 0;
            int totalProfit = current.profitUang + trustBonusMoney + speedBonusMoney + streakBonusMoney;

            lastOutcomeWasQuickResponse = quickResponse;
            lastStreakBonusMoney = streakBonusMoney;
            if (quickResponse) dailyQuickResponseCount++;

            lastMissionProfit += totalProfit;
            int targetTrust = current.rewardTrust + (quickResponse ? 3 : 0);
            int actualGain = Mathf.Min(targetTrust, 100 - currentTrust);

            lastMissionTrustGained += actualGain;
            AddTrust(targetTrust);
            currentMoney += totalProfit;

            if (quickResponse)
                CommentPopupManager.Instance?.PushSystemAlert($"\"Respon kilat! Bantuan {current.missionTitle} tiba sangat cepat! (+${speedBonusMoney}, +3% Trust)\"");
            if (currentStreak >= 2)
                CommentPopupManager.Instance?.PushSystemAlert($"\"Mantap! {currentStreak}x pengiriman sukses beruntun! Bonus streak +${streakBonusMoney}\"");
        }
        else
        {
            dailyFailCount++;
            totalQuestWrong++;
            currentStreak = 0;
            int prevTrust = currentTrust;
            AddTrust(-10);
            lastMissionTrustGained += (currentTrust - prevTrust);
        }

        // Hapus misi yang sudah ditangani agar klik tanda seru (!) dalam urutan bebas selalu sinkron
        int completedIdx = dailyMissions.IndexOf(current);
        if (completedIdx != -1)
            dailyMissions.RemoveAt(completedIdx);

        currentMissionIndex = 0;

        if (!isCorrect && CheckTrustCrisisGameOver())
            return;

        if (IsAllMissionsCompleted())
        {
            MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
            if (timer != null) timer.StopAllTimers();
        }
    }

    public bool CheckTrustCrisisGameOver()
    {
        if (isGameOver || currentTrust > 0) return false;
        isGameOver = true;

        StopAllCoroutines();
        spawnRoutine = null;

        MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
        if (timer != null) timer.StopAllTimers();

        SummaryManager summary = FindFirstObjectByType<SummaryManager>(FindObjectsInactive.Include);
        if (summary != null) summary.ShowGameOver();
        return true;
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
        DisasterAlertBanner.Instance?.ShowAlert(mission);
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

        dailyFailCount++;
        totalQuestAbandoned++;
        currentStreak = 0;
        int prevTrust = currentTrust;
        AddTrust(-20);
        lastMissionTrustGained += (currentTrust - prevTrust);
        CommentPopupManager.Instance?.PushSystemAlert($"\"{failedMission.missionTitle} terlewat! Warga kecewa karena bantuan tidak datang.\"");
        if (CheckTrustCrisisGameOver()) return;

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

        int failedIndex = dailyMissions.IndexOf(failedMission);
        if (failedIndex != -1)
        {
            dailyMissions.RemoveAt(failedIndex);
            if (failedIndex < currentMissionIndex)
            {
                currentMissionIndex = Mathf.Max(0, currentMissionIndex - 1);
            }
        }

        HUDManager hud = FindFirstObjectByType<HUDManager>();
        if (hud != null)
        {
            hud.UpdateHUD();
            hud.UpdateReportNotif();
            hud.CheckEndDayCondition();
        }
        if (IsAllMissionsCompleted())
        {
            MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
            if (timer != null) timer.StopAllTimers();
        }
    }

    public void ForceFailAllRemainingMissions()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
        if (timer != null) timer.StopAllTimers();

        while (currentMissionIndex < dailyMissions.Count)
        {
            FailSpecificMission(dailyMissions[currentMissionIndex]);
        }

        HUDManager hud = FindFirstObjectByType<HUDManager>(FindObjectsInactive.Include);
        if (hud != null)
        {
            hud.UpdateHUD();
            hud.ShowEndDayButton();
        }
    }
}