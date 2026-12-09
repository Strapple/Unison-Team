using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays today's needed items in the Shop as Cozy Colored Tag Pills with Icon + Label
/// (matching the Cozy Modern Pastel mockup instead of plain floating yellow text).
/// </summary>
public class CozyShopNeedsPanel : MonoBehaviour
{
    [Header("Tag Pills (Icon + Text)")]
    public GameObject pillKesehatan;
    public GameObject pillBangunan;
    public GameObject pillPangan;
    public GameObject pillDarurat;
    public GameObject emptyNotice;

    private void OnEnable()
    {
        RefreshNeeds();
    }

    public void RefreshNeeds()
    {
        bool needKesehatan = false;
        bool needBangunan = false;
        bool needPangan = false;
        bool needDarurat = false;

        if (GameManager.Instance != null && GameManager.Instance.dailyMissions != null)
        {
            foreach (MissionData m in GameManager.Instance.dailyMissions)
            {
                if (m == null || string.IsNullOrEmpty(m.correctItemName)) continue;
                string item = m.correctItemName;
                if (item.Contains("Kesehatan") || item.Contains("Obat")) needKesehatan = true;
                else if (item.Contains("Bangunan")) needBangunan = true;
                else if (item.Contains("Pangan")) needPangan = true;
                else if (item.Contains("Darurat") || item.Contains("SDM")) needDarurat = true;
            }
        }

        bool any = needKesehatan || needBangunan || needPangan || needDarurat;
        if (pillKesehatan != null) pillKesehatan.SetActive(needKesehatan);
        if (pillBangunan != null) pillBangunan.SetActive(needBangunan);
        if (pillPangan != null) pillPangan.SetActive(needPangan);
        if (pillDarurat != null) pillDarurat.SetActive(needDarurat);
        if (emptyNotice != null) emptyNotice.SetActive(!any);
    }
}
