using UnityEngine;
using System.Collections;
using UnityEngine.Events;

public class TruckWaypoint : MonoBehaviour
{
    [Header("Rute & Pengaturan")]
    public Transform[] waypoints;
    public float baseMoveSpeed = 5f;
    public float waitAtDestination = 3f;

    [Header("Status Kecepatan (Diubah oleh Event)")]
    [Range(0.1f, 3f)]
    public float speedMultiplier = 1f;

    [Header("Audio")]
    public AudioSource engineAudio;

    [Header("Event Pemicu")]
    public UnityEvent onTruckFinished;

    [Header("VFX")]
    public ParticleSystem exhaustSmoke;

    [Header("Camera")]
    public CameraController cameraController;

    private float currentMoveSpeed;
    private Transform[] currentRoute;

    // TAMBAHAN: Variabel untuk mengecek apakah truk sedang di jalan
    [HideInInspector] public bool isDeliveryInProgress = false;

    void Start()
    {
        currentMoveSpeed = baseMoveSpeed * speedMultiplier;
        if (engineAudio != null) engineAudio.playOnAwake = false;
    }

    public float GetEstimatedTime(Transform[] targetWaypoints)
    {
        Transform[] routeToCheck = targetWaypoints;
        if (routeToCheck == null || routeToCheck.Length == 0) routeToCheck = waypoints;
        if (routeToCheck == null || routeToCheck.Length == 0) return 0f;

        float totalDistance = 0f;
        for (int i = 1; i < routeToCheck.Length; i++)
            totalDistance += Vector3.Distance(routeToCheck[i - 1].position, routeToCheck[i].position);

        float currentSpeed = baseMoveSpeed * speedMultiplier;
        return (totalDistance / currentSpeed) + waitAtDestination;
    }

    public void StartDelivery(Transform[] newWaypoints = null)
    {
        // TAMBAHAN: Jangan jalan kalau truk sedang dipakai
        if (isDeliveryInProgress) return;

        if (newWaypoints != null && newWaypoints.Length > 0) currentRoute = newWaypoints;
        else currentRoute = waypoints;

        if (currentRoute == null || currentRoute.Length == 0)
        {
            Debug.LogError("Rute truk kosong! Tidak ada waypoint.");
            return;
        }

        // TAMBAHAN: Set status jadi sibuk
        isDeliveryInProgress = true;

        gameObject.SetActive(true);
        transform.position = currentRoute[0].position;
        currentMoveSpeed = baseMoveSpeed * speedMultiplier;

        if (engineAudio != null) engineAudio.Play();
        if (exhaustSmoke != null) exhaustSmoke.Play();

        ResolveCameraController();
        if (cameraController != null) cameraController.FollowTarget(transform);

        StartCoroutine(MoveTruckRoutine());
    }

    IEnumerator MoveTruckRoutine()
    {
        for (int i = 0; i < currentRoute.Length; i++)
            yield return StartCoroutine(MoveToWaypoint(currentRoute[i]));

        Debug.Log("Truk sampai di desa. Menurunkan barang...");
        if (exhaustSmoke != null) exhaustSmoke.Stop();
        if (cameraController != null) cameraController.Shake(0.14f, 0.2f);
        yield return StartCoroutine(ArrivalPunchRoutine());
        yield return new WaitForSeconds(waitAtDestination);

        if (exhaustSmoke != null) exhaustSmoke.Play();
        for (int i = currentRoute.Length - 1; i >= 0; i--)
            yield return StartCoroutine(MoveToWaypoint(currentRoute[i]));

        Debug.Log("Truk sampai di kantor dan menghilang.");

        if (engineAudio != null) engineAudio.Stop();
        if (exhaustSmoke != null) exhaustSmoke.Stop();

        if (cameraController != null) cameraController.StopFollowing();

        onTruckFinished?.Invoke();
        gameObject.SetActive(false);

        // TAMBAHAN: Set status jadi tidak sibuk (bisa dipakai lagi)
        isDeliveryInProgress = false;
    }

    IEnumerator MoveToWaypoint(Transform targetWaypoint)
    {
        while (Vector3.Distance(transform.position, targetWaypoint.position) > 0.1f)
        {
            Vector3 direction = (targetWaypoint.position - transform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f);
            }
            transform.position = Vector3.MoveTowards(transform.position, targetWaypoint.position, currentMoveSpeed * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator ArrivalPunchRoutine()
    {
        Vector3 baseScale = transform.localScale;
        float duration = 0.22f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float squash = Mathf.Sin(t * Mathf.PI);
            transform.localScale = new Vector3(
                baseScale.x * (1f + 0.14f * squash),
                baseScale.y * (1f - 0.14f * squash),
                baseScale.z * (1f + 0.14f * squash));
            yield return null;
        }
        transform.localScale = baseScale;
    }

    void ResolveCameraController()
    {
        if (cameraController != null) return;
        if (Camera.main != null) cameraController = Camera.main.GetComponent<CameraController>();
        if (cameraController == null) cameraController = FindFirstObjectByType<CameraController>();
    }
}