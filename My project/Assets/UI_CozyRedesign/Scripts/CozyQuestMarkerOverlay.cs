using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Dispatch-style Circular Radial Countdown Disaster Pins projected onto Canvas_Gameplay.
/// Draws each active 3D QuestMarker as a crisp circular (!) badge ringed by a live 360°
/// countdown arc synced to MissionTimer, plus a compact hover callout card (Title + Icon × Count + Thumbnail).
/// </summary>
public class CozyQuestMarkerOverlay : MonoBehaviour
{
    public static CozyQuestMarkerOverlay Instance { get; private set; }

    [Header("Legacy / Fallback Assets")]
    public Sprite pinSprite;
    public Sprite haloSprite;
    public Sprite badgePillSprite;
    public Font displayFont;
    public Font bodyFont;

    [Header("ArtCraft Dispatch Pin Sprites")]
    public Sprite dispatchTrackSprite;
    public Sprite dispatchRingFillSprite;
    public Sprite dispatchCoreSprite;
    public Sprite dispatchExclSprite;
    public Sprite dispatchPulseRingSprite;
    public Sprite iconCheckSprite;
    public Sprite panelFrameSprite;

    [Header("ArtCraft Category Icons")]
    public Sprite iconPanganSprite;
    public Sprite iconKesehatanSprite;
    public Sprite iconBangunanSprite;
    public Sprite iconDaruratSprite;

    [Header("Overlay Container")]
    public RectTransform overlayRoot;

    [Header("Panels That Hide Pins While Open")]
    public List<GameObject> blockingPanels = new List<GameObject>();

    private class PinEntry
    {
        public QuestMarker marker;
        public RectTransform root;
        public RectTransform pulseRing1Rt;
        public UnityEngine.UI.Image pulseRing1Img;
        public RectTransform pulseRing2Rt;
        public UnityEngine.UI.Image pulseRing2Img;
        public float phaseOffset;
        public UnityEngine.UI.Image ringFill;
        public UnityEngine.UI.Image coreDisc;
        public UnityEngine.UI.Image centerGlyph;
        public GameObject calloutRoot;
        public UnityEngine.UI.Text calloutTitle;
        public UnityEngine.UI.Image calloutCatIcon;
        public UnityEngine.UI.Text calloutNeedText;
        public UnityEngine.UI.Image calloutThumb;
        public bool isHovered;
    }

