using UnityEngine;
using UnityEngine.UI;

public class EventManager : MonoBehaviour
{
    public static EventManager Instance;

    [Header("Daftar Event")]
    public EventData[] allEvents;
    [Range(0f, 1f)]
    public float eventChance = 0.35f; // 0.35 = 35%

    [Header("UI Event")]
    public GameObject eventPopupPanel;
    public Text txtEventTitle;
    public Text txtEventDesc;

    [Header("References")]
    public TruckWaypoint truckWaypoint;

    private EventData currentEvent;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        if (eventPopupPanel != null) eventPopupPanel.SetActive(false);
        if (truckWaypoint == null) truckWaypoint = FindObjectOfType<TruckWaypoint>();
        WorldAtmosphereController.EnsureInstance();
    }

    // Fungsi ini dipanggil saat memulai misi/hari baru
    public void RollRandomEvent()
    {
        // Reset efek dari event sebelumnya
        if (truckWaypoint != null) truckWaypoint.speedMultiplier = 1f;
        GameManager.Instance.bonusDonasi = 0;

        // Roll peluang 35% (0.35)
        float roll = Random.Range(0f, 1f);

        if (roll <= eventChance)
        {
            // Dapat Event! Jika Trust tinggi (>=80%), ada peluang ekstra mendapat event positif (Donasi/Relawan)
            currentEvent = allEvents[Random.Range(0, allEvents.Length)];
            if (GameManager.Instance != null && GameManager.Instance.currentTrust >= 80
                && (currentEvent.eventType == EventType.Hujan || currentEvent.eventType == EventType.Longsor)
                && Random.value < 0.5f)
            {
                for (int i = 0; i < allEvents.Length; i++)
                {
                    if (allEvents[i].eventType == EventType.Donasi || allEvents[i].eventType == EventType.Relawan)
                    {
                        currentEvent = allEvents[i];
                        break;
                    }
                }
            }
            ApplyEventEffect(currentEvent);
            WorldAtmosphereController.EnsureInstance().SetWeatherFromEvent(currentEvent);
            ShowEventUI(currentEvent);
        }
        else
        {
            currentEvent = null;
            WorldAtmosphereController.EnsureInstance().SetWeather(WorldAtmosphereController.WeatherState.Clear);
            Debug.Log("Tidak ada event hari ini. Cuaca cerah!");
        }
    }

    void ApplyEventEffect(EventData evt)
    {
        if (evt.eventType == EventType.Hujan || evt.eventType == EventType.Longsor || evt.eventType == EventType.Relawan)
        {
            if (truckWaypoint != null)
                truckWaypoint.speedMultiplier = evt.speedMultiplier;
        }
        else if (evt.eventType == EventType.Donasi)
        {
            GameManager.Instance.bonusDonasi = evt.bonusMoney;
        }
    }

    void ShowEventUI(EventData evt)
    {
        if (eventPopupPanel != null)
        {
            txtEventTitle.text = "EVENT HARI INI: " + evt.eventName;
            txtEventDesc.text = evt.description;
            eventPopupPanel.SetActive(true);
        }
    }

    public void CloseEventUI()
    {
        if (eventPopupPanel != null) eventPopupPanel.SetActive(false);
    }
}