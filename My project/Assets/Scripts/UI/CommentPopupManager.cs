using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the Cozy ArtCraft "Komentar Warga" live citizen chat feed.
/// Shows 2 compact bubbles by default and supports expanding into a scrollable
/// full feed showing all active & historical citizen comments of the day.
/// </summary>
public class CommentPopupManager : MonoBehaviour
{
    public static CommentPopupManager Instance { get; private set; }

    [Header("UI References")]
    public GameObject commentBox;
    public UnityEngine.UI.Button btnCloseComment;
    public UnityEngine.UI.Button btnOpenComment;
    public UnityEngine.UI.Text txtPrimaryComment;
    public UnityEngine.UI.Text txtSecondaryComment;

    [Header("Expandable Feed References")]
    public UnityEngine.UI.Button btnExpandComment;
    public UnityEngine.UI.Image imgExpandIcon;
    public Sprite expandSprite;
    public Sprite collapseSprite;
    public Sprite bubbleFrameSprite;
    public Font commentFont;

    [Header("Settings")]
    public bool openByDefault = true;
    public bool useOfflineCommentAI = true;
    public float rotateInterval = 6.5f;
    public Vector2 collapsedSize = new Vector2(436f, 240f);
    public Vector2 expandedSize = new Vector2(468f, 520f);

    private float rotateTimer = 0f;
    private int rotationIndex = 0;
    private string latestEventComment = null;
    private float eventCommentHoldTimer = 0f;

    private bool isExpanded = false;
    private readonly List<string> commentHistory = new List<string>();
    private ScrollRect expandedScrollRect;
    private RectTransform expandedContent;
    private GameObject compactBubble1;
    private GameObject compactBubble2;
    private GameObject compactPrimaryTextGo;

    private static readonly string[] KeracunanPool = {
        "\"Puskesmas penuh, tolong segera kirim obat ke desa barat!\"",
        "\"Apotek umum kehabisan obat, warga menunggu bantuan medis!\"",
        "\"Banyak warga mual keracunan, segera kirim stok obat ya Posko!\""
    };

    private static readonly string[] BanjirPool = {
        "\"Air mulai naik di dusun timur, butuh bahan bangunan!\"",
        "\"Tanggul sungai mulai retak, kirim bahan bangunan secepatnya!\"",
        "\"Banjir masuk rumah warga, butuh material buat tanggul darurat!\""
    };

    private static readonly string[] PanganPool = {
        "\"Stok beras mulai menipis, warga menunggu kiriman bahan pangan!\"",
        "\"Dapur umum kehabisan bahan pangan, mohon segera disuplai!\""
    };

    private static readonly string[] DaruratPool = {
        "\"Warga butuh bantuan tim SDM darurat di lokasi kejadian!\"",
        "\"Korsleting di rumah warga, kirim relawan SDM segera ya Posko!\""
    };

    private static readonly string[] LongsorGempaPool = {
        "\"Akses jalan terhambat bencana, warga butuh bantuan logistik cepat!\"",
        "\"Beberapa rumah rusak kena bencana, mohon kirim stok yang tepat!\""
    };

    private static readonly string[] IdleCozyPool = {
        "\"Klik tanda seru (!) di peta untuk langsung kirim bantuan!\"",
        "\"Jangan lupa cek Panduan supaya jumlah bantuan pas ya Posko!\"",
        "\"Stok bisa dibeli kapan saja lewat tombol Toko di kanan layar.\""
    };

    private static readonly string[] SuccessPool = {
        "\"Terima kasih banyak Posko! Bantuan tiba tepat waktu!\"",
        "\"Barang yang datang pas banget, warga jadi lega!\"",
        "\"Mantap tim logistik, gercep banget kirim bantuannya!\""
    };

    private static readonly string[] FailPool = {
        "\"Aduh, bantuan yang datang belum sesuai kebutuhan kami...\"",
        "\"Coba cek Panduan lagi ya Posko, kami butuh jenis barang lain!\""
    };

