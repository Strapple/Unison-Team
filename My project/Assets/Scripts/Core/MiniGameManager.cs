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
        if (txtPlayerMoney != null) txtPlayerMoney.text = $"Uang: ${GameManager.Instance.currentMoney}";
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
        }
    }

    public void OnNextClicked()
    {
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
    }
}