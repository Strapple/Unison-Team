using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Device Confirmation Popup")]
    public GameObject deviceConfirmPanel;
    public Button btnSelectPC;
    public Button btnSelectMobile;
    public Button btnCloseConfirm;

    void Start()
    {
        Time.timeScale = 1f;

        // Pastikan sesi game sebelumnya (DontDestroyOnLoad GameManager) benar-benar berhenti & ter-reset saat masuk Main Menu
        if (GameManager.Instance != null)
            GameManager.Instance.ResetGame();

        if (deviceConfirmPanel != null)
            deviceConfirmPanel.SetActive(false);

        if (btnSelectPC != null)
            btnSelectPC.onClick.AddListener(OnSelectPCClicked);
        if (btnSelectMobile != null)
            btnSelectMobile.onClick.AddListener(OnSelectMobileClicked);
        if (btnCloseConfirm != null)
            btnCloseConfirm.onClick.AddListener(OnCloseDeviceConfirmClicked);
    }

    public void OnPlayClicked()
    {
        if (deviceConfirmPanel != null)
        {
            deviceConfirmPanel.SetActive(true);
            return;
        }

        // Fallback jika panel belum dipasang
        SceneManager.LoadScene("Gameplay");
    }

    public void OnSelectPCClicked()
    {
        GameManager.IsMobileMode = false;
        SceneManager.LoadScene("Gameplay");
    }

    public void OnSelectMobileClicked()
    {
        GameManager.IsMobileMode = true;
        SceneManager.LoadScene("Gameplay");
    }

    public void OnCloseDeviceConfirmClicked()
    {
        if (deviceConfirmPanel != null)
            deviceConfirmPanel.SetActive(false);
    }

    public void OnQuitClicked()
    {
        Debug.Log("Keluar dari game...");
        Application.Quit();
    }
}
