using UnityEngine;
using UnityEngine.UI;

public class SummaryManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject summaryPanel;
    public Text txtMissionTitle;
    public Text txtCost;
    public Text txtRevenue;
    public Text txtProfit;
    public Text txtTrust;

    void Start()
    {
        if (summaryPanel != null) summaryPanel.SetActive(false);
    }

    public void ShowSummary()
    {
        summaryPanel.SetActive(true);
        summaryPanel.transform.SetAsLastSibling();

        int day = GameManager.Instance.currentDay;
        int successCount = GameManager.Instance.dailySuccessCount;
        int failCount = GameManager.Instance.dailyFailCount;
        int cost = GameManager.Instance.lastMissionCost;
        int income = GameManager.Instance.lastMissionProfit;
        int trust = GameManager.Instance.lastMissionTrustGained;
        int totalTrust = GameManager.Instance.currentTrust;
        int donasi = GameManager.Instance.bonusDonasi;

        int netProfit = (income + donasi) - cost;

        txtMissionTitle.text = $"LAPORAN HARI KE-{day}\nMisi Berhasil: {successCount}  |  Misi Gagal: {failCount}";
        txtCost.text = $"Biaya Belanja: -${cost}";

        if (donasi > 0)
            txtRevenue.text = $"Pendapatan Misi: +${income} (+Donasi ${donasi})";
        else
            txtRevenue.text = $"Pendapatan Misi: +${income}";

        if (netProfit >= 0)
            txtProfit.text = $"Profit Bersih: +${netProfit}";
        else
            txtProfit.text = $"Kerugian: -${Mathf.Abs(netProfit)}";

        string trustSign = trust > 0 ? "+" : "";
        txtTrust.text = $"Perubahan Trust: {trustSign}{trust}% (Total: {totalTrust}%)";
    }

    public void OnLanjutClicked()
    {
        Debug.Log("TOMBOL LANJUT BERHASIL DIKLIK!");

        // 1. Maju ke hari berikutnya
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AdvanceToNextDay();
        }

        // 2. RESET WAKTU KE 1 PM
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.ResetTime();
        }

        // 3. Panggil fungsi reset UI
        MissionMenuManager menuManager = FindFirstObjectByType<MissionMenuManager>(FindObjectsInactive.Include);

        if (menuManager != null)
        {
            menuManager.ResetToMenu();
        }
        else
        {
            Debug.LogError("MissionMenuManager tidak ditemukan!");
        }

        // 4. Matikan Summary
        summaryPanel.SetActive(false);

        Debug.Log("Berhasil lanjut ke hari berikutnya.");
    }
}