    private class PinHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public System.Action<bool> onHoverChanged;
        public void OnPointerEnter(PointerEventData eventData) => onHoverChanged?.Invoke(true);
        public void OnPointerExit(PointerEventData eventData) => onHoverChanged?.Invoke(false);
    }

    private readonly List<PinEntry> pins = new List<PinEntry>();
    private Canvas rootCanvas;
    private RectTransform canvasRect;
    private MissionTimer cachedTimer;
    private bool initialized = false;

    private static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out Color c);
        return c;
    }

    private void Awake()
    {
        Instance = this;
        if (overlayRoot == null) overlayRoot = GetComponent<RectTransform>();
        rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null)
        {
            rootCanvas = rootCanvas.rootCanvas;
            canvasRect = rootCanvas.transform as RectTransform;
        }
    }

    private void Start()
    {
        BuildPins();
    }

    private void BuildPins()
    {
        if (initialized || overlayRoot == null) return;
        initialized = true;

        cachedTimer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);

        QuestMarker[] markers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        foreach (QuestMarker m in markers)
        {
            if (m == null || m.gameObject.scene.rootCount == 0) continue;

            HideLegacyExclamationVisual(m);

            // Root container for this Dispatch pin
            var pinGo = new GameObject($"DispatchPin_{m.name}", typeof(RectTransform));
            pinGo.transform.SetParent(overlayRoot, false);
            var pinRt = pinGo.GetComponent<RectTransform>();
            pinRt.anchorMin = new Vector2(0.5f, 0.5f);
            pinRt.anchorMax = new Vector2(0.5f, 0.5f);
            pinRt.pivot = new Vector2(0.5f, 0.5f);
            pinRt.sizeDelta = new Vector2(88f, 88f);

            // 0. Red Heartbeat Silhouette Pulse Rings (lub-dub radar highlight behind pin)
            Sprite pulseSp = dispatchPulseRingSprite != null ? dispatchPulseRingSprite : haloSprite;
            var pulse1Go = new GameObject("HeartbeatRing1", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pulse1Go.transform.SetParent(pinGo.transform, false);
            var pulse1Rt = pulse1Go.GetComponent<RectTransform>();
            StretchFull(pulse1Rt);
            var pulse1Img = pulse1Go.GetComponent<UnityEngine.UI.Image>();
            pulse1Img.sprite = pulseSp;
            pulse1Img.color = new Color(0.88f, 0.27f, 0.22f, 0f);
            pulse1Img.preserveAspect = true;
            pulse1Img.raycastTarget = false;

            var pulse2Go = new GameObject("HeartbeatRing2", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            pulse2Go.transform.SetParent(pinGo.transform, false);
            var pulse2Rt = pulse2Go.GetComponent<RectTransform>();
            StretchFull(pulse2Rt);
            var pulse2Img = pulse2Go.GetComponent<UnityEngine.UI.Image>();
            pulse2Img.sprite = pulseSp;
            pulse2Img.color = new Color(0.88f, 0.27f, 0.22f, 0f);
            pulse2Img.preserveAspect = true;
            pulse2Img.raycastTarget = false;

            // 1. Outer Track Ring (dark espresso border + muted track)
            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            trackGo.transform.SetParent(pinGo.transform, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            StretchFull(trackRt);
            var trackImg = trackGo.GetComponent<UnityEngine.UI.Image>();
            trackImg.sprite = dispatchTrackSprite != null ? dispatchTrackSprite : pinSprite;
            trackImg.color = Color.white;
            trackImg.preserveAspect = true;
            trackImg.raycastTarget = false;

            // 2. 360° Radial Countdown Fill Arc
            var ringGo = new GameObject("RingFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            ringGo.transform.SetParent(pinGo.transform, false);
            var ringRt = ringGo.GetComponent<RectTransform>();
            StretchFull(ringRt);
            var ringImg = ringGo.GetComponent<UnityEngine.UI.Image>();
            ringImg.sprite = dispatchRingFillSprite != null ? dispatchRingFillSprite : dispatchTrackSprite;
            ringImg.color = Hex("#FAF4E6");
            ringImg.type = UnityEngine.UI.Image.Type.Filled;
            ringImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            ringImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            ringImg.fillClockwise = false;
            ringImg.fillAmount = 1f;
            ringImg.preserveAspect = true;
            ringImg.raycastTarget = false;

            // 3. Clickable Center Disc
            var coreGo = new GameObject("Btn_Core", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            coreGo.transform.SetParent(pinGo.transform, false);
            var coreRt = coreGo.GetComponent<RectTransform>();
            StretchFull(coreRt);
            var coreImg = coreGo.GetComponent<UnityEngine.UI.Image>();
            coreImg.sprite = dispatchCoreSprite != null ? dispatchCoreSprite : pinSprite;
            coreImg.color = Hex("#D8633B");
            coreImg.preserveAspect = true;

            var btn = coreGo.GetComponent<UnityEngine.UI.Button>();
            QuestMarker captured = m;
            btn.onClick.AddListener(() => OnPinClicked(captured));

            // 4. Center Exclamation (!) / Checkmark Glyph
            var glyphGo = new GameObject("Glyph", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            glyphGo.transform.SetParent(coreGo.transform, false);
            var glyphRt = glyphGo.GetComponent<RectTransform>();
            StretchFull(glyphRt);
            var glyphImg = glyphGo.GetComponent<UnityEngine.UI.Image>();
            glyphImg.sprite = dispatchExclSprite;
            glyphImg.color = Color.white;
            glyphImg.preserveAspect = true;
            glyphImg.raycastTarget = false;

            // 5. Compact Dispatch Hover Callout Card (like "Witch Hunt" in Dispatch)
            var calloutGo = BuildCalloutCard(pinGo.transform, m.missionToComplete, out var cTitle, out var cCatIcon, out var cNeedTxt, out var cThumb);
            calloutGo.SetActive(false);

            var entry = new PinEntry
            {
                marker = m,
                root = pinRt,
                pulseRing1Rt = pulse1Rt,
                pulseRing1Img = pulse1Img,
                pulseRing2Rt = pulse2Rt,
                pulseRing2Img = pulse2Img,
                phaseOffset = pins.Count * 0.37f,
                ringFill = ringImg,
                coreDisc = coreImg,
                centerGlyph = glyphImg,
                calloutRoot = calloutGo,
                calloutTitle = cTitle,
                calloutCatIcon = cCatIcon,
                calloutNeedText = cNeedTxt,
                calloutThumb = cThumb,
                isHovered = false
            };

            var hover = coreGo.AddComponent<PinHoverRelay>();
            hover.onHoverChanged = hovered =>
            {
                entry.isHovered = hovered;
                if (entry.calloutRoot != null)
                {
                    if (hovered) RefreshCalloutContent(entry);
                    entry.calloutRoot.SetActive(hovered);
                }
            };

            pinGo.SetActive(false);
            pins.Add(entry);
        }
    }

    private GameObject BuildCalloutCard(
        Transform parent,
        MissionData mission,
        out UnityEngine.UI.Text txtTitle,
        out UnityEngine.UI.Image imgCatIcon,
        out UnityEngine.UI.Text txtNeed,
        out UnityEngine.UI.Image imgThumb)
    {
        var cardGo = new GameObject("DispatchCallout", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        cardGo.transform.SetParent(parent, false);
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(1f, 0.5f);
        cardRt.anchorMax = new Vector2(1f, 0.5f);
        cardRt.pivot = new Vector2(0f, 0.5f);
        cardRt.anchoredPosition = new Vector2(12f, 0f);
        cardRt.sizeDelta = new Vector2(248f, 108f);

        var cardImg = cardGo.GetComponent<UnityEngine.UI.Image>();
        cardImg.sprite = panelFrameSprite != null ? panelFrameSprite : badgePillSprite;
        if (cardImg.sprite != null && cardImg.sprite.border != Vector4.zero)
            cardImg.type = UnityEngine.UI.Image.Type.Sliced;
        cardImg.color = Hex("#FAF4E6");
        cardImg.raycastTarget = false;

        // Top terracotta title bar
        var topBar = new GameObject("Header", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        topBar.transform.SetParent(cardGo.transform, false);
        var topRt = topBar.GetComponent<RectTransform>();
        topRt.anchorMin = new Vector2(0f, 1f);
        topRt.anchorMax = new Vector2(1f, 1f);
        topRt.pivot = new Vector2(0.5f, 1f);
        topRt.offsetMin = new Vector2(4f, -34f);
        topRt.offsetMax = new Vector2(-4f, -4f);
        var topImg = topBar.GetComponent<UnityEngine.UI.Image>();
        topImg.color = Hex("#9E4638");
        topImg.raycastTarget = false;

        var titleGo = new GameObject("TxtTitle", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        titleGo.transform.SetParent(topBar.transform, false);
        var tRt = titleGo.GetComponent<RectTransform>();
        StretchFull(tRt, 10f, 10f, 2f, 2f);
        txtTitle = titleGo.GetComponent<UnityEngine.UI.Text>();
        if (displayFont != null) txtTitle.font = displayFont;
        txtTitle.fontSize = 15;
        txtTitle.color = Hex("#FAF4E6");
        txtTitle.alignment = TextAnchor.MiddleLeft;
        txtTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
        txtTitle.raycastTarget = false;

        // Category Icon + Count chip (left)
        var chipGo = new GameObject("NeedChip", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        chipGo.transform.SetParent(cardGo.transform, false);
        var chipRt = chipGo.GetComponent<RectTransform>();
        chipRt.anchorMin = new Vector2(0f, 0f);
        chipRt.anchorMax = new Vector2(0f, 0f);
        chipRt.pivot = new Vector2(0f, 0f);
        chipRt.anchoredPosition = new Vector2(12f, 14f);
        chipRt.sizeDelta = new Vector2(92f, 46f);
        var chipImg = chipGo.GetComponent<UnityEngine.UI.Image>();
        chipImg.sprite = panelFrameSprite;
        if (chipImg.sprite != null && chipImg.sprite.border != Vector4.zero)
            chipImg.type = UnityEngine.UI.Image.Type.Sliced;
        chipImg.color = Hex("#EFE6D2");
        chipImg.raycastTarget = false;

        var catGo = new GameObject("CatIcon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        catGo.transform.SetParent(chipGo.transform, false);
        var catRt = catGo.GetComponent<RectTransform>();
        catRt.anchorMin = new Vector2(0f, 0.5f);
        catRt.anchorMax = new Vector2(0f, 0.5f);
        catRt.pivot = new Vector2(0f, 0.5f);
        catRt.anchoredPosition = new Vector2(8f, 0f);
        catRt.sizeDelta = new Vector2(30f, 30f);
        imgCatIcon = catGo.GetComponent<UnityEngine.UI.Image>();
        imgCatIcon.preserveAspect = true;
        imgCatIcon.raycastTarget = false;

        var needGo = new GameObject("TxtNeed", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        needGo.transform.SetParent(chipGo.transform, false);
        var nRt = needGo.GetComponent<RectTransform>();
        nRt.anchorMin = new Vector2(0f, 0f);
        nRt.anchorMax = new Vector2(1f, 1f);
        nRt.offsetMin = new Vector2(40f, 2f);
        nRt.offsetMax = new Vector2(-6f, -2f);
        txtNeed = needGo.GetComponent<UnityEngine.UI.Text>();
        if (displayFont != null) txtNeed.font = displayFont;
        txtNeed.fontSize = 20;
        txtNeed.color = Hex("#3B2F23");
        txtNeed.alignment = TextAnchor.MiddleLeft;
        txtNeed.raycastTarget = false;

        // Disaster thumbnail (right)
        var thumbGo = new GameObject("Thumb", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        thumbGo.transform.SetParent(cardGo.transform, false);
        var thRt = thumbGo.GetComponent<RectTransform>();
        thRt.anchorMin = new Vector2(1f, 0f);
        thRt.anchorMax = new Vector2(1f, 0f);
        thRt.pivot = new Vector2(1f, 0f);
        thRt.anchoredPosition = new Vector2(-12f, 10f);
        thRt.sizeDelta = new Vector2(124f, 56f);
        imgThumb = thumbGo.GetComponent<UnityEngine.UI.Image>();
        imgThumb.color = Hex("#DDD2BD");
        imgThumb.preserveAspect = true;
        imgThumb.raycastTarget = false;

        return cardGo;
    }

    private void RefreshCalloutContent(PinEntry entry)
    {
        MissionData m = entry.marker != null ? entry.marker.missionToComplete : null;
        if (m == null) return;

        if (entry.calloutTitle != null)
            entry.calloutTitle.text = m.missionTitle;

        if (entry.calloutNeedText != null)
            entry.calloutNeedText.text = $"×{m.correctAmount}";

        if (entry.calloutCatIcon != null)
        {
            Sprite catSp = ResolveCategoryIcon(m.correctItemName);
            entry.calloutCatIcon.sprite = catSp;
            entry.calloutCatIcon.enabled = catSp != null;
        }

        if (entry.calloutThumb != null)
        {
            if (m.missionImage != null)
            {
                entry.calloutThumb.sprite = m.missionImage;
                entry.calloutThumb.color = Color.white;
            }
            else
            {
                entry.calloutThumb.sprite = null;
                entry.calloutThumb.color = Hex("#DDD2BD");
            }
        }
    }

    private Sprite ResolveCategoryIcon(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return iconPanganSprite;
        if (itemName.Contains("Kesehatan") || itemName.Contains("Obat")) return iconKesehatanSprite;
        if (itemName.Contains("Bangunan")) return iconBangunanSprite;
        if (itemName.Contains("Darurat") || itemName.Contains("SDM")) return iconDaruratSprite;
        return iconPanganSprite;
    }

    private void HideLegacyExclamationVisual(QuestMarker m)
    {
        Transform tandaSeru = m.transform.Find("TandaSeru");
        if (tandaSeru != null)
        {
            foreach (var r in tandaSeru.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }
        if (m.visualExclamation != null && m.visualExclamation != m.gameObject)
        {
            foreach (var r in m.visualExclamation.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;
        }
    }

    private bool IsAnyBlockingPanelOpen()
    {
        foreach (var go in blockingPanels)
            if (go != null && go.activeInHierarchy) return true;
        return false;
    }

    private void LateUpdate()
    {
        if (!initialized) BuildPins();
        if (cachedTimer == null) cachedTimer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);

        Camera cam = Camera.main;
        bool blocked = IsAnyBlockingPanelOpen();

        foreach (var p in pins)
        {
            if (p.marker == null || p.root == null) continue;

            HideLegacyExclamationVisual(p.marker);

            bool isCheckmark = p.marker.visualCheckmark != null && p.marker.visualCheckmark.activeSelf;
            bool markerVisible = p.marker.gameObject.activeInHierarchy;

            if (!markerVisible || blocked || cam == null || canvasRect == null)
            {
                if (p.root.gameObject.activeSelf) p.root.gameObject.SetActive(false);
                if (p.calloutRoot != null && p.calloutRoot.activeSelf) p.calloutRoot.SetActive(false);
                p.isHovered = false;
                continue;
            }

            Vector3 worldPos = p.marker.transform.position + new Vector3(0f, 2.2f, 0f);
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0f)
            {
                if (p.root.gameObject.activeSelf) p.root.gameObject.SetActive(false);
                continue;
            }

            Camera uiCam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? (rootCanvas.worldCamera ?? cam) : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, uiCam, out Vector2 localPt))
            {
                if (!p.root.gameObject.activeSelf) p.root.gameObject.SetActive(true);
                p.root.anchoredPosition = localPt;

                // Flip hover callout left if pin is near right edge of screen
                if (p.calloutRoot != null && p.isHovered)
                {
                    var cRt = p.calloutRoot.GetComponent<RectTransform>();
                    bool nearRight = localPt.x > (canvasRect.rect.width * 0.25f);
                    cRt.anchorMin = new Vector2(nearRight ? 0f : 1f, 0.5f);
                    cRt.anchorMax = new Vector2(nearRight ? 0f : 1f, 0.5f);
                    cRt.pivot = new Vector2(nearRight ? 1f : 0f, 0.5f);
                    cRt.anchoredPosition = new Vector2(nearRight ? -12f : 12f, 0f);
                }

                // Drive live 360° Radial Countdown Ring, Dispatch color state & Heartbeat Red Silhouette Pulse
                if (isCheckmark)
                {
                    if (p.ringFill != null) p.ringFill.fillAmount = 0f;
                    if (p.coreDisc != null) p.coreDisc.color = Hex("#4B7F52");
                    if (p.centerGlyph != null && iconCheckSprite != null) p.centerGlyph.sprite = iconCheckSprite;
                    if (p.pulseRing1Img != null) p.pulseRing1Img.enabled = false;
                    if (p.pulseRing2Img != null) p.pulseRing2Img.enabled = false;
                    p.root.localScale = Vector3.one;
                }
                else
                {
                    if (p.centerGlyph != null && dispatchExclSprite != null) p.centerGlyph.sprite = dispatchExclSprite;

                    float ratio = 1f;
                    if (cachedTimer != null && cachedTimer.TryGetMissionTime(p.marker.missionToComplete, out float rem, out float tot, out bool running) && tot > 0f)
                    {
                        ratio = Mathf.Clamp01(rem / tot);
                    }

                    if (p.ringFill != null)
                        p.ringFill.fillAmount = ratio;

                    bool isCritical = ratio <= 0.30f;
                    if (p.coreDisc != null)
                        p.coreDisc.color = isCritical ? Hex("#B83E30") : Hex("#D8633B");
                    if (p.ringFill != null)
                        p.ringFill.color = isCritical ? Hex("#F5C95B") : Hex("#FAF4E6");

                    // Calm periodic red highlight ring ping every few seconds (pin itself stays completely steady)
                    float cycle = isCritical ? 1.85f : 3.20f;
                    float pingDur = 0.95f;
                    float tInCycle = (Time.unscaledTime + p.phaseOffset) % cycle;

                    if (p.pulseRing2Img != null) p.pulseRing2Img.enabled = false;

                    if (p.pulseRing1Rt != null && p.pulseRing1Img != null)
                    {
                        if (tInCycle < pingDur)
                        {
                            p.pulseRing1Img.enabled = true;
                            float u = Mathf.Clamp01(tInCycle / pingDur);
                            // Smooth ease-out expansion from pin rim outward
                            float eased = 1f - Mathf.Pow(1f - u, 2.5f);
                            float scale = Mathf.Lerp(1.02f, isCritical ? 1.72f : 1.58f, eased);
                            // Soft fade-in then smooth fade-out
                            float alpha = (u < 0.20f ? (u / 0.20f) : Mathf.Pow(1f - ((u - 0.20f) / 0.80f), 1.4f)) * (isCritical ? 0.82f : 0.68f);

                            p.pulseRing1Rt.localScale = new Vector3(scale, scale, 1f);
                            p.pulseRing1Img.color = isCritical
                                ? new Color(0.86f, 0.20f, 0.18f, alpha)
                                : new Color(0.90f, 0.30f, 0.24f, alpha);
                        }
                        else
                        {
                            p.pulseRing1Img.enabled = false;
                        }
                    }

                    p.root.localScale = Vector3.one;
                }
            }
        }
    }

    private static void ApplyHeartbeatRing(
        RectTransform rt,
        UnityEngine.UI.Image img,
        float tNorm,
        float startT,
        float endT,
        float startScale,
        float endScale,
        float maxAlpha,
        bool isCritical)
    {
        if (rt == null || img == null) return;
        if (tNorm < startT || tNorm > endT)
        {
            img.enabled = false;
            return;
        }

        img.enabled = true;
        float u = Mathf.Clamp01((tNorm - startT) / Mathf.Max(0.01f, endT - startT));
        float eased = 1f - Mathf.Pow(1f - u, 2.2f);
        float scale = Mathf.Lerp(startScale, endScale, eased);
        // Quick attack, smooth fade-out silhouette
        float alpha = (u < 0.18f ? (u / 0.18f) : (1f - ((u - 0.18f) / 0.82f))) * maxAlpha;

        rt.localScale = new Vector3(scale, scale, 1f);
        Color baseCol = isCritical ? new Color(0.84f, 0.18f, 0.16f, alpha) : new Color(0.90f, 0.30f, 0.24f, alpha);
        img.color = baseCol;
    }

    /// <summary>
    /// Immediately triggers a fresh red highlight ring ping on the pin for the given mission
    /// (called when the player clicks a disaster alert notification and camera focuses on it).
    /// </summary>
    public void TriggerHighlightPing(MissionData mission)
    {
        if (mission == null) return;
        foreach (var p in pins)
        {
            if (p.marker != null && p.marker.missionToComplete == mission)
            {
                // Align phaseOffset so tInCycle starts right at 0.0 (immediate ping!)
                p.phaseOffset = -Time.unscaledTime;
                break;
            }
        }
    }

    private void OnPinClicked(QuestMarker marker)
    {
        if (QuestPopupManager.Instance != null)
            QuestPopupManager.Instance.OpenPopupForMarker(marker);
    }

    private static void StretchFull(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }
}
