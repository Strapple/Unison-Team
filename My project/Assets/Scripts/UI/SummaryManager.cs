using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SummaryManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject summaryPanel;
    public Text txtMissionTitle;
    public Text txtCost;
    public Text txtRevenue;
    public Text txtProfit;
    public Text txtTrust;

    [Header("Tamat (End Game) UI References")]
    public GameObject tamatPanel;
    public Text txtTamatHeader;
    public Text txtTamatSubtitle;
    public Text txtTamatSuccess;
    public Text txtTamatWrong;
    public Text txtTamatAbandoned;
    public string mainMenuSceneName = "Main Menu";

    void Start()
    {
        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (tamatPanel != null) tamatPanel.SetActive(false);
    }

    private bool IsFinalDay()
    {
        if (GameManager.Instance == null) return false;
        MissionMenuManager menuManager = FindFirstObjectByType<MissionMenuManager>(FindObjectsInactive.Include);
        if (menuManager == null || menuManager.allDays == null || menuManager.allDays.Count == 0) return false;
        return GameManager.Instance.currentDay >= menuManager.allDays.Count;
    }

    public void ShowSummary()
    {
        if (IsFinalDay() && tamatPanel != null)
        {
            ShowTamat();
            return;
        }

        if (tamatPanel != null) tamatPanel.SetActive(false);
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

        txtMissionTitle.text = $"Ringkasan Hari ke-{day}  ·  {successCount} berhasil, {failCount} gagal";
        txtCost.text = $"Biaya belanja: -${cost}";

        if (donasi > 0)
            txtRevenue.text = $"Pendapatan misi: +${income} (+Donasi ${donasi})";
        else
            txtRevenue.text = $"Pendapatan misi: +${income}";

        if (netProfit >= 0)
            txtProfit.text = $"Selisih kas: +${netProfit}";
        else
            txtProfit.text = $"Selisih kas: -${Mathf.Abs(netProfit)}";

        string trustSign = trust > 0 ? "+" : "";
        txtTrust.text = $"Perubahan hari ini: {trustSign}{trust}%  (Total {totalTrust}%)";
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

    /// <summary>
    /// Menampilkan panel Tamat saat seluruh hari telah diselesaikan.
    /// </summary>
    public void ShowTamat()
    {
        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (tamatPanel == null) return;

        tamatPanel.SetActive(true);
        tamatPanel.transform.SetAsLastSibling();

        if (txtTamatHeader != null)
            txtTamatHeader.text = "Tugas Posko Selesai";

        if (txtTamatSubtitle != null)
            txtTamatSubtitle.text = $"Seluruh {GameManager.Instance.currentDay} hari distribusi bantuan telah dituntaskan";

        if (txtTamatSuccess != null)
            txtTamatSuccess.text = $"Misi terselesaikan: {GameManager.Instance.totalQuestSuccess}";

        if (txtTamatWrong != null)
            txtTamatWrong.text = $"Barang tidak tepat: {GameManager.Instance.totalQuestWrong}";

        if (txtTamatAbandoned != null)
            txtTamatAbandoned.text = $"Misi terlewat: {GameManager.Instance.totalQuestAbandoned}";
    }

    /// <summary>
    /// Kembali ke Main Menu dan mereset progres permainan ke hari paling awal.
    /// </summary>
    public void OnMainMenuClicked()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetGame();
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }
}