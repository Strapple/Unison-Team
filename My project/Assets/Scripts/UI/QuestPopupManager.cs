using UnityEngine;
using UnityEngine.UI;

public class QuestPopupManager : MonoBehaviour
{
    public static QuestPopupManager Instance;

    [Header("UI References")]
    public GameObject popupPanel;
    public Text titleText;
    public Text costText;
    public Text txtEstimasi;
    public Button kirimButton;
    public Text logText;
    public CameraController cameraController;
    public Button truckButton;

    [Header("Selected Items Box")]
    public GameObject boxPangan;
    public Text txtBoxPangan;
    public GameObject boxBangunan;
    public Text txtBoxBangunan;
    public GameObject boxKesehatan;
    public Text txtBoxKesehatan;
    public GameObject boxDarurat;
    public Text txtBoxDarurat;

    [Header("Audio SFX")]
    public SFXPlayer sfxSenang;
    public SFXPlayer sfxSedih;

    [Header("References")]
    public TruckWaypoint truckWaypoint;

    private MissionData currentMission;
    private QuestMarker activeMarker;
    private int countPangan = 0;
    private int countBangunan = 0;
    private int countKesehatan = 0;
    private int countDarurat = 0;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        popupPanel.SetActive(false);
        if (boxPangan != null) boxPangan.SetActive(false);
        if (boxBangunan != null) boxBangunan.SetActive(false);
        if (boxKesehatan != null) boxKesehatan.SetActive(false);
        if (boxDarurat != null) boxDarurat.SetActive(false);
    }

    public void OpenPopup()
    {
        if (truckWaypoint != null && truckWaypoint.isDeliveryInProgress)
        {
            if (logText != null) logText.text = "Kurir: 'Truk sedang dalam perjalanan. Tunggu sampai kembali!'";
            return;
        }

        currentMission = GameManager.Instance.GetCurrentMission();

        if (currentMission == null)
        {
            if (logText != null) logText.text = "Kurir: 'Tidak ada report yang tersedia saat ini.'";
            return;
        }

        countPangan = 0; countBangunan = 0; countKesehatan = 0; countDarurat = 0;
        if (boxPangan != null) boxPangan.SetActive(false);
        if (boxBangunan != null) boxBangunan.SetActive(false);
        if (boxKesehatan != null) boxKesehatan.SetActive(false);
        if (boxDarurat != null) boxDarurat.SetActive(false);

        ItemCardUI[] allCards = Resources.FindObjectsOfTypeAll<ItemCardUI>();
        foreach (var card in allCards) card.ResetAmount();

        activeMarker = null;
        QuestMarker[] allMarkers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        foreach (var m in allMarkers)
        {
            if (m.missionToComplete == currentMission && m.gameObject.activeInHierarchy)
            {
                activeMarker = m;
                break;
            }
        }

        if (activeMarker != null && cameraController != null)
            cameraController.ZoomTo(activeMarker.transform.position);

        titleText.text = $"REPORT {(GameManager.Instance.currentMissionIndex + 1)}\n{currentMission.missionTitle}\nPilih stok untuk dikirim:";

        if (truckWaypoint != null && txtEstimasi != null && activeMarker != null)
        {
            float estTime = truckWaypoint.GetEstimatedTime(activeMarker.missionWaypoints);
            txtEstimasi.text = $"Estimasi Waktu: {Mathf.CeilToInt(estTime)} Detik";
        }

        popupPanel.SetActive(true);
        if (logText != null) logText.text = "Pilih barang lalu klik Kirim.";

        UpdateUI();
    }

    public void OnItemAmountChanged(string itemName, int amountChange)
    {
        if (itemName == "Pangan") countPangan += amountChange;
        else if (itemName == "Bangunan") countBangunan += amountChange;
        else if (itemName == "Kesehatan") countKesehatan += amountChange;
        else if (itemName == "Darurat") countDarurat += amountChange;

        UpdateUI();
        UpdateSelectedItemBoxes();
    }

    void UpdateSelectedItemBoxes()
    {
        if (boxPangan != null && txtBoxPangan != null)
        {
            boxPangan.SetActive(countPangan > 0);
            if (countPangan > 0) txtBoxPangan.text = countPangan.ToString();
        }
        if (boxBangunan != null && txtBoxBangunan != null)
        {
            boxBangunan.SetActive(countBangunan > 0);
            if (countBangunan > 0) txtBoxBangunan.text = countBangunan.ToString();
        }
        if (boxKesehatan != null && txtBoxKesehatan != null)
        {
            boxKesehatan.SetActive(countKesehatan > 0);
            if (countKesehatan > 0) txtBoxKesehatan.text = countKesehatan.ToString();
        }
        if (boxDarurat != null && txtBoxDarurat != null)
        {
            boxDarurat.SetActive(countDarurat > 0);
            if (countDarurat > 0) txtBoxDarurat.text = countDarurat.ToString();
        }
    }

    void UpdateUI()
    {
        if (costText != null) costText.text = $"Total Dikirim: {countPangan + countBangunan + countKesehatan + countDarurat}";
        bool isSomethingSelected = (countPangan > 0 || countBangunan > 0 || countKesehatan > 0 || countDarurat > 0);
        if (kirimButton != null) kirimButton.interactable = isSomethingSelected;
    }

    public void OnKirimClicked()
    {
        if (countPangan > 0) GameManager.Instance.RemoveItem("Pangan", countPangan);
        if (countBangunan > 0) GameManager.Instance.RemoveItem("Bangunan", countBangunan);
        if (countKesehatan > 0) GameManager.Instance.RemoveItem("Kesehatan", countKesehatan);
        if (countDarurat > 0) GameManager.Instance.RemoveItem("Darurat", countDarurat);

        bool isCorrect = false;
        if (currentMission.correctItemName == "Pangan")
            isCorrect = (countPangan == currentMission.correctAmount && countBangunan == 0 && countKesehatan == 0 && countDarurat == 0);
        else if (currentMission.correctItemName == "Bangunan")
            isCorrect = (countBangunan == currentMission.correctAmount && countPangan == 0 && countKesehatan == 0 && countDarurat == 0);
        else if (currentMission.correctItemName == "Kesehatan")
            isCorrect = (countKesehatan == currentMission.correctAmount && countPangan == 0 && countBangunan == 0 && countDarurat == 0);
        else if (currentMission.correctItemName == "Darurat")
            isCorrect = (countDarurat == currentMission.correctAmount && countPangan == 0 && countBangunan == 0 && countKesehatan == 0);

        GameManager.Instance.ProcessMissionOutcome(isCorrect);

        if (isCorrect && logText != null) logText.text = "Warga: 'Terima kasih banyak! Bantuanmu sangat tepat.'";
        else if (!isCorrect && logText != null) logText.text = "Warga: 'Ini bukan yang kami butuhkan...' (Trust -10%)";

        if (isCorrect)
        {
            if (sfxSenang != null) sfxSenang.PlaySFX();
        }
        else
        {
            if (sfxSedih != null) sfxSedih.PlaySFX();
        }

        popupPanel.SetActive(false);
        if (cameraController != null) cameraController.ResetZoom();

        if (activeMarker != null)
        {
            if (isCorrect) activeMarker.PlaySuccessAnimation();
            else activeMarker.gameObject.SetActive(false);
        }

        HUDManager hud = FindObjectOfType<HUDManager>();
        if (hud != null)
        {
            hud.UpdateReportNotif();
            hud.UpdateHUD();
        }

        if (truckWaypoint != null)
        {
            if (activeMarker != null && activeMarker.missionWaypoints.Length > 0)
                truckWaypoint.StartDelivery(activeMarker.missionWaypoints);
            else
                truckWaypoint.StartDelivery(null);
        }

        MissionTimer timer = FindFirstObjectByType<MissionTimer>();
        if (timer != null && currentMission != null)
        {
            timer.StopSpecificTimer(currentMission);
        }

        UpdateTruckButtonState();
    }

    public void OnBatalkanClicked()
    {
        popupPanel.SetActive(false);
        if (cameraController != null) cameraController.ResetZoom();
    }

    void UpdateTruckButtonState()
    {
        if (truckButton != null)
        {
            truckButton.interactable = !truckWaypoint.isDeliveryInProgress;
        }
    }

    public void EnableTruckButton()
    {
        if (truckButton != null)
        {
            truckButton.interactable = true;
        }
    }
}