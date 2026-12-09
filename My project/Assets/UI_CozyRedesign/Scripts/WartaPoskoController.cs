using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives the Cozy Modern Pastel "Warta Posko — Portal Berita Warga" daily summary screen
/// (inspired by Berita Rakun / Portal Web Rakun) on SummaryPanel without replacing SummaryManager.
/// Syncs automatically on OnEnable() with live GameManager stats and switches between
/// "Laporan Utama" and "Komentar Warga" tabs.
/// </summary>
public class WartaPoskoController : MonoBehaviour
{
    [Header("Sidebar Navigation")]
    public UnityEngine.UI.Button btnTabUtama;
    public UnityEngine.UI.Button btnTabKomentar;
    public UnityEngine.UI.Image imgTabUtamaBg;
    public UnityEngine.UI.Image imgTabKomentarBg;
    public UnityEngine.UI.Text txtTabUtamaLabel;
    public UnityEngine.UI.Text txtTabKomentarLabel;
    public UnityEngine.UI.Text txtSidebarDay;
    public UnityEngine.UI.Text txtEmblemIssue;

    [Header("Tab Content Roots")]
    public GameObject panelUtama;
    public GameObject panelKomentar;
    public UnityEngine.UI.Button btnOpenFeedFromCard;
    public UnityEngine.UI.Button btnHeroArrow;

    [Header("Top Volume Bar")]
    public UnityEngine.UI.Text txtActiveDayPill;

    [Header("Laporan Utama — Adaptive Editorial Elements")]
    public UnityEngine.UI.Text txtBigIssueNum;
    public UnityEngine.UI.Text txtIssueSub;
    public UnityEngine.UI.Text txtStampStatus;
    public UnityEngine.UI.Text txtStampNote;
    public UnityEngine.UI.Image imgStickerBg;
    public UnityEngine.UI.Text txtStickerLabel;
    public UnityEngine.UI.Text txtHeroHeadline;
    public UnityEngine.UI.Text txtHeroSummary;

    [Header("Bento KPI & Trust Meter")]
    public UnityEngine.UI.Image imgFinanceBadgeBg;
    public UnityEngine.UI.Text txtFinanceBadge;
    public UnityEngine.UI.Text txtMissionsVal;
    public UnityEngine.UI.Text txtBalanceVal;
    public UnityEngine.UI.Text txtTrustDeltaBig;
    public UnityEngine.UI.Text txtTrustScoreLabel;
    public UnityEngine.UI.Image imgTrustBarFill;
    public UnityEngine.UI.Image imgTrustQuoteBg;
    public UnityEngine.UI.Text txtTrustQuote;

    [Header("Komentar Warga Feed (3 Dynamic Cards)")]
    public UnityEngine.UI.Text[] feedTitles;
    public UnityEngine.UI.Text[] feedExcerpts;
    public UnityEngine.UI.Text[] feedAuthors;
    public UnityEngine.UI.Text[] feedStats;

