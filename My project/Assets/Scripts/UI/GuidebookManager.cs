using UnityEngine;
using UnityEngine.UI;

public class GuidebookManager : MonoBehaviour
{
    [Header("UI Panel")]
    public GameObject guidebookPanel;

    [Header("UI Content")]
    public Text txtTitle;
    public Text txtSolution;
    public Image imgGuidebook; // <-- TAMBAHAN: Untuk menampilkan gambar

    [Header("Halaman Guidebook (Isi Manual di Inspector)")]
    public string[] pageTitles;
    [TextArea] public string[] pageSolutions;
    public Sprite[] pageImages; // <-- TAMBAHAN: Array untuk gambar

    private int currentPageIndex = 0;

    void Start()
    {
        if (guidebookPanel != null) guidebookPanel.SetActive(false);
    }

    public void OpenGuidebook()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(7)) return;
        currentPageIndex = 0;
        guidebookPanel.SetActive(true);
        UpdatePageUI();

        // TAMBAHAN TUTORIAL: Pemain membuka Guidebook -> lanjut ke Step 8 (tutup Guidebook)
        TutorialManager.Instance?.NextStep();
    }

    public void CloseGuidebook()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.AllowOnlyStep(8)) return;
        guidebookPanel.SetActive(false);

        // TAMBAHAN TUTORIAL: Pemain menutup Guidebook -> lanjut ke Step 9 (klik ikon truk)
        TutorialManager.Instance?.NextStep();
    }

    public void NextPage()
    {
        if (currentPageIndex < pageTitles.Length - 1)
        {
            currentPageIndex++;
            UpdatePageUI();
        }
    }

    public void PreviousPage()
    {
        if (currentPageIndex > 0)
        {
            currentPageIndex--;
            UpdatePageUI();
        }
    }

    void UpdatePageUI()
    {
        if (pageTitles.Length > 0 && pageSolutions.Length > 0)
        {
            txtTitle.text = pageTitles[currentPageIndex];
            txtSolution.text = pageSolutions[currentPageIndex];
        }

        // TAMBAHAN: Mengatur gambar per halaman
        if (imgGuidebook != null)
        {
            if (pageImages.Length > currentPageIndex && pageImages[currentPageIndex] != null)
            {
                imgGuidebook.sprite = pageImages[currentPageIndex];
                imgGuidebook.gameObject.SetActive(true);
            }
            else
            {
                imgGuidebook.gameObject.SetActive(false); // Sembunyikan jika gambar tidak ada
            }
        }
    }
}