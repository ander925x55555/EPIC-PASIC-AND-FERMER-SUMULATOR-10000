using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
public sealed class UISoundPlayer : MonoBehaviour
{
    private static UISoundPlayer instance;
    private static UISoundLibrary library;
    private AudioSource source;
    private float nextHover;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; library = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        library = Resources.Load<UISoundLibrary>("Audio/UISounds");
        if (library != null) EnsurePlayer();
    }

    private static UISoundPlayer EnsurePlayer()
    {
        if (instance == null)
            instance = new GameObject("UI · звуки").AddComponent<UISoundPlayer>();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(this); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        // Пауза отключает звуки мира, но кнопки меню должны оставаться слышны.
        source.ignoreListenerPause = true;
        source.outputAudioMixerGroup = library != null ? library.outputGroup : null;
    }

    private void Start()
    {
        if (library != null && library.outputGroup != null)
        {
            float level = Mathf.Clamp01(PlayerPrefs.GetFloat("HoneyPaws.MasterVolume", 1f));
            library.outputGroup.audioMixer.SetFloat("MasterVolume", Mathf.Log10(Mathf.Max(level, .0001f)) * 20f);
        }
    }

    public static bool Play(UISoundCue cue)
    {
        if (library == null) library = Resources.Load<UISoundLibrary>("Audio/UISounds");
        var sound = library != null ? library.Get(cue) : null;
        if (sound == null || sound.clip == null) return false;
        var player = EnsurePlayer();
        if (cue == UISoundCue.Hover && Time.unscaledTime < player.nextHover) return false;
        if (cue == UISoundCue.Hover) player.nextHover = Time.unscaledTime + .065f;
        player.source.outputAudioMixerGroup = library.outputGroup;
        player.source.PlayOneShot(sound.clip, Mathf.Clamp01(library.volume) * Mathf.Clamp01(sound.volume));
        return true;
    }
}
