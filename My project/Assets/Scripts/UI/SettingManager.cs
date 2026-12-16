using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject settingPanel;
    public Slider musicSlider;
    public Button btnLanjut;
    public Button btnMenuUtama;

    [Header("Audio")]
    public AudioSource musicSource;

    [Header("Scene Settings")]
    public string mainMenuSceneName = "Main Menu";
    public bool pauseGameWhenOpen = true;

    private const string MusicVolPrefKey = "MusicVolume";

    void Start()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);

        float defaultVol = musicSource != null ? musicSource.volume : 1f;
        float savedVol = PlayerPrefs.GetFloat(MusicVolPrefKey, defaultVol);

        if (musicSource != null)
            musicSource.volume = savedVol;
        if (BGMManager.Instance != null)
            BGMManager.Instance.SetMasterVolume(savedVol);

        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.value = savedVol;
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (btnLanjut != null)
            btnLanjut.onClick.AddListener(CloseSetting);

        if (btnMenuUtama != null)
            btnMenuUtama.onClick.AddListener(GoToMainMenu);
    }

    public void OpenSetting()
    {
        if (settingPanel != null)
            settingPanel.SetActive(true);

        if (pauseGameWhenOpen)
            Time.timeScale = 0f;
    }

    public void CloseSetting()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);

        if (pauseGameWhenOpen)
            Time.timeScale = 1f;
    }

    public void OnMusicVolumeChanged(float value)
    {
        if (musicSource != null)
            musicSource.volume = value;
        if (BGMManager.Instance != null)
            BGMManager.Instance.SetMasterVolume(value);

        PlayerPrefs.SetFloat(MusicVolPrefKey, value);
        PlayerPrefs.Save();
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;

        MissionTimer timer = FindFirstObjectByType<MissionTimer>(FindObjectsInactive.Include);
        if (timer != null)
            timer.StopAllTimers();

        if (TimeManager.Instance != null)
            TimeManager.Instance.ResetTime();

        if (GameManager.Instance != null)
            GameManager.Instance.ResetGame();

        SceneManager.LoadScene(mainMenuSceneName);
    }
}
