using UnityEngine;
using UnityEngine.UI;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance;

    [Header("UI References")]
    public Text txtTimeDisplay; // Tarik Teks Jam (1 PM) ke sini

    [Header("Time Settings")]
    public float realSecondsPerGameHour = 120f; // 120 detik = 2 menit = 1 jam game
    public int currentHour = 1;
    public bool isPM = true;

    private float timer = 0f;
    private bool hasTriggeredDayEnd = false;

    /// <summary>0..1 progress within the current in-game hour for accurate analog clock hands.</summary>
    public float HourProgress => realSecondsPerGameHour > 0f ? Mathf.Clamp01(timer / realSecondsPerGameHour) : 0f;
    public float ExactHour12 => (currentHour % 12) + HourProgress;
    public float ExactMinutes => HourProgress * 60f;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        UpdateTimeUI();
        WorldAtmosphereController.EnsureInstance();
    }

    void Update()
    {
        if (hasTriggeredDayEnd) return;
        if (GameManager.Instance == null || !GameManager.Instance.isMapInitialized || GameManager.Instance.IsAllMissionsCompleted())
            return;

        timer += Time.deltaTime;

        if (timer >= realSecondsPerGameHour)
        {
            timer = 0f;
            AdvanceHour();
        }
    }

    void AdvanceHour()
    {
        currentHour++;

        if (currentHour > 12)
        {
            currentHour = 1;
            isPM = !isPM;
        }

        UpdateTimeUI();

        if (!hasTriggeredDayEnd && isPM && currentHour >= 7)
        {
            hasTriggeredDayEnd = true;
            if (GameManager.Instance != null)
                GameManager.Instance.ForceFailAllRemainingMissions();
        }
    }

    public void UpdateTimeUI()
    {
        if (txtTimeDisplay != null)
        {
            string amPm = isPM ? "PM" : "AM";
            txtTimeDisplay.text = $"{currentHour} {amPm}";
        }
    }

    // Fungsi untuk mereset waktu ke 1 PM (dipanggil saat ganti hari)
    public void ResetTime()
    {
        currentHour = 1;
        isPM = true;
        timer = 0f;
        hasTriggeredDayEnd = false;
        UpdateTimeUI();
        Debug.Log("Waktu telah di-reset ke jam 1 PM.");
    }
}