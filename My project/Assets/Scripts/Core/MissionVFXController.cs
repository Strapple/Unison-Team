using System.Collections.Generic;
using UnityEngine;

public class MissionVFXController : MonoBehaviour
{
    public enum DisasterVFXType
    {
        AutoDetect,
        None,
        Banjir,
        GempaBumi,
        PlnMati,
        Longsor,
        Keracunan
    }

    [Header("Tipe Efek Misi")]
    public DisasterVFXType vfxType = DisasterVFXType.AutoDetect;

    [Header("Gempa Bumi (Camera Shake & Retakan)")]
    public float quakeShakeIntensity = 0.45f;
    public float quakeShakeDuration = 0.9f;
    public bool enableAftershocks = true;
    public float aftershockIntervalMin = 7f;
    public float aftershockIntervalMax = 12f;

    [Header("Banjir (Genangan Air, Hujan & Puing)")]
    public int puddleCount = 7;
    public float puddleRadiusRange = 4.4f;

    [Header("Longsor (Batu & Tanah Bergelinding)")]
    public int boulderCount = 8;
    public float landslideDistance = 10.5f;
    public float landslideSpeed = 4.5f;
    public Color boulderColor = new Color(0.42f, 0.28f, 0.17f, 1f);

    [Header("PLN Mati (Konsleting & Percikan Listrik)")]
    public float flickerMaxIntensity = 7f;
    public float flickerRange = 11f;

    [Header("Keracunan (Kabut Gas Beracun)")]
    public ParticleSystem referenceTruckSmoke;

    private QuestMarker questMarker;
    private DisasterVFXType resolvedType = DisasterVFXType.None;
    private bool vfxBuilt = false;

    private GameObject vfxRoot;
    private readonly List<ParticleSystem> managedParticles = new List<ParticleSystem>();

    // Banjir
    private struct WaterPoolAnim
    {
        public Transform tr;
        public Vector3 basePos;
        public Vector3 baseScale;
        public float phase;
        public float speed;
    }
    private struct FloatingDebris
    {
        public Transform tr;
        public Vector3 basePos;
        public Quaternion baseRot;
        public float phase;
        public float bobSpeed;
        public float bobAmp;
        public float rockAmp;
    }
    private readonly List<WaterPoolAnim> floodPools = new List<WaterPoolAnim>();
    private readonly List<FloatingDebris> floodDebris = new List<FloatingDebris>();

    // Gempa Bumi
    private struct QuakeRubble
    {
        public Transform tr;
        public Vector3 basePos;
        public float phase;
    }
    private readonly List<QuakeRubble> quakeRubbles = new List<QuakeRubble>();
    private ParticleSystem quakeDustBurstPS;
    private float aftershockTimer = 0f;
    private float rubbleShakeTimer = 0f;

    // PLN Mati
    private Light flickerLight;
    private Transform sparkCoreTransform;
    private Renderer flickerBulbRenderer;
    private ParticleSystem electricSparksPS;
    private float flickerTimer = 0f;
    private int sputterPulsesRemaining = 0;
    private bool flickerOn = false;

    // Longsor
    private struct RollingBoulder
    {
        public Transform tr;
        public float progress;
        public float speed;
        public float lateralOffset;
        public float radius;
        public float bounceFreq;
        public float bounceHeight;
        public Vector3 spinAxis;
    }
    private readonly List<RollingBoulder> boulders = new List<RollingBoulder>();
    private Vector3 uphillDir = new Vector3(0f, 0f, 1f);

    // Keracunan
    private Light toxicGlowLight;
    private float toxicPulsePhase = 0f;

    private Material instanceDirtMat;
    private Material instanceDarkDirtMat;

    // Cached procedural assets (shared across instances)
    private static Material cachedWaterMat;
    private static Material cachedDeepWaterMat;
    private static Material cachedWoodMat;
    private static Material cachedCrackMat;
    private static Material cachedToxicSludgeMat;
    private static Material cachedSparkCoreMat;
    private static Material cachedSoftSmokeMat;
    private static Material cachedDustMat;
    private static Material cachedToxicGasMat;
    private static Material cachedRippleMat;
    private static Material cachedRainMat;
    private static Material cachedSparkParticleMat;

    private static Texture2D cachedSoftCloudTex;
    private static Texture2D cachedRippleTex;
    private static Texture2D cachedStreakTex;
    private static Mesh cachedOrganicPuddleMesh;
    private static Mesh cachedRockMeshA;
    private static Mesh cachedRockMeshB;
    private static Mesh cachedCrackMesh;

    void OnValidate()
    {
        if (instanceDirtMat != null)
            ApplyDirtColor(instanceDirtMat, boulderColor);
        if (instanceDarkDirtMat != null)
            ApplyDirtColor(instanceDarkDirtMat, boulderColor * 0.72f);
    }

    void Awake()
    {
        questMarker = GetComponent<QuestMarker>();
    }

    void OnEnable()
    {
        resolvedType = ResolveVFXType();
        if (resolvedType == DisasterVFXType.None) return;

        if (!vfxBuilt)
        {
            BuildVFX();
            vfxBuilt = true;
        }

        if (vfxRoot != null) vfxRoot.SetActive(true);

        for (int i = 0; i < managedParticles.Count; i++)
        {
            if (managedParticles[i] != null)
                managedParticles[i].Play();
        }

        if (resolvedType == DisasterVFXType.GempaBumi)
        {
            TriggerEarthquakeShake(quakeShakeIntensity, quakeShakeDuration, true);
            aftershockTimer = Random.Range(aftershockIntervalMin, aftershockIntervalMax);
        }
        else if (resolvedType == DisasterVFXType.PlnMati)
        {
            flickerTimer = 0.05f;
            sputterPulsesRemaining = Random.Range(2, 5);
            flickerOn = false;
        }
    }

    void OnDisable()
    {
        StopVFX();
    }

