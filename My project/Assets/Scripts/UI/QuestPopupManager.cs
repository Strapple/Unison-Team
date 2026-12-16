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
    public Button clearAllButton;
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
    private int countPangan = 0, countBangunan = 0, countKesehatan = 0, countDarurat = 0;

    void Awake() { if (Instance == null) Instance = this; else Destroy(gameObject); }

    void Start()
    {
        popupPanel.SetActive(false);
        if (boxPangan != null) boxPangan.SetActive(false);
        if (boxBangunan != null) boxBangunan.SetActive(false);
        if (boxKesehatan != null) boxKesehatan.SetActive(false);
        if (boxDarurat != null) boxDarurat.SetActive(false);

        if (clearAllButton != null)
            clearAllButton.onClick.AddListener(OnClearAllItemsClicked);
    }

    public void OpenPopup()
    {
        OpenPopupForMarker(null);
    }

    public void OpenPopupForMarker(QuestMarker clickedMarker)
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.OpenTruck))
            return;

        if (truckWaypoint != null && truckWaypoint.isDeliveryInProgress && !truckWaypoint.CanEnqueueDelivery)
        {
            if (logText != null) logText.text = "Kurir: 'Truk & antrean pengiriman sedang penuh. Tunggu sebentar!'";
            return;
        }

        if (clickedMarker != null && clickedMarker.missionToComplete != null)
        {
            currentMission = clickedMarker.missionToComplete;
            if (GameManager.Instance != null && GameManager.Instance.dailyMissions != null)
            {
                int idx = GameManager.Instance.dailyMissions.IndexOf(currentMission);
                if (idx >= 0) GameManager.Instance.currentMissionIndex = idx;
            }
        }
        else
        {
            currentMission = GameManager.Instance.GetCurrentMission();
        }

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
        foreach (var card in allCards)
        {
            card.ResetAmount();
            card.UpdateStockUI();
        }

        activeMarker = clickedMarker;
        QuestMarker fallbackMarker = null;
        if (activeMarker == null)
        {
            QuestMarker[] allMarkers = Resources.FindObjectsOfTypeAll<QuestMarker>();
            foreach (var m in allMarkers)
            {
                if (m.gameObject.scene.rootCount == 0) continue;
                if (m.missionToComplete == currentMission)
                {
                    if (m.gameObject.activeInHierarchy) { activeMarker = m; break; }
                    if (fallbackMarker == null) fallbackMarker = m;
                }
            }
        }

        if (activeMarker == null && fallbackMarker != null)
        {
            fallbackMarker.gameObject.SetActive(true);
            activeMarker = fallbackMarker;

            MissionTimer timer = FindFirstObjectByType<MissionTimer>();
            if (timer != null) timer.StartSpecificTimer(currentMission);
        }

        if (cameraController == null)
        {
            if (Camera.main != null) cameraController = Camera.main.GetComponent<CameraController>();
            if (cameraController == null) cameraController = FindFirstObjectByType<CameraController>();
        }

        if (activeMarker != null && cameraController != null) cameraController.ZoomTo(activeMarker.transform.position);

        string queueTag = (truckWaypoint != null && truckWaypoint.isDeliveryInProgress) ? " [ANTREAN TRUK]" : "";
        titleText.text = $"REPORT {(GameManager.Instance.currentMissionIndex + 1)}{queueTag}\n{currentMission.missionTitle}\nPilih stok untuk dikirim:";

        if (truckWaypoint != null && txtEstimasi != null && activeMarker != null)
        {
            float estTime = truckWaypoint.GetEstimatedTime(activeMarker.missionWaypoints);
            txtEstimasi.text = $"Estimasi Waktu: {Mathf.CeilToInt(estTime)} Detik";
        }

        popupPanel.SetActive(true);
        if (logText != null) logText.text = "Pilih barang lalu klik Kirim.";
        UpdateUI();

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.OpenTruck))
            TutorialManager.Instance.NextStep();
    }

    public void OnItemAmountChanged(string itemName, int amountChange)
    {
        if (itemName == "Pangan") countPangan += amountChange;
        else if (itemName == "Bangunan") countBangunan += amountChange;
        else if (itemName == "Kesehatan") countKesehatan += amountChange;
        else if (itemName == "Darurat") countDarurat += amountChange;
        UpdateUI(); UpdateSelectedItemBoxes();
    }

    void UpdateSelectedItemBoxes()
    {
        if (boxPangan != null && txtBoxPangan != null) { boxPangan.SetActive(countPangan > 0); if (countPangan > 0) txtBoxPangan.text = countPangan.ToString(); }
        if (boxBangunan != null && txtBoxBangunan != null) { boxBangunan.SetActive(countBangunan > 0); if (countBangunan > 0) txtBoxBangunan.text = countBangunan.ToString(); }
        if (boxKesehatan != null && txtBoxKesehatan != null) { boxKesehatan.SetActive(countKesehatan > 0); if (countKesehatan > 0) txtBoxKesehatan.text = countKesehatan.ToString(); }
        if (boxDarurat != null && txtBoxDarurat != null) { boxDarurat.SetActive(countDarurat > 0); if (countDarurat > 0) txtBoxDarurat.text = countDarurat.ToString(); }
    }

    void UpdateUI()
    {
        if (costText != null) costText.text = $"Total Dikirim: {countPangan + countBangunan + countKesehatan + countDarurat}";
        bool isSomethingSelected = (countPangan > 0 || countBangunan > 0 || countKesehatan > 0 || countDarurat > 0);
        if (kirimButton != null) kirimButton.interactable = isSomethingSelected;
        if (clearAllButton != null) clearAllButton.interactable = isSomethingSelected;
    }

    public void OnClearAllItemsClicked()
    {
        countPangan = 0;
        countBangunan = 0;
        countKesehatan = 0;
        countDarurat = 0;

        ItemCardUI[] allCards = Resources.FindObjectsOfTypeAll<ItemCardUI>();
        foreach (var card in allCards)
        {
            card.ResetAmount();
            card.UpdateStockUI();
        }

        UpdateUI();
        UpdateSelectedItemBoxes();

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive &&
            TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.SendTruckItems))
        {
            TutorialManager.Instance.SetInstructionText("Klik Card Bangunan 3x, lalu klik KIRIM. (0/3)");
        }
    }

    public void OnKirimClicked()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
        {
            if (!TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.SendTruckItems) || countBangunan != 3)
                return;
        }

        if (countPangan > 0) GameManager.Instance.RemoveItem("Pangan", countPangan);
        if (countBangunan > 0) GameManager.Instance.RemoveItem("Bangunan", countBangunan);
        if (countKesehatan > 0) GameManager.Instance.RemoveItem("Kesehatan", countKesehatan);
        if (countDarurat > 0) GameManager.Instance.RemoveItem("Darurat", countDarurat);

        bool isCorrect = false;
        if (currentMission.correctItemName == "Pangan") isCorrect = (countPangan == currentMission.correctAmount && countBangunan == 0 && countKesehatan == 0 && countDarurat == 0);
        else if (currentMission.correctItemName == "Bangunan") isCorrect = (countBangunan == currentMission.correctAmount && countPangan == 0 && countKesehatan == 0 && countDarurat == 0);
        else if (currentMission.correctItemName == "Kesehatan") isCorrect = (countKesehatan == currentMission.correctAmount && countPangan == 0 && countBangunan == 0 && countDarurat == 0);
        else if (currentMission.correctItemName == "Darurat") isCorrect = (countDarurat == currentMission.correctAmount && countPangan == 0 && countBangunan == 0 && countKesehatan == 0);

        GameManager.Instance.ProcessSpecificMissionOutcome(currentMission, isCorrect);

        if (CommentPopupManager.Instance != null)
            CommentPopupManager.Instance.PushDeliveryReaction(isCorrect);
        else if (isCorrect && logText != null) logText.text = "Warga: 'Terima kasih banyak! Bantuanmu sangat tepat.'";
        else if (!isCorrect && logText != null) logText.text = "Warga: 'Ini bukan yang kami butuhkan...' (Trust -10%)";

        if (isCorrect)
        {
            if (sfxSenang != null) sfxSenang.PlaySFX();
            string feedback = "BANTUAN TEPAT!";
            if (GameManager.Instance.lastOutcomeWasQuickResponse) feedback = "RESPON KILAT! +BONUS";
            else if (GameManager.Instance.currentStreak >= 2) feedback = $"STREAK x{GameManager.Instance.currentStreak}! +${GameManager.Instance.lastStreakBonusMoney}";

            FloatingFeedback.SpawnScreenText(feedback, new Color(0.35f, 1f, 0.45f), new Vector2(0f, 110f), 38);
            if (cameraController != null) cameraController.Shake(0.15f, 0.18f);
        }
        else
        {
            if (sfxSedih != null) sfxSedih.PlaySFX();
            FloatingFeedback.SpawnScreenText("BARANG SALAH! (-10% Trust)", new Color(1f, 0.35f, 0.35f), new Vector2(0f, 110f), 36);
            if (cameraController != null) cameraController.Shake(0.35f, 0.3f);
        }

        popupPanel.SetActive(false);
        if (cameraController != null) cameraController.ResetZoom();

        if (activeMarker != null)
        {
            if (isCorrect) activeMarker.PlaySuccessAnimation();
            else activeMarker.gameObject.SetActive(false);
        }

        HUDManager hud = FindFirstObjectByType<HUDManager>();
        if (hud != null) { hud.UpdateReportNotif(); hud.UpdateHUD(); hud.CheckEndDayCondition(); }

        if (truckWaypoint != null)
        {
            Transform[] route = (activeMarker != null && activeMarker.missionWaypoints.Length > 0) ? activeMarker.missionWaypoints : null;
            if (truckWaypoint.isDeliveryInProgress)
            {
                truckWaypoint.EnqueueDelivery(route);
                FloatingFeedback.SpawnScreenText("MASUK ANTREAN TRUK!", new Color(0.98f, 0.84f, 0.35f), new Vector2(0f, 55f), 28);
            }
            else
            {
                truckWaypoint.StartDelivery(route);
            }
        }

        MissionTimer timer = FindFirstObjectByType<MissionTimer>();
        if (timer != null && currentMission != null) timer.StopSpecificTimer(currentMission);

        UpdateTruckButtonState();

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.SendTruckItems))
            TutorialManager.Instance.NextStep();
    }

    public void OnBatalkanClicked()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive) return;
        popupPanel.SetActive(false);
        if (cameraController != null) cameraController.ResetZoom();
    }

    void UpdateTruckButtonState()
    {
        if (truckButton != null && truckWaypoint != null)
            truckButton.interactable = !truckWaypoint.isDeliveryInProgress || truckWaypoint.CanEnqueueDelivery;
    }
    public void EnableTruckButton() { if (truckButton != null) truckButton.interactable = true; }
}