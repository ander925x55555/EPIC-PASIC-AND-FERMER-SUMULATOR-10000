using System;
using UnityEngine;
using UnityEngine.Audio;

public enum UISoundCue { Hover, Click, Confirm, Back, Open, Close, Error }

[CreateAssetMenu(menuName = "HoneyPaws/Звуки интерфейса", fileName = "UISounds")]
public sealed class UISoundLibrary : ScriptableObject
{
    [Serializable] public sealed class Sound
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = .7f;
    }
    [Header("Выход в микшер Ромы")]
    public AudioMixerGroup outputGroup;
    [Range(0f, 1f)] public float volume = 1f;
    [Header("Кнопки")]
    public Sound hover = new Sound { volume = .35f };
    public Sound click = new Sound();
    public Sound confirm = new Sound();
    public Sound back = new Sound();
    [Header("Окна и сообщения")]
    public Sound open = new Sound();
    public Sound close = new Sound();
    public Sound error = new Sound();

    // Пустой слот разрешён: звук можно добавить позже, без ошибок при запуске.
    public Sound Get(UISoundCue cue) => cue switch
    {
        UISoundCue.Hover => hover, UISoundCue.Click => click,
        UISoundCue.Confirm => confirm, UISoundCue.Back => back,
        UISoundCue.Open => open, UISoundCue.Close => close, UISoundCue.Error => error,
        _ => null
    };
}