    public void StopVFX()
    {
        for (int i = 0; i < managedParticles.Count; i++)
        {
            if (managedParticles[i] != null)
                managedParticles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (electricSparksPS != null)
            electricSparksPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (quakeDustBurstPS != null)
            quakeDustBurstPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (vfxRoot != null) vfxRoot.SetActive(false);
    }

    void Update()
    {
        if (vfxRoot == null || !vfxRoot.activeSelf) return;

        switch (resolvedType)
        {
            case DisasterVFXType.Banjir:
                UpdateBanjir();
                break;
            case DisasterVFXType.GempaBumi:
                UpdateGempaBumi();
                break;
            case DisasterVFXType.PlnMati:
                UpdatePlnFlicker();
                break;
            case DisasterVFXType.Longsor:
                UpdateLongsor();
                break;
            case DisasterVFXType.Keracunan:
                UpdateKeracunan();
                break;
        }
    }

    DisasterVFXType ResolveVFXType()
    {
        if (vfxType != DisasterVFXType.AutoDetect) return vfxType;
        if (questMarker == null || questMarker.missionToComplete == null) return DisasterVFXType.None;

        string title = questMarker.missionToComplete.missionTitle.ToLowerInvariant();
        if (title.Contains("banjir")) return DisasterVFXType.Banjir;
        if (title.Contains("gempa")) return DisasterVFXType.GempaBumi;
        if (title.Contains("pln") || title.Contains("listrik") || title.Contains("mati")) return DisasterVFXType.PlnMati;
        if (title.Contains("longsor") || title.Contains("pemulihan") || title.Contains("jembatan")) return DisasterVFXType.Longsor;
        if (title.Contains("racun") || title.Contains("keracunan")) return DisasterVFXType.Keracunan;

        return DisasterVFXType.None;
    }

    void BuildVFX()
    {
        managedParticles.Clear();
        vfxRoot = new GameObject("MissionVFX_" + resolvedType);
        vfxRoot.transform.SetParent(transform, false);
        vfxRoot.transform.localPosition = Vector3.zero;

        switch (resolvedType)
        {
            case DisasterVFXType.Banjir:
                BuildBanjir();
                break;
            case DisasterVFXType.GempaBumi:
                BuildGempaBumi();
                break;
            case DisasterVFXType.PlnMati:
                BuildPlnFlicker();
                break;
            case DisasterVFXType.Longsor:
                BuildLongsor();
                break;
            case DisasterVFXType.Keracunan:
                BuildKeracunan();
                break;
        }
    }

    // =========================================================================
    // 1. BANJIR: Genangan organik keruh + riak air + hujan deras + puing mengapung
    // =========================================================================
    void BuildBanjir()
    {
        floodPools.Clear();
        floodDebris.Clear();

        Material waterMat = GetWaterMaterial();
        Material deepWaterMat = GetDeepWaterMaterial();
        Material woodMat = GetWoodMaterial();
        Mesh puddleMesh = GetOrganicPuddleMesh();

        // Genangan utama lebih besar & keruh di tengah
        int totalPools = Mathf.Max(4, puddleCount);
        for (int i = 0; i < totalPools; i++)
        {
            bool isCenter = (i == 0);
            float angle = (i * (360f / Mathf.Max(1, totalPools - 1))) * Mathf.Deg2Rad + Random.Range(-0.3f, 0.3f);
            float dist = isCenter ? 0.25f : Random.Range(1.2f, puddleRadiusRange);
            Vector3 worldPos = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            worldPos.y = GetGroundY(worldPos) + (isCenter ? 0.045f : 0.035f + i * 0.002f);

            GameObject puddle = CreateMeshObject($"GenanganBanjir_{i}", puddleMesh, isCenter ? deepWaterMat : waterMat, vfxRoot.transform, true);
            puddle.transform.position = worldPos;
            puddle.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            float sx = isCenter ? Random.Range(3.2f, 4.1f) : Random.Range(1.6f, 3.1f);
            float sz = sx * Random.Range(0.75f, 1.2f);
            Vector3 scale = new Vector3(sx, 1f, sz);
            puddle.transform.localScale = scale;

            floodPools.Add(new WaterPoolAnim
            {
                tr = puddle.transform,
                basePos = worldPos,
                baseScale = scale,
                phase = Random.Range(0f, Mathf.PI * 2f),
                speed = Random.Range(1.2f, 2.1f)
            });
        }

        // Puing kayu / ranting mengapung di permukaan banjir
        int debrisCount = 5;
        for (int i = 0; i < debrisCount; i++)
        {
            float angle = (i * (360f / debrisCount) + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
            float dist = Random.Range(0.7f, puddleRadiusRange * 0.72f);
            Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            pos.y = GetGroundY(pos) + 0.07f;

            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = $"PuingBanjir_{i}";
            DestroyCollider(plank);
            plank.transform.SetParent(vfxRoot.transform, true);
            plank.transform.position = pos;
            Quaternion rot = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-6f, 6f));
            plank.transform.rotation = rot;
            plank.transform.localScale = new Vector3(Random.Range(0.45f, 0.95f), Random.Range(0.06f, 0.11f), Random.Range(0.14f, 0.28f));

            Renderer r = plank.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = woodMat;

            floodDebris.Add(new FloatingDebris
            {
                tr = plank.transform,
                basePos = pos,
                baseRot = rot,
                phase = Random.Range(0f, Mathf.PI * 2f),
                bobSpeed = Random.Range(2.0f, 3.2f),
                bobAmp = Random.Range(0.025f, 0.05f),
                rockAmp = Random.Range(4f, 8f)
            });
        }

        // Riak air melingkar di permukaan genangan
        Vector3 centerGround = transform.position;
        centerGround.y = GetGroundY(centerGround) + 0.065f;

        ParticleSystem ripplePS = CreateBaseParticleSystem("RiakAirBanjir", centerGround, GetRippleMaterial());
        var rMain = ripplePS.main;
        rMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.35f);
        rMain.startSpeed = 0f;
        rMain.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        rMain.startColor = new Color(0.78f, 0.9f, 0.96f, 0.55f);
        rMain.maxParticles = 35;

        var rEmission = ripplePS.emission;
        rEmission.rateOverTime = 14f;

        var rShape = ripplePS.shape;
        rShape.shapeType = ParticleSystemShapeType.Circle;
        rShape.radius = puddleRadiusRange * 0.85f;
        rShape.rotation = new Vector3(-90f, 0f, 0f);

