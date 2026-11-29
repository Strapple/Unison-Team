using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI; // Wajib ditambahkan

public class ItemCardUI : MonoBehaviour, IPointerClickHandler
{
    public string itemName;
    public int currentAmount = 0;

    [Header("UI References")]
    public Text txtStock; // <-- TAMBAHAN: Teks untuk menampilkan sisa stok gudang

    void Start()
    {
        UpdateStockUI();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        bool tutorialActive = TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive;
        if (tutorialActive)
        {
            if (!TutorialManager.Instance.AllowOnlyStep(10)) return;
            if (itemName != "Bangunan") return;
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (currentAmount >= 3) return;
        }

        int availableStock = 0;
        if (itemName == "Pangan") availableStock = GameManager.Instance.inventoryPangan;
        else if (itemName == "Bangunan") availableStock = GameManager.Instance.inventoryBangunan;
        else if (itemName == "Kesehatan") availableStock = GameManager.Instance.inventoryKesehatan;
        else if (itemName == "Darurat") availableStock = GameManager.Instance.inventoryDarurat;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (currentAmount < availableStock)
            {
                currentAmount++;
                QuestPopupManager.Instance.OnItemAmountChanged(itemName, 1);
                UpdateStockUI(); // Update UI setiap kali diklik

                if (tutorialActive)
                {
                    if (currentAmount < 3)
                    {
                        TutorialManager.Instance.SetInstructionText($"Klik kiri Card Bangunan 3x, lalu klik KIRIM. ({currentAmount}/3)");
                    }
                    else
                    {
                        TutorialManager.Instance.SetInstructionText("Sudah 3 Bangunan! Sekarang klik tombol KIRIM.");
                        if (QuestPopupManager.Instance != null && QuestPopupManager.Instance.kirimButton != null)
                            TutorialManager.Instance.SetArrowTargetOverride(QuestPopupManager.Instance.kirimButton.transform);
                    }
                }
            }
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (currentAmount > 0)
            {
                currentAmount--;
                QuestPopupManager.Instance.OnItemAmountChanged(itemName, -1);
                UpdateStockUI(); // Update UI setiap kali diklik
            }
        }
    }

    public void ResetAmount()
    {
        currentAmount = 0;
        UpdateStockUI();
    }

    // FUNGSI BARU: Untuk menampilkan sisa stok
    public void UpdateStockUI()
    {
        if (txtStock == null) return;

        int stock = 0;
        if (itemName == "Pangan") stock = GameManager.Instance.inventoryPangan;
        else if (itemName == "Bangunan") stock = GameManager.Instance.inventoryBangunan;
        else if (itemName == "Kesehatan") stock = GameManager.Instance.inventoryKesehatan;
        else if (itemName == "Darurat") stock = GameManager.Instance.inventoryDarurat;

        // Tampilkan stok yang belum dipilih/dimasukkan ke truk
        int remainingStock = stock - currentAmount;
        txtStock.text = $"Stok: {remainingStock}";
    }
}