    private static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        return c;
    }

    private void Start()
    {
        if (btnTabUtama != null) btnTabUtama.onClick.AddListener(() => SwitchTab(true));
        if (btnTabKomentar != null) btnTabKomentar.onClick.AddListener(() => SwitchTab(false));
        if (btnOpenFeedFromCard != null) btnOpenFeedFromCard.onClick.AddListener(() => SwitchTab(false));
        if (btnHeroArrow != null) btnHeroArrow.onClick.AddListener(() => SwitchTab(false));
    }

    private void OnEnable()
    {
        SwitchTab(true);
        RefreshFromGameManager();
    }

    public void SwitchTab(bool showUtama)
    {
        if (panelUtama != null) panelUtama.SetActive(showUtama);
        if (panelKomentar != null) panelKomentar.SetActive(!showUtama);

        Color activeBg = Hex("#FFFBF2");
        Color inactiveBg = new Color(0.168f, 0.204f, 0.188f, 0.90f);
        Color activeTxt = Hex("#2B3430");
        Color inactiveTxt = Hex("#F4ECE0");

        if (imgTabUtamaBg != null) imgTabUtamaBg.color = showUtama ? activeBg : inactiveBg;
        if (txtTabUtamaLabel != null) txtTabUtamaLabel.color = showUtama ? activeTxt : inactiveTxt;

        if (imgTabKomentarBg != null) imgTabKomentarBg.color = !showUtama ? activeBg : inactiveBg;
        if (txtTabKomentarLabel != null) txtTabKomentarLabel.color = !showUtama ? activeTxt : inactiveTxt;
    }

    public void RefreshFromGameManager()
    {
        if (GameManager.Instance == null) return;

        int day = Mathf.Max(1, GameManager.Instance.currentDay);
        int successCount = GameManager.Instance.dailySuccessCount;
        int failCount = GameManager.Instance.dailyFailCount;
        int totalMissions = Mathf.Max(1, successCount + failCount);
        int cost = GameManager.Instance.lastMissionCost;
        int income = GameManager.Instance.lastMissionProfit;
        int donasi = GameManager.Instance.bonusDonasi;
        int netProfit = (income + donasi) - cost;
        int trustDelta = GameManager.Instance.lastMissionTrustGained;
        int totalTrust = Mathf.Clamp(GameManager.Instance.currentTrust, 0, 100);
        int wallet = GameManager.Instance.currentMoney;

        bool isGoodDay = (netProfit >= 0 && trustDelta >= 0 && failCount <= successCount);
        string issueCode = day < 10 ? $"0{day}" : day.ToString();

        if (txtBigIssueNum != null) txtBigIssueNum.text = issueCode;
        if (txtEmblemIssue != null) txtEmblemIssue.text = issueCode;
        if (txtIssueSub != null) txtIssueSub.text = $"HARI KE-{day}";
        if (txtSidebarDay != null) txtSidebarDay.text = $"Posko Siaga  •  Hari Ke-{day}";
        if (txtActiveDayPill != null) txtActiveDayPill.text = $"Hari {day}";

        if (txtMissionsVal != null) txtMissionsVal.text = $"{successCount} / {totalMissions} Bencana";
        if (txtBalanceVal != null) txtBalanceVal.text = $"${wallet}";

        string trustSign = trustDelta > 0 ? "+" : "";
        if (txtTrustDeltaBig != null)
        {
            txtTrustDeltaBig.text = $"{trustSign}{trustDelta}%";
            txtTrustDeltaBig.color = trustDelta >= 0 ? Hex("#2E7D50") : Hex("#B53E31");
        }

        string trustTier = totalTrust >= 70 ? "Sangat Baik" : (totalTrust >= 40 ? "Stabil" : "Kritis");
        if (txtTrustScoreLabel != null)
        {
            txtTrustScoreLabel.text = $"{totalTrust}% ({trustTier})";
            txtTrustScoreLabel.color = totalTrust >= 40 ? Hex("#2E7D50") : Hex("#B53E31");
        }
        if (imgTrustBarFill != null)
        {
            imgTrustBarFill.fillAmount = totalTrust / 100f;
            imgTrustBarFill.color = totalTrust >= 40 ? Hex("#45A86E") : Hex("#E05D4E");
        }

        if (isGoodDay)
        {
            if (txtStampStatus != null) { txtStampStatus.text = "Kerja Bagus!"; txtStampStatus.color = Hex("#2E7D50"); }
            if (txtStampNote != null) txtStampNote.text = "Distribusi logistik hari ini berjalan lancar & warga terbantu.";
            if (imgStickerBg != null) imgStickerBg.color = Hex("#E59F2E");
            if (txtStickerLabel != null) txtStickerLabel.text = "KERJA BAGUS!";
            if (txtHeroHeadline != null) txtHeroHeadline.text = $"Hari {day}: Posko Tanggap Darurat Banjir Pujian Warga Desa!";
            if (txtHeroSummary != null) txtHeroSummary.text = "Kupas tuntas Warta Posko! Penanganan bencana hari ini memuaskan—cek neraca dana dan suara warga di bawah.";
            if (imgFinanceBadgeBg != null) imgFinanceBadgeBg.color = Hex("#E3F5E8");
            if (txtFinanceBadge != null) { txtFinanceBadge.text = "Untung"; txtFinanceBadge.color = Hex("#2E7D50"); }
            if (imgTrustQuoteBg != null) imgTrustQuoteBg.color = Hex("#E3F5E8");
            if (txtTrustQuote != null) { txtTrustQuote.text = "\"Truk bantuan datang tepat waktu, warga merasa sangat aman!\""; txtTrustQuote.color = Hex("#2E7D50"); }
            PopulateFeed(day, true, successCount, failCount, netProfit);
        }
        else
        {
            if (txtStampStatus != null) { txtStampStatus.text = "Evaluasi"; txtStampStatus.color = Hex("#B53E31"); }
            if (txtStampNote != null) txtStampNote.text = "Perlu percepatan kirim bantuan & siapkan stok logistik lebih awal.";
            if (imgStickerBg != null) imgStickerBg.color = Hex("#E05D4E");
            if (txtStickerLabel != null) txtStickerLabel.text = "DARURAT!";
            if (txtHeroHeadline != null) txtHeroHeadline.text = $"Hari {day}: Tantangan Berat! Warga Menunggu Bantuan Lebih Cepat";
            if (txtHeroSummary != null) txtHeroSummary.text = "Laporan Warta Posko: Beberapa kebutuhan darurat hari ini belum tertangani maksimal—evaluasi stok untuk besok.";
            if (imgFinanceBadgeBg != null) imgFinanceBadgeBg.color = Hex("#FDE8E4");
            if (txtFinanceBadge != null) { txtFinanceBadge.text = netProfit >= 0 ? "Stabil" : "Rugi"; txtFinanceBadge.color = Hex("#B53E31"); }
            if (imgTrustQuoteBg != null) imgTrustQuoteBg.color = Hex("#FDE8E4");
            if (txtTrustQuote != null) { txtTrustQuote.text = "\"Warga berharap besok stok bantuan di Posko bisa dikirim lebih cepat.\""; txtTrustQuote.color = Hex("#B53E31"); }
            PopulateFeed(day, false, successCount, failCount, netProfit);
        }
    }

    private void PopulateFeed(int day, bool good, int successCount, int failCount, int netProfit)
    {
        string[] titles = good
            ? new[] {
                "Truk Posko Datang Secepat Kilat, Warga Desa Lega!",
                $"Rilis Resmi Posko: {successCount} Misi Hari Ke-{day} Berhasil Tuntas!",
                "Koordinasi Logistik Hari Ini Jadi Contoh Bagi Desa Sebelah"
            }
            : new[] {
                $"Warga Menunggu Bantuan Logistik Hari Ke-{day} Lebih Cepat!",
                $"Laporan Resmi Posko: Evaluasi Distribusi Hari Ke-{day}",
                "Tips Warga: Beli Stok Sesuai Kebutuhan Hari Ini di Toko!"
            };

        string[] excerpts = good
            ? new[] {
                "Baru saja laporan masuk, truk bantuan langsung tiba dengan barang yang tepat. Terima kasih tim Posko!",
                $"[Pengumuman Resmi] Distribusi hari ke-{day} berjalan lancar dengan hasil bersih +${Mathf.Max(0, netProfit)} untuk kas desa.",
                "Kalau stok obat, pangan, dan bahan bangunan siap sejak pagi, semua bencana langsung beres!"
            }
            : new[] {
                $"Hari ini masih ada {Mathf.Max(1, failCount)} laporan yang terlewat atau kurang tepat. Semoga besok lebih sigap ya!",
                $"[Pengumuman Resmi] Posko mencatat hasil bersih {(netProfit >= 0 ? "+" : "-")}${Mathf.Abs(netProfit)}. Kami akan perbaiki stok besok.",
                "Jangan lupa cek Guidebook sebelum kirim truk supaya jumlah dan jenis barang pas dengan permintaan warga."
            };

        string[] authors = good
            ? new[] { "BuSiti_Apotek", "HumasPosko  [Resmi]", "PakRT_Timur" }
            : new[] { "WargaDesaBarat", "HumasPosko  [Resmi]", "PakRT_Timur" };

        string[] stats = good
            ? new[] { "28.940 Suka   •   63 Komentar", "34.120 Suka   •   95 Komentar", "21.500 Suka   •   48 Komentar" }
            : new[] { "12.480 Suka   •   84 Komentar", "9.320 Suka   •   41 Komentar", "15.910 Suka   •   112 Komentar" };

        for (int i = 0; i < 3; i++)
        {
            if (feedTitles != null && i < feedTitles.Length && feedTitles[i] != null) feedTitles[i].text = titles[i];
            if (feedExcerpts != null && i < feedExcerpts.Length && feedExcerpts[i] != null) feedExcerpts[i].text = excerpts[i];
            if (feedAuthors != null && i < feedAuthors.Length && feedAuthors[i] != null) feedAuthors[i].text = authors[i];
            if (feedStats != null && i < feedStats.Length && feedStats[i] != null) feedStats[i].text = stats[i];
        }
    }
}
