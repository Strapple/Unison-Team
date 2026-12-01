using UnityEngine;

/// <summary>
/// Menyorot krat target (misal Krat_Bangunan) saat step tutorial tertentu aktif
/// dengan efek pulse skala, kilau warna/emisi, dan cahaya titik.
/// </summary>
public class TutorialCrateHighlight : MonoBehaviour
{
    [Header("Tutorial Settings")]
    public int tutorialStepIndex = 3;

    [Header("Highlight Visuals")]
    public Color highlightColor = new Color(1f, 0.85f, 0.2f, 1f);
    public float pulseSpeed = 5f;
    public float scaleAmplitude = 0.08f;
    public float lightIntensity = 4f;
    public float lightRange = 4f;

    private Renderer[] renderers;
    private MaterialPropertyBlock propBlock;
    private Vector3 baseScale;
    private Light highlightLight;
    private bool wasHighlighted = false;

    void Awake()
    {
        baseScale = transform.localScale;
        renderers = GetComponentsInChildren<Renderer>(true);
        propBlock = new MaterialPropertyBlock();

        GameObject lightObj = new GameObject("TutorialHighlightLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        highlightLight = lightObj.AddComponent<Light>();
        highlightLight.type = LightType.Point;
        highlightLight.color = highlightColor;
        highlightLight.intensity = lightIntensity;
        highlightLight.range = lightRange;
        highlightLight.enabled = false;
    }

    void Update()
    {
        bool shouldHighlight = TutorialManager.Instance != null
            && TutorialManager.Instance.IsTutorialActive
            && TutorialManager.Instance.CurrentStepIndex == tutorialStepIndex;

        if (shouldHighlight)
        {
            float wave = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
            transform.localScale = baseScale * (1f + wave * scaleAmplitude);

            Color glow = Color.Lerp(Color.white, highlightColor, 0.4f + wave * 0.6f);
            Color emission = highlightColor * (0.5f + wave * 1.2f);

            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(propBlock);
                propBlock.SetColor("_BaseColor", glow);
                propBlock.SetColor("_Color", glow);
                propBlock.SetColor("_EmissionColor", emission);
                r.SetPropertyBlock(propBlock);
            }

            if (highlightLight != null)
            {
                highlightLight.enabled = true;
                highlightLight.intensity = lightIntensity * (0.7f + wave * 0.6f);
            }

            wasHighlighted = true;
        }
        else if (wasHighlighted)
        {
            ClearHighlight();
        }
    }

    void OnDisable()
    {
        if (wasHighlighted) ClearHighlight();
    }

    void ClearHighlight()
    {
        transform.localScale = baseScale;
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.SetPropertyBlock(null);
        }
        if (highlightLight != null) highlightLight.enabled = false;
        wasHighlighted = false;
    }
}
