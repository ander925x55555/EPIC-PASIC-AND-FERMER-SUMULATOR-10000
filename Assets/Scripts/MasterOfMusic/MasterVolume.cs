using UnityEngine;
using UnityEngine.Audio;

public class MasterVolume : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;

    private const string PreferenceKey = "HoneyPaws.MasterVolume";

    public float Level { get; private set; } = 1f;

    private void Awake() => Level = Mathf.Clamp01(PlayerPrefs.GetFloat(PreferenceKey, 1f));

    private void Start() => ApplyLevel();

    public void SetMasterVolume(float value)
    {
        Level = Mathf.Clamp01(value);
        ApplyLevel();
        PlayerPrefs.SetFloat(PreferenceKey, Level);
    }

    public void SavePreference() => PlayerPrefs.Save();

    private void ApplyLevel()
    {
        // от -80 до 0
        float db = Mathf.Log10(Mathf.Max(Level, 0.0001f)) * 20f;
        if (audioMixer != null) audioMixer.SetFloat("MasterVolume", db);
    }

    public void SetMusicVolume(float value)
    {
        float db = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        audioMixer.SetFloat("MusicVolume", db);
    }

    public void SetSFXVolume(float value)
    {
        float db = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        audioMixer.SetFloat("SFXVolume", db);
    }
}
