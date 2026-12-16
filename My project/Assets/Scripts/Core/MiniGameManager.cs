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
    public PlayerPickup playerPickup;

    [Header("Shop UI (Kasir)")]
    public GameObject miniGameUI;
    public Text txtReceipt;
    public Text txtTotalCost;
    public Text txtPlayerMoney;
    public Text txtEstimates;
    public Button btnBuy;
    public Button btnNext;
    public Button btnCancelShop;
    public Button btnClearReceipt;

    [Header("Mobile Controls")]
    public GameObject mobileControlsPanel;

    [Header("Animasi Kasir")]
    public Animator cashierAnimator;

    private int receiptPangan = 0;
    private int receiptBangunan = 0;
    private int receiptKesehatan = 0;
    private int receiptDarurat = 0;
    private bool isPaid = false;
    private bool isFromMap = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        if (cameraController == null) cameraController = FindFirstObjectByType<CameraController>();
        if (playerPickup == null) playerPickup = FindFirstObjectByType<PlayerPickup>();
    }

    void Start()
    {
        btnBuy.onClick.AddListener(OnBuyClicked);
        btnNext.onClick.AddListener(OnNextClicked);
        if (btnCancelShop != null) btnCancelShop.onClick.AddListener(OnNextClicked);
        if (btnClearReceipt != null) btnClearReceipt.onClick.AddListener(OnClearReceiptClicked);
        if (miniGameUI != null) miniGameUI.SetActive(false);
    }

    public void OpenShopFromMap()
    {
        // Bergeser +1 karena tambahan step ambil troli
        if (TutorialManager.Instance != null && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.OpenShopFromMap)) return;
        StartMiniGame(true);
        TutorialManager.Instance?.NextStep();
    }

    public void StartMiniGame()
    {
        StartMiniGame(false);
    }

    public void StartMiniGame(bool fromMap)
    {
        isFromMap = fromMap;

        receiptPangan = 0;
        receiptBangunan = 0;
        receiptKesehatan = 0;
        receiptDarurat = 0;
        isPaid = false;

        // Pastikan troli dikembalikan ke ruangan & tumpukan kosong saat sesi shop baru dimulai
        if (playerPickup != null) playerPickup.ReturnTrolleyToRoom();

        UpdateShopUI();
        UpdateEstimatesUI();

        if (BGMManager.Instance != null)
        {
            BGMManager.Instance.PlayShopBGM();
            BGMManager.Instance.PlayShopAmbience();
        }
        WorldAtmosphereController.EnsureInstance().SetIndoorMode(true);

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
        if (btnClearReceipt != null) btnClearReceipt.gameObject.SetActive(true);

        if (btnCancelShop != null) btnCancelShop.gameObject.SetActive(isFromMap);
        if (mobileControlsPanel != null) mobileControlsPanel.SetActive(GameManager.IsMobileMode);
    }

    void UpdateEstimatesUI()
    {
        CozyShopNeedsPanel cozyNeeds = FindFirstObjectByType<CozyShopNeedsPanel>(FindObjectsInactive.Include);
        if (cozyNeeds != null) cozyNeeds.RefreshNeeds();

        if (txtEstimates == null) return;
        System.Collections.Generic.HashSet<string> neededItems = new System.Collections.Generic.HashSet<string>();
        foreach (MissionData mission in GameManager.Instance.dailyMissions)
        {
            if (!string.IsNullOrEmpty(mission.correctItemName)) neededItems.Add(mission.correctItemName);
        }

        if (neededItems.Count == 0) txtEstimates.text = "Kebutuhan Hari Ini: -";
        else txtEstimates.text = $"Kebutuhan Hari Ini:\n{string.Join(", ", neededItems)}";

        PoskoUpgradeSystem upg = PoskoUpgradeSystem.EnsureInstance();
        if (!string.IsNullOrEmpty(upg.dailyDiscountItem))
            txtEstimates.text += $"\nPromo -25%: {upg.dailyDiscountItem}";
    }

    public int GetItemPrice(string itemName)
    {
        MissionData currentMission = GameManager.Instance.GetCurrentMission();
        if (currentMission == null) return 0;

        PoskoUpgradeSystem upg = PoskoUpgradeSystem.EnsureInstance();
        if (itemName.Contains("Pangan")) return upg.GetDiscountedPrice("Pangan", currentMission.hargaPangan);
        if (itemName.Contains("Bangunan")) return upg.GetDiscountedPrice("Bangunan", currentMission.hargaBangunan);
        if (itemName.Contains("Kesehatan")) return upg.GetDiscountedPrice("Kesehatan", currentMission.hargaKesehatan);
        if (itemName.Contains("Darurat")) return upg.GetDiscountedPrice("Darurat", currentMission.hargaDarurat);
        return 0;
    }

    public int GetCurrentReceiptTotalCost()
    {
        MissionData currentMission = GameManager.Instance.GetCurrentMission();
        if (currentMission == null) return 0;

        return (receiptPangan * GetItemPrice("Pangan")) +
               (receiptBangunan * GetItemPrice("Bangunan")) +
               (receiptKesehatan * GetItemPrice("Kesehatan")) +
               (receiptDarurat * GetItemPrice("Darurat"));
    }

    /// <summary>
    /// Mengecek apakah uang player cukup untuk menambah 1 item lagi
    /// (memperhitungkan barang yang sudah di struk kasir + barang yang sedang ditumpuk di troli).
    /// </summary>
    public bool CanAffordAdditionalItem(string itemName, int currentTrolleyCost)
    {
        if (isPaid) return false;
        int itemPrice = GetItemPrice(itemName);
        int totalCommitted = GetCurrentReceiptTotalCost() + currentTrolleyCost + itemPrice;
        return GameManager.Instance.currentMoney >= totalCommitted;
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
        int cashierOnlyCost = 0;

        int trolleyPangan = playerPickup != null ? playerPickup.GetTrolleyItemCount("Pangan") : 0;
        int trolleyBangunan = playerPickup != null ? playerPickup.GetTrolleyItemCount("Bangunan") : 0;
        int trolleyKesehatan = playerPickup != null ? playerPickup.GetTrolleyItemCount("Kesehatan") : 0;
        int trolleyDarurat = playerPickup != null ? playerPickup.GetTrolleyItemCount("Darurat") : 0;

        int totalPangan = receiptPangan + trolleyPangan;
        int totalBangunan = receiptBangunan + trolleyBangunan;
        int totalKesehatan = receiptKesehatan + trolleyKesehatan;
        int totalDarurat = receiptDarurat + trolleyDarurat;

        MissionData currentMission = GameManager.Instance.GetCurrentMission();
        PoskoUpgradeSystem upg = PoskoUpgradeSystem.EnsureInstance();

        if (currentMission != null)
        {
            if (totalPangan > 0)
            {
                int harga = GetItemPrice("Pangan");
                string tagTroli = trolleyPangan > 0 ? $" (+{trolleyPangan} di troli)" : "";
                string tagPromo = upg.IsDailyDiscountItem("Pangan") ? " [PROMO]" : "";
                receiptText += $"- Pangan x{totalPangan}{tagTroli}{tagPromo} = ${harga * totalPangan}\n";
                totalCost += (totalPangan * harga);
                cashierOnlyCost += (receiptPangan * harga);
            }
            if (totalBangunan > 0)
            {
                int harga = GetItemPrice("Bangunan");
                string tagTroli = trolleyBangunan > 0 ? $" (+{trolleyBangunan} di troli)" : "";
                string tagPromo = upg.IsDailyDiscountItem("Bangunan") ? " [PROMO]" : "";
                receiptText += $"- Bangunan x{totalBangunan}{tagTroli}{tagPromo} = ${harga * totalBangunan}\n";
                totalCost += (totalBangunan * harga);
                cashierOnlyCost += (receiptBangunan * harga);
            }
            if (totalKesehatan > 0)
            {
                int harga = GetItemPrice("Kesehatan");
                string tagTroli = trolleyKesehatan > 0 ? $" (+{trolleyKesehatan} di troli)" : "";
                string tagPromo = upg.IsDailyDiscountItem("Kesehatan") ? " [PROMO]" : "";
                receiptText += $"- Kesehatan x{totalKesehatan}{tagTroli}{tagPromo} = ${harga * totalKesehatan}\n";
                totalCost += (totalKesehatan * harga);
                cashierOnlyCost += (receiptKesehatan * harga);
            }
            if (totalDarurat > 0)
            {
                int harga = GetItemPrice("Darurat");
                string tagTroli = trolleyDarurat > 0 ? $" (+{trolleyDarurat} di troli)" : "";
                string tagPromo = upg.IsDailyDiscountItem("Darurat") ? " [PROMO]" : "";
                receiptText += $"- Darurat x{totalDarurat}{tagTroli}{tagPromo} = ${harga * totalDarurat}\n";
                totalCost += (totalDarurat * harga);
                cashierOnlyCost += (receiptDarurat * harga);
            }
        }

        if (totalPangan == 0 && totalBangunan == 0 && totalKesehatan == 0 && totalDarurat == 0)
            receiptText += "(Kosong)";

        if (txtReceipt != null) txtReceipt.text = receiptText;
        if (txtTotalCost != null) txtTotalCost.text = $"Total: ${totalCost}";

        if (btnBuy != null) btnBuy.interactable = (cashierOnlyCost > 0 && GameManager.Instance.currentMoney >= cashierOnlyCost);
    }

    public void OnClearReceiptClicked()
    {
        if (isPaid) return;
        receiptPangan = 0;
        receiptBangunan = 0;
        receiptKesehatan = 0;
        receiptDarurat = 0;

        if (playerPickup != null)
        {
            playerPickup.ClearAllTrolleyVisuals();
        }

        if (cashierAnimator != null)
        {
            cashierAnimator.SetTrigger("isTyping");
        }

        UpdateShopUI();
    }

    public void OnBuyClicked()
    {
        // Bergeser +1 karena tambahan step ambil troli (sebelumnya step 5 -> sekarang step 6)
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
        {
            if (!TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.ClickBuyButton) || receiptBangunan < 3) return;
        }

        if (receiptPangan == 0 && receiptBangunan == 0 && receiptKesehatan == 0 && receiptDarurat == 0) return;

        int totalCost = GetCurrentReceiptTotalCost();

        if (GameManager.Instance.currentMoney >= totalCost)
        {
            isPaid = true;
            GameManager.Instance.currentMoney -= totalCost;
            GameManager.Instance.lastMissionCost += totalCost;

            GameManager.Instance.AddItem("Pangan", receiptPangan);
            GameManager.Instance.AddItem("Bangunan", receiptBangunan);
            GameManager.Instance.AddItem("Kesehatan", receiptKesehatan);
            GameManager.Instance.AddItem("Darurat", receiptDarurat);

            // Kembalikan troli ke pajangan setelah pembayaran selesai
            if (playerPickup != null) playerPickup.ReturnTrolleyToRoom();

            UpdateShopUI();
            if (btnBuy != null) btnBuy.gameObject.SetActive(false);
            if (btnNext != null) btnNext.gameObject.SetActive(true);
            if (playerMovement != null) playerMovement.canMove = false;
            if (btnCancelShop != null) btnCancelShop.gameObject.SetActive(false);
            if (btnClearReceipt != null) btnClearReceipt.gameObject.SetActive(false);
            if (mobileControlsPanel != null) mobileControlsPanel.SetActive(false);

            TutorialManager.Instance?.NextStep();
        }
    }

    public void OnNextClicked()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive
        && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.ClickNextToMap)
        && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.CloseShopToMap))
        return;

        if (!isPaid && btnCancelShop != null && !btnCancelShop.gameObject.activeSelf) return;

        // Pastikan troli kembali ke posisi awal jika keluar lewat tombol batal
        if (playerPickup != null) playerPickup.ReturnTrolleyToRoom();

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
        if (mobileControlsPanel != null) mobileControlsPanel.SetActive(false);
        if (canvasMiniGame != null) canvasMiniGame.SetActive(false);

        if (canvasGameplay != null) canvasGameplay.SetActive(true);
        if (environment3D != null) environment3D.SetActive(true);

        if (BGMManager.Instance != null)
        {
            BGMManager.Instance.PlayMainBGM();
            BGMManager.Instance.PlayGameplayAmbience();
        }
        WorldAtmosphereController.EnsureInstance().SetIndoorMode(false);

        HUDManager hud = FindFirstObjectByType<HUDManager>();
        if (hud != null) hud.UpdateHUD();

        MissionTimer timer = FindFirstObjectByType<MissionTimer>();
        if (timer != null) timer.PauseAllTimers(false);

        if (GameManager.Instance != null && !GameManager.Instance.isMapInitialized)
        {
            if (timer != null && GameManager.Instance.dailyMissions.Count > 0)
            {
                timer.StartAllTimers(GameManager.Instance.dailyMissions);
            }
            GameManager.Instance.StartSpawningMissions();
            GameManager.Instance.isMapInitialized = true;
        }

        TutorialManager.Instance?.NextStep();
    }

    public void RefreshShopUI()
    {
        UpdateShopUI();
    }
}