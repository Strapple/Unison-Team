using UnityEngine;

/// <summary>
/// Menghidupkan atmosfer dunia peta Gameplay secara dinamis:
/// - Siklus pencahayaan Siang (1 PM) -> Golden Hour (4 PM) -> Senja (5:30 PM) -> Menjelang Malam (7 PM)
/// - Efek cuaca global sesuai EventManager (Hujan + kilat jauh, Longsor/berdebu, atau Cerah dengan partikel cahaya/kunang-kunang)
/// - Otomatis menonaktifkan efek outdoor & mengembalikan cahaya asli saat masuk Shop (indoor).
/// </summary>
public class WorldAtmosphereController : MonoBehaviour
{
    public static WorldAtmosphereController Instance { get; private set; }

    public enum WeatherState
    {
        Clear,
        Rain,
        Dusty
    }

    [Header("Dynamic Lighting")]
    public bool enableDayNightCycle = true;
    public bool enableAtmosphericFog = true;
    [Range(0f, 0.015f)] public float clearFogDensity = 0.0028f;
    [Range(0f, 0.02f)] public float rainFogDensity = 0.0062f;
    [Range(0f, 0.02f)] public float dustyFogDensity = 0.0052f;

    [Header("Weather & Ambient Particles")]
    public bool enableWeatherParticles = true;
    public bool enableLightningInRain = true;

    public WeatherState CurrentWeather { get; private set; } = WeatherState.Clear;
    public bool IsIndoorMode { get; private set; } = false;

    /// <summary>True saat senja/malam (>= 5:15 PM) atau saat hujan deras — dipakai truk untuk menyalakan lampu depan.</summary>
    public bool IsLowLight
    {
        get
        {
            if (IsIndoorMode) return false;
            if (CurrentWeather == WeatherState.Rain) return true;
            return GetDayProgress01() >= 0.70f; // ~5:12 PM ke atas
        }
    }

    private Light sunLight;
    private Quaternion baseSunRotation;
    private Color baseSunColor = Color.white;
    private float baseSunIntensity = 1.2f;

    private bool baseFogEnabled;
    private FogMode baseFogMode;
    private Color baseFogColor;
    private float baseFogDensity;
    private Color baseAmbientLight;

    private float weatherBlendRain = 0f;
    private float weatherBlendDust = 0f;
    private float lightningTimer = 8f;
    private float lightningFlashIntensity = 0f;

    private GameObject weatherRoot;
    private ParticleSystem globalRainPS;
    private ParticleSystem globalDustPS;
    private ParticleSystem ambientMotesPS;

    private static Texture2D cachedSoftDotTex;
    private static Texture2D cachedRainStreakTex;
    private static Material cachedRainMat;
    private static Material cachedDustMat;
    private static Material cachedMotesMat;

    public static WorldAtmosphereController EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<WorldAtmosphereController>();
        if (Instance != null) return Instance;

