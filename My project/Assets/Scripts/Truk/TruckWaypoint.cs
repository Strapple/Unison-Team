using UnityEngine;
using System.Collections;
using System.Collections.Generic;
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

    [Header("Visual Polish (Otomatis)")]
    public bool enableDynamicHeadlights = true;
    public bool enableRoadDustTrail = true;
    public bool enableSuspensionBounce = true;

    private float currentMoveSpeed;
    private Transform[] currentRoute;
    private readonly Queue<Transform[]> queuedRoutes = new Queue<Transform[]>();
    private bool isMovingOnRoad = false;
    private float lastBounceOffset = 0f;
    private float bouncePhase = 0f;

    public bool HasQueuedDelivery => queuedRoutes.Count > 0;
    public bool CanEnqueueDelivery => queuedRoutes.Count < 1;

    private Light headlightLeft;
    private Light headlightRight;
    private ParticleSystem roadDustPS;
    private ParticleSystem arrivalBurstPS;
    private bool polishBuilt = false;

    private static Texture2D cachedTruckDustTex;
    private static Material cachedTruckDustMat;
    private static Material cachedArrivalSparkMat;

    // TAMBAHAN: Variabel untuk mengecek apakah truk sedang di jalan
    [HideInInspector] public bool isDeliveryInProgress = false;

    void Start()
    {
        currentMoveSpeed = baseMoveSpeed * speedMultiplier;
        if (engineAudio != null) engineAudio.playOnAwake = false;
        EnsureTruckPolish();
    }

    void Update()
    {
        UpdateHeadlights();
        UpdateEnginePitch();
    }

    public float GetEstimatedTime(Transform[] targetWaypoints)
    {
        Transform[] routeToCheck = targetWaypoints;
        if (routeToCheck == null || routeToCheck.Length == 0) routeToCheck = waypoints;
        if (routeToCheck == null || routeToCheck.Length == 0) return 0f;

        float totalDistance = 0f;
        for (int i = 1; i < routeToCheck.Length; i++)
            totalDistance += Vector3.Distance(routeToCheck[i - 1].position, routeToCheck[i].position);

        float currentSpeed = GetEffectiveMoveSpeed();
        return (totalDistance / Mathf.Max(0.1f, currentSpeed)) + GetEffectiveWaitDuration();
    }

    public float GetEffectiveMoveSpeed()
    {
        float effectiveWeather = speedMultiplier;
        float upgradeSpeed = 1f;

        if (PoskoUpgradeSystem.Instance != null)
        {
            upgradeSpeed = PoskoUpgradeSystem.Instance.GetTruckSpeedMultiplier();
            if (effectiveWeather < 1f)
            {
                float mitigation = PoskoUpgradeSystem.Instance.GetWeatherSlowdownMitigation();
                effectiveWeather = Mathf.Lerp(effectiveWeather, 1f, Mathf.Clamp01(mitigation));
            }
        }

        return Mathf.Max(0.5f, baseMoveSpeed * effectiveWeather * upgradeSpeed);
    }

    public float GetEffectiveWaitDuration()
    {
        float upgradeWait = PoskoUpgradeSystem.Instance != null ? PoskoUpgradeSystem.Instance.GetUnloadWaitMultiplier() : 1f;
        float trustWait = GameManager.Instance != null ? GameManager.Instance.GetTrustUnloadSpeedMultiplier() : 1f;
        return Mathf.Max(0.6f, waitAtDestination * upgradeWait * trustWait);
    }

    public bool EnqueueDelivery(Transform[] nextWaypoints)
    {
        if (!isDeliveryInProgress || !CanEnqueueDelivery) return false;
        Transform[] route = (nextWaypoints != null && nextWaypoints.Length > 0) ? nextWaypoints : waypoints;
        if (route == null || route.Length == 0) return false;
        queuedRoutes.Enqueue(route);
        return true;
    }

    public void StartDelivery(Transform[] newWaypoints = null)
    {
        // Jika truk sedang dipakai, masukkan ke antrean jika tersedia
        if (isDeliveryInProgress)
        {
            EnqueueDelivery(newWaypoints);
            return;
        }

        if (newWaypoints != null && newWaypoints.Length > 0) currentRoute = newWaypoints;
        else currentRoute = waypoints;

        if (currentRoute == null || currentRoute.Length == 0)
        {
            Debug.LogError("Rute truk kosong! Tidak ada waypoint.");
            return;
        }

        // TAMBAHAN: Set status jadi sibuk
        isDeliveryInProgress = true;
        lastBounceOffset = 0f;

        gameObject.SetActive(true);
        EnsureTruckPolish();
        transform.position = currentRoute[0].position;
        currentMoveSpeed = GetEffectiveMoveSpeed();

        if (engineAudio != null) engineAudio.Play();
        if (exhaustSmoke != null) exhaustSmoke.Play();
        SetRoadDustActive(true);

        ResolveCameraController();
        if (cameraController != null) cameraController.FollowTarget(transform);

        StartCoroutine(MoveTruckRoutine());
    }

    IEnumerator MoveTruckRoutine()
    {
        while (true)
        {
            currentMoveSpeed = GetEffectiveMoveSpeed();
            isMovingOnRoad = true;
            for (int i = 0; i < currentRoute.Length; i++)
                yield return StartCoroutine(MoveToWaypoint(currentRoute[i]));

            ClearSuspensionBounce();
            isMovingOnRoad = false;
            SetRoadDustActive(false);

            Debug.Log("Truk sampai di desa. Menurunkan barang...");
            if (exhaustSmoke != null) exhaustSmoke.Stop();
            if (cameraController != null) cameraController.Shake(0.14f, 0.2f);
            if (arrivalBurstPS != null) arrivalBurstPS.Emit(18);
            yield return StartCoroutine(ArrivalPunchRoutine());
            yield return new WaitForSeconds(GetEffectiveWaitDuration());

            if (exhaustSmoke != null) exhaustSmoke.Play();
            SetRoadDustActive(true);
            isMovingOnRoad = true;
            for (int i = currentRoute.Length - 1; i >= 0; i--)
                yield return StartCoroutine(MoveToWaypoint(currentRoute[i]));

            ClearSuspensionBounce();
            isMovingOnRoad = false;
            SetRoadDustActive(false);

            // Jika ada pengiriman di antrean, langsung berangkat lagi tanpa jeda
            if (queuedRoutes.Count > 0)
            {
                currentRoute = queuedRoutes.Dequeue();
                transform.position = currentRoute[0].position;
                if (exhaustSmoke != null) exhaustSmoke.Play();
                SetRoadDustActive(true);
                FloatingFeedback.SpawnScreenText("TRUK LANJUT KE ANTREAN!", new Color(0.98f, 0.86f, 0.36f), new Vector2(0f, 95f), 30);
                continue;
            }

            break;
        }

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
        while (Vector3.Distance(GetBasePosition(), targetWaypoint.position) > 0.1f)
        {
            ClearSuspensionBounce();

            Vector3 direction = (targetWaypoint.position - transform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 6f);
            }
            transform.position = Vector3.MoveTowards(transform.position, targetWaypoint.position, currentMoveSpeed * Time.deltaTime);

            if (enableSuspensionBounce)
            {
                bouncePhase += Time.deltaTime * Mathf.Clamp(currentMoveSpeed * 3.2f, 8f, 22f);
                lastBounceOffset = Mathf.Abs(Mathf.Sin(bouncePhase)) * 0.045f;
                transform.position += Vector3.up * lastBounceOffset;
            }

            yield return null;
        }
        ClearSuspensionBounce();
    }

    Vector3 GetBasePosition()
    {
        return transform.position - Vector3.up * lastBounceOffset;
    }

    void ClearSuspensionBounce()
    {
        if (lastBounceOffset != 0f)
        {
            transform.position -= Vector3.up * lastBounceOffset;
            lastBounceOffset = 0f;
        }
    }

    void EnsureTruckPolish()
    {
        if (polishBuilt) return;
        polishBuilt = true;

        // 1. Lampu depan truk (otomatis nyala saat senja/malam atau hujan)
        if (enableDynamicHeadlights)
        {
            headlightLeft = CreateHeadlight("TruckHeadlight_L", new Vector3(-0.35f, 0.55f, 0.95f));
            headlightRight = CreateHeadlight("TruckHeadlight_R", new Vector3(0.35f, 0.55f, 0.95f));
        }

        // 2. Debu ban / cipratan air di belakang truk
        if (enableRoadDustTrail)
        {
            GameObject dustObj = new GameObject("TruckRoadDustVFX");
            dustObj.transform.SetParent(transform, false);
            dustObj.transform.localPosition = new Vector3(0f, 0.12f, -1.0f);

            roadDustPS = dustObj.AddComponent<ParticleSystem>();
            roadDustPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = roadDustPS.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.38f, 0.78f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.72f, 0.62f, 0.48f, 0.45f);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 45;

            var emit = roadDustPS.emission;
            emit.enabled = true;
            emit.rateOverTime = 16f;

            var shape = roadDustPS.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.75f, 0.12f, 0.2f);

            var sizeLife = roadDustPS.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(0.5f, 1.2f),
                new Keyframe(1f, 1.65f)
            ));

            var colLife = roadDustPS.colorOverLifetime;
            colLife.enabled = true;
            Gradient dg = new Gradient();
            dg.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.2f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = new ParticleSystem.MinMaxGradient(dg);

            var rend = dustObj.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                rend.sharedMaterial = GetTruckDustMaterial();
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // 3. Efek percikan hangat saat truk tiba mengantar bantuan
        GameObject burstObj = new GameObject("TruckArrivalBurstVFX");
        burstObj.transform.SetParent(transform, false);
        burstObj.transform.localPosition = new Vector3(0f, 0.6f, 0f);

        arrivalBurstPS = burstObj.AddComponent<ParticleSystem>();
        arrivalBurstPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var bMain = arrivalBurstPS.main;
        bMain.playOnAwake = false;
        bMain.loop = false;
        bMain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        bMain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
        bMain.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        bMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.9f, 0.45f, 1f),
            new Color(0.55f, 0.95f, 0.55f, 1f)
        );
        bMain.gravityModifier = 0.35f;
        bMain.simulationSpace = ParticleSystemSimulationSpace.World;
        bMain.maxParticles = 30;

        var bEmit = arrivalBurstPS.emission;
        bEmit.enabled = true;
        bEmit.rateOverTime = 0f;

        var bShape = arrivalBurstPS.shape;
        bShape.enabled = true;
        bShape.shapeType = ParticleSystemShapeType.Hemisphere;
        bShape.radius = 0.6f;

        var bCol = arrivalBurstPS.colorOverLifetime;
        bCol.enabled = true;
        Gradient bg = new Gradient();
        bg.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) }
        );
        bCol.color = new ParticleSystem.MinMaxGradient(bg);

        var bRend = burstObj.GetComponent<ParticleSystemRenderer>();
        if (bRend != null)
        {
            bRend.sharedMaterial = GetArrivalSparkMaterial();
            bRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    Light CreateHeadlight(string lightName, Vector3 localPos)
    {
        GameObject obj = new GameObject(lightName);
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

        Light l = obj.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = new Color(1f, 0.93f, 0.72f);
        l.spotAngle = 58f;
        l.range = 10f;
        l.intensity = 0f;
        return l;
    }

    void UpdateHeadlights()
    {
        if (!enableDynamicHeadlights || (headlightLeft == null && headlightRight == null)) return;

        bool shouldBeOn = isDeliveryInProgress
            && WorldAtmosphereController.Instance != null
            && WorldAtmosphereController.Instance.IsLowLight;

        float targetIntensity = shouldBeOn ? 4.8f : 0f;
        float rate = Time.deltaTime * 6f;

        if (headlightLeft != null)
            headlightLeft.intensity = Mathf.MoveTowards(headlightLeft.intensity, targetIntensity, rate);
        if (headlightRight != null)
            headlightRight.intensity = Mathf.MoveTowards(headlightRight.intensity, targetIntensity, rate);
    }

    void UpdateEnginePitch()
    {
        if (engineAudio == null || !engineAudio.isPlaying) return;
        float targetPitch = isMovingOnRoad
            ? Mathf.Clamp(0.95f + currentMoveSpeed * 0.028f, 0.92f, 1.32f)
            : 0.84f;
        engineAudio.pitch = Mathf.Lerp(engineAudio.pitch, targetPitch, Time.deltaTime * 5f);
    }

    void SetRoadDustActive(bool active)
    {
        if (roadDustPS == null) return;
        if (active)
        {
            bool isRaining = WorldAtmosphereController.Instance != null
                && WorldAtmosphereController.Instance.CurrentWeather == WorldAtmosphereController.WeatherState.Rain;
            var main = roadDustPS.main;
            main.startColor = isRaining
                ? new Color(0.75f, 0.86f, 0.95f, 0.42f)
                : new Color(0.72f, 0.62f, 0.48f, 0.45f);
            if (!roadDustPS.isPlaying) roadDustPS.Play();
        }
        else
        {
            if (roadDustPS.isPlaying) roadDustPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    static Texture2D GetTruckDustTexture()
    {
        if (cachedTruckDustTex != null) return cachedTruckDustTex;
        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, r)));
            }
        }
        tex.Apply();
        cachedTruckDustTex = tex;
        return cachedTruckDustTex;
    }

    static Material CreateTruckParticleMat(bool additive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.color = Color.white;
        Texture2D tex = GetTruckDustTexture();
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) mat.EnableKeyword("_BLENDMODE_ADD");
        return mat;
    }

    static Material GetTruckDustMaterial()
    {
        if (cachedTruckDustMat == null) cachedTruckDustMat = CreateTruckParticleMat(false);
        return cachedTruckDustMat;
    }

    static Material GetArrivalSparkMaterial()
    {
        if (cachedArrivalSparkMat == null) cachedArrivalSparkMat = CreateTruckParticleMat(true);
        return cachedArrivalSparkMat;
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