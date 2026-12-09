using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Replaces the legacy 3D red "!" TextMeshPro on every QuestMarker with crisp, clickable
/// Cozy Modern Pastel Coral Circle "!" Pins (with pulsing halo & "BARU!" pill) projected onto Canvas_Gameplay.
/// Clicking any pin directly opens QuestPopupManager for that exact disaster mission!
/// </summary>
public class CozyQuestMarkerOverlay : MonoBehaviour
{
    [Header("Visual Assets")]
    public Sprite pinSprite;
    public Sprite haloSprite;
    public Sprite badgePillSprite;
    public Font displayFont;

    [Header("Overlay Container")]
    public RectTransform overlayRoot;

    [Header("Panels That Hide Pins While Open")]
    public List<GameObject> blockingPanels = new List<GameObject>();

    private class PinEntry
    {
        public QuestMarker marker;
        public RectTransform root;
        public RectTransform halo;
        public RectTransform badge;
        public float phase;
    }

    private readonly List<PinEntry> pins = new List<PinEntry>();
    private Canvas rootCanvas;
    private RectTransform canvasRect;
    private bool initialized = false;

    private void Awake()
    {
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

        QuestMarker[] markers = Resources.FindObjectsOfTypeAll<QuestMarker>();
        int idx = 0;
        foreach (QuestMarker m in markers)
        {
            if (m == null || m.gameObject.scene.rootCount == 0) continue;

            // Hide the old tall 3D red "TandaSeru" MeshRenderer cleanly without breaking QuestMarker
            HideLegacyExclamationVisual(m);

            // Create crisp Cozy Coral Circle "!" Pin Button
            GameObject pinGo = new GameObject($"CozyPin_{m.name}", typeof(RectTransform));
            pinGo.transform.SetParent(overlayRoot, false);
            var pinRt = pinGo.GetComponent<RectTransform>();
            pinRt.anchorMin = new Vector2(0.5f, 0.5f);
            pinRt.anchorMax = new Vector2(0.5f, 0.5f);
            pinRt.pivot = new Vector2(0.5f, 0.5f);
            pinRt.sizeDelta = new Vector2(88f, 88f);

            // Pulsing Halo behind pin
            GameObject haloGo = new GameObject("Halo", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            haloGo.transform.SetParent(pinGo.transform, false);
            var haloRt = haloGo.GetComponent<RectTransform>();
            haloRt.anchorMin = new Vector2(0.5f, 0.5f);
            haloRt.anchorMax = new Vector2(0.5f, 0.5f);
            haloRt.sizeDelta = new Vector2(118f, 118f);
            var haloImg = haloGo.GetComponent<UnityEngine.UI.Image>();
            haloImg.sprite = haloSprite;
            haloImg.color = new Color(1f, 1f, 1f, 0.7f);
            haloImg.raycastTarget = false;

            // Clickable Coral Pin Button
            GameObject btnGo = new GameObject("Btn_Pin", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            btnGo.transform.SetParent(pinGo.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.sizeDelta = new Vector2(86f, 86f);
            var btnImg = btnGo.GetComponent<UnityEngine.UI.Image>();
            btnImg.sprite = pinSprite;
            btnImg.color = Color.white;
            btnImg.preserveAspect = true;

            var btn = btnGo.GetComponent<UnityEngine.UI.Button>();
            QuestMarker captured = m;
            btn.onClick.AddListener(() => OnPinClicked(captured));

            // Floating Amber "BARU!" Pill Tag above the pin
            GameObject badgeGo = new GameObject("Badge_Baru", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            badgeGo.transform.SetParent(pinGo.transform, false);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 0f);
            badgeRt.anchoredPosition = new Vector2(0f, 6f);
            badgeRt.sizeDelta = new Vector2(78f, 28f);
            var bImg = badgeGo.GetComponent<UnityEngine.UI.Image>();
            bImg.sprite = badgePillSprite;
            bImg.type = UnityEngine.UI.Image.Type.Sliced;
            ColorUtility.TryParseHtmlString("#E59F2E", out Color amber);
            bImg.color = amber;
            bImg.raycastTarget = false;

            GameObject bTxtGo = new GameObject("Txt", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            bTxtGo.transform.SetParent(badgeGo.transform, false);
            var btRt = bTxtGo.GetComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = Vector2.zero;
            btRt.offsetMax = Vector2.zero;
            var bTxt = bTxtGo.GetComponent<UnityEngine.UI.Text>();
            bTxt.text = "BARU!";
            if (displayFont != null) bTxt.font = displayFont;
            bTxt.fontSize = 14;
            bTxt.color = new Color(1f, 0.992f, 0.973f, 1f);
            bTxt.alignment = TextAnchor.MiddleCenter;
            bTxt.raycastTarget = false;

            pinGo.SetActive(false);
            pins.Add(new PinEntry { marker = m, root = pinRt, halo = haloRt, badge = badgeRt, phase = idx * 1.1f });
            idx++;
        }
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
        Camera cam = Camera.main;
        bool blocked = IsAnyBlockingPanelOpen();

        foreach (var p in pins)
        {
            if (p.marker == null || p.root == null) continue;

            // Keep legacy 3D exclamation hidden even after ResetMarker()
            HideLegacyExclamationVisual(p.marker);

            bool markerActive = p.marker.gameObject.activeInHierarchy &&
                                (p.marker.visualCheckmark == null || !p.marker.visualCheckmark.activeSelf);

            if (!markerActive || blocked || cam == null || canvasRect == null)
            {
                if (p.root.gameObject.activeSelf) p.root.gameObject.SetActive(false);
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
                float bob = Mathf.Sin(Time.unscaledTime * 3.8f + p.phase) * 7f;
                p.root.anchoredPosition = localPt + new Vector2(0f, bob);

                if (p.halo != null)
                {
                    float s = 1f + 0.24f * Mathf.Sin(Time.unscaledTime * 4.2f + p.phase);
                    p.halo.localScale = new Vector3(s, s, 1f);
                }
            }
        }
    }

    private void OnPinClicked(QuestMarker marker)
    {
        if (QuestPopupManager.Instance != null)
            QuestPopupManager.Instance.OpenPopupForMarker(marker);
    }
}
