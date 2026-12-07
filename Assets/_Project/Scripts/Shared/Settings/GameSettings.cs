using System;
using UnityEngine;
using UnityEngine.InputSystem;

public static class GameSettings
{
    private static string lookSensitivityKey = "settings.lookSensitivity";
    private static string weaponSensitivityKey = "settings.weaponSensitivity";
    private static string masterVolumeKey = "settings.masterVolume";
    private static string sfxVolumeKey = "settings.sfxVolume";
    private static string musicVolumeKey = "settings.musicVolume";
    private static string voiceVolumeKey = "settings.voiceVolume";
    private static string bindingsKey = "settings.bindings";

    public static float LookSensitivity { get; private set; } = 1f;
    public static float WeaponSensitivity { get; private set; } = 1f;
    public static float MasterVolume { get; private set; } = 1f;
    public static float SfxVolume { get; private set; } = 1f;
    public static float MusicVolume { get; private set; } = 1f;
    public static float VoiceVolume { get; private set; } = 1f;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        LookSensitivity = PlayerPrefs.GetFloat(lookSensitivityKey, 1f);
        WeaponSensitivity = PlayerPrefs.GetFloat(weaponSensitivityKey, 1f);
        MasterVolume = PlayerPrefs.GetFloat(masterVolumeKey, 1f);
        SfxVolume = PlayerPrefs.GetFloat(sfxVolumeKey, 1f);
        MusicVolume = PlayerPrefs.GetFloat(musicVolumeKey, 1f);
        VoiceVolume = PlayerPrefs.GetFloat(voiceVolumeKey, 1f);

        InputSystem.actions.RemoveAllBindingOverrides();
        string bindings = PlayerPrefs.GetString(bindingsKey, "");
        if (bindings.Length > 0)
        {
            InputSystem.actions.LoadBindingOverridesFromJson(bindings);
        }

        Apply();
    }

    public static void SetLookSensitivity(float value)
    {
        LookSensitivity = value;
        Apply();
    }

    public static void SetWeaponSensitivity(float value)
    {
        WeaponSensitivity = value;
        Apply();
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = value;
        Apply();
    }

    public static void SetSfxVolume(float value)
    {
        SfxVolume = value;
        Apply();
    }

    public static void SetMusicVolume(float value)
    {
        MusicVolume = value;
        Apply();
    }

    public static void SetVoiceVolume(float value)
    {
        VoiceVolume = value;
        Apply();
    }

    public static void ResetBindings()
    {
        InputSystem.actions.RemoveAllBindingOverrides();
        Save();
        Apply();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat(lookSensitivityKey, LookSensitivity);
        PlayerPrefs.SetFloat(weaponSensitivityKey, WeaponSensitivity);
        PlayerPrefs.SetFloat(masterVolumeKey, MasterVolume);
        PlayerPrefs.SetFloat(sfxVolumeKey, SfxVolume);
        PlayerPrefs.SetFloat(musicVolumeKey, MusicVolume);
        PlayerPrefs.SetFloat(voiceVolumeKey, VoiceVolume);
        PlayerPrefs.SetString(bindingsKey, InputSystem.actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    private static void Apply()
    {
        AudioListener.volume = MasterVolume;

        if (Changed != null)
        {
            Changed();
        }
    }
}
