using UnityEngine;
using UnityEngine.UI;

public class OptionsMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;

    [SerializeField] private Slider lookSensitivitySlider;
    [SerializeField] private Slider weaponSensitivitySlider;

    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider voiceVolumeSlider;

    [SerializeField] private KeybindRow[] keybindRows;
    [SerializeField] private Button resetControlsButton;
    [SerializeField] private Button backButton;

    public bool IsOpen
    {
        get
        {
            return panel.activeSelf;
        }
    }

    public bool IsRebinding
    {
        get
        {
            foreach (KeybindRow row in keybindRows)
            {
                if (row.IsRebinding)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void Awake()
    {
        panel.SetActive(false);

        lookSensitivitySlider.onValueChanged.AddListener(GameSettings.SetLookSensitivity);
        weaponSensitivitySlider.onValueChanged.AddListener(GameSettings.SetWeaponSensitivity);
        masterVolumeSlider.onValueChanged.AddListener(GameSettings.SetMasterVolume);
        sfxVolumeSlider.onValueChanged.AddListener(GameSettings.SetSfxVolume);
        musicVolumeSlider.onValueChanged.AddListener(GameSettings.SetMusicVolume);
        voiceVolumeSlider.onValueChanged.AddListener(GameSettings.SetVoiceVolume);

        resetControlsButton.onClick.AddListener(ResetControls);
        backButton.onClick.AddListener(Close);
    }

    public void Open()
    {
        lookSensitivitySlider.SetValueWithoutNotify(GameSettings.LookSensitivity);
        weaponSensitivitySlider.SetValueWithoutNotify(GameSettings.WeaponSensitivity);
        masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        voiceVolumeSlider.SetValueWithoutNotify(GameSettings.VoiceVolume);

        panel.SetActive(true);
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        GameSettings.Save();
        panel.SetActive(false);
    }

    private void ResetControls()
    {
        GameSettings.ResetBindings();

        foreach (KeybindRow row in keybindRows)
        {
            row.Refresh();
        }
    }
}
