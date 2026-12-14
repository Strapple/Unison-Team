using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Cozy ArtCraft Breaking Disaster Alert Banner.
/// Announces each newly spawned disaster strictly ONCE (never re-triggers when completing another disaster),
/// queues overlapping alerts with a clean breather gap so notifications never stack,
/// and smoothly focuses the camera directly onto the disaster location when clicked.
/// </summary>
public class DisasterAlertBanner : MonoBehaviour, IPointerClickHandler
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
    public float displayDuration = 3.5f;
    public float edgeGlowDuration = 0f;
    public float cooldownBetweenAlerts = 0.85f;

    private MissionData activeAlertMission;
    private readonly HashSet<MissionData> announcedMissions = new HashSet<MissionData>();
    private readonly Queue<MissionData> pendingAlerts = new Queue<MissionData>();

    private float showTimer = 0f;
    private float cooldownTimer = 0f;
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
        ResetForNewDay();
    }

    /// <summary>
    /// Clears announcement history & queue at the start of a new day or game reset.
    /// </summary>
    public void ResetForNewDay()
    {
        announcedMissions.Clear();
        pendingAlerts.Clear();
        activeAlertMission = null;
        cooldownTimer = 0f;
        Dismiss();
    }

    private void Update()
    {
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

            // Clean breather gap before displaying any queued disaster alert so banners never stack
            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.unscaledDeltaTime;
            }
            else if (pendingAlerts.Count > 0)
            {
                TryDequeueNextAlert();
            }
        }

        // Edge glow (disabled when edgeGlowDuration == 0)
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

    /// <summary>
    /// Called strictly when a new disaster spawns on the map (from GameManager.ActivateMarkerForMission).
    /// Announces each disaster at most once and queues cleanly if another alert is still showing.
    /// </summary>
    public void ShowAlert(MissionData mission)
    {
        if (mission == null) return;
        if (announcedMissions.Contains(mission)) return;

        announcedMissions.Add(mission);

        if (isShowing || cooldownTimer > 0f)
        {
            pendingAlerts.Enqueue(mission);
            return;
        }

        PresentAlertNow(mission);
    }

    private void TryDequeueNextAlert()
    {
        while (pendingAlerts.Count > 0)
        {
            MissionData next = pendingAlerts.Dequeue();
            if (next == null) continue;
            // Skip queued alert if that mission was already completed or failed while waiting
            if (GameManager.Instance != null && GameManager.Instance.dailyMissions != null &&
                !GameManager.Instance.dailyMissions.Contains(next))
                continue;

            PresentAlertNow(next);
            return;
        }
    }

    private void PresentAlertNow(MissionData mission)
    {
        activeAlertMission = mission;

        if (txtKicker != null)
            txtKicker.text = "Bencana baru · Klik untuk lihat lokasi";

        if (txtTitle != null)
            txtTitle.text = mission.missionTitle;

        if (txtSubtitle != null)
        {
            int estReward = mission.profitUang + (mission.correctAmount * mission.hargaPangan);
            txtSubtitle.text = $"+${estReward}  ·  +{mission.rewardTrust}% Trust";
        }

        if (imgThumbnail != null && mission.missionImage != null)
        {
            imgThumbnail.sprite = mission.missionImage;
            imgThumbnail.color = Color.white;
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
        if (isShowing)
            cooldownTimer = Mathf.Max(cooldownTimer, cooldownBetweenAlerts);

        isShowing = false;
        glowTimer = 0f;
        if (bannerCanvasGroup != null)
        {
            bannerCanvasGroup.interactable = false;
            bannerCanvasGroup.blocksRaycasts = false;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isShowing) return;
        if (btnDismiss != null && eventData != null && eventData.pointerPressRaycast.gameObject != null)
        {
            if (eventData.pointerPressRaycast.gameObject.transform.IsChildOf(btnDismiss.transform))
                return;
        }
        FocusOnAlertDisaster();
    }

    private void OnCheckReportClicked()
    {
        FocusOnAlertDisaster();
    }

    public void FocusOnAlertDisaster()
    {
        MissionData targetMission = activeAlertMission != null
            ? activeAlertMission
            : (GameManager.Instance != null ? GameManager.Instance.GetCurrentMission() : null);

        Dismiss();

        if (targetMission == null) return;

        ReportManager report = FindFirstObjectByType<ReportManager>(FindObjectsInactive.Include);
        if (report != null && report.reportPopupPanel != null && report.reportPopupPanel.activeSelf)
            report.reportPopupPanel.SetActive(false);

        QuestMarker targetMarker = FindMarkerForMission(targetMission);
        if (targetMarker != null)
        {
            CameraController camCtrl = FindFirstObjectByType<CameraController>(FindObjectsInactive.Include);
            if (camCtrl != null)
                camCtrl.FocusOn(targetMarker.transform.position, 0.45f);

            CozyQuestMarkerOverlay.Instance?.TriggerHighlightPing(targetMission);
        }
    }

    private static QuestMarker FindMarkerForMission(MissionData mission)
    {
        if (mission == null) return null;
        QuestMarker fallback = null;
        QuestMarker[] allMarkers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        foreach (QuestMarker m in allMarkers)
        {
            if (m == null || m.gameObject.scene.rootCount == 0) continue;
            if (m.missionToComplete == mission)
            {
                if (m.gameObject.activeInHierarchy) return m;
                fallback = m;
            }
        }
        return fallback;
    }
}
