using UnityEngine;
using UnityEngine.UI;

public class GuidebookManager : MonoBehaviour
{
    [Header("UI Panel")]
    public GameObject guidebookPanel;

    [Header("UI Content")]
    public Text txtTitle;
    public Text txtSolution;
    public Image imgGuidebook;

    [Header("Halaman Guidebook (Isi Manual di Inspector)")]
    public string[] pageTitles;
    [TextArea] public string[] pageSolutions;
    public Sprite[] pageImages;

    private int currentPageIndex = 0;

    void Start()
    {
        if (guidebookPanel != null) guidebookPanel.SetActive(false);
    }

    public void OpenGuidebook()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.OpenGuidebook))
            return;

        currentPageIndex = 0;
        guidebookPanel.SetActive(true);
        UpdatePageUI();

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.OpenGuidebook))
            TutorialManager.Instance.NextStep();
    }

    public void CloseGuidebook()
    {
        if (TutorialManager.Instance != null && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.CloseGuidebook))
            return;

        guidebookPanel.SetActive(false);

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.CloseGuidebook))
            TutorialManager.Instance.NextStep();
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

        if (imgGuidebook != null)
        {
            if (pageImages.Length > currentPageIndex && pageImages[currentPageIndex] != null)
            {
                imgGuidebook.sprite = pageImages[currentPageIndex];
                imgGuidebook.gameObject.SetActive(true);
            }
            else
            {
                imgGuidebook.gameObject.SetActive(false);
            }
        }
    }
}