    private static Color Hex(string h, float a = 1f)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        c.a = a;
        return c;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (commentBox != null)
        {
            if (txtPrimaryComment == null)
            {
                Transform t = commentBox.transform.Find("Txt_Comment");
                if (t != null) txtPrimaryComment = t.GetComponent<UnityEngine.UI.Text>();
            }
            if (txtSecondaryComment == null)
            {
                Transform t2 = commentBox.transform.Find("Cozy_CommentBubble2/Txt_Comment2");
                if (t2 != null) txtSecondaryComment = t2.GetComponent<UnityEngine.UI.Text>();
            }

            Transform b1 = commentBox.transform.Find("Cozy_CommentBubble1");
            Transform b2 = commentBox.transform.Find("Cozy_CommentBubble2");
            compactBubble1 = b1 != null ? b1.gameObject : null;
            compactBubble2 = b2 != null ? b2.gameObject : null;
            compactPrimaryTextGo = txtPrimaryComment != null ? txtPrimaryComment.gameObject : null;

            if (btnExpandComment == null)
            {
                Transform expTr = commentBox.transform.Find("Btn_ExpandComment");
                if (expTr != null)
                {
                    btnExpandComment = expTr.GetComponent<UnityEngine.UI.Button>();
                    Transform ic = expTr.Find("ArtCraftIcon");
                    if (ic != null) imgExpandIcon = ic.GetComponent<UnityEngine.UI.Image>();
                }
            }

            EnsureExpandedScrollArea();
        }

        if (btnCloseComment != null)
            btnCloseComment.onClick.AddListener(CloseComment);

        if (btnOpenComment != null)
            btnOpenComment.onClick.AddListener(OpenComment);

        if (btnExpandComment != null)
            btnExpandComment.onClick.AddListener(ToggleExpand);

