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

    [Header("Gempa Bumi (Camera Shake)")]
    public float quakeShakeIntensity = 0.4f;
    public float quakeShakeDuration = 0.85f;

    [Header("Banjir (Genangan Air)")]
    public int puddleCount = 7;
    public float puddleRadiusRange = 4.2f;

    [Header("Longsor (Tanah Bergelinding)")]
    public int boulderCount = 6;
    public float landslideDistance = 10f;
    public float landslideSpeed = 4.2f;
    public Color boulderColor = new Color(0.42f, 0.27f, 0.15f, 1f);

    [Header("PLN Mati (Flicker)")]
    public float flickerMaxIntensity = 6f;
    public float flickerRange = 10f;

    [Header("Keracunan (Kabut Asap Hijau dari Asap Truk)")]
    public ParticleSystem referenceTruckSmoke;

    private QuestMarker questMarker;
    private DisasterVFXType resolvedType = DisasterVFXType.None;
    private bool vfxBuilt = false;

    private GameObject vfxRoot;

    // PLN Mati
    private Light flickerLight;
    private Renderer flickerBulbRenderer;
    private float flickerTimer = 0f;
    private bool flickerOn = true;

    // Longsor
    private struct RollingBoulder
    {
        public Transform tr;
        public float progress;
        public float speed;
        public float lateralOffset;
        public float radius;
        public Vector3 spinAxis;
    }
    private readonly List<RollingBoulder> boulders = new List<RollingBoulder>();
    private readonly List<ParticleSystem> landslideSmokeSystems = new List<ParticleSystem>();
    private Vector3 uphillDir = new Vector3(0f, 0f, 1f);

    // Keracunan
    private ParticleSystem toxicSmokePS;

    private Material instanceDirtMat;

    private static Material cachedWaterMat;
    private static Material cachedToxicMat;
    private static Material cachedSparkMat;

    void OnValidate()
    {
        if (instanceDirtMat != null)
            ApplyDirtColor(instanceDirtMat, boulderColor);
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

        if (resolvedType == DisasterVFXType.GempaBumi)
        {
            TriggerEarthquakeShake();
        }
        else if (resolvedType == DisasterVFXType.Longsor)
        {
            PlayLandslideSmoke();
        }
        else if (resolvedType == DisasterVFXType.Keracunan && toxicSmokePS != null)
        {
            toxicSmokePS.Play();
        }
    }

    void OnDisable()
    {
        StopVFX();
    }

    public void StopVFX()
    {
        if (toxicSmokePS != null) toxicSmokePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        for (int i = 0; i < landslideSmokeSystems.Count; i++)
        {
            if (landslideSmokeSystems[i] != null)
                landslideSmokeSystems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (vfxRoot != null) vfxRoot.SetActive(false);
    }

    void Update()
    {
        if (vfxRoot == null || !vfxRoot.activeSelf) return;

        switch (resolvedType)
        {
            case DisasterVFXType.PlnMati:
                UpdatePlnFlicker();
                break;
            case DisasterVFXType.Longsor:
                UpdateLongsor();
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
        vfxRoot = new GameObject("MissionVFX_" + resolvedType);
        vfxRoot.transform.SetParent(transform, false);
        vfxRoot.transform.localPosition = Vector3.zero;

        switch (resolvedType)
        {
            case DisasterVFXType.Banjir:
                BuildBanjir();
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

    // 1. BANJIR: Genangan air tipis di tanah (di bawah kaki NPC)
    void BuildBanjir()
    {
        Material waterMat = GetWaterMaterial();

        for (int i = 0; i < puddleCount; i++)
        {
            float angle = (i * (360f / Mathf.Max(1, puddleCount))) * Mathf.Deg2Rad + Random.Range(-0.25f, 0.25f);
            float dist = (i == 0) ? 0.6f : Random.Range(1.4f, puddleRadiusRange);
            Vector3 worldPos = transform.position + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            worldPos.y = GetGroundY(worldPos) + 0.03f;

            GameObject puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            puddle.name = $"GenanganAir_{i}";
            DestroyCollider(puddle);
            puddle.transform.SetParent(vfxRoot.transform, true);
            puddle.transform.position = worldPos;
            puddle.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            float sx = Random.Range(1.6f, 3.2f);
            float sz = sx * Random.Range(0.7f, 1.15f);
            Vector3 scale = new Vector3(sx, 0.012f, sz);
            puddle.transform.localScale = scale;

            Renderer rend = puddle.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = waterMat;
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    // 2. GEMPA BUMI: Camera shake singkat saat misi spawn
    void TriggerEarthquakeShake()
    {
        CameraController camCtrl = FindFirstObjectByType<CameraController>();
        if (camCtrl != null)
        {
            camCtrl.Shake(quakeShakeIntensity, quakeShakeDuration);
        }
    }

    // 3. PLN MATI: Cahaya & percikan listrik berkedip-kedip
    void BuildPlnFlicker()
    {
        GameObject lightObj = new GameObject("PLN_FlickerLight");
        lightObj.transform.SetParent(vfxRoot.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 2.2f, 0f);

        flickerLight = lightObj.AddComponent<Light>();
        flickerLight.type = LightType.Point;
        flickerLight.color = new Color(1f, 0.88f, 0.4f);
        flickerLight.intensity = flickerMaxIntensity;
        flickerLight.range = flickerRange;

        GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "PLN_SparkBulb";
        DestroyCollider(bulb);
        bulb.transform.SetParent(lightObj.transform, false);
        bulb.transform.localPosition = Vector3.zero;
        bulb.transform.localScale = Vector3.one * 0.45f;

        flickerBulbRenderer = bulb.GetComponent<Renderer>();
        if (flickerBulbRenderer != null)
        {
            flickerBulbRenderer.sharedMaterial = GetSparkMaterial();
            flickerBulbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void UpdatePlnFlicker()
    {
        flickerTimer -= Time.deltaTime;
        if (flickerTimer <= 0f)
        {
            flickerOn = !flickerOn;
            flickerTimer = flickerOn ? Random.Range(0.04f, 0.14f) : Random.Range(0.05f, 0.45f);

            if (flickerLight != null)
                flickerLight.intensity = flickerOn ? Random.Range(flickerMaxIntensity * 0.6f, flickerMaxIntensity) : 0f;

            if (flickerBulbRenderer != null)
                flickerBulbRenderer.enabled = flickerOn;
        }
    }

    // 4. LONGSOR: Tanah & batu bergelinding dari arah gunung/bukit disertai asap seperti truk
    void BuildLongsor()
    {
        uphillDir = FindUphillDirection();
        Material dirtMat = GetDirtMaterial();
        ParticleSystem truckSmoke = FindTruckSmoke();
        boulders.Clear();
        landslideSmokeSystems.Clear();

        for (int i = 0; i < boulderCount; i++)
        {
            GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            chunk.name = $"TanahLongsor_{i}";
            DestroyCollider(chunk);
            chunk.transform.SetParent(vfxRoot.transform, true);

            float radius = Random.Range(0.35f, 0.7f);
            chunk.transform.localScale = new Vector3(radius * 1.15f, radius * 0.9f, radius);

            Renderer rend = chunk.GetComponent<Renderer>();
            if (rend != null) rend.sharedMaterial = dirtMat;

            RollingBoulder b = new RollingBoulder
            {
                tr = chunk.transform,
                progress = (float)i / Mathf.Max(1, boulderCount),
                speed = landslideSpeed * Random.Range(0.8f, 1.25f),
                lateralOffset = Random.Range(-2.4f, 2.4f),
                radius = radius,
                spinAxis = Vector3.Cross(Vector3.up, -uphillDir).normalized
            };
            if (b.spinAxis == Vector3.zero) b.spinAxis = Vector3.right;

            boulders.Add(b);
            PositionBoulder(b);

            ParticleSystem boulderSmoke = CreateBoulderSmoke(chunk.transform, radius, truckSmoke, dirtMat);
            landslideSmokeSystems.Add(boulderSmoke);
        }
    }

    ParticleSystem CreateBoulderSmoke(Transform parent, float radius, ParticleSystem truckSmoke, Material fallbackMat)
    {
        GameObject smokeObj = new GameObject("AsapLongsor");
        smokeObj.transform.SetParent(parent, false);
        smokeObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = smokeObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 2f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.15f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.7f, radius * 1.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = -0.04f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 24;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 8f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius * 0.55f;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.8f),
            new Keyframe(0.25f, 1.1f),
            new Keyframe(1f, 0f)
        );
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var psRenderer = smokeObj.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            Material mat = fallbackMat;
            if (truckSmoke != null)
            {
                var truckRend = truckSmoke.GetComponent<ParticleSystemRenderer>();
                if (truckRend != null)
                {
                    if (truckRend.mesh != null)
                    {
                        psRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                        psRenderer.mesh = truckRend.mesh;
                    }
                    if (truckRend.sharedMaterial != null)
                        mat = truckRend.sharedMaterial;
                }
            }
            psRenderer.sharedMaterial = mat;
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        return ps;
    }

    void PlayLandslideSmoke()
    {
        for (int i = 0; i < landslideSmokeSystems.Count; i++)
        {
            if (landslideSmokeSystems[i] != null)
                landslideSmokeSystems[i].Play();
        }
    }

    void UpdateLongsor()
    {
        for (int i = 0; i < boulders.Count; i++)
        {
            RollingBoulder b = boulders[i];
            if (b.tr == null) continue;

            b.progress += (b.speed / Mathf.Max(1f, landslideDistance)) * Time.deltaTime;
            if (b.progress > 1f)
            {
                b.progress -= 1f;
                b.lateralOffset = Random.Range(-2.4f, 2.4f);
            }

            PositionBoulder(b);
            b.tr.Rotate(b.spinAxis, b.speed * 140f * Time.deltaTime, Space.World);
            boulders[i] = b;
        }
    }

    void PositionBoulder(RollingBoulder b)
    {
        Vector3 right = Vector3.Cross(Vector3.up, uphillDir).normalized;
        Vector3 startPos = transform.position + uphillDir * landslideDistance + right * b.lateralOffset;
        Vector3 endPos = transform.position - uphillDir * 1.5f + right * b.lateralOffset;
        Vector3 pos = Vector3.Lerp(startPos, endPos, b.progress);
        pos.y = GetGroundY(pos) + b.radius * 0.45f;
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

    ParticleSystem FindTruckSmoke()
    {
        if (referenceTruckSmoke != null) return referenceTruckSmoke;

        ParticleSystem fallback = null;
        ParticleSystem[] allPS = Resources.FindObjectsOfTypeAll<ParticleSystem>();
        foreach (var ps in allPS)
        {
            if (ps.gameObject.scene.rootCount == 0) continue;
            if (ps.gameObject.name == "AsapVFX")
            {
                if (ps.transform.parent != null && ps.transform.parent.name == "Truck")
                    return ps;
                if (fallback == null) fallback = ps;
            }
        }
        return fallback;
    }

    // 5. KERACUNAN: Kabut asap hijau tipis (memakai mesh & gaya asap truk)
    void BuildKeracunan()
    {
        ParticleSystem truckSmoke = FindTruckSmoke();

        GameObject fogObj = new GameObject("KabutAsapHijau");
        fogObj.transform.SetParent(vfxRoot.transform, false);
        Vector3 baseWorld = transform.position;
        fogObj.transform.position = new Vector3(baseWorld.x, GetGroundY(baseWorld) + 0.5f, baseWorld.z);

        toxicSmokePS = fogObj.AddComponent<ParticleSystem>();
        toxicSmokePS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = toxicSmokePS.main;
        main.duration = 5f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
        main.startColor = new Color(0.32f, 0.9f, 0.35f, 0.22f);
        main.gravityModifier = -0.015f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        var emission = toxicSmokePS.emission;
        emission.enabled = true;
        emission.rateOverTime = 12f;

        var shape = toxicSmokePS.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 2.8f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var colLife = toxicSmokePS.colorOverLifetime;
        colLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(0.35f, 0.95f, 0.38f), 0f),
                new GradientColorKey(new Color(0.25f, 0.78f, 0.28f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.22f, 0.25f),
                new GradientAlphaKey(0.18f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(grad);

        var psRenderer = fogObj.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            if (truckSmoke != null)
            {
                var truckRend = truckSmoke.GetComponent<ParticleSystemRenderer>();
                if (truckRend != null && truckRend.mesh != null)
                {
                    psRenderer.renderMode = ParticleSystemRenderMode.Mesh;
                    psRenderer.mesh = truckRend.mesh;
                }
            }
            psRenderer.sharedMaterial = GetToxicMaterial();
            psRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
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

    static Material CreateURPTransparentMaterial(Color color, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return mat;
    }

    static Material GetWaterMaterial()
    {
        if (cachedWaterMat == null)
            cachedWaterMat = CreateURPTransparentMaterial(new Color(0.14f, 0.56f, 0.88f, 0.58f), 0.92f);
        return cachedWaterMat;
    }

    static Material GetToxicMaterial()
    {
        if (cachedToxicMat == null)
            cachedToxicMat = CreateURPTransparentMaterial(new Color(0.3f, 0.88f, 0.34f, 0.22f), 0.1f);
        return cachedToxicMat;
    }

    Material GetDirtMaterial()
    {
        if (instanceDirtMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            instanceDirtMat = new Material(shader);
            if (instanceDirtMat.HasProperty("_Smoothness")) instanceDirtMat.SetFloat("_Smoothness", 0.1f);
        }
        ApplyDirtColor(instanceDirtMat, boulderColor);
        return instanceDirtMat;
    }

    static void ApplyDirtColor(Material mat, Color color)
    {
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
    }

    static Material GetSparkMaterial()
    {
        if (cachedSparkMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            cachedSparkMat = new Material(shader);
            Color glow = new Color(1f, 0.92f, 0.45f, 1f);
            cachedSparkMat.color = glow;
            if (cachedSparkMat.HasProperty("_BaseColor")) cachedSparkMat.SetColor("_BaseColor", glow);
        }
        return cachedSparkMat;
    }
}
