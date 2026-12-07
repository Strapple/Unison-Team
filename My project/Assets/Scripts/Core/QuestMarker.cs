using UnityEngine;
using System.Collections;

public class QuestMarker : MonoBehaviour
{
    [Header("Data")]
    public MissionData missionToComplete;

    [Header("Rute Truk Spesifik Desa Ini")]
    public Transform[] missionWaypoints;

    [Header("Visual Marker")]
    public GameObject visualExclamation;
    public GameObject visualCheckmark;

    private Vector3 baseScale;
    private Vector3 exclamationBaseLocalPos;
    private Vector3 checkmarkBaseScale;
    private bool initialized = false;

    void Awake()
    {
        baseScale = transform.localScale;
        if (visualExclamation != null) exclamationBaseLocalPos = visualExclamation.transform.localPosition;
        if (visualCheckmark != null) checkmarkBaseScale = visualCheckmark.transform.localScale;
        initialized = true;

        if (GetComponent<MissionVFXController>() == null)
            gameObject.AddComponent<MissionVFXController>();
    }

    void Start()
    {
        if (visualCheckmark != null) visualCheckmark.SetActive(false);
    }

    void OnEnable()
    {
        if (!initialized) return;
        StartCoroutine(PopScaleRoutine(transform, baseScale, 0.25f));
    }

    void Update()
    {
        if (visualExclamation != null && visualExclamation.activeSelf)
        {
            float bob = Mathf.Sin(Time.time * 4f) * 0.22f;
            visualExclamation.transform.localPosition = exclamationBaseLocalPos + new Vector3(0f, bob, 0f);
        }
    }

    public void PlaySuccessAnimation()
    {
        var vfx = GetComponent<MissionVFXController>();
        if (vfx != null) vfx.StopVFX();
        StartCoroutine(SuccessSequence());
    }

    IEnumerator SuccessSequence()
    {
        if (visualExclamation != null) visualExclamation.SetActive(false);
        if (visualCheckmark != null)
        {
            visualCheckmark.SetActive(true);
            yield return StartCoroutine(PopScaleRoutine(visualCheckmark.transform, checkmarkBaseScale, 0.25f));
        }

        yield return new WaitForSeconds(1.8f);

        gameObject.SetActive(false);
    }

    IEnumerator PopScaleRoutine(Transform target, Vector3 targetScale, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float mult = t < 0.6f ? Mathf.Lerp(0.2f, 1.25f, t / 0.6f) : Mathf.Lerp(1.25f, 1.0f, (t - 0.6f) / 0.4f);
            target.localScale = targetScale * mult;
            yield return null;
        }
        target.localScale = targetScale;
    }

    // Fungsi untuk mengembalikan tampilan ke tanda seru dan mematikan ceklis
    public void ResetMarker()
    {
        StopAllCoroutines();

        var vfx = GetComponent<MissionVFXController>();
        if (vfx != null) vfx.StopVFX();

        if (visualExclamation != null) visualExclamation.SetActive(true);
        if (visualCheckmark != null) visualCheckmark.SetActive(false);
    }
}