        var rSize = ripplePS.sizeOverLifetime;
        rSize.enabled = true;
        rSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.2f),
            new Keyframe(1f, 1.25f)
        ));

        var rCol = ripplePS.colorOverLifetime;
        rCol.enabled = true;
        rCol.color = BuildAlphaFadeGradient(new Color(0.82f, 0.92f, 0.98f), 0f, 0.55f, 0.2f, 0f);

        var rRend = ripplePS.GetComponent<ParticleSystemRenderer>();
        if (rRend != null)
        {
            rRend.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        }
        managedParticles.Add(ripplePS);

        // Hujan deras lokal di atas area banjir
        Vector3 rainPos = centerGround + new Vector3(0f, 8.5f, 0f);
        ParticleSystem rainPS = CreateBaseParticleSystem("HujanBanjir", rainPos, GetRainMaterial());
        var rainMain = rainPS.main;
        rainMain.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.72f);
        rainMain.startSpeed = new ParticleSystem.MinMaxCurve(13f, 16.5f);
        rainMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
        rainMain.startColor = new Color(0.78f, 0.88f, 0.98f, 0.52f);
        rainMain.maxParticles = 140;

        var rainEmission = rainPS.emission;
        rainEmission.rateOverTime = 85f;

        var rainShape = rainPS.shape;
        rainShape.shapeType = ParticleSystemShapeType.Box;
        rainShape.scale = new Vector3(puddleRadiusRange * 1.9f, 0.5f, puddleRadiusRange * 1.9f);
        rainPS.transform.rotation = Quaternion.Euler(98f, 18f, 0f); // Sedikit miring terbawa angin

        var rainRend = rainPS.GetComponent<ParticleSystemRenderer>();
        if (rainRend != null)
        {
            rainRend.renderMode = ParticleSystemRenderMode.Stretch;
            rainRend.lengthScale = 5.5f;
            rainRend.velocityScale = 0.08f;
        }
        managedParticles.Add(rainPS);

        // Kabut / cipratan hujan tipis di permukaan air
        ParticleSystem mistPS = CreateBaseParticleSystem("KabutHujanBanjir", centerGround + Vector3.up * 0.25f, GetSoftSmokeMaterial());
        var mMain = mistPS.main;
        mMain.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
        mMain.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
        mMain.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
        mMain.startColor = new Color(0.72f, 0.82f, 0.88f, 0.16f);
        mMain.gravityModifier = -0.02f;
        mMain.maxParticles = 30;

        var mEmission = mistPS.emission;
        mEmission.rateOverTime = 10f;

        var mShape = mistPS.shape;
        mShape.shapeType = ParticleSystemShapeType.Circle;
        mShape.radius = puddleRadiusRange * 0.85f;
        mShape.rotation = new Vector3(-90f, 0f, 0f);

        var mCol = mistPS.colorOverLifetime;
        mCol.enabled = true;
        mCol.color = BuildAlphaFadeGradient(new Color(0.75f, 0.84f, 0.9f), 0f, 0.16f, 0.35f, 0f);
        managedParticles.Add(mistPS);
    }

    void UpdateBanjir()
    {
        float t = Time.time;

        for (int i = 0; i < floodPools.Count; i++)
        {
            WaterPoolAnim p = floodPools[i];
            if (p.tr == null) continue;

            float wave = Mathf.Sin(t * p.speed + p.phase);
            p.tr.position = p.basePos + new Vector3(0f, wave * 0.012f, 0f);
            float scalePulse = 1f + wave * 0.035f;
            p.tr.localScale = new Vector3(p.baseScale.x * scalePulse, p.baseScale.y, p.baseScale.z * (2f - scalePulse));
        }

        for (int i = 0; i < floodDebris.Count; i++)
        {
            FloatingDebris d = floodDebris[i];
            if (d.tr == null) continue;

            float bob = Mathf.Sin(t * d.bobSpeed + d.phase);
            float rock = Mathf.Cos(t * (d.bobSpeed * 0.8f) + d.phase);
            d.tr.position = d.basePos + new Vector3(rock * 0.04f, bob * d.bobAmp, bob * 0.03f);
            d.tr.rotation = d.baseRot * Quaternion.Euler(bob * d.rockAmp, rock * 3f, rock * d.rockAmp);
        }
    }

    // =========================================================================
    // 2. GEMPA BUMI: Retakan tanah + puing bergetar + debu seismik + gempa susulan
    // =========================================================================
    void BuildGempaBumi()
    {
        quakeRubbles.Clear();
        Material crackMat = GetCrackMaterial();
        Material dirtMat = GetDirtMaterial();
        Material darkDirtMat = GetDarkDirtMaterial();
        Mesh crackMesh = GetCrackMesh();
        Mesh rockA = GetRockMeshA();
        Mesh rockB = GetRockMeshB();

        Vector3 center = transform.position;

        // 5 retakan tanah menjalar dari pusat gempa
        int crackCount = 5;
        for (int i = 0; i < crackCount; i++)
        {
            float angleDeg = i * (360f / crackCount) + Random.Range(-22f, 22f);
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * Random.Range(0.45f, 1.1f);
            Vector3 pos = center + offset;
            pos.y = GetGroundY(pos) + 0.04f;

            GameObject crack = CreateMeshObject($"RetakanGempa_{i}", crackMesh, crackMat, vfxRoot.transform, true);
            crack.transform.position = pos;
            crack.transform.rotation = Quaternion.Euler(0f, -angleDeg + 90f, 0f);
            crack.transform.localScale = new Vector3(Random.Range(0.85f, 1.35f), 1f, Random.Range(2.4f, 3.8f));
        }

        // Puing batu berserakan di sekitar retakan yang ikut bergetar saat gempa
        int rubbleCount = 9;
        for (int i = 0; i < rubbleCount; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(0.8f, 3.8f);
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            float radius = Random.Range(0.16f, 0.38f);
            pos.y = GetGroundY(pos) + radius * 0.35f;

            GameObject rock = CreateMeshObject($"PuingGempa_{i}", (i % 2 == 0) ? rockA : rockB, (i % 3 == 0) ? darkDirtMat : dirtMat, vfxRoot.transform, true);
            rock.transform.position = pos;
            rock.transform.rotation = Random.rotation;
            rock.transform.localScale = new Vector3(radius * Random.Range(0.9f, 1.4f), radius * Random.Range(0.6f, 1.0f), radius * Random.Range(0.9f, 1.3f));

            quakeRubbles.Add(new QuakeRubble
            {
                tr = rock.transform,
                basePos = pos,
                phase = Random.Range(0f, 100f)
            });
        }

        // Debu seismik tipis yang terus naik dari retakan
        Vector3 groundCenter = new Vector3(center.x, GetGroundY(center) + 0.15f, center.z);
        ParticleSystem ambientDust = CreateBaseParticleSystem("DebuGempa", groundCenter, GetDustMaterial());
        var dMain = ambientDust.main;
        dMain.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
        dMain.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.65f);
        dMain.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.3f);
        dMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        dMain.startColor = new Color(0.66f, 0.58f, 0.48f, 0.34f);
        dMain.gravityModifier = -0.04f;
        dMain.maxParticles = 45;

        var dEmit = ambientDust.emission;
        dEmit.rateOverTime = 8f;

        var dShape = ambientDust.shape;
        dShape.shapeType = ParticleSystemShapeType.Circle;
        dShape.radius = 2.8f;
        dShape.rotation = new Vector3(-90f, 0f, 0f);

        var dSize = ambientDust.sizeOverLifetime;
        dSize.enabled = true;
        dSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(0.45f, 1.15f),
            new Keyframe(1f, 1.6f)
        ));

        var dCol = ambientDust.colorOverLifetime;
        dCol.enabled = true;
        dCol.color = BuildAlphaFadeGradient(new Color(0.68f, 0.6f, 0.5f), 0f, 0.32f, 0.25f, 0f);
        managedParticles.Add(ambientDust);

        // Ledakan debu saat gempa awal & tiap gempa susulan
        quakeDustBurstPS = CreateBaseParticleSystem("DebuSusulanGempa", groundCenter + Vector3.up * 0.1f, GetDustMaterial());
        var bMain = quakeDustBurstPS.main;
        bMain.loop = false;
        bMain.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        bMain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
        bMain.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        bMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        bMain.startColor = new Color(0.62f, 0.53f, 0.43f, 0.45f);
        bMain.gravityModifier = -0.02f;
        bMain.maxParticles = 40;

        var bEmit = quakeDustBurstPS.emission;
        bEmit.rateOverTime = 0f;

        var bShape = quakeDustBurstPS.shape;
        bShape.shapeType = ParticleSystemShapeType.Hemisphere;
        bShape.radius = 2.4f;

        var bCol = quakeDustBurstPS.colorOverLifetime;
        bCol.enabled = true;
        bCol.color = BuildAlphaFadeGradient(new Color(0.64f, 0.55f, 0.45f), 0f, 0.45f, 0.2f, 0f);
    }

    void UpdateGempaBumi()
    {
        // Getaran puing selama gempa / gempa susulan berlangsung
        if (rubbleShakeTimer > 0f)
        {
            rubbleShakeTimer -= Time.deltaTime;
            float amp = Mathf.Clamp01(rubbleShakeTimer) * 0.08f;
            for (int i = 0; i < quakeRubbles.Count; i++)
            {
                QuakeRubble r = quakeRubbles[i];
                if (r.tr == null) continue;
                Vector3 jitter = new Vector3(
                    Mathf.Sin(Time.time * 42f + r.phase) * amp,
                    Mathf.Abs(Mathf.Cos(Time.time * 36f + r.phase)) * amp * 0.8f,
                    Mathf.Cos(Time.time * 45f + r.phase) * amp
                );
                r.tr.position = r.basePos + jitter;
            }
            if (rubbleShakeTimer <= 0f)
            {
                for (int i = 0; i < quakeRubbles.Count; i++)
                {
                    if (quakeRubbles[i].tr != null)
                        quakeRubbles[i].tr.position = quakeRubbles[i].basePos;
                }
            }
        }

        if (!enableAftershocks) return;

        aftershockTimer -= Time.deltaTime;
        if (aftershockTimer <= 0f)
        {
            aftershockTimer = Random.Range(aftershockIntervalMin, aftershockIntervalMax);
            TriggerEarthquakeShake(quakeShakeIntensity * 0.45f, quakeShakeDuration * 0.55f, false);
        }
    }

    void TriggerEarthquakeShake(float intensity, float duration, bool isInitial)
    {
        rubbleShakeTimer = Mathf.Max(rubbleShakeTimer, duration + 0.35f);

        if (quakeDustBurstPS != null)
        {
            quakeDustBurstPS.Emit(isInitial ? 22 : 12);
        }

        CameraController camCtrl = FindFirstObjectByType<CameraController>();
        if (camCtrl != null)
        {
            camCtrl.Shake(intensity, duration);
        }
    }

    // =========================================================================
    // 3. PLN MATI: Konsleting berkedip tidak beraturan + percikan api listrik + asap gelap
    // =========================================================================
    void BuildPlnFlicker()
    {
        Vector3 sparkPos = new Vector3(0f, 2.15f, 0f);

        GameObject lightObj = new GameObject("PLN_ShortCircuitLight");
        lightObj.transform.SetParent(vfxRoot.transform, false);
        lightObj.transform.localPosition = sparkPos;

        flickerLight = lightObj.AddComponent<Light>();
        flickerLight.type = LightType.Point;
        flickerLight.color = new Color(0.75f, 0.9f, 1f);
        flickerLight.intensity = 0f;
        flickerLight.range = flickerRange;

        // Inti kilatan busur listrik kecil (hanya muncul sekejap saat percikan terjadi)
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "PLN_ArcCore";
        DestroyCollider(core);
        core.transform.SetParent(lightObj.transform, false);
        core.transform.localPosition = Vector3.zero;
        core.transform.localScale = Vector3.one * 0.22f;
        sparkCoreTransform = core.transform;

        flickerBulbRenderer = core.GetComponent<Renderer>();
        if (flickerBulbRenderer != null)
        {
            flickerBulbRenderer.sharedMaterial = GetSparkCoreMaterial();
            flickerBulbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flickerBulbRenderer.enabled = false;
        }

        // Percikan bunga api listrik menyembur keluar & jatuh kena gravitasi
        Vector3 worldSparkPos = vfxRoot.transform.TransformPoint(sparkPos);
        electricSparksPS = CreateBaseParticleSystem("PLN_ElectricSparks", worldSparkPos, GetSparkParticleMaterial());
        var spMain = electricSparksPS.main;
        spMain.loop = false;
        spMain.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.58f);
        spMain.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 6.5f);
        spMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        spMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.92f, 0.45f, 1f),
            new Color(0.68f, 0.92f, 1f, 1f)
        );
        spMain.gravityModifier = 1.65f;
        spMain.maxParticles = 80;

        var spEmit = electricSparksPS.emission;
        spEmit.rateOverTime = 0f;

        var spShape = electricSparksPS.shape;
        spShape.shapeType = ParticleSystemShapeType.Sphere;
        spShape.radius = 0.18f;

        var spCol = electricSparksPS.colorOverLifetime;
        spCol.enabled = true;
        Gradient spGrad = new Gradient();
        spGrad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(1f, 0.98f, 0.85f), 0f),
                new GradientColorKey(new Color(1f, 0.72f, 0.2f), 0.5f),
                new GradientColorKey(new Color(0.9f, 0.35f, 0.08f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.9f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        spCol.color = new ParticleSystem.MinMaxGradient(spGrad);

        var spRend = electricSparksPS.GetComponent<ParticleSystemRenderer>();
        if (spRend != null)
        {
            spRend.renderMode = ParticleSystemRenderMode.Stretch;
            spRend.lengthScale = 2.6f;
            spRend.velocityScale = 0.12f;
        }

        // Asap tipis gelap naik dari titik konsleting
        ParticleSystem burnSmoke = CreateBaseParticleSystem("PLN_ElectricalSmoke", worldSparkPos + Vector3.up * 0.1f, GetSoftSmokeMaterial());
        var smMain = burnSmoke.main;
        smMain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
        smMain.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
        smMain.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
        smMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        smMain.startColor = new Color(0.18f, 0.19f, 0.22f, 0.34f);
        smMain.gravityModifier = -0.08f;
        smMain.maxParticles = 35;

        var smEmit = burnSmoke.emission;
        smEmit.rateOverTime = 6f;

        var smShape = burnSmoke.shape;
        smShape.shapeType = ParticleSystemShapeType.Cone;
        smShape.angle = 16f;
        smShape.radius = 0.25f;
        smShape.rotation = new Vector3(-90f, 0f, 0f);

        var smSize = burnSmoke.sizeOverLifetime;
        smSize.enabled = true;
        smSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.45f),
            new Keyframe(1f, 1.75f)
        ));

        var smCol = burnSmoke.colorOverLifetime;
        smCol.enabled = true;
        smCol.color = BuildAlphaFadeGradient(new Color(0.16f, 0.17f, 0.2f), 0f, 0.34f, 0.25f, 0f);
        managedParticles.Add(burnSmoke);
    }

    void UpdatePlnFlicker()
    {
        flickerTimer -= Time.deltaTime;
        if (flickerTimer > 0f) return;

        if (flickerOn)
        {
            // Padamkan kilatan
            flickerOn = false;
            if (flickerLight != null) flickerLight.intensity = 0f;
            if (flickerBulbRenderer != null) flickerBulbRenderer.enabled = false;

            if (sputterPulsesRemaining > 0)
            {
                // Jeda sangat singkat antar kedipan dalam 1 rentetan konsleting
                flickerTimer = Random.Range(0.04f, 0.11f);
            }
            else
            {
                // Jeda padam lebih lama (mati lampu) sebelum konslet lagi
                flickerTimer = Random.Range(0.7f, 1.85f);
                sputterPulsesRemaining = Random.Range(2, 5);
            }
        }
        else
        {
            // Nyalakan kilatan konsleting + semburkan percikan listrik
            flickerOn = true;
            sputterPulsesRemaining--;
            flickerTimer = Random.Range(0.03f, 0.085f);

            bool blueArc = Random.value > 0.38f;
            if (flickerLight != null)
            {
                flickerLight.color = blueArc ? new Color(0.68f, 0.88f, 1f) : new Color(1f, 0.84f, 0.38f);
                flickerLight.intensity = Random.Range(flickerMaxIntensity * 0.65f, flickerMaxIntensity * 1.15f);
            }

            if (flickerBulbRenderer != null)
            {
                flickerBulbRenderer.enabled = true;
                if (sparkCoreTransform != null)
                {
                    float s = Random.Range(0.14f, 0.34f);
                    sparkCoreTransform.localScale = new Vector3(s * Random.Range(0.8f, 1.4f), s, s * Random.Range(0.8f, 1.4f));
                }
            }

            if (electricSparksPS != null)
            {
                electricSparksPS.Emit(Random.Range(8, 18));
            }
        }
    }

    // =========================================================================
    // 4. LONGSOR: Tumpukan tanah + batu bergerigi jatuh memantul + kepulan debu tebal
    // =========================================================================
    void BuildLongsor()
    {
        uphillDir = FindUphillDirection();
        Material dirtMat = GetDirtMaterial();
        Material darkDirtMat = GetDarkDirtMaterial();
        Mesh rockA = GetRockMeshA();
        Mesh rockB = GetRockMeshB();
        boulders.Clear();

        Vector3 right = Vector3.Cross(Vector3.up, uphillDir).normalized;

        // Tumpukan tanah & batu longsor yang sudah menimbun di bagian bawah
        int pileCount = 7;
        for (int i = 0; i < pileCount; i++)
        {
            float lat = Random.Range(-2.3f, 2.3f);
            float forward = Random.Range(-0.9f, 1.6f);
            Vector3 pos = transform.position + uphillDir * forward + right * lat;
            float r = Random.Range(0.45f, 0.95f);
            pos.y = GetGroundY(pos) + r * 0.25f;

            GameObject pile = CreateMeshObject($"TimbunanLongsor_{i}", (i % 2 == 0) ? rockA : rockB, (i % 2 == 0) ? darkDirtMat : dirtMat, vfxRoot.transform, true);
            pile.transform.position = pos;
            pile.transform.rotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0f, 360f), Random.Range(-20f, 20f));
            pile.transform.localScale = new Vector3(r * Random.Range(1.2f, 1.7f), r * Random.Range(0.55f, 0.9f), r * Random.Range(1.1f, 1.5f));
        }

        // Batu & gumpalan tanah bergelinding menuruni lereng
        int count = Mathf.Max(5, boulderCount);
        for (int i = 0; i < count; i++)
        {
            float radius = Random.Range(0.28f, 0.72f);
            GameObject chunk = CreateMeshObject($"BatuLongsor_{i}", (i % 2 == 0) ? rockA : rockB, (i % 3 == 0) ? darkDirtMat : dirtMat, vfxRoot.transform, true);
            chunk.transform.localScale = new Vector3(
                radius * Random.Range(0.95f, 1.35f),
                radius * Random.Range(0.75f, 1.1f),
                radius * Random.Range(0.9f, 1.25f)
            );
            chunk.transform.rotation = Random.rotation;

            RollingBoulder b = new RollingBoulder
            {
                tr = chunk.transform,
                progress = (float)i / count,
                speed = landslideSpeed * Random.Range(0.78f, 1.32f),
                lateralOffset = Random.Range(-2.6f, 2.6f),
                radius = radius,
                bounceFreq = Random.Range(3.5f, 6.0f),
                bounceHeight = Random.Range(0.14f, 0.38f),
                spinAxis = Vector3.Cross(Vector3.up, -uphillDir).normalized
            };
            if (b.spinAxis == Vector3.zero) b.spinAxis = Vector3.right;

            boulders.Add(b);
            PositionBoulder(b);

            // Kepulan debu tanah mengikuti tiap batu besar
            if (i < 5)
            {
                ParticleSystem trailDust = CreateLandslideTrailDust(chunk.transform, radius);
                managedParticles.Add(trailDust);
            }
        }

        // Kepulan debu tebal di zona tumbukan bawah
        Vector3 basePos = transform.position + uphillDir * 0.8f;
        basePos.y = GetGroundY(basePos) + 0.35f;
        ParticleSystem impactDust = CreateBaseParticleSystem("DebuZonaLongsor", basePos, GetDustMaterial());
        var imMain = impactDust.main;
        imMain.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
        imMain.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.15f);
        imMain.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        imMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        imMain.startColor = new Color(0.58f, 0.44f, 0.3f, 0.38f);
        imMain.gravityModifier = -0.04f;
        imMain.maxParticles = 45;

        var imEmit = impactDust.emission;
        imEmit.rateOverTime = 11f;

        var imShape = impactDust.shape;
        imShape.shapeType = ParticleSystemShapeType.Box;
        imShape.scale = new Vector3(4.2f, 0.4f, 2.6f);

        var imSize = impactDust.sizeOverLifetime;
        imSize.enabled = true;
        imSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.55f),
            new Keyframe(0.4f, 1.2f),
            new Keyframe(1f, 1.65f)
        ));

        var imCol = impactDust.colorOverLifetime;
        imCol.enabled = true;
        imCol.color = BuildAlphaFadeGradient(new Color(0.6f, 0.46f, 0.32f), 0f, 0.38f, 0.25f, 0f);
        managedParticles.Add(impactDust);
    }

    ParticleSystem CreateLandslideTrailDust(Transform parent, float radius)
    {
        GameObject dustObj = new GameObject("DebuBatuLongsor");
        dustObj.transform.SetParent(parent, false);
        dustObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
        main.startSize = new ParticleSystem.MinMaxCurve(radius * 1.3f, radius * 2.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new Color(0.56f, 0.42f, 0.28f, 0.36f);
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 28;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 9f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius * 0.5f;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(0.35f, 1.2f),
            new Keyframe(1f, 1.7f)
        ));

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        colLife.color = BuildAlphaFadeGradient(new Color(0.58f, 0.44f, 0.3f), 0f, 0.36f, 0.2f, 0f);

        var psRenderer = dustObj.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.sharedMaterial = GetDustMaterial();
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return ps;
    }

    void UpdateLongsor()
    {
        for (int i = 0; i < boulders.Count; i++)
        {
            RollingBoulder b = boulders[i];
            if (b.tr == null) continue;

            // Percepatan gravitasi halus saat menuruni lereng
            float gravityBoost = Mathf.Lerp(0.72f, 1.38f, b.progress);
            b.progress += ((b.speed * gravityBoost) / Mathf.Max(1f, landslideDistance)) * Time.deltaTime;
            if (b.progress > 1f)
            {
                b.progress -= 1f;
                b.lateralOffset = Random.Range(-2.6f, 2.6f);
            }

            PositionBoulder(b);
            b.tr.Rotate(b.spinAxis, b.speed * gravityBoost * 165f * Time.deltaTime, Space.World);
            boulders[i] = b;
        }
    }

    void PositionBoulder(RollingBoulder b)
    {
        Vector3 right = Vector3.Cross(Vector3.up, uphillDir).normalized;
        Vector3 startPos = transform.position + uphillDir * landslideDistance + right * b.lateralOffset;
        Vector3 endPos = transform.position - uphillDir * 1.4f + right * b.lateralOffset;
        Vector3 pos = Vector3.Lerp(startPos, endPos, b.progress);

        // Pantulan alami kecil saat batu menggelinding
        float bounce = Mathf.Abs(Mathf.Sin(b.progress * Mathf.PI * b.bounceFreq)) * b.bounceHeight * (1f - b.progress * 0.4f);
        pos.y = GetGroundY(pos) + b.radius * 0.42f + bounce;
        b.tr.position = pos;
    }

    Vector3 FindUphillDirection()
    {
        Vector3 bestDir = new Vector3(0f, 0f, 1f);
        float maxHeight = float.MinValue;

        for (int i = 0; i < 12; i++)
        {
            float angle = i * (360f / 12f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 probe = transform.position + dir * landslideDistance;
            float h = GetGroundY(probe);
            if (h > maxHeight)
            {
                maxHeight = h;
                bestDir = dir;
            }
        }
        return bestDir.normalized;
    }

    // =========================================================================
    // 5. KERACUNAN: Asap gas beracun tebal & smoky 2-layer + sumber limbah rapi + cahaya samar
    // =========================================================================
    void BuildKeracunan()
    {
        Vector3 baseWorld = transform.position;
        float groundY = GetGroundY(baseWorld);
        Mesh puddleMesh = GetOrganicPuddleMesh();
        Material sludgeMat = GetToxicSludgeMaterial();

        // 1 genangan sumber limbah rapi tepat di pusat asap
        Vector3 pPos = new Vector3(baseWorld.x, groundY + 0.04f, baseWorld.z);
        GameObject sludge = CreateMeshObject("SumberLimbahRacun", puddleMesh, sludgeMat, vfxRoot.transform, true);
        sludge.transform.position = pPos;
        sludge.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        sludge.transform.localScale = new Vector3(2.3f, 1f, 2.0f);

        // Layer 1: Asap racun pekat & tebal bergulung rendah di pusat area
        ParticleSystem denseSmoke = CreateBaseParticleSystem("AsapRacunInti", new Vector3(baseWorld.x, groundY + 0.55f, baseWorld.z), GetToxicGasMaterial());
        var dsMain = denseSmoke.main;
        dsMain.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.2f);
        dsMain.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.5f);
        dsMain.startSize = new ParticleSystem.MinMaxCurve(2.4f, 3.8f);
        dsMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        dsMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.26f, 0.48f, 0.14f, 1f),
            new Color(0.38f, 0.62f, 0.18f, 1f)
        );
        dsMain.gravityModifier = -0.025f;
        dsMain.maxParticles = 95;

        var dsEmit = denseSmoke.emission;
        dsEmit.rateOverTime = 26f;

        var dsShape = denseSmoke.shape;
        dsShape.shapeType = ParticleSystemShapeType.Circle;
        dsShape.radius = 1.85f;
        dsShape.rotation = new Vector3(-90f, 0f, 0f);

        var dsSize = denseSmoke.sizeOverLifetime;
        dsSize.enabled = true;
        dsSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(0.35f, 1.18f),
            new Keyframe(1f, 1.55f)
        ));

        var dsNoise = denseSmoke.noise;
        dsNoise.enabled = true;
        dsNoise.strength = 0.55f;
        dsNoise.frequency = 0.35f;
        dsNoise.scrollSpeed = 0.28f;

        var dsRot = denseSmoke.rotationOverLifetime;
        dsRot.enabled = true;
        dsRot.z = new ParticleSystem.MinMaxCurve(-0.42f, 0.42f);

        var dsCol = denseSmoke.colorOverLifetime;
        dsCol.enabled = true;
        Gradient dsGrad = new Gradient();
        dsGrad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.34f, 0.58f, 0.16f), 0f),
                new GradientColorKey(new Color(0.28f, 0.48f, 0.15f), 0.55f),
                new GradientColorKey(new Color(0.18f, 0.28f, 0.12f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.76f, 0.22f),
                new GradientAlphaKey(0.62f, 0.68f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        dsCol.color = new ParticleSystem.MinMaxGradient(dsGrad);
        managedParticles.Add(denseSmoke);

        // Layer 2: Kepulan asap smoky naik & mengembang ke atas
        ParticleSystem risingSmoke = CreateBaseParticleSystem("AsapRacunKepul", new Vector3(baseWorld.x, groundY + 0.45f, baseWorld.z), GetToxicGasMaterial());
        var rsMain = risingSmoke.main;
        rsMain.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.8f);
        rsMain.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
        rsMain.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.1f);
        rsMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        rsMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.44f, 0.72f, 0.20f, 1f),
            new Color(0.32f, 0.54f, 0.18f, 1f)
        );
        rsMain.gravityModifier = -0.055f;
        rsMain.maxParticles = 70;

        var rsEmit = risingSmoke.emission;
        rsEmit.rateOverTime = 18f;

        var rsShape = risingSmoke.shape;
        rsShape.shapeType = ParticleSystemShapeType.Cone;
        rsShape.angle = 20f;
        rsShape.radius = 1.25f;
        rsShape.rotation = new Vector3(-90f, 0f, 0f);

        var rsSize = risingSmoke.sizeOverLifetime;
        rsSize.enabled = true;
        rsSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(0.4f, 1.15f),
            new Keyframe(1f, 1.75f)
        ));

        var rsNoise = risingSmoke.noise;
        rsNoise.enabled = true;
        rsNoise.strength = 0.6f;
        rsNoise.frequency = 0.45f;
        rsNoise.scrollSpeed = 0.35f;

        var rsRot = risingSmoke.rotationOverLifetime;
        rsRot.enabled = true;
        rsRot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

        var rsCol = risingSmoke.colorOverLifetime;
        rsCol.enabled = true;
        Gradient rsGrad = new Gradient();
        rsGrad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.48f, 0.76f, 0.22f), 0f),
                new GradientColorKey(new Color(0.32f, 0.52f, 0.18f), 0.55f),
                new GradientColorKey(new Color(0.20f, 0.28f, 0.16f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.58f, 0.2f),
                new GradientAlphaKey(0.42f, 0.65f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        rsCol.color = new ParticleSystem.MinMaxGradient(rsGrad);
        managedParticles.Add(risingSmoke);

        // Cahaya hijau kekuningan redup berdenyut pelan dari dalam kepulan asap
        GameObject glowObj = new GameObject("ToxicGlowLight");
        glowObj.transform.SetParent(vfxRoot.transform, false);
        glowObj.transform.position = new Vector3(baseWorld.x, groundY + 1.0f, baseWorld.z);
        toxicGlowLight = glowObj.AddComponent<Light>();
        toxicGlowLight.type = LightType.Point;
        toxicGlowLight.color = new Color(0.52f, 0.85f, 0.2f);
        toxicGlowLight.intensity = 1.5f;
        toxicGlowLight.range = 6.5f;
        toxicPulsePhase = Random.Range(0f, Mathf.PI * 2f);
    }

    void UpdateKeracunan()
    {
        if (toxicGlowLight != null)
        {
            toxicGlowLight.intensity = 1.35f + Mathf.Sin(Time.time * 2.2f + toxicPulsePhase) * 0.45f;
        }
    }

    // =========================================================================
    // HELPERS: Particle, Ground, Procedural Meshes, Procedural Textures & Materials
    // =========================================================================
    ParticleSystem CreateBaseParticleSystem(string objName, Vector3 worldPos, Material mat)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(vfxRoot.transform, true);
        obj.transform.position = worldPos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 4f;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;

        var shape = ps.shape;
        shape.enabled = true;

        var rend = obj.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        return ps;
    }

    static GameObject CreateMeshObject(string name, Mesh mesh, Material mat, Transform parent, bool worldPositionStays)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, worldPositionStays);
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static ParticleSystem.MinMaxGradient BuildAlphaFadeGradient(Color rgb, float startAlpha, float peakAlpha, float peakTime, float endAlpha)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(rgb, 0f),
                new GradientColorKey(rgb * 0.88f, 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(startAlpha, 0f),
                new GradientAlphaKey(peakAlpha, peakTime),
                new GradientAlphaKey(peakAlpha * 0.7f, Mathf.Lerp(peakTime, 1f, 0.6f)),
                new GradientAlphaKey(endAlpha, 1f)
            }
        );
        return new ParticleSystem.MinMaxGradient(g);
    }

    float GetGroundY(Vector3 worldPos)
    {
        Terrain t = Terrain.activeTerrain;
        if (t != null)
        {
            return t.SampleHeight(worldPos) + t.transform.position.y;
        }
        if (Physics.Raycast(new Vector3(worldPos.x, worldPos.y + 15f, worldPos.z), Vector3.down, out RaycastHit hit, 50f))
        {
            return hit.point.y;
        }
        return transform.position.y;
    }

    static void DestroyCollider(GameObject obj)
    {
        Collider c = obj.GetComponent<Collider>();
        if (c != null) Destroy(c);
    }

    // --- Procedural Textures ---
    static Texture2D GetSoftCloudTexture()
    {
        if (cachedSoftCloudTex != null) return cachedSoftCloudTex;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(u * u + v * v);
                float radial = Mathf.Clamp01(1f - dist);
                float n1 = Mathf.PerlinNoise(x * 0.085f + 3.1f, y * 0.085f + 7.4f);
                float n2 = Mathf.PerlinNoise(x * 0.17f + 11.2f, y * 0.17f + 1.9f);
                float body = Mathf.Pow(Mathf.SmoothStep(0f, 1f, radial), 0.78f);
                float alpha = Mathf.Clamp01(body * Mathf.Lerp(0.68f, 1.05f, n1 * 0.65f + n2 * 0.35f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedSoftCloudTex = tex;
        return cachedSoftCloudTex;
    }

    static Texture2D GetRippleTexture()
    {
        if (cachedRippleTex != null) return cachedRippleTex;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(u * u + v * v);
                float ring1 = Mathf.Exp(-Mathf.Pow((dist - 0.72f) / 0.11f, 2f));
                float ring2 = Mathf.Exp(-Mathf.Pow((dist - 0.42f) / 0.09f, 2f)) * 0.45f;
                float alpha = Mathf.Clamp01((ring1 + ring2) * (dist < 0.98f ? 1f : 0f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedRippleTex = tex;
        return cachedRippleTex;
    }

    static Texture2D GetStreakTexture()
    {
        if (cachedStreakTex != null) return cachedStreakTex;

        const int w = 32;
        const int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f;
                float v = (y + 0.5f) / h * 2f - 1f;
                float fx = Mathf.Clamp01(1f - Mathf.Abs(u));
                float fy = Mathf.Clamp01(1f - Mathf.Abs(v));
                float alpha = Mathf.Pow(fx, 1.8f) * Mathf.Pow(fy, 1.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedStreakTex = tex;
        return cachedStreakTex;
    }

    // --- Procedural Meshes ---
    static Mesh GetOrganicPuddleMesh()
    {
        if (cachedOrganicPuddleMesh != null) return cachedOrganicPuddleMesh;

        const int segments = 28;
        Mesh mesh = new Mesh { name = "OrganicPuddleMesh" };
        Vector3[] verts = new Vector3[segments + 1];
        Vector2[] uvs = new Vector2[segments + 1];
        int[] tris = new int[segments * 3];

        verts[0] = Vector3.zero;
        uvs[0] = new Vector2(0.5f, 0.5f);

        for (int i = 0; i < segments; i++)
        {
            float a = (i / (float)segments) * Mathf.PI * 2f;
            float r = 0.5f * (1f
                + 0.14f * Mathf.Sin(a * 3f + 0.4f)
                + 0.09f * Mathf.Cos(a * 5f - 0.8f)
                + 0.05f * Mathf.Sin(a * 7f + 1.2f));
            float px = Mathf.Cos(a) * r;
            float pz = Mathf.Sin(a) * r;
            verts[i + 1] = new Vector3(px, 0f, pz);
            uvs[i + 1] = new Vector2(px + 0.5f, pz + 0.5f);

            int next = (i + 1) % segments;
            tris[i * 3] = 0;
            tris[i * 3 + 1] = next + 1;
            tris[i * 3 + 2] = i + 1;
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        cachedOrganicPuddleMesh = mesh;
        return cachedOrganicPuddleMesh;
    }

    static Mesh GetRockMeshA()
    {
        if (cachedRockMeshA != null) return cachedRockMeshA;
        cachedRockMeshA = BuildCraggyRockMesh(1.37f);
        return cachedRockMeshA;
    }

    static Mesh GetRockMeshB()
    {
        if (cachedRockMeshB != null) return cachedRockMeshB;
        cachedRockMeshB = BuildCraggyRockMesh(4.91f);
        return cachedRockMeshB;
    }

    static Mesh BuildCraggyRockMesh(float seed)
    {
        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Mesh src = temp.GetComponent<MeshFilter>().sharedMesh;
        Mesh mesh = Instantiate(src);
        mesh.name = "CraggyRockMesh";
        Destroy(temp);

        Vector3[] verts = mesh.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i].normalized;
            float n = Mathf.Sin(v.x * 5.2f + seed) * Mathf.Cos(v.y * 4.7f - seed) * 0.16f
                    + Mathf.Sin(v.z * 7.3f + v.x * 3.1f + seed * 1.7f) * 0.11f
                    + Mathf.Cos(v.y * 9.1f + v.z * 4.2f) * 0.07f;
            verts[i] = v * (0.5f * (1f + n));
        }

        mesh.vertices = verts;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh GetCrackMesh()
    {
        if (cachedCrackMesh != null) return cachedCrackMesh;

        Mesh mesh = new Mesh { name = "EarthquakeCrackMesh" };
        const int steps = 8;
        Vector3[] verts = new Vector3[(steps + 1) * 2];
        int[] tris = new int[steps * 6];

        float xOffset = 0f;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float z = t;
            xOffset += Mathf.Sin(t * 14f + i * 1.7f) * 0.06f;
            float halfW = Mathf.Lerp(0.16f, 0.015f, t) * (0.8f + 0.35f * Mathf.Abs(Mathf.Cos(i * 2.3f)));

            verts[i * 2] = new Vector3(xOffset - halfW, 0f, z);
            verts[i * 2 + 1] = new Vector3(xOffset + halfW, 0f, z);

            if (i < steps)
            {
                int vIdx = i * 2;
                int tIdx = i * 6;
                tris[tIdx] = vIdx;
                tris[tIdx + 1] = vIdx + 2;
                tris[tIdx + 2] = vIdx + 1;

                tris[tIdx + 3] = vIdx + 1;
                tris[tIdx + 4] = vIdx + 2;
                tris[tIdx + 5] = vIdx + 3;
            }
        }

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        cachedCrackMesh = mesh;
        return cachedCrackMesh;
    }

    // --- Materials ---
    static Material CreateURPTransparentMaterial(Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return mat;
    }

    static Material CreateURPParticleMaterial(Texture2D tex, Color baseColor, bool additive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.color = baseColor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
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

    static Material GetWaterMaterial()
    {
        if (cachedWaterMat == null)
            cachedWaterMat = CreateURPTransparentMaterial(new Color(0.24f, 0.39f, 0.42f, 0.72f), 0.88f);
        return cachedWaterMat;
    }

    static Material GetDeepWaterMaterial()
    {
        if (cachedDeepWaterMat == null)
            cachedDeepWaterMat = CreateURPTransparentMaterial(new Color(0.19f, 0.31f, 0.33f, 0.82f), 0.92f);
        return cachedDeepWaterMat;
    }

    static Material GetWoodMaterial()
    {
        if (cachedWoodMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            cachedWoodMat = new Material(shader);
            Color wood = new Color(0.38f, 0.25f, 0.14f, 1f);
            cachedWoodMat.color = wood;
            if (cachedWoodMat.HasProperty("_BaseColor")) cachedWoodMat.SetColor("_BaseColor", wood);
            if (cachedWoodMat.HasProperty("_Smoothness")) cachedWoodMat.SetFloat("_Smoothness", 0.2f);
        }
        return cachedWoodMat;
    }

    static Material GetCrackMaterial()
    {
        if (cachedCrackMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            cachedCrackMat = new Material(shader);
            Color dark = new Color(0.12f, 0.10f, 0.08f, 1f);
            cachedCrackMat.color = dark;
            if (cachedCrackMat.HasProperty("_BaseColor")) cachedCrackMat.SetColor("_BaseColor", dark);
            if (cachedCrackMat.HasProperty("_Smoothness")) cachedCrackMat.SetFloat("_Smoothness", 0.05f);
        }
        return cachedCrackMat;
    }

    static Material GetToxicSludgeMaterial()
    {
        if (cachedToxicSludgeMat == null)
            cachedToxicSludgeMat = CreateURPTransparentMaterial(new Color(0.24f, 0.42f, 0.10f, 0.82f), 0.78f);
        return cachedToxicSludgeMat;
    }

    static Material GetSoftSmokeMaterial()
    {
        if (cachedSoftSmokeMat == null)
            cachedSoftSmokeMat = CreateURPParticleMaterial(GetSoftCloudTexture(), Color.white, false);
        return cachedSoftSmokeMat;
    }

    static Material GetDustMaterial()
    {
        if (cachedDustMat == null)
            cachedDustMat = CreateURPParticleMaterial(GetSoftCloudTexture(), Color.white, false);
        return cachedDustMat;
    }

    static Material GetToxicGasMaterial()
    {
        if (cachedToxicGasMat == null)
            cachedToxicGasMat = CreateURPParticleMaterial(GetSoftCloudTexture(), Color.white, false);
        return cachedToxicGasMat;
    }

    static Material GetRippleMaterial()
    {
        if (cachedRippleMat == null)
            cachedRippleMat = CreateURPParticleMaterial(GetRippleTexture(), Color.white, false);
        return cachedRippleMat;
    }

    static Material GetRainMaterial()
    {
        if (cachedRainMat == null)
            cachedRainMat = CreateURPParticleMaterial(GetStreakTexture(), Color.white, false);
        return cachedRainMat;
    }

    static Material GetSparkParticleMaterial()
    {
        if (cachedSparkParticleMat == null)
            cachedSparkParticleMat = CreateURPParticleMaterial(GetStreakTexture(), Color.white, true);
        return cachedSparkParticleMat;
    }

    Material GetDirtMaterial()
    {
        if (instanceDirtMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            instanceDirtMat = new Material(shader);
            if (instanceDirtMat.HasProperty("_Smoothness")) instanceDirtMat.SetFloat("_Smoothness", 0.12f);
        }
        ApplyDirtColor(instanceDirtMat, boulderColor);
        return instanceDirtMat;
    }

    Material GetDarkDirtMaterial()
    {
        if (instanceDarkDirtMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            instanceDarkDirtMat = new Material(shader);
            if (instanceDarkDirtMat.HasProperty("_Smoothness")) instanceDarkDirtMat.SetFloat("_Smoothness", 0.08f);
        }
        ApplyDirtColor(instanceDarkDirtMat, boulderColor * 0.72f);
        return instanceDarkDirtMat;
    }

    static void ApplyDirtColor(Material mat, Color color)
    {
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
    }

    static Material GetSparkCoreMaterial()
    {
        if (cachedSparkCoreMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            cachedSparkCoreMat = new Material(shader);
            Color glow = new Color(0.88f, 0.96f, 1f, 1f);
            cachedSparkCoreMat.color = glow;
            if (cachedSparkCoreMat.HasProperty("_BaseColor")) cachedSparkCoreMat.SetColor("_BaseColor", glow);
        }
        return cachedSparkCoreMat;
    }
}
