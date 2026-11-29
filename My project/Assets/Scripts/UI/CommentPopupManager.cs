using UnityEngine;
using UnityEngine.UI;

public class CommentPopupManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject commentBox;
    public Button btnCloseComment;
    public Button btnOpenComment;

    [Header("Settings")]
    public bool openByDefault = true;

    void Start()
    {
        if (btnCloseComment != null)
            btnCloseComment.onClick.AddListener(CloseComment);

        if (btnOpenComment != null)
            btnOpenComment.onClick.AddListener(OpenComment);

        SetCommentOpen(openByDefault);
    }

    public void OpenComment()
    {
        SetCommentOpen(true);
    }

    public void CloseComment()
    {
        SetCommentOpen(false);
    }

    private void SetCommentOpen(bool isOpen)
    {
        if (commentBox != null)
            commentBox.SetActive(isOpen);

        if (btnOpenComment != null)
            btnOpenComment.gameObject.SetActive(!isOpen);
    }
}