        ApplyExpandState(false);
        SetCommentOpen(openByDefault);
        RefreshContextualComments();
    }

    private void Update()
    {
        if (eventCommentHoldTimer > 0f)
        {
            eventCommentHoldTimer -= Time.unscaledDeltaTime;
            if (eventCommentHoldTimer <= 0f)
                latestEventComment = null;
        }

        rotateTimer += Time.unscaledDeltaTime;
        if (rotateTimer >= rotateInterval)
        {
            rotateTimer = 0f;
            rotationIndex++;
            RefreshContextualComments();
        }
    }

    public void PushDeliveryReaction(bool isCorrect)
    {
        string msg;
        if (useOfflineCommentAI)
        {
            bool isQuick = GameManager.Instance != null && GameManager.Instance.lastOutcomeWasQuickResponse;
            int streak = GameManager.Instance != null ? GameManager.Instance.currentStreak : 0;
            string missionTitle = GameManager.Instance != null ? GameManager.Instance.lastMissionTitle : "";
            msg = OfflineCitizenCommentAI.GenerateDeliveryReaction(isCorrect, isQuick, streak, missionTitle);
        }
        else
        {
            string[] pool = isCorrect ? SuccessPool : FailPool;
            msg = pool[Random.Range(0, pool.Length)];
        }

        latestEventComment = msg;
        eventCommentHoldTimer = 8f;
        rotateTimer = 0f;
        AddToHistory(msg);
        RefreshContextualComments();
    }

    public void PushSystemAlert(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;
        latestEventComment = msg;
        eventCommentHoldTimer = 8f;
        rotateTimer = 0f;
        AddToHistory(msg);
        RefreshContextualComments();
    }

    private void AddToHistory(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;
        commentHistory.Remove(msg);
        commentHistory.Insert(0, msg);
        if (commentHistory.Count > 24)
            commentHistory.RemoveAt(commentHistory.Count - 1);
    }

    public void ToggleExpand()
    {
        ApplyExpandState(!isExpanded);
        RefreshContextualComments();
    }

    private void ApplyExpandState(bool expanded)
    {
        isExpanded = expanded;
        if (commentBox == null) return;

        var rt = commentBox.GetComponent<RectTransform>();
        if (rt != null)
            rt.sizeDelta = isExpanded ? expandedSize : collapsedSize;

        if (compactBubble1 != null) compactBubble1.SetActive(!isExpanded);
        if (compactBubble2 != null) compactBubble2.SetActive(!isExpanded);
        if (compactPrimaryTextGo != null) compactPrimaryTextGo.SetActive(!isExpanded);

        if (expandedScrollRect != null)
            expandedScrollRect.gameObject.SetActive(isExpanded);

        if (imgExpandIcon != null)
        {
            Sprite sp = isExpanded ? collapseSprite : expandSprite;
            if (sp != null) imgExpandIcon.sprite = sp;
        }
    }

    private void EnsureExpandedScrollArea()
    {
        if (commentBox == null || expandedScrollRect != null) return;

        Transform existing = commentBox.transform.Find("ExpandedScrollFeed");
        GameObject scrollGo;
        if (existing != null)
        {
            scrollGo = existing.gameObject;
            expandedScrollRect = scrollGo.GetComponent<ScrollRect>();
            Transform contentTr = existing.Find("Viewport/Content");
            expandedContent = contentTr as RectTransform;
            if (expandedScrollRect != null && expandedContent != null) return;
        }

        scrollGo = new GameObject("ExpandedScrollFeed", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(commentBox.transform, false);
        var srt = scrollGo.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.pivot = new Vector2(0.5f, 0.5f);
        srt.offsetMin = new Vector2(14f, 14f);
        srt.offsetMax = new Vector2(-14f, -64f);

        var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(RectMask2D));
        vpGo.transform.SetParent(scrollGo.transform, false);
        var vpRt = vpGo.GetComponent<RectTransform>();
        vpRt.anchorMin = Vector2.zero;
        vpRt.anchorMax = Vector2.one;
        vpRt.offsetMin = Vector2.zero;
        vpRt.offsetMax = Vector2.zero;
        var vpImg = vpGo.GetComponent<UnityEngine.UI.Image>();
        vpImg.color = new Color(1f, 1f, 1f, 0.004f);

        var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(vpGo.transform, false);
        expandedContent = contentGo.GetComponent<RectTransform>();
        expandedContent.anchorMin = new Vector2(0f, 1f);
        expandedContent.anchorMax = new Vector2(1f, 1f);
        expandedContent.pivot = new Vector2(0.5f, 1f);
        expandedContent.anchoredPosition = Vector2.zero;
        expandedContent.sizeDelta = new Vector2(0f, 0f);

        var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f;
        vlg.padding = new RectOffset(2, 2, 2, 6);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        expandedScrollRect = scrollGo.GetComponent<ScrollRect>();
        expandedScrollRect.viewport = vpRt;
        expandedScrollRect.content = expandedContent;
        expandedScrollRect.horizontal = false;
        expandedScrollRect.vertical = true;
        expandedScrollRect.movementType = ScrollRect.MovementType.Elastic;
        expandedScrollRect.scrollSensitivity = 28f;

        scrollGo.SetActive(false);
    }

    public void RefreshContextualComments()
    {
        List<string> activePool = new List<string>();

        if (!string.IsNullOrEmpty(latestEventComment))
            activePool.Add(latestEventComment);

        if (GameManager.Instance != null && GameManager.Instance.dailyMissions != null)
        {
            foreach (MissionData m in GameManager.Instance.dailyMissions)
            {
                if (m == null) continue;

                string line;
                if (useOfflineCommentAI)
                {
                    line = OfflineCitizenCommentAI.GenerateMissionComment(m);
                }
                else
                {
                    string title = (m.missionTitle ?? "").ToLowerInvariant();
                    string item = (m.correctItemName ?? "").ToLowerInvariant();

                    if (title.Contains("racun") || item.Contains("kesehatan"))
                        line = KeracunanPool[rotationIndex % KeracunanPool.Length];
                    else if (title.Contains("banjir") || item.Contains("bangunan"))
                        line = BanjirPool[rotationIndex % BanjirPool.Length];
                    else if (item.Contains("pangan"))
                        line = PanganPool[rotationIndex % PanganPool.Length];
                    else if (title.Contains("korslet") || item.Contains("darurat"))
                        line = DaruratPool[rotationIndex % DaruratPool.Length];
                    else
                        line = LongsorGempaPool[rotationIndex % LongsorGempaPool.Length];
                }

                if (!activePool.Contains(line))
                    activePool.Add(line);
            }
        }

        if (useOfflineCommentAI)
        {
            string ambientLine = OfflineCitizenCommentAI.GenerateAmbientComment();
            if (!activePool.Contains(ambientLine))
                activePool.Add(ambientLine);
        }
        else if (GameManager.Instance != null && GameManager.Instance.currentTrust < 40)
        {
            activePool.Add("\"Trust warga mulai rendah! Segera selesaikan laporan darurat.\"");
        }

        foreach (string h in commentHistory)
        {
            if (!activePool.Contains(h))
                activePool.Add(h);
        }

        foreach (string tip in IdleCozyPool)
        {
            if (!activePool.Contains(tip))
                activePool.Add(tip);
        }

        string line1 = activePool.Count > 0 ? activePool[0] : IdleCozyPool[0];
        string line2 = activePool.Count > 1 ? activePool[1] : IdleCozyPool[1];

        if (txtPrimaryComment != null)
            txtPrimaryComment.text = line1;

        if (txtSecondaryComment != null)
            txtSecondaryComment.text = line2;

        if (isExpanded && expandedContent != null)
            RebuildExpandedFeed(activePool);
    }

    private void RebuildExpandedFeed(List<string> lines)
    {
        for (int i = expandedContent.childCount - 1; i >= 0; i--)
            Destroy(expandedContent.GetChild(i).gameObject);

        Font f = commentFont != null ? commentFont : (txtPrimaryComment != null ? txtPrimaryComment.font : null);
        Sprite frame = bubbleFrameSprite;
        if (frame == null && compactBubble1 != null)
        {
            var img = compactBubble1.GetComponent<UnityEngine.UI.Image>();
            if (img != null) frame = img.sprite;
        }

        for (int i = 0; i < lines.Count; i++)
        {
            var itemGo = new GameObject($"CommentItem_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(HorizontalLayoutGroup));
            itemGo.transform.SetParent(expandedContent, false);

            var bg = itemGo.GetComponent<UnityEngine.UI.Image>();
            if (frame != null)
            {
                bg.sprite = frame;
                bg.type = UnityEngine.UI.Image.Type.Sliced;
            }
            bg.color = i == 0 ? Hex("#FAF4E6") : Hex("#EFE6D2");

            var hlg = itemGo.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 12, 12);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;

            var txtGo = new GameObject("Txt", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            txtGo.transform.SetParent(itemGo.transform, false);
            var t = txtGo.GetComponent<UnityEngine.UI.Text>();
            t.text = lines[i];
            t.font = f;
            t.fontSize = 15;
            t.color = i == 0 ? Hex("#3B2F23") : Hex("#5B4A3A");
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.15f;
        }
    }

    public void OpenComment()
    {
        SetCommentOpen(true);
        RefreshContextualComments();
    }

    public void CloseComment()
    {
        ApplyExpandState(false);
        SetCommentOpen(false);
    }

    private void SetCommentOpen(bool isOpen)
    {
        if (commentBox != null)
            commentBox.SetActive(isOpen);

        if (btnOpenComment != null)
            btnOpenComment.gameObject.SetActive(!isOpen);
    }
}
