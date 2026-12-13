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
        // Compact Single-Page Warta Posko mode: keep Laporan Utama visible and hide verbose 2nd tab
        if (panelUtama != null) panelUtama.SetActive(true);
        if (panelKomentar != null) panelKomentar.SetActive(false);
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
        int totalTrust = Mathf.Clamp(GameManager.Instance.currentTrust, 0, 100);
        int wallet = GameManager.Instance.currentMoney;
        int walletBefore = Mathf.Max(0, GameManager.Instance.dayStartMoney);
        int netProfit = wallet - walletBefore;
        int trustBefore = Mathf.Clamp(GameManager.Instance.dayStartTrust, 0, 100);
        int trustDelta = totalTrust - trustBefore;

        bool isGoodDay = (netProfit >= 0 && trustDelta >= 0 && failCount <= successCount);
        string issueCode = day < 10 ? $"0{day}" : day.ToString();

        if (txtBigIssueNum != null) txtBigIssueNum.text = issueCode;
        if (txtEmblemIssue != null) txtEmblemIssue.text = $"Edisi {issueCode}";
        if (txtIssueSub != null) txtIssueSub.text = $"Hari {day}";
        if (txtSidebarDay != null) txtSidebarDay.text = $"Edisi {issueCode} · Hari {day}";
        if (txtActiveDayPill != null) txtActiveDayPill.text = $"Edisi {issueCode} · Hari {day}";

        if (txtMissionsVal != null) txtMissionsVal.text = $"{successCount} / {totalMissions}";
        if (txtBalanceVal != null) txtBalanceVal.text = $"${walletBefore} → ${wallet}";

        string trustSign = trustDelta > 0 ? "+" : "";
        if (txtTrustDeltaBig != null)
        {
            txtTrustDeltaBig.gameObject.SetActive(true);
            txtTrustDeltaBig.transform.SetAsLastSibling();
            txtTrustDeltaBig.text = $"{trustBefore}% → {totalTrust}%";
            txtTrustDeltaBig.color = trustDelta >= 0 ? Hex("#3B2F23") : Hex("#C95644");
        }

        if (txtTrustScoreLabel != null)
        {
            txtTrustScoreLabel.text = $"{trustSign}{trustDelta}%";
            txtTrustScoreLabel.color = trustDelta > 0 ? Hex("#4B7F52") : (trustDelta < 0 ? Hex("#C95644") : Hex("#6E5C4A"));
        }
        if (imgTrustBarFill != null)
        {
            float fillRatio = Mathf.Clamp01(totalTrust / 100f);
            imgTrustBarFill.type = UnityEngine.UI.Image.Type.Filled;
            imgTrustBarFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            imgTrustBarFill.fillOrigin = 0;
            imgTrustBarFill.fillAmount = fillRatio;
            var fillRt = imgTrustBarFill.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(fillRatio, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            imgTrustBarFill.enabled = totalTrust > 0;
            imgTrustBarFill.color = totalTrust >= 40 ? Hex("#4B7F52") : Hex("#C95644");
        }

        if (txtStampStatus != null && txtStampStatus.transform.parent != null)
            txtStampStatus.transform.parent.SetAsLastSibling();
        if (imgFinanceBadgeBg != null)
            imgFinanceBadgeBg.transform.SetAsLastSibling();

        if (imgStickerBg != null) imgStickerBg.gameObject.SetActive(false);

        if (isGoodDay)
        {
            if (txtStampStatus != null) { txtStampStatus.text = "Terkendali"; txtStampStatus.color = Hex("#4B7F52"); }
            if (txtStampNote != null) txtStampNote.text = $"{failCount} terlewat";
            if (txtHeroHeadline != null) txtHeroHeadline.text = $"Bantuan tiba tepat waktu, warga mulai tenang";
            if (txtHeroSummary != null) txtHeroSummary.text = "";
            if (imgFinanceBadgeBg != null) imgFinanceBadgeBg.color = Hex("#E5F0E6");
            if (txtFinanceBadge != null) { txtFinanceBadge.text = $"+${Mathf.Max(0, netProfit)}"; txtFinanceBadge.color = Hex("#4B7F52"); }
            if (imgTrustQuoteBg != null) imgTrustQuoteBg.color = Hex("#EFE6D2");
            if (txtTrustQuote != null) { txtTrustQuote.text = "\"Truk datang tepat waktu dengan barang yang dibutuhkan warga.\"  —  Bu Sari"; txtTrustQuote.color = Hex("#3B2F23"); }
        }
        else
        {
            if (txtStampStatus != null) { txtStampStatus.text = "Evaluasi"; txtStampStatus.color = Hex("#C95644"); }
            if (txtStampNote != null) txtStampNote.text = $"{failCount} terlewat";
            if (txtHeroHeadline != null) txtHeroHeadline.text = $"Sebagian dusun masih menunggu kiriman bantuan";
            if (txtHeroSummary != null) txtHeroSummary.text = "";
            if (imgFinanceBadgeBg != null) imgFinanceBadgeBg.color = Hex("#F8EAE7");
            if (txtFinanceBadge != null) { txtFinanceBadge.text = $"{(netProfit >= 0 ? "+" : "-")}${Mathf.Abs(netProfit)}"; txtFinanceBadge.color = Hex("#C95644"); }
            if (imgTrustQuoteBg != null) imgTrustQuoteBg.color = Hex("#EFE6D2");
            if (txtTrustQuote != null) { txtTrustQuote.text = "\"Warga berharap besok bantuan bisa dikirim lebih cepat.\"  —  Pak Wiryo"; txtTrustQuote.color = Hex("#3B2F23"); }
        }
    }

    private void PopulateFeed(int day, bool good, int successCount, int failCount, int netProfit)
    {
        string[] titles = good
            ? new[] {
                "Kiriman logistik tiba sesuai jadwal di pos dusun",
                $"Catatan posko: {successCount} misi hari ke-{day} selesai",
                "Koordinasi pengiriman hari ini menjaga stok tetap stabil"
            }
            : new[] {
                $"Warga dusun menunggu bantuan hari ke-{day} lebih cepat",
                $"Evaluasi posko: distribusi logistik hari ke-{day}",
                "Catatan persiapan: cek kebutuhan barang di panduan"
            };

        string[] excerpts = good
            ? new[] {
                "Laporan warga langsung ditindaklanjuti dan barang yang datang sesuai kebutuhan di lapangan.",
                $"Distribusi hari ke-{day} tercatat lancar dengan selisih kas bersih +${Mathf.Max(0, netProfit)} untuk operasional besok.",
                "Menyiapkan stok obat, pangan, dan bahan bangunan sejak pagi membantu pengiriman selesai tanpa kendala."
            }
            : new[] {
                $"Hari ini masih ada {Mathf.Max(1, failCount)} laporan yang terlewat atau kurang tepat. Warga menunggu perbaikan besok.",
                $"Posko mencatat selisih kas {(netProfit >= 0 ? "+" : "-")}${Mathf.Abs(netProfit)} pada hari ke-{day}. Prioritas stok perlu ditinjau ulang.",
                "Periksa panduan barang sebelum mengirim truk agar jenis dan jumlah bantuan sesuai permintaan dusun."
            };

        string[] authors = good
            ? new[] { "Bu Sari · Bidan Desa", "Catatan Resmi Posko", "Pak RT · Dusun Timur" }
            : new[] { "Warga · Dusun Barat", "Catatan Resmi Posko", "Pak RT · Dusun Timur" };

        string[] stats = good
            ? new[] { $"Hari {day} · 24 pembaca", $"Hari {day} · Arsip posko", $"Hari {day} · 18 pembaca" }
            : new[] { $"Hari {day} · 31 pembaca", $"Hari {day} · Arsip posko", $"Hari {day} · 22 pembaca" };

        for (int i = 0; i < 3; i++)
        {
            if (feedTitles != null && i < feedTitles.Length && feedTitles[i] != null) feedTitles[i].text = titles[i];
            if (feedExcerpts != null && i < feedExcerpts.Length && feedExcerpts[i] != null) feedExcerpts[i].text = excerpts[i];
            if (feedAuthors != null && i < feedAuthors.Length && feedAuthors[i] != null) feedAuthors[i].text = authors[i];
            if (feedStats != null && i < feedStats.Length && feedStats[i] != null) feedStats[i].text = stats[i];
        }
    }
}
