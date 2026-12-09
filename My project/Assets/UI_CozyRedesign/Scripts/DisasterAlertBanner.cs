using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cozy Modern Pastel Breaking Disaster Alert Banner + Soft Coral Edge Glow.
/// Automatically detects newly active missions from GameManager (or via ShowAlert)
/// so the player always notices immediately when a new disaster report arrives.
/// </summary>
public class DisasterAlertBanner : MonoBehaviour
{
    public static DisasterAlertBanner Instance { get; private set; }

    [Header("Toast References")]
    public RectTransform bannerRoot;
    public CanvasGroup bannerCanvasGroup;
    public UnityEngine.UI.Image imgThumbnail;
    public UnityEngine.UI.Text txtKicker;
    public UnityEngine.UI.Text txtTitle;
    public UnityEngine.UI.Text txtSubtitle;
    public UnityEngine.UI.Image imgTimerFill;
    public UnityEngine.UI.Button btnCheckReport;
    public UnityEngine.UI.Button btnDismiss;

    [Header("Edge Glow")]
    public UnityEngine.UI.Image imgEdgeGlow;

    [Header("Timing")]
    public float displayDuration = 7.5f;
    public float edgeGlowDuration = 3.5f;

    private MissionData lastAnnouncedMission;
    private float showTimer = 0f;
    private float glowTimer = 0f;
    private bool isShowing = false;
    private Vector2 shownPos;
    private Vector2 hiddenPos;

    private void Awake()
    {
        Instance = this;
        if (bannerRoot != null)
        {
            shownPos = bannerRoot.anchoredPosition;
            hiddenPos = shownPos + new Vector2(0f, 120f);
            bannerRoot.anchoredPosition = hiddenPos;
        }
        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.alpha = 0f;
            bannerCanvasGroup.interactable = false;
            bannerCanvasGroup.blocksRaycasts = false;
        }
        if (imgEdgeGlow != null)
        {
            Color c = imgEdgeGlow.color;
            c.a = 0f;
            imgEdgeGlow.color = c;
            imgEdgeGlow.raycastTarget = false;
        }
    }

    private void Start()
    {
        if (btnCheckReport != null)
            btnCheckReport.onClick.AddListener(OnCheckReportClicked);
        if (btnDismiss != null)
            btnDismiss.onClick.AddListener(Dismiss);
    }

    private void OnEnable()
    {
        // Reset per gameplay session activation
        lastAnnouncedMission = null;
    }

    private void Update()
    {
        // Detect new active mission automatically without modifying GameManager
        if (GameManager.Instance != null)
        {
            MissionData current = GameManager.Instance.GetCurrentMission();
            if (current != null && current != lastAnnouncedMission)
            {
                lastAnnouncedMission = current;
                ShowAlert(current);
            }
            else if (current == null)
            {
                lastAnnouncedMission = null;
            }
        }

        // Animate banner slide & countdown
        if (isShowing)
        {
            showTimer -= Time.unscaledDeltaTime;
            if (imgTimerFill != null && displayDuration > 0f)
                imgTimerFill.fillAmount = Mathf.Clamp01(showTimer / displayDuration);

            if (bannerRoot != null)
                bannerRoot.anchoredPosition = Vector2.Lerp(bannerRoot.anchoredPosition, shownPos, Time.unscaledDeltaTime * 11f);
            if (bannerCanvasGroup != null)
                bannerCanvasGroup.alpha = Mathf.Lerp(bannerCanvasGroup.alpha, 1f, Time.unscaledDeltaTime * 12f);

            if (showTimer <= 0f)
                Dismiss();
        }
        else
        {
            if (bannerRoot != null)
                bannerRoot.anchoredPosition = Vector2.Lerp(bannerRoot.anchoredPosition, hiddenPos, Time.unscaledDeltaTime * 10f);
            if (bannerCanvasGroup != null)
                bannerCanvasGroup.alpha = Mathf.Lerp(bannerCanvasGroup.alpha, 0f, Time.unscaledDeltaTime * 10f);
        }

        // Animate soft coral edge glow pulse
        if (imgEdgeGlow != null)
        {
            Color c = imgEdgeGlow.color;
            if (glowTimer > 0f)
            {
                glowTimer -= Time.unscaledDeltaTime;
                float pulse = 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 5.5f);
                float fadeOut = Mathf.Clamp01(glowTimer / 0.8f);
                c.a = pulse * fadeOut * 0.72f;
            }
            else
            {
                c.a = Mathf.Lerp(c.a, 0f, Time.unscaledDeltaTime * 8f);
            }
            imgEdgeGlow.color = c;
        }
    }

    public void ShowAlert(MissionData mission)
    {
        if (mission == null) return;

        if (txtKicker != null)
            txtKicker.text = $"LAPORAN BENCANA BARU!  •  {mission.missionType.ToString().ToUpper()}";

        if (txtTitle != null)
            txtTitle.text = mission.missionTitle;

        if (txtSubtitle != null)
        {
            int estReward = mission.profitUang + (mission.correctAmount * mission.hargaPangan);
            string loc = string.IsNullOrEmpty(mission.locationDesc) ? "Cek tanda (!) di peta" : mission.locationDesc;
            txtSubtitle.text = $"{loc}  •  Reward +${estReward} & +{mission.rewardTrust}% Trust";
        }

        if (imgThumbnail != null)
        {
            if (mission.missionImage != null)
            {
                imgThumbnail.sprite = mission.missionImage;
                imgThumbnail.color = Color.white;
            }
        }

        if (imgTimerFill != null)
            imgTimerFill.fillAmount = 1f;

        showTimer = displayDuration;
        glowTimer = edgeGlowDuration;
        isShowing = true;

        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.interactable = true;
            bannerCanvasGroup.blocksRaycasts = true;
        }
    }

    public void Dismiss()
    {
        isShowing = false;
        glowTimer = 0f;
        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.interactable = false;
            bannerCanvasGroup.blocksRaycasts = false;
        }
    }

    private void OnCheckReportClicked()
    {
        Dismiss();
        ReportManager report = FindFirstObjectByType<ReportManager>();
        if (report != null)
            report.OpenReportPopup();
    }
}
