using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("UI References")]
    public Slider VolumeSlider;
    public Toggle FullscreenToggle;

    private void Start()
    {
        // Load saved preferences
        if (VolumeSlider != null)
        {
            VolumeSlider.value = PlayerPrefs.GetFloat("MasterVolume", 1f);
            VolumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (FullscreenToggle != null)
        {
            FullscreenToggle.isOn = PlayerPrefs.GetInt("IsFullscreen", Screen.fullScreen ? 1 : 0) == 1;
            FullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        // Apply loaded settings immediately
        ApplySettings();
    }

    public void SetVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat("MasterVolume", volume);
        PlayerPrefs.Save();
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt("IsFullscreen", isFullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplySettings()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        Screen.fullScreen = PlayerPrefs.GetInt("IsFullscreen", Screen.fullScreen ? 1 : 0) == 1;
    }
}