        GameObject go = new GameObject("WorldAtmosphereController");
        Instance = go.AddComponent<WorldAtmosphereController>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CacheSceneLighting();
        BuildWeatherParticles();
    }

    void OnDestroy()
    {
        RestoreBaseLighting();
        if (Instance == this) Instance = null;
    }

    void CacheSceneLighting()
    {
        Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional && lights[i].gameObject.activeInHierarchy)
            {
                sunLight = lights[i];
                break;
            }
        }
        if (sunLight == null && RenderSettings.sun != null)
            sunLight = RenderSettings.sun;

        if (sunLight != null)
        {
            baseSunRotation = sunLight.transform.rotation;
            baseSunColor = sunLight.color;
            baseSunIntensity = sunLight.intensity;
        }

        baseFogEnabled = RenderSettings.fog;
        baseFogMode = RenderSettings.fogMode;
        baseFogColor = RenderSettings.fogColor;
        baseFogDensity = RenderSettings.fogDensity;
        baseAmbientLight = RenderSettings.ambientLight;
    }

    void RestoreBaseLighting()
    {
        if (sunLight != null)
        {
            sunLight.transform.rotation = baseSunRotation;
            sunLight.color = baseSunColor;
            sunLight.intensity = baseSunIntensity;
        }

        RenderSettings.fog = baseFogEnabled;
        RenderSettings.fogMode = baseFogMode;
        RenderSettings.fogColor = baseFogColor;
        RenderSettings.fogDensity = baseFogDensity;
        RenderSettings.ambientLight = baseAmbientLight;
    }

    public void SetWeather(WeatherState weather)
    {
        CurrentWeather = weather;
        if (weather == WeatherState.Rain)
            lightningTimer = Random.Range(6f, 12f);
        SyncParticlePlayback();
    }

    public void SetWeatherFromEvent(EventData evt)
    {
        if (evt == null)
        {
            SetWeather(WeatherState.Clear);
            return;
        }

        switch (evt.eventType)
        {
            case EventType.Hujan:
                SetWeather(WeatherState.Rain);
                break;
            case EventType.Longsor:
                SetWeather(WeatherState.Dusty);
                break;
            default:
                SetWeather(WeatherState.Clear);
                break;
        }
    }

    public void SetIndoorMode(bool indoor)
    {
        if (IsIndoorMode == indoor) return;
        IsIndoorMode = indoor;

        if (IsIndoorMode)
        {
            RestoreBaseLighting();
            if (weatherRoot != null) weatherRoot.SetActive(false);
        }
        else
        {
            if (weatherRoot != null) weatherRoot.SetActive(true);
            SyncParticlePlayback();
        }
    }

    /// <summary>0 = 1 PM (siang), 0.5 = 4 PM (golden hour), 0.78 = ~5:40 PM (senja), 1 = 7 PM (menjelang malam).</summary>
    public float GetDayProgress01()
    {
        if (TimeManager.Instance == null) return 0.15f;
        float exactHour = TimeManager.Instance.ExactHour12; // 1.0 .. 7.0+
        return Mathf.Clamp01((exactHour - 1f) / 6f);
    }

    void Update()
    {
        if (IsIndoorMode) return;

        float dt = Time.deltaTime;
        float targetRain = (CurrentWeather == WeatherState.Rain) ? 1f : 0f;
        float targetDust = (CurrentWeather == WeatherState.Dusty) ? 1f : 0f;
        weatherBlendRain = Mathf.MoveTowards(weatherBlendRain, targetRain, dt * 0.8f);
        weatherBlendDust = Mathf.MoveTowards(weatherBlendDust, targetDust, dt * 0.8f);

        UpdateLightning(dt);
        if (enableDayNightCycle)
            UpdateLightingAndFog();

        UpdateWeatherFollowCamera();
    }

    void UpdateLightning(float dt)
    {
        if (lightningFlashIntensity > 0f)
        {
            lightningFlashIntensity = Mathf.MoveTowards(lightningFlashIntensity, 0f, dt * 6.5f);
        }

        if (!enableLightningInRain || CurrentWeather != WeatherState.Rain) return;

        lightningTimer -= dt;
        if (lightningTimer <= 0f)
        {
            lightningFlashIntensity = Random.Range(0.9f, 1.55f);
            lightningTimer = Random.Range(7.5f, 15f);
        }
    }

    void UpdateLightingAndFog()
    {
        float p = GetDayProgress01();

        // Kurva warna & intensitas matahari alami: Siang -> Golden Hour -> Senja -> Menjelang Malam
        Color sunCol;
        Color ambientCol;
        Color fogCol;
        float sunIntensity;

        if (p < 0.45f)
        {
            float t = p / 0.45f;
            sunCol = Color.Lerp(new Color(1.0f, 0.97f, 0.90f), new Color(1.0f, 0.86f, 0.62f), t);
            ambientCol = Color.Lerp(new Color(0.56f, 0.63f, 0.72f), new Color(0.58f, 0.55f, 0.52f), t);
            fogCol = Color.Lerp(new Color(0.76f, 0.85f, 0.92f), new Color(0.88f, 0.78f, 0.66f), t);
            sunIntensity = Mathf.Lerp(baseSunIntensity, baseSunIntensity * 1.05f, t);
        }
        else if (p < 0.78f)
        {
            float t = (p - 0.45f) / 0.33f;
            sunCol = Color.Lerp(new Color(1.0f, 0.86f, 0.62f), new Color(1.0f, 0.55f, 0.32f), t);
            ambientCol = Color.Lerp(new Color(0.58f, 0.55f, 0.52f), new Color(0.42f, 0.34f, 0.44f), t);
            fogCol = Color.Lerp(new Color(0.88f, 0.78f, 0.66f), new Color(0.68f, 0.47f, 0.46f), t);
            sunIntensity = Mathf.Lerp(baseSunIntensity * 1.05f, baseSunIntensity * 0.76f, t);
        }
        else
        {
            float t = (p - 0.78f) / 0.22f;
            sunCol = Color.Lerp(new Color(1.0f, 0.55f, 0.32f), new Color(0.48f, 0.56f, 0.82f), t);
            ambientCol = Color.Lerp(new Color(0.42f, 0.34f, 0.44f), new Color(0.24f, 0.28f, 0.42f), t);
            fogCol = Color.Lerp(new Color(0.68f, 0.47f, 0.46f), new Color(0.24f, 0.29f, 0.44f), t);
            sunIntensity = Mathf.Lerp(baseSunIntensity * 0.76f, baseSunIntensity * 0.45f, t);
        }

        // Modulasi cuaca Hujan (mendung sejuk & lebih gelap)
        if (weatherBlendRain > 0.001f)
        {
            sunCol = Color.Lerp(sunCol, new Color(0.66f, 0.74f, 0.86f), weatherBlendRain * 0.72f);
            ambientCol = Color.Lerp(ambientCol, new Color(0.34f, 0.40f, 0.48f), weatherBlendRain * 0.65f);
            fogCol = Color.Lerp(fogCol, new Color(0.45f, 0.52f, 0.60f), weatherBlendRain * 0.78f);
            sunIntensity *= Mathf.Lerp(1f, 0.58f, weatherBlendRain);
        }

        // Modulasi cuaca Longsor (berdebu hangat kecokelatan)
        if (weatherBlendDust > 0.001f)
        {
            sunCol = Color.Lerp(sunCol, new Color(0.95f, 0.78f, 0.58f), weatherBlendDust * 0.55f);
            ambientCol = Color.Lerp(ambientCol, new Color(0.55f, 0.47f, 0.38f), weatherBlendDust * 0.5f);
            fogCol = Color.Lerp(fogCol, new Color(0.72f, 0.60f, 0.46f), weatherBlendDust * 0.72f);
            sunIntensity *= Mathf.Lerp(1f, 0.85f, weatherBlendDust);
        }

        // Kilat jauh saat hujan
        if (lightningFlashIntensity > 0.01f)
        {
            sunCol = Color.Lerp(sunCol, new Color(0.85f, 0.93f, 1f), Mathf.Clamp01(lightningFlashIntensity * 0.6f));
            sunIntensity += lightningFlashIntensity * 1.1f;
            fogCol = Color.Lerp(fogCol, new Color(0.78f, 0.86f, 0.96f), Mathf.Clamp01(lightningFlashIntensity * 0.35f));
        }

        if (sunLight != null)
        {
            sunLight.color = sunCol;
            sunLight.intensity = sunIntensity;

            // Rotasi sudut matahari halus agar bayangan memanjang secara natural menjelang sore
            Vector3 baseEuler = baseSunRotation.eulerAngles;
            float pitch = Mathf.Lerp(54f, 18f, p);
            float yaw = baseEuler.y + Mathf.Lerp(-22f, 38f, p);
            sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        RenderSettings.ambientLight = ambientCol;

        if (enableAtmosphericFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogCol;
            float targetDensity = clearFogDensity;
            targetDensity = Mathf.Lerp(targetDensity, rainFogDensity, weatherBlendRain);
            targetDensity = Mathf.Lerp(targetDensity, dustyFogDensity, weatherBlendDust);
            RenderSettings.fogDensity = targetDensity;
        }

        // Ubah warna ambient motes jadi kunang-kunang hangat saat senja
        if (ambientMotesPS != null)
        {
            var main = ambientMotesPS.main;
            bool duskFireflies = p >= 0.65f && CurrentWeather == WeatherState.Clear;
            main.startColor = duskFireflies
                ? new Color(1f, 0.88f, 0.38f, 0.85f)
                : new Color(1f, 0.96f, 0.82f, 0.42f);
        }
    }

    void UpdateWeatherFollowCamera()
    {
        if (weatherRoot == null || Camera.main == null) return;

        Transform camTr = Camera.main.transform;
        // Proyeksi ke pusat pandang di ketinggian tanah sekitar peta
        Vector3 lookPos = camTr.position + camTr.forward * 22f;
        lookPos.y = 0f;
        weatherRoot.transform.position = lookPos;
    }

    void BuildWeatherParticles()
    {
        weatherRoot = new GameObject("WorldWeatherEffects");
        weatherRoot.transform.SetParent(transform, false);

        // 1. Global Rain Curtain (untuk Event Hujan)
        globalRainPS = CreateWeatherPS("GlobalRainCurtain", new Vector3(0f, 24f, 0f), GetRainMaterial());
        var rMain = globalRainPS.main;
        rMain.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.35f);
        rMain.startSpeed = new ParticleSystem.MinMaxCurve(20f, 26f);
        rMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
        rMain.startColor = new Color(0.78f, 0.88f, 0.98f, 0.48f);
        rMain.maxParticles = 420;

        var rEmit = globalRainPS.emission;
        rEmit.rateOverTime = 260f;

        var rShape = globalRainPS.shape;
        rShape.shapeType = ParticleSystemShapeType.Box;
        rShape.scale = new Vector3(46f, 2f, 46f);
        globalRainPS.transform.localRotation = Quaternion.Euler(100f, 16f, 0f);

        var rRend = globalRainPS.GetComponent<ParticleSystemRenderer>();
        if (rRend != null)
        {
            rRend.renderMode = ParticleSystemRenderMode.Stretch;
            rRend.lengthScale = 6.5f;
            rRend.velocityScale = 0.08f;
        }

        // 2. Global Airborne Dust (untuk Event Longsor)
        globalDustPS = CreateWeatherPS("GlobalDustWind", new Vector3(0f, 4.5f, 0f), GetDustMaterial());
        var dMain = globalDustPS.main;
        dMain.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
        dMain.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
        dMain.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.15f);
        dMain.startColor = new Color(0.76f, 0.64f, 0.48f, 0.28f);
        dMain.maxParticles = 120;

        var dEmit = globalDustPS.emission;
        dEmit.rateOverTime = 28f;

        var dShape = globalDustPS.shape;
        dShape.shapeType = ParticleSystemShapeType.Box;
        dShape.scale = new Vector3(42f, 7f, 42f);

        var dNoise = globalDustPS.noise;
        dNoise.enabled = true;
        dNoise.strength = 0.8f;
        dNoise.frequency = 0.25f;

        // 3. Ambient Sunlit Motes / Kunang-Kunang Senja (untuk cuaca cerah)
        ambientMotesPS = CreateWeatherPS("AmbientSunMotes", new Vector3(0f, 3.5f, 0f), GetMotesMaterial());
        var mMain = ambientMotesPS.main;
        mMain.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.0f);
        mMain.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
        mMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
        mMain.startColor = new Color(1f, 0.96f, 0.82f, 0.42f);
        mMain.maxParticles = 75;

        var mEmit = ambientMotesPS.emission;
        mEmit.rateOverTime = 14f;

        var mShape = ambientMotesPS.shape;
        mShape.shapeType = ParticleSystemShapeType.Box;
        mShape.scale = new Vector3(38f, 6f, 38f);

        var mNoise = ambientMotesPS.noise;
        mNoise.enabled = true;
        mNoise.strength = 0.6f;
        mNoise.frequency = 0.3f;

        var mCol = ambientMotesPS.colorOverLifetime;
        mCol.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.25f),
                new GradientAlphaKey(0.85f, 0.75f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        mCol.color = new ParticleSystem.MinMaxGradient(g);

        SyncParticlePlayback();
    }

    void SyncParticlePlayback()
    {
        if (!enableWeatherParticles || IsIndoorMode)
        {
            SetPSActive(globalRainPS, false);
            SetPSActive(globalDustPS, false);
            SetPSActive(ambientMotesPS, false);
            return;
        }

        SetPSActive(globalRainPS, CurrentWeather == WeatherState.Rain);
        SetPSActive(globalDustPS, CurrentWeather == WeatherState.Dusty);
        SetPSActive(ambientMotesPS, CurrentWeather == WeatherState.Clear);
    }

    static void SetPSActive(ParticleSystem ps, bool active)
    {
        if (ps == null) return;
        if (active)
        {
            if (!ps.isPlaying) ps.Play();
        }
        else
        {
            if (ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    ParticleSystem CreateWeatherPS(string name, Vector3 localPos, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(weatherRoot.transform, false);
        obj.transform.localPosition = localPos;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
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

    static Texture2D GetSoftDotTexture()
    {
        if (cachedSoftDotTex != null) return cachedSoftDotTex;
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
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, r * r));
            }
        }
        tex.Apply();
        cachedSoftDotTex = tex;
        return cachedSoftDotTex;
    }

    static Texture2D GetRainStreakTexture()
    {
        if (cachedRainStreakTex != null) return cachedRainStreakTex;
        const int w = 16;
        const int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f;
                float v = (y + 0.5f) / h * 2f - 1f;
                float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u)), 1.8f) * Mathf.Clamp01(1f - Mathf.Abs(v));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedRainStreakTex = tex;
        return cachedRainStreakTex;
    }

    static Material CreateParticleMat(Texture2D tex, bool additive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.color = Color.white;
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

    static Material GetRainMaterial()
    {
        if (cachedRainMat == null) cachedRainMat = CreateParticleMat(GetRainStreakTexture(), false);
        return cachedRainMat;
    }

    static Material GetDustMaterial()
    {
        if (cachedDustMat == null) cachedDustMat = CreateParticleMat(GetSoftDotTexture(), false);
        return cachedDustMat;
    }

    static Material GetMotesMaterial()
    {
        if (cachedMotesMat == null) cachedMotesMat = CreateParticleMat(GetSoftDotTexture(), true);
        return cachedMotesMat;
    }
}
