using UnityEngine;
using System.Collections;

public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance;

    [Header("Audio Source")]
    public AudioSource bgmSource;

    [Header("Audio Clips")]
    public AudioClip mainBGM; // Musik untuk Menu & Peta
    public AudioClip shopBGM; // Musik untuk Toko

    [Header("Settings")]
    public float fadeDuration = 1.5f; // Durasi transisi (detik)

    private float defaultVolume = 0.5f;
    private Coroutine fadeCoroutine;

    void Awake()
    {
        // Singleton agar musik tidak terputus saat pindah scene/hari
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            if (bgmSource == null) bgmSource = GetComponent<AudioSource>();
            if (bgmSource != null) defaultVolume = bgmSource.volume;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (bgmSource == null) bgmSource = GetComponent<AudioSource>();
        if (bgmSource != null) defaultVolume = bgmSource.volume;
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

    private void PlayBGM(AudioClip newClip)
    {
        if (newClip == null) return;

        // Jika musik yang diminta sudah diputar, jangan ulangi
        if (bgmSource.clip == newClip && bgmSource.isPlaying) return;

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeToNewClip(newClip));
    }

    // Coroutine untuk transisi halus (Fade Out -> Ganti Lagu -> Fade In)
    IEnumerator FadeToNewClip(AudioClip newClip)
    {
        // Fade Out
        if (bgmSource.isPlaying)
        {
            float startVol = bgmSource.volume;
            for (float t = 0; t < fadeDuration; t += Time.deltaTime)
            {
                bgmSource.volume = Mathf.Lerp(startVol, 0, t / fadeDuration);
                yield return null;
            }
            bgmSource.volume = 0;
        }

        // Ganti Lagu & Play
        bgmSource.clip = newClip;
        bgmSource.Play();

        // Fade In
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            bgmSource.volume = Mathf.Lerp(0, defaultVolume, t / fadeDuration);
            yield return null;
        }
        bgmSource.volume = defaultVolume;
    }
}