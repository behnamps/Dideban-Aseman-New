using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingManager : MonoBehaviour
{
    [Header("Audio Mixer")]
    public AudioMixer mixer;
    public AudioMixer gameSoundMixer;

    [Space(15)]
    public AudioSource audioSourcel;

    public Slider volumeSlider;
    public Slider gameSoundVolumeSlider;
    public Slider gameSensitivitySlider;

    public Toggle toggleSound;
    public Toggle toggleHG;
    public Toggle toggleMG;
    public Toggle toggleLG;

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        string level = GraphicSettings.GetSavedLevel();

        toggleHG.SetIsOnWithoutNotify(level == "High");
        toggleLG.SetIsOnWithoutNotify(level == "Low");
        toggleMG.SetIsOnWithoutNotify(level != "High" && level != "Low");

        GraphicSettings.ApplyGraphic(level);

        bool soundEnabled = PlayerPrefs.GetInt("ActiveSound", 0) == 0;

        toggleSound.SetIsOnWithoutNotify(soundEnabled);
        ToggleActiveSound(soundEnabled);

        float volume = PlayerPrefs.GetFloat("sliderValue", volumeSlider.value);
        float gameVolume = PlayerPrefs.GetFloat("GameSoundValue", gameSoundVolumeSlider.value);
        float sensitivity = LoadSensitivity();

        volumeSlider.SetValueWithoutNotify(volume);
        gameSoundVolumeSlider.SetValueWithoutNotify(gameVolume);
        gameSensitivitySlider.SetValueWithoutNotify(sensitivity);

        SetVolume(volume);
        SetVolumeGameSound(gameVolume);
        SetSensitivity(sensitivity);
    }

    public void SetVolume(float value)
    {
        PlayerPrefs.SetFloat("sliderValue", value);

        mixer.SetFloat(
            "volume",
            Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f
        );
    }

    public void SetVolumeGameSound(float value)
    {
        PlayerPrefs.SetFloat("GameSoundValue", value);

        gameSoundMixer.SetFloat(
            "GameSoundVolume",
            Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f
        );
    }

    public void SetSensitivity(float value)
    {
        SecurePrefs.SetFloat("GameSensitivity", value);
        SecurePrefs.Save();
    }

    // One-time migration of the old sensitivity setting to SecurePrefs.
    private float LoadSensitivity()
    {
        const string key = "GameSensitivity";

        if (!SecurePrefs.HasKey(key))
        {
            float oldValue = PlayerPrefs.GetFloat(key, 3f);
            SecurePrefs.SetFloat(key, oldValue);
            SecurePrefs.Save();
        }

        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        return SecurePrefs.GetFloat(key, 3f);
    }

    public void ToggleActiveSound(bool value)
    {
        volumeSlider.interactable = value;
        audioSourcel.mute = !value;

        PlayerPrefs.SetInt("ActiveSound", value ? 0 : 1);
    }

    private void SaveGraphic(string level)
    {
        PlayerPrefs.SetString(GraphicSettings.Key, level);
        PlayerPrefs.Save();
        GraphicSettings.ApplyGraphic(level);
    }

    public void ToggleHighGraphic(bool value)
    {
        if (value)
            SaveGraphic("High");
    }

    public void ToggleMediumGraphic(bool value)
    {
        if (value)
            SaveGraphic("Medium");
    }

    public void ToggleLowGraphic(bool value)
    {
        if (value)
            SaveGraphic("Low");
    }

    private void OnDisable()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
            PlayerPrefs.Save();
    }
}