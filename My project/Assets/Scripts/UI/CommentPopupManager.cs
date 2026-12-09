using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the Cozy Modern Pastel "Komentar Warga" live citizen chat feed.
/// Automatically generates varied, contextual citizen comments based on active disasters,
/// delivery outcomes, and current citizen Trust (matching the Cozy Pastel mockup).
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

    [Header("Settings")]
    public bool openByDefault = true;
    public float rotateInterval = 6.5f;

    private float rotateTimer = 0f;
    private int rotationIndex = 0;
    private string latestEventComment = null;
    private float eventCommentHoldTimer = 0f;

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
        "\"Klik tanda seru (!) merah di peta untuk langsung kirim bantuan!\"",
        "\"Jangan lupa cek Guidebook supaya jumlah bantuan pas ya Posko!\"",
        "\"Stok bisa dibeli kapan saja lewat tombol Toko di kanan layar.\""
    };

    private static readonly string[] SuccessPool = {
        "\"Terima kasih banyak Posko! Bantuan tiba tepat waktu!\"",
        "\"Alhamdulillah barangnya pas banget, warga jadi lega!\"",
        "\"Mantap tim logistik, gercep banget kirim bantuannya!\""
    };

    private static readonly string[] FailPool = {
        "\"Aduh, bantuan yang datang belum sesuai kebutuhan kami...\"",
        "\"Coba cek Guidebook lagi ya Posko, kami butuh jenis barang lain!\""
    };

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (txtPrimaryComment == null && commentBox != null)
        {
            Transform t = commentBox.transform.Find("Txt_Comment");
            if (t != null) txtPrimaryComment = t.GetComponent<UnityEngine.UI.Text>();
        }
        if (txtSecondaryComment == null && commentBox != null)
        {
            Transform t2 = commentBox.transform.Find("Cozy_CommentBubble2/Txt_Comment2");
            if (t2 != null) txtSecondaryComment = t2.GetComponent<UnityEngine.UI.Text>();
        }

        if (btnCloseComment != null)
            btnCloseComment.onClick.AddListener(CloseComment);

        if (btnOpenComment != null)
            btnOpenComment.onClick.AddListener(OpenComment);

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
        string[] pool = isCorrect ? SuccessPool : FailPool;
        latestEventComment = pool[Random.Range(0, pool.Length)];
        eventCommentHoldTimer = 8f;
        rotateTimer = 0f;
        RefreshContextualComments();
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
                string title = (m.missionTitle ?? "").ToLowerInvariant();
                string item = (m.correctItemName ?? "").ToLowerInvariant();

                if (title.Contains("racun") || item.Contains("kesehatan"))
                    activePool.Add(KeracunanPool[rotationIndex % KeracunanPool.Length]);
                else if (title.Contains("banjir") || item.Contains("bangunan"))
                    activePool.Add(BanjirPool[rotationIndex % BanjirPool.Length]);
                else if (item.Contains("pangan"))
                    activePool.Add(PanganPool[rotationIndex % PanganPool.Length]);
                else if (title.Contains("korslet") || item.Contains("darurat"))
                    activePool.Add(DaruratPool[rotationIndex % DaruratPool.Length]);
                else
                    activePool.Add(LongsorGempaPool[rotationIndex % LongsorGempaPool.Length]);
            }
        }

        // Fill up with cozy tips / trust remarks so there are always 2 distinct varied bubbles
        if (GameManager.Instance != null && GameManager.Instance.currentTrust < 40)
            activePool.Add("\"Trust warga mulai rendah! Segera selesaikan laporan darurat.\"");

        activePool.Add(IdleCozyPool[rotationIndex % IdleCozyPool.Length]);
        activePool.Add(IdleCozyPool[(rotationIndex + 1) % IdleCozyPool.Length]);

        string line1 = activePool[0];
        string line2 = activePool.Count > 1 ? activePool[1] : IdleCozyPool[0];
        if (line2 == line1 && activePool.Count > 2) line2 = activePool[2];

        if (txtPrimaryComment != null)
            txtPrimaryComment.text = line1;

        if (txtSecondaryComment != null)
            txtSecondaryComment.text = line2;
    }

    public void OpenComment()
    {
        SetCommentOpen(true);
        RefreshContextualComments();
    }

    public void CloseComment()
    {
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
