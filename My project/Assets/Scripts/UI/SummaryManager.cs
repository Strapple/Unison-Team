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

    private Button upgradePoskoButton;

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

        string grade = GameManager.Instance.GetDailyGrade();
        txtMissionTitle.text = $"Ringkasan Hari ke-{day}  ·  Grade {grade}  ({successCount} berhasil, {failCount} gagal)";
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
        string extraStats = "";
        if (GameManager.Instance.dailyQuickResponseCount > 0)
            extraStats += $"  ·  Kilat: {GameManager.Instance.dailyQuickResponseCount}x";
        if (GameManager.Instance.bestDailyStreak >= 2)
            extraStats += $"  ·  Streak: {GameManager.Instance.bestDailyStreak}x";
        txtTrust.text = $"Trust hari ini: {trustSign}{trust}% (Total {totalTrust}%){extraStats}";

        EnsureUpgradePoskoButton();
    }

    void EnsureUpgradePoskoButton()
    {
        if (upgradePoskoButton != null || summaryPanel == null) return;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject btnObj = new GameObject("Btn_UpgradePosko", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(summaryPanel.transform, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-28f, -24f);
        rt.sizeDelta = new Vector2(195f, 46f);

        Image img = btnObj.GetComponent<Image>();
        img.color = new Color(0.24f, 0.54f, 0.32f, 1f);

        GameObject txtObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        Text label = txtObj.GetComponent<Text>();
        label.font = font;
        label.text = "UPGRADE POSKO";
        label.fontSize = 16;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;

        upgradePoskoButton = btnObj.GetComponent<Button>();
        upgradePoskoButton.onClick.AddListener(() =>
        {
            Canvas parentCanvas = summaryPanel.GetComponentInParent<Canvas>();
            Transform host = parentCanvas != null ? parentCanvas.transform : summaryPanel.transform;
            PoskoUpgradeSystem.EnsureInstance().OpenUpgradeModal(host);
        });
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

        // 4. Matikan Summary & Modal Upgrade
        PoskoUpgradeSystem.Instance?.CloseUpgradeModal();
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
    /// Menampilkan layar Krisis Kepercayaan (Game Over) ketika Trust jatuh ke 0%.
    /// </summary>
    public void ShowGameOver()
    {
        PoskoUpgradeSystem.Instance?.CloseUpgradeModal();
        if (summaryPanel != null) summaryPanel.SetActive(false);
        if (tamatPanel == null) return;

        tamatPanel.SetActive(true);
        tamatPanel.transform.SetAsLastSibling();

        if (txtTamatHeader != null)
            txtTamatHeader.text = "Posko Ditutup · Trust 0%";

        if (txtTamatSubtitle != null)
            txtTamatSubtitle.text = $"Kepercayaan warga habis pada Hari ke-{GameManager.Instance.currentDay}. Evaluasi strategi distribusi dan coba lagi!";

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