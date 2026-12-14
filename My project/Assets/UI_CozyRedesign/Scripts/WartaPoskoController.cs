using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drives the Cozy ArtCraft single-page "Warta Posko" daily summary screen on SummaryPanel.
/// Animates coin/money and trust values smoothly from 0 up to the player's current total
/// with the daily delta (+ / -) displayed cleanly right beside each total.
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

    [Header("Dynamic Trust Face in Warta Posko")]
    public UnityEngine.UI.Image imgTrustFaceIcon;
    public Sprite trustHappySprite;
    public Sprite trustSmileSprite;
    public Sprite trustNeutralSprite;
    public Sprite trustSadSprite;

    [Header("Komentar Warga Feed (Legacy Refs Preserved)")]
    public UnityEngine.UI.Text[] feedTitles;
    public UnityEngine.UI.Text[] feedExcerpts;
    public UnityEngine.UI.Text[] feedAuthors;
    public UnityEngine.UI.Text[] feedStats;

    [Header("Count-Up Animation")]
    public float countUpDuration = 0.9f;

    private Coroutine animRoutine;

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

    private void OnDisable()
    {
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
    }

    public void SwitchTab(bool showUtama)
    {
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
        int totalTrust = Mathf.Clamp(GameManager.Instance.currentTrust, 0, 100);
        int wallet = Mathf.Max(0, GameManager.Instance.currentMoney);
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

        // Hide redundant separate delta badges since (+delta) is now displayed cleanly beside each animated total
        if (imgFinanceBadgeBg != null) imgFinanceBadgeBg.gameObject.SetActive(false);
        if (txtTrustScoreLabel != null) txtTrustScoreLabel.gameObject.SetActive(false);

        if (txtBalanceVal != null)
        {
            txtBalanceVal.supportRichText = true;
            txtBalanceVal.color = Hex("#3B2F23");
        }
        if (txtTrustDeltaBig != null)
        {
            txtTrustDeltaBig.gameObject.SetActive(true);
            txtTrustDeltaBig.supportRichText = true;
            txtTrustDeltaBig.transform.SetAsLastSibling();
            txtTrustDeltaBig.color = Hex("#3B2F23");
        }

        if (txtStampStatus != null && txtStampStatus.transform.parent != null)
            txtStampStatus.transform.parent.SetAsLastSibling();

        if (imgStickerBg != null) imgStickerBg.gameObject.SetActive(false);

        if (isGoodDay)
        {
            if (txtStampStatus != null) { txtStampStatus.text = "Terkendali"; txtStampStatus.color = Hex("#4B7F52"); }
            if (txtStampStatus != null && txtStampStatus.transform.parent != null)
            {
                var stBg = txtStampStatus.transform.parent.GetComponent<UnityEngine.UI.Image>();
                if (stBg != null) stBg.color = Hex("#E5F0E6");
            }
            if (txtStampNote != null) txtStampNote.text = $"{failCount} terlewat";
            if (txtHeroHeadline != null) txtHeroHeadline.text = "Bantuan tiba tepat waktu, warga mulai tenang";
            if (txtHeroSummary != null) txtHeroSummary.text = "";
            if (imgTrustQuoteBg != null) imgTrustQuoteBg.color = Hex("#EFE6D2");
            if (txtTrustQuote != null) { txtTrustQuote.text = "\"Truk datang tepat waktu dengan barang yang dibutuhkan warga.\"  —  Bu Sari"; txtTrustQuote.color = Hex("#3B2F23"); }
        }
        else
        {
            if (txtStampStatus != null) { txtStampStatus.text = "Evaluasi"; txtStampStatus.color = Hex("#C95644"); }
            if (txtStampStatus != null && txtStampStatus.transform.parent != null)
            {
                var stBg = txtStampStatus.transform.parent.GetComponent<UnityEngine.UI.Image>();
                if (stBg != null) stBg.color = Hex("#F8EAE7");
            }
            if (txtStampNote != null) txtStampNote.text = $"{failCount} terlewat";
            if (txtHeroHeadline != null) txtHeroHeadline.text = "Sebagian dusun masih menunggu kiriman bantuan";
            if (txtHeroSummary != null) txtHeroSummary.text = "";
            if (imgTrustQuoteBg != null) imgTrustQuoteBg.color = Hex("#EFE6D2");
            if (txtTrustQuote != null) { txtTrustQuote.text = "\"Warga berharap besok bantuan bisa dikirim lebih cepat.\"  —  Pak Wiryo"; txtTrustQuote.color = Hex("#3B2F23"); }
        }

        if (animRoutine != null) StopCoroutine(animRoutine);
        if (gameObject.activeInHierarchy)
            animRoutine = StartCoroutine(AnimateSummaryNumbers(successCount, totalMissions, wallet, netProfit, totalTrust, trustDelta));
        else
            ApplyDisplayValues(successCount, totalMissions, wallet, netProfit, totalTrust, trustDelta, true);
    }

    private IEnumerator AnimateSummaryNumbers(int targetSuccess, int totalMissions, int targetMoney, int moneyDelta, int targetTrust, int trustDelta)
    {
        float duration = Mathf.Max(0.2f, countUpDuration);
        float elapsed = 0f;

        // Start cleanly from 0
        ApplyDisplayValues(0, totalMissions, 0, moneyDelta, 0, trustDelta, false);

        // Short calm delay so panel entrance settles before numbers roll up
        float introDelay = 0.12f;
        while (introDelay > 0f)
        {
            introDelay -= Time.unscaledDeltaTime;
            yield return null;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            // Smooth cubic ease-out
            float eased = 1f - Mathf.Pow(1f - u, 3f);

            int curMissions = Mathf.RoundToInt(Mathf.Lerp(0f, targetSuccess, eased));
            int curMoney = Mathf.RoundToInt(Mathf.Lerp(0f, targetMoney, eased));
            float curTrustFloat = Mathf.Lerp(0f, targetTrust, eased);
            int curTrust = Mathf.RoundToInt(curTrustFloat);

            ApplyDisplayValues(curMissions, totalMissions, curMoney, moneyDelta, curTrust, trustDelta, u >= 0.72f, curTrustFloat / 100f);
            yield return null;
        }

        // Snap to exact final numbers with (+delta) beside them
        ApplyDisplayValues(targetSuccess, totalMissions, targetMoney, moneyDelta, targetTrust, trustDelta, true, targetTrust / 100f);

        // Subtle crisp landing pop on money & trust text
        float popDur = 0.18f;
        float popT = 0f;
        while (popT < popDur)
        {
            popT += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(popT / popDur);
            float scale = 1f + Mathf.Sin(p * Mathf.PI) * 0.065f;
            if (txtBalanceVal != null) txtBalanceVal.transform.localScale = Vector3.one * scale;
            if (txtTrustDeltaBig != null) txtTrustDeltaBig.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        if (txtBalanceVal != null) txtBalanceVal.transform.localScale = Vector3.one;
        if (txtTrustDeltaBig != null) txtTrustDeltaBig.transform.localScale = Vector3.one;
        animRoutine = null;
    }

    private void ApplyDisplayValues(int missions, int totalMissions, int money, int moneyDelta, int trust, int trustDelta, bool showDelta, float? barRatioOverride = null)
    {
        if (txtMissionsVal != null)
            txtMissionsVal.text = $"{missions} / {totalMissions}";

        if (txtBalanceVal != null)
        {
            if (showDelta)
            {
                string mHex = moneyDelta > 0 ? "#4B7F52" : (moneyDelta < 0 ? "#C95644" : "#6E5C4A");
                string mSign = moneyDelta >= 0 ? "+" : "-";
                txtBalanceVal.text = $"${money}  <size=21><color={mHex}>({mSign}${Mathf.Abs(moneyDelta)})</color></size>";
            }
            else
            {
                txtBalanceVal.text = $"${money}";
            }
        }

        if (txtTrustDeltaBig != null)
        {
            if (showDelta)
            {
                string tHex = trustDelta > 0 ? "#4B7F52" : (trustDelta < 0 ? "#C95644" : "#6E5C4A");
                string tSign = trustDelta >= 0 ? "+" : "";
                txtTrustDeltaBig.text = $"{trust}%  <size=21><color={tHex}>({tSign}{trustDelta}%)</color></size>";
            }
            else
            {
                txtTrustDeltaBig.text = $"{trust}%";
            }
        }

        float fillRatio = barRatioOverride.HasValue ? Mathf.Clamp01(barRatioOverride.Value) : Mathf.Clamp01(trust / 100f);
        if (imgTrustBarFill != null)
        {
            // Keep full-width rect + Horizontal Filled inside masked BarTrack so low values (e.g. 5%) NEVER squash pointy!
            var fillRt = imgTrustBarFill.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            imgTrustBarFill.type = UnityEngine.UI.Image.Type.Filled;
            imgTrustBarFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            imgTrustBarFill.fillOrigin = 0;
            imgTrustBarFill.fillAmount = fillRatio;
            imgTrustBarFill.enabled = fillRatio > 0.001f;
            imgTrustBarFill.color = GetTrustColor(trust);
        }

        if (imgTrustFaceIcon != null)
        {
            Sprite face = GetTrustFaceSprite(trust);
            if (face != null)
            {
                imgTrustFaceIcon.sprite = face;
                imgTrustFaceIcon.color = Color.white;
            }
        }
    }

    private Color GetTrustColor(int trustVal)
    {
        if (trustVal >= 70) return Hex("#3F8E58");
        if (trustVal >= 40) return Hex("#4B7F52");
        if (trustVal >= 20) return Hex("#D9942A");
        return Hex("#C95644");
    }

    private Sprite GetTrustFaceSprite(int trustVal)
    {
        if (trustVal >= 70) return trustHappySprite != null ? trustHappySprite : trustSmileSprite;
        if (trustVal >= 40) return trustSmileSprite;
        if (trustVal >= 20) return trustNeutralSprite != null ? trustNeutralSprite : trustSmileSprite;
        return trustSadSprite != null ? trustSadSprite : trustNeutralSprite;
    }
}
