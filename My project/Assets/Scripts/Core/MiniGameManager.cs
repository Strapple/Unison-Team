using UnityEngine;
using UnityEngine.UI;

public class MiniGameManager : MonoBehaviour
{
    public static MiniGameManager Instance;

    [Header("UI References")]
    public GameObject canvasMiniGame;
    public GameObject canvasGameplay;
    public GameObject environment3D;

    [Header("Camera References")]
    public Camera mainCamera;
    public Transform shopViewPoint;
    public Transform mapViewPoint;
    public CameraController cameraController;
    public PlayerMovement playerMovement;

    [Header("Shop UI (Kasir)")]
    public GameObject miniGameUI;
    public Text txtReceipt;
    public Text txtTotalCost;
    public Text txtPlayerMoney;
    public Text txtEstimates; // <-- TAMBAHAN: Teks Kisi-kisi Kebutuhan
    public Button btnBuy;
    public Button btnNext;
    public Button btnCancelShop;

    private int receiptPangan = 0;
    private int receiptBangunan = 0;
    private int receiptKesehatan = 0;
    private int receiptDarurat = 0;
    private bool isPaid = false;
    private bool isFromMap = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        if (cameraController == null) cameraController = FindObjectOfType<CameraController>();
    }

    void Start()
    {
        btnBuy.onClick.AddListener(OnBuyClicked);
        btnNext.onClick.AddListener(OnNextClicked);
        if (btnCancelShop != null) btnCancelShop.onClick.AddListener(OnNextClicked);
        if (miniGameUI != null) miniGameUI.SetActive(false);
    }

    public void OpenShopFromMap()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive) return;
        isFromMap = true;
        StartMiniGame();
    }

    public void StartMiniGame()
    {
        receiptPangan = 0;
        receiptBangunan = 0;
        receiptKesehatan = 0;
        receiptDarurat = 0;
        isPaid = false;

        UpdateShopUI();
        UpdateEstimatesUI(); // <-- Panggil fungsi kisi-kisi di sini

        MissionTimer timer = FindFirstObjectByType<MissionTimer>();
        if (timer != null) timer.PauseAllTimers(true);

        if (playerMovement != null) playerMovement.canMove = true;
        if (cameraController != null) cameraController.SetPause(true);

        if (mainCamera != null && shopViewPoint != null)
        {
            mainCamera.transform.position = shopViewPoint.position;
            mainCamera.transform.rotation = shopViewPoint.rotation;
        }

        if (canvasGameplay != null) canvasGameplay.SetActive(false);
        if (environment3D != null) environment3D.SetActive(false);

        if (canvasMiniGame != null) canvasMiniGame.SetActive(true);
        if (miniGameUI != null) miniGameUI.SetActive(true);

        if (btnBuy != null) btnBuy.gameObject.SetActive(true);
        if (btnNext != null) btnNext.gameObject.SetActive(false);
        if (btnCancelShop != null) btnCancelShop.gameObject.SetActive(isFromMap);
    }

    // FUNGSI BARU: Untuk merangkum barang yang dibutuhkan hari ini
    void UpdateEstimatesUI()
    {
        if (txtEstimates == null) return;

        // Gunakan HashSet agar jika 2 misi butuh "Pangan", hanya ditulis "Pangan" sekali
        System.Collections.Generic.HashSet<string> neededItems = new System.Collections.Generic.HashSet<string>();

        // Baca semua misi hari ini
        foreach (MissionData mission in GameManager.Instance.dailyMissions)
        {
            if (!string.IsNullOrEmpty(mission.correctItemName))
            {
                neededItems.Add(mission.correctItemName);
            }
        }

        // Jika tidak ada misi
        if (neededItems.Count == 0)
        {
            txtEstimates.text = "Estimasi Kebutuhan: -";
            return;
        }

        // Gabungkan menjadi satu teks (misal: "Pangan, Kesehatan")
        string listBarang = string.Join(", ", neededItems);
        txtEstimates.text = $"<color=yellow>Kebutuhan Hari Ini:\n{listBarang}</color>";
    }

    public int GetReceiptCount(string itemName)
    {
        if (itemName.Contains("Pangan")) return receiptPangan;
        if (itemName.Contains("Bangunan")) return receiptBangunan;
        if (itemName.Contains("Kesehatan")) return receiptKesehatan;
        if (itemName.Contains("Darurat")) return receiptDarurat;
        return 0;
    }

    public void AddItemToReceipt(string itemName)
    {
        if (isPaid) return;
        if (itemName.Contains("Pangan")) receiptPangan++;
        else if (itemName.Contains("Bangunan")) receiptBangunan++;
        else if (itemName.Contains("Kesehatan")) receiptKesehatan++;
        else if (itemName.Contains("Darurat")) receiptDarurat++;
        UpdateShopUI();
    }

    void UpdateShopUI()
    {
        if (txtPlayerMoney != null) txtPlayerMoney.text = $" ${GameManager.Instance.currentMoney}";
        string receiptText = "STRUK BELANJA:\n";
        int totalCost = 0;

        MissionData currentMission = GameManager.Instance.GetCurrentMission();

        if (currentMission != null)
        {
            if (receiptPangan > 0)
            {
                int harga = currentMission.hargaPangan;
                receiptText += $"- Pangan x{receiptPangan} = ${harga * receiptPangan}\n";
                totalCost += (receiptPangan * harga);
            }
            if (receiptBangunan > 0)
            {
                int harga = currentMission.hargaBangunan;
                receiptText += $"- Bangunan x{receiptBangunan} = ${harga * receiptBangunan}\n";
                totalCost += (receiptBangunan * harga);
            }
            if (receiptKesehatan > 0)
            {
                int harga = currentMission.hargaKesehatan;
                receiptText += $"- Kesehatan x{receiptKesehatan} = ${harga * receiptKesehatan}\n";
                totalCost += (receiptKesehatan * harga);
            }
            if (receiptDarurat > 0)
            {
                int harga = currentMission.hargaDarurat;
                receiptText += $"- Darurat x{receiptDarurat} = ${harga * receiptDarurat}\n";
                totalCost += (receiptDarurat * harga);
            }
        }

        if (receiptPangan == 0 && receiptBangunan == 0 && receiptKesehatan == 0 && receiptDarurat == 0)
            receiptText += "(Kosong)";

        if (txtReceipt != null) txtReceipt.text = receiptText;
        if (txtTotalCost != null) txtTotalCost.text = $"Total: ${totalCost}";
    }

    public void OnBuyClicked()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
        {
            if (!TutorialManager.Instance.AllowOnlyStep(5) || receiptBangunan < 3) return;
        }
        if (receiptPangan == 0 && receiptBangunan == 0 && receiptKesehatan == 0 && receiptDarurat == 0) return;

        MissionData currentMission = GameManager.Instance.GetCurrentMission();
        if (currentMission == null) return;

        int totalCost = (receiptPangan * currentMission.hargaPangan) +
                        (receiptBangunan * currentMission.hargaBangunan) +
                        (receiptKesehatan * currentMission.hargaKesehatan) +
                        (receiptDarurat * currentMission.hargaDarurat);

        if (GameManager.Instance.currentMoney >= totalCost)
        {
            isPaid = true;
            GameManager.Instance.currentMoney -= totalCost;
            GameManager.Instance.lastMissionCost += totalCost;

            GameManager.Instance.AddItem("Pangan", receiptPangan);
            GameManager.Instance.AddItem("Bangunan", receiptBangunan);
            GameManager.Instance.AddItem("Kesehatan", receiptKesehatan);
            GameManager.Instance.AddItem("Darurat", receiptDarurat);

            UpdateShopUI();
            if (btnBuy != null) btnBuy.gameObject.SetActive(false);
            if (btnNext != null) btnNext.gameObject.SetActive(true);
            if (playerMovement != null) playerMovement.canMove = false;
            if (btnCancelShop != null) btnCancelShop.gameObject.SetActive(false);

            // TAMBAHAN TUTORIAL: Selesai BAYAR -> lanjut ke Step 6 (klik NEXT)
            TutorialManager.Instance?.NextStep();
        }
    }

    public void OnNextClicked()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(6)) return;
        if (!isPaid && btnCancelShop != null && !btnCancelShop.gameObject.activeSelf) return;

        if (mainCamera != null && mapViewPoint != null)
        {
            mainCamera.transform.position = mapViewPoint.position;
            mainCamera.transform.rotation = mapViewPoint.rotation;
        }

        if (cameraController != null)
        {
            cameraController.SetPause(false);
            cameraController.ResetZoom();
        }

        if (miniGameUI != null) miniGameUI.SetActive(false);
        if (canvasMiniGame != null) canvasMiniGame.SetActive(false);

        if (canvasGameplay != null) canvasGameplay.SetActive(true);
        if (environment3D != null) environment3D.SetActive(true);

        HUDManager hud = FindObjectOfType<HUDManager>();
        if (hud != null) hud.UpdateHUD();

        MissionTimer timer = FindFirstObjectByType<MissionTimer>();
        if (timer != null) timer.PauseAllTimers(false);

        if (!isFromMap && timer != null && GameManager.Instance.dailyMissions.Count > 0)
        {
            timer.StartAllTimers(GameManager.Instance.dailyMissions);
        }
        isFromMap = false;

        // TAMBAHAN TUTORIAL: Pemain selesai belanja (BAYAR + NEXT) dan kembali ke peta
        TutorialManager.Instance?.NextStep();
    }
}