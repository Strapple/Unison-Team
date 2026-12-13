using UnityEngine;

/// <summary>
/// Drives the Cozy Analog Clock hands on TopBar/Cozy_ClockCircle directly from TimeManager.
/// Rotates both hour and minute hands smoothly and accurately clockwise in real time.
/// </summary>
public class CozyAnalogClock : MonoBehaviour
{
    public RectTransform hourHand;
    public RectTransform minuteHand;

    [Tooltip("Smoothing speed for clock hand rotation (smoothly sweeps on ResetTime too).")]
    public float smoothSpeed = 10f;

    private float currentHourAngle = -30f;   // 1:00 default
    private float currentMinuteAngle = 0f;   // :00 default
    private bool initialized = false;

    private void OnEnable()
    {
        SyncImmediately();
    }

    private void Start()
    {
        SyncImmediately();
    }

    private void SyncImmediately()
    {
        GetTargetAngles(out currentHourAngle, out currentMinuteAngle);
        ApplyAngles();
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) SyncImmediately();

        GetTargetAngles(out float targetHour, out float targetMin);

        float t = Mathf.Clamp01(Time.deltaTime * smoothSpeed);
        currentHourAngle = Mathf.LerpAngle(currentHourAngle, targetHour, t);
        currentMinuteAngle = Mathf.LerpAngle(currentMinuteAngle, targetMin, t);
        ApplyAngles();
    }

    private void GetTargetAngles(out float hourAngle, out float minuteAngle)
    {
        if (TimeManager.Instance != null)
        {
            float exactHour = TimeManager.Instance.ExactHour12;   // 0..12
            float exactMin = TimeManager.Instance.ExactMinutes;   // 0..60
            // Clockwise in Unity UI is negative Z rotation (0 deg = 12 o'clock)
            hourAngle = -(exactHour % 12f) * 30f;
            minuteAngle = -(exactMin % 60f) * 6f;
        }
        else
        {
            hourAngle = -30f;  // 1:00 PM default
            minuteAngle = 0f;
        }
    }

    private void ApplyAngles()
    {
        if (hourHand != null)
            hourHand.localRotation = Quaternion.Euler(0f, 0f, currentHourAngle);
        if (minuteHand != null)
            minuteHand.localRotation = Quaternion.Euler(0f, 0f, currentMinuteAngle);
    }
}
