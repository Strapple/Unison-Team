using UnityEngine;
using System.Collections;

/// <summary>
/// Memberikan animasi pop-in (overshoot) dan fade-in saat panel/popup UI diaktifkan.
/// </summary>
public class UIPopupJuice : MonoBehaviour
{
    [Header("Pop-In Settings")]
    public float duration = 0.22f;
    public float startScaleMultiplier = 0.85f;
    public bool fadeAlpha = true;

    private Vector3 baseScale;
    private CanvasGroup canvasGroup;
    private Coroutine animRoutine;
    private bool initialized = false;

    void Awake()
    {
        baseScale = transform.localScale;
        if (fadeAlpha)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        initialized = true;
    }

    void OnEnable()
    {
        if (!initialized) return;
        if (animRoutine != null) StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimatePopIn());
    }

    void OnDisable()
    {
        if (!initialized) return;
        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }
        transform.localScale = baseScale;
        if (canvasGroup != null) canvasGroup.alpha = 1f;
    }

    IEnumerator AnimatePopIn()
    {
        float elapsed = 0f;
        transform.localScale = baseScale * startScaleMultiplier;
        if (canvasGroup != null) canvasGroup.alpha = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // EaseOutBack curve for snappy overshoot
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            float scale = Mathf.LerpUnclamped(startScaleMultiplier, 1f, eased);
            transform.localScale = baseScale * scale;

            if (canvasGroup != null)
                canvasGroup.alpha = Mathf.Clamp01(t * 1.4f);

            yield return null;
        }

        transform.localScale = baseScale;
        if (canvasGroup != null) canvasGroup.alpha = 1f;
        animRoutine = null;
    }
}
