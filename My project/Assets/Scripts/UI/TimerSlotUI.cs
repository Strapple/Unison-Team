using UnityEngine;
using UnityEngine.UI;

public class TimerSlotUI : MonoBehaviour
{
    [Header("UI References")]
    public Image imgIcon;
    public Slider sliderTime;
    public Text txtTimeLeft;

    // Fungsi untuk mengatur data awal saat timer dibuat
    public void Setup(MissionData mission)
    {
        gameObject.SetActive(true);

        if (imgIcon != null && mission.missionImage != null)
            imgIcon.sprite = mission.missionImage;

        if (sliderTime != null)
        {
            sliderTime.maxValue = mission.timeLimitInSeconds;
            sliderTime.value = mission.timeLimitInSeconds;
        }

        if (txtTimeLeft != null)
            txtTimeLeft.text = Mathf.CeilToInt(mission.timeLimitInSeconds).ToString() + "s";
    }

    // Fungsi yang dipanggil setiap frame oleh MissionTimer
    public void UpdateTime(float currentTime)
    {
        if (sliderTime != null) sliderTime.value = currentTime;
        if (txtTimeLeft != null) txtTimeLeft.text = Mathf.CeilToInt(currentTime).ToString() + "s";
    }

    // Fungsi untuk menyembunyikan slot ini saja
    public void StopAndHide()
    {
        gameObject.SetActive(false);
    }
}