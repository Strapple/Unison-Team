using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Spawns lightweight floating feedback text on screen (e.g., +$50, +20% Trust, TEPAT!).
/// Works without requiring manual prefab setup.
/// </summary>
public class FloatingFeedback : MonoBehaviour
{
    private static Font cachedFont;

    public static void SpawnScreenText(string message, Color color, Vector2 anchoredOffset, int fontSize = 34)
    {
        Canvas targetCanvas = FindBestCanvas();
        if (targetCanvas == null) return;

        GameObject go = new GameObject("FloatingFeedbackText", typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(targetCanvas.transform, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredOffset;
        rt.sizeDelta = new Vector2(600f, 80f);

        Text txt = go.GetComponent<Text>();
        txt.text = message;
        txt.font = GetFont();
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.raycastTarget = false;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        outline.effectDistance = new Vector2(2f, -2f);

        FloatingFeedback runner = go.AddComponent<FloatingFeedback>();
        runner.StartCoroutine(runner.AnimateRoutine(rt, txt));
    }

    public static void SpawnNearTransform(string message, Color color, Transform target, Vector2 extraOffset, int fontSize = 30)
    {
        if (target == null)
        {
            SpawnScreenText(message, color, extraOffset, fontSize);
            return;
        }

        Canvas targetCanvas = FindBestCanvas();
        if (targetCanvas == null) return;

        Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(Camera.main, target.position);
        RectTransform canvasRect = targetCanvas.GetComponent<RectTransform>();
        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : Camera.main, out localPoint))
        {
            SpawnScreenText(message, color, localPoint + extraOffset, fontSize);
        }
        else
        {
            SpawnScreenText(message, color, extraOffset, fontSize);
        }
    }

    IEnumerator AnimateRoutine(RectTransform rt, Text txt)
    {
        Vector2 startPos = rt.anchoredPosition;
        Color startColor = txt.color;
        float duration = 1.15f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Pop-in scale then settle
            float scale = t < 0.15f ? Mathf.Lerp(0.5f, 1.2f, t / 0.15f) : Mathf.Lerp(1.2f, 1.0f, (t - 0.15f) / 0.25f);
            if (t > 0.4f) scale = 1.0f;
            rt.localScale = Vector3.one * scale;

            // Ease-out upward float
            float moveY = 75f * (1f - Mathf.Pow(1f - t, 3f));
            rt.anchoredPosition = startPos + new Vector2(0f, moveY);

            // Fade out in the last 40%
            float alpha = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f);
            txt.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

            yield return null;
        }

        Destroy(gameObject);
    }

    private static Canvas FindBestCanvas()
    {
        HUDManager hud = FindFirstObjectByType<HUDManager>();
        if (hud != null && hud.gameObject.activeInHierarchy)
        {
            Canvas c = hud.GetComponentInParent<Canvas>();
            if (c != null && c.gameObject.activeInHierarchy) return c;
        }

        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in canvases)
        {
            if (c.gameObject.activeInHierarchy && c.renderMode != RenderMode.WorldSpace)
                return c;
        }
        return null;
    }

    private static Font GetFont()
    {
        if (cachedFont != null) return cachedFont;
        Text anyText = FindFirstObjectByType<Text>();
        if (anyText != null && anyText.font != null)
        {
            cachedFont = anyText.font;
            return cachedFont;
        }
        cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return cachedFont;
    }
}
