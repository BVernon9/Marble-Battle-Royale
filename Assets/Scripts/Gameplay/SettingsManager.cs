using UnityEngine;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance { get; private set; }

    private const string DisplayNameKey = "DisplayName";
    private const string MarbleColourKey = "MarbleColourIndex";
    private const string AiCountKey = "AiCount";
    private const string MasterVolumeKey = "MasterVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SfxVolumeKey = "SfxVolume";

    public string DisplayName { get; private set; } = "Player";
    public int MarbleColourIndex { get; private set; } = 0;
    public int AiCount { get; private set; } = 2;

    public float MasterVolume { get; private set; } = 1f;
    public float MusicVolume { get; private set; } = 0.7f;
    public float SfxVolume { get; private set; } = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSettings();
    }

    private void LoadSettings()
    {
        DisplayName =
            PlayerPrefs.GetString(DisplayNameKey, "Player");

        MarbleColourIndex =
            PlayerPrefs.GetInt(MarbleColourKey, 0);

        AiCount =
            PlayerPrefs.GetInt(AiCountKey, 2);

        MasterVolume =
            PlayerPrefs.GetFloat(MasterVolumeKey, 1f);

        MusicVolume =
            PlayerPrefs.GetFloat(MusicVolumeKey, 0.7f);

        SfxVolume =
            PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
    }

    public void SetDisplayName(string newName)
    {
        string cleanedName = newName.Trim();

        if (string.IsNullOrEmpty(cleanedName))
        {
            cleanedName = "Player";
        }

        DisplayName = cleanedName;

        PlayerPrefs.SetString(DisplayNameKey, DisplayName);
        PlayerPrefs.Save();
    }

    public void SetAiCount(int newAiCount)
    {
        AiCount = Mathf.Clamp(newAiCount, 0, 4);

        PlayerPrefs.SetInt(AiCountKey, AiCount);
        PlayerPrefs.Save();
    }

    public void SetMarbleColourIndex(int newColourIndex)
    {
        MarbleColourIndex = Mathf.Max(0, newColourIndex);

        PlayerPrefs.SetInt(
            MarbleColourKey,
            MarbleColourIndex
        );

        PlayerPrefs.Save();
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(
            MasterVolumeKey,
            MasterVolume
        );

        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(
            MusicVolumeKey,
            MusicVolume
        );

        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);

        PlayerPrefs.SetFloat(
            SfxVolumeKey,
            SfxVolume
        );

        PlayerPrefs.Save();
    }
}