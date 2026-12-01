using UnityEngine;
using UnityEngine.UI;

public class TimerSlotUI : MonoBehaviour
{
    [Header("UI References")]
    public Image imgIcon;
    public Slider sliderTime;
    public Text txtTimeLeft;

    private Color defaultTextColor = Color.white;
    private Vector3 defaultTextScale = Vector3.one;
    private bool cachedDefaults = false;

    void CacheDefaults()
    {
        if (cachedDefaults) return;
        if (txtTimeLeft != null)
        {
            defaultTextColor = txtTimeLeft.color;
            defaultTextScale = txtTimeLeft.transform.localScale;
        }
        cachedDefaults = true;
    }

    // Fungsi untuk mengatur data awal saat timer dibuat
    public void Setup(MissionData mission)
    {
        CacheDefaults();

        if (imgIcon != null && mission.missionImage != null)
            imgIcon.sprite = mission.missionImage;

        if (sliderTime != null)
        {
            sliderTime.maxValue = mission.timeLimitInSeconds;
            sliderTime.value = mission.timeLimitInSeconds;
        }

        if (txtTimeLeft != null)
        {
            txtTimeLeft.text = Mathf.CeilToInt(mission.timeLimitInSeconds).ToString() + "s";
            txtTimeLeft.color = defaultTextColor;
            txtTimeLeft.transform.localScale = defaultTextScale;
        }
    }

    // Fungsi yang dipanggil setiap frame oleh MissionTimer
    public void UpdateTime(float currentTime)
    {
        CacheDefaults();
        if (sliderTime != null) sliderTime.value = currentTime;
        if (txtTimeLeft != null)
        {
            txtTimeLeft.text = Mathf.CeilToInt(currentTime).ToString() + "s";
            if (currentTime > 0f && currentTime <= 5f)
            {
                txtTimeLeft.color = Color.red;
                float pulse = 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)) * 0.18f;
                txtTimeLeft.transform.localScale = defaultTextScale * pulse;
            }
            else
            {
                txtTimeLeft.color = defaultTextColor;
                txtTimeLeft.transform.localScale = defaultTextScale;
            }
        }
    }

    // TAMBAHAN: Fungsi untuk menampilkan slot (dipanggil saat misi muncul)
    public void Show()
    {
        gameObject.SetActive(true);
    }

    // TAMBAHAN: Fungsi untuk menyembunyikan slot (dipanggil saat misi belum muncul)
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    // Fungsi untuk menyembunyikan slot saat misi selesai/gagal
    public void StopAndHide()
    {
        gameObject.SetActive(false);
    }
}