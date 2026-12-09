using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attached to QuestPopupPanel so that when the Dispatch (Kirim Bantuan) overlay opens,
/// conflicting map HUD elements (CommentBox, Truck button, Guidebook, Shop) hide cleanly
/// and restore their exact previous state when closed — eliminating all HUD collisions.
/// </summary>
public class CozyDispatchFocusHelper : MonoBehaviour
{
    [Header("HUD Elements to Temporarily Hide While Dispatch Is Open")]
    public List<GameObject> hideWhileActive = new List<GameObject>();

    private readonly Dictionary<GameObject, bool> previousStates = new Dictionary<GameObject, bool>();

    private void OnEnable()
    {
        previousStates.Clear();
        foreach (GameObject go in hideWhileActive)
        {
            if (go == null) continue;
            previousStates[go] = go.activeSelf;
            if (go.activeSelf)
                go.SetActive(false);
        }
    }

    private void OnDisable()
    {
        foreach (var kv in previousStates)
        {
            if (kv.Key != null)
                kv.Key.SetActive(kv.Value);
        }
        previousStates.Clear();
    }
}
