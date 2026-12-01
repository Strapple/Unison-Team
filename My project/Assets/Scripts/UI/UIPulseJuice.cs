using UnityEngine;

/// <summary>
/// Memberikan animasi denyut (pulse) lembut untuk menarik perhatian pada elemen HUD penting.
/// </summary>
public class UIPulseJuice : MonoBehaviour
{
    [Header("Pulse Settings")]
    public float minScale = 0.96f;
    public float maxScale = 1.12f;
    public float pulseSpeed = 4f;

    private Vector3 baseScale;
    private bool initialized = false;

    void Awake()
    {
        baseScale = transform.localScale;
        initialized = true;
    }

    void OnDisable()
    {
        if (initialized) transform.localScale = baseScale;
    }

    void Update()
    {
        float wave = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
        float scale = Mathf.Lerp(minScale, maxScale, wave);
        transform.localScale = baseScale * scale;
    }
}
