using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance;

    private enum AmbienceMode
    {
        None,
        Gameplay,
        Shop
    }

    [Header("Audio Source")]
    public AudioSource bgmSource;
    [Tooltip("Opsional. Jika dikosongkan, AudioSource untuk ambience akan dibuat otomatis saat game berjalan.")]
    public AudioSource ambienceSource;

    [Header("Audio Clips (BGM)")]
    public AudioClip mainBGM; // Musik untuk Menu & Peta
    public AudioClip shopBGM; // Musik untuk Toko

    [Header("Ambience Gameplay (3 Slot)")]
    public AudioClip gameplayAmbience; // Slot 1 Ambience Gameplay
    [Range(0f, 1f)] public float gameplayAmbienceVolume = 0.5f;

    public AudioClip gameplayAmbience2; // Slot 2 Ambience Gameplay
    [Range(0f, 1f)] public float gameplayAmbienceVolume2 = 0.5f;

    public AudioClip gameplayAmbience3; // Slot 3 Ambience Gameplay
    [Range(0f, 1f)] public float gameplayAmbienceVolume3 = 0.5f;

    [Header("Ambience Shop (2 Slot)")]
    public AudioClip shopAmbience; // Slot 1 Ambience Shop
    [Range(0f, 1f)] public float shopAmbienceVolume = 0.5f;

    public AudioClip shopAmbience2; // Slot 2 Ambience Shop
    [Range(0f, 1f)] public float shopAmbienceVolume2 = 0.5f;

    [Header("Settings")]
    public float fadeDuration = 1.5f; // Durasi transisi (detik)

    private const int AmbienceLayerCount = 3;
    private const string MusicVolPrefKey = "MusicVolume";
    private float defaultVolume = 0.5f;
    private float masterVolumeScale = 1f;
    private Coroutine fadeCoroutine;
    private AudioSource[] ambienceSources;
    private Coroutine[] ambienceFadeCoroutines;
    private AmbienceMode currentAmbienceMode = AmbienceMode.None;

    void Awake()
    {
        // Singleton agar musik tidak terputus saat pindah scene/hari
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            EnsureAudioSources();
            masterVolumeScale = PlayerPrefs.GetFloat(MusicVolPrefKey, 1f);
            ApplyMasterVolumeImmediate();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    void Start()
    {
        EnsureAudioSources();
    }

    void OnValidate()
    {
        if (!Application.isPlaying || ambienceSources == null) return;

        for (int i = 0; i < ambienceSources.Length; i++)
        {
            if (ambienceSources[i] == null) continue;
            if (ambienceFadeCoroutines != null && ambienceFadeCoroutines[i] != null) continue;

            if (ambienceSources[i].isPlaying)
            {
                ambienceSources[i].volume = GetCurrentTargetAmbienceVolume(i) * masterVolumeScale;
            }
        }
    }

    public void SetMasterVolume(float volume)
    {
        masterVolumeScale = Mathf.Clamp01(volume);
        ApplyMasterVolumeImmediate();
    }

    private void ApplyMasterVolumeImmediate()
    {
        if (bgmSource != null && fadeCoroutine == null)
            bgmSource.volume = defaultVolume * masterVolumeScale;

        if (ambienceSources == null) return;
        for (int i = 0; i < ambienceSources.Length; i++)
        {
            if (ambienceSources[i] == null) continue;
            if (ambienceFadeCoroutines != null && ambienceFadeCoroutines[i] != null) continue;
            if (ambienceSources[i].isPlaying)
                ambienceSources[i].volume = GetCurrentTargetAmbienceVolume(i) * masterVolumeScale;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Gameplay")
        {
            StopAmbience();
        }
    }

    private void EnsureAudioSources()
    {
        if (bgmSource == null) bgmSource = GetComponent<AudioSource>();
        if (bgmSource != null) defaultVolume = bgmSource.volume;

        if (ambienceSources == null || ambienceSources.Length != AmbienceLayerCount)
        {
            ambienceSources = new AudioSource[AmbienceLayerCount];
        }

        if (ambienceFadeCoroutines == null || ambienceFadeCoroutines.Length != AmbienceLayerCount)
        {
            ambienceFadeCoroutines = new Coroutine[AmbienceLayerCount];
        }

        if (ambienceSource == null)
        {
            ambienceSource = CreateAmbienceAudioSource();
        }
        else
        {
            ambienceSource.loop = true;
        }

        ambienceSources[0] = ambienceSource;

        for (int i = 1; i < AmbienceLayerCount; i++)
        {
            if (ambienceSources[i] == null)
            {
                ambienceSources[i] = CreateAmbienceAudioSource();
            }
            else
            {
                ambienceSources[i].loop = true;
            }
        }
    }

    private AudioSource CreateAmbienceAudioSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    // Fungsi untuk memutar BGM Utama (Menu/Peta)
    public void PlayMainBGM()
    {
        PlayBGM(mainBGM);
    }

    // Fungsi untuk memutar BGM Toko
    public void PlayShopBGM()
    {
        PlayBGM(shopBGM);
    }

    // Fungsi untuk memutar semua layer Ambience Gameplay (3 slot)
    public void PlayGameplayAmbience()
    {
        currentAmbienceMode = AmbienceMode.Gameplay;
        PlayAmbienceLayer(0, gameplayAmbience, gameplayAmbienceVolume);
        PlayAmbienceLayer(1, gameplayAmbience2, gameplayAmbienceVolume2);
        PlayAmbienceLayer(2, gameplayAmbience3, gameplayAmbienceVolume3);
    }

    // Fungsi untuk memutar semua layer Ambience Shop (2 slot, slot ke-3 otomatis dimatikan)
    public void PlayShopAmbience()
    {
        currentAmbienceMode = AmbienceMode.Shop;
        PlayAmbienceLayer(0, shopAmbience, shopAmbienceVolume);
        PlayAmbienceLayer(1, shopAmbience2, shopAmbienceVolume2);
        PlayAmbienceLayer(2, null, 0f);
    }

    // Fungsi untuk menghentikan semua Ambience dengan fade out
    public void StopAmbience()
    {
        currentAmbienceMode = AmbienceMode.None;
        for (int i = 0; i < AmbienceLayerCount; i++)
        {
            PlayAmbienceLayer(i, null, 0f);
        }
    }

    private void PlayBGM(AudioClip newClip)
    {
        if (newClip == null || bgmSource == null) return;

        // Jika musik yang diminta sudah diputar, jangan ulangi
        if (bgmSource.clip == newClip && bgmSource.isPlaying) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeToNewClip(newClip));
    }

    private void PlayAmbienceLayer(int layerIndex, AudioClip newClip, float targetVolume)
    {
        EnsureAudioSources();
        if (layerIndex < 0 || layerIndex >= ambienceSources.Length) return;

        AudioSource src = ambienceSources[layerIndex];
        if (src == null) return;

        // Jika clip yang diminta kosong, matikan layer ambience yang sedang berjalan
        if (newClip == null)
        {
            if (ambienceFadeCoroutines[layerIndex] != null) StopCoroutine(ambienceFadeCoroutines[layerIndex]);
            if (src.isPlaying)
            {
                ambienceFadeCoroutines[layerIndex] = StartCoroutine(FadeOutAmbience(layerIndex));
            }
            return;
        }

        // Jika ambience yang sama sudah diputar di layer ini, cukup sesuaikan volumenya
        if (src.clip == newClip && src.isPlaying)
        {
            if (ambienceFadeCoroutines[layerIndex] != null) StopCoroutine(ambienceFadeCoroutines[layerIndex]);
            ambienceFadeCoroutines[layerIndex] = null;
            src.volume = targetVolume * masterVolumeScale;
            return;
        }

        if (ambienceFadeCoroutines[layerIndex] != null) StopCoroutine(ambienceFadeCoroutines[layerIndex]);
        ambienceFadeCoroutines[layerIndex] = StartCoroutine(FadeToNewAmbience(layerIndex, newClip));
    }

    private float GetCurrentTargetAmbienceVolume(int layerIndex)
    {
        if (currentAmbienceMode == AmbienceMode.Gameplay)
        {
            if (layerIndex == 0) return gameplayAmbienceVolume;
            if (layerIndex == 1) return gameplayAmbienceVolume2;
            if (layerIndex == 2) return gameplayAmbienceVolume3;
        }
        else if (currentAmbienceMode == AmbienceMode.Shop)
        {
            if (layerIndex == 0) return shopAmbienceVolume;
            if (layerIndex == 1) return shopAmbienceVolume2;
        }
        return 0f;
    }

    // Coroutine untuk transisi halus BGM (Fade Out -> Ganti Lagu -> Fade In)
    IEnumerator FadeToNewClip(AudioClip newClip)
    {
        if (fadeDuration <= 0f)
        {
            bgmSource.clip = newClip;
            bgmSource.volume = defaultVolume * masterVolumeScale;
            bgmSource.Play();
            fadeCoroutine = null;
            yield break;
        }

        // Fade Out
        if (bgmSource.isPlaying)
        {
            float startVol = bgmSource.volume;
            for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                bgmSource.volume = Mathf.Lerp(startVol, 0f, t / fadeDuration);
                yield return null;
            }
            bgmSource.volume = 0f;
        }

        // Ganti Lagu & Play
        bgmSource.clip = newClip;
        bgmSource.Play();

        // Fade In
        for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            bgmSource.volume = Mathf.Lerp(0f, defaultVolume * masterVolumeScale, t / fadeDuration);
            yield return null;
        }
        bgmSource.volume = defaultVolume * masterVolumeScale;
        fadeCoroutine = null;
    }

    // Coroutine untuk transisi halus per layer Ambience (Fade Out -> Ganti Ambience -> Fade In)
    IEnumerator FadeToNewAmbience(int layerIndex, AudioClip newClip)
    {
        AudioSource src = ambienceSources[layerIndex];

        if (fadeDuration <= 0f)
        {
            src.clip = newClip;
            src.loop = true;
            src.volume = GetCurrentTargetAmbienceVolume(layerIndex) * masterVolumeScale;
            src.Play();
            ambienceFadeCoroutines[layerIndex] = null;
            yield break;
        }

        // Fade Out ambience sebelumnya jika sedang menyala
        if (src.isPlaying)
        {
            float startVol = src.volume;
            for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                src.volume = Mathf.Lerp(startVol, 0f, t / fadeDuration);
                yield return null;
            }
            src.volume = 0f;
        }

        // Ganti Clip & Play
        src.clip = newClip;
        src.loop = true;
        src.Play();

        // Fade In ke volume Inspector
        for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            src.volume = Mathf.Lerp(0f, GetCurrentTargetAmbienceVolume(layerIndex) * masterVolumeScale, t / fadeDuration);
            yield return null;
        }
        src.volume = GetCurrentTargetAmbienceVolume(layerIndex) * masterVolumeScale;
        ambienceFadeCoroutines[layerIndex] = null;
    }

    IEnumerator FadeOutAmbience(int layerIndex)
    {
        AudioSource src = ambienceSources[layerIndex];

        if (fadeDuration > 0f && src.isPlaying)
        {
            float startVol = src.volume;
            for (float t = 0; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                src.volume = Mathf.Lerp(startVol, 0f, t / fadeDuration);
                yield return null;
            }
        }

        src.volume = 0f;
        src.Stop();
        src.clip = null;
        ambienceFadeCoroutines[layerIndex] = null;
    }
}