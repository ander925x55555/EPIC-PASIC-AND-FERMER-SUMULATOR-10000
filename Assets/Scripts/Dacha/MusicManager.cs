using System.Collections;
using UnityEngine;

public sealed class MusicManager : MonoBehaviour
{
    [Header("Источники")]
    [SerializeField] private AudioSource sourceA;
    [SerializeField] private AudioSource sourceB;

    [Header("Плейлисты")]
    [SerializeField] private AudioClip[] dayPlaylist;
    [SerializeField] private AudioClip[] nightPlaylist;

    [Header("Настройки")]
 
    [SerializeField, Range(0f, 1f)] private float volume = 1f;
    [Tooltip("Порог, ниже которого плейлист считается 'выключенным' и можно менять трек")]
    [SerializeField, Range(0.01f, 0.2f)] private float switchThreshold = 0.05f;

    private float daylight = 1f;          // 1 = день, 0 = ночь
    private int dayIndex, nightIndex;
    private bool daySourceIsA = true;     // какой источник сейчас за дневной плейлист
    private bool nightSourceIsA = false;  // какой — за ночной (всегда противоположный)
    private Coroutine dayRoutine, nightRoutine;

    private AudioClip[] DayList => dayPlaylist;
    private AudioClip[] NightList => nightPlaylist;
    private float masterVolumeMultiplier = 1f;
    private void Awake()
    {
        // После пересохранения сцены плейлисты могут сохраниться без аудиоисточников.
        if (sourceA == null) sourceA = gameObject.AddComponent<AudioSource>();
        if (sourceB == null || sourceB == sourceA) sourceB = gameObject.AddComponent<AudioSource>();

        foreach (var s in new[] { sourceA, sourceB })
        {
            s.loop = false;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
        }
    }

    private void Start()
    {
        // На старте громкость 0, чтобы потом плавно нарастить
        masterVolumeMultiplier = 0f;

        // Запускаем оба плейлиста
        StartPlaylist(isDay: true);
        StartPlaylist(isDay: false);

        // Запускаем корутину плавного появления
        StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        float t = 0f;
        float fadeDuration = 4f; // Длительность плавного вступления (4 секунды)

        while (t < 1f)
        {
            t += Time.deltaTime / fadeDuration;
            masterVolumeMultiplier = Mathf.Lerp(0f, 1f, t);
            ApplyVolumes(); // Применяем новые громкости каждый кадр
            yield return null;
        }
        masterVolumeMultiplier = 1f;
    }

    /// <summary>Вызывается из DachaClock.ApplyLighting каждый кадр. daylight: 1 = день, 0 = ночь.</summary>
    public void SetDaylight(float value)
    {
        daylight = Mathf.Clamp01(value);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (sourceA == null || sourceB == null) return;

        AudioSource daySrc = daySourceIsA ? sourceA : sourceB;
        AudioSource nightSrc = daySourceIsA ? sourceB : sourceA;

        // Учитываем и daylight, и плавное вступление
        daySrc.volume = daylight * volume * masterVolumeMultiplier;
        nightSrc.volume = (1f - daylight) * volume * masterVolumeMultiplier;
    }

    private void StartPlaylist(bool isDay)
    {
        AudioClip[] list = isDay ? DayList : NightList;
        if (list == null || list.Length == 0) return;

        AudioSource src = isDay
            ? (daySourceIsA ? sourceA : sourceB)
            : (daySourceIsA ? sourceB : sourceA);

        if (src == null) return;

        int idx = isDay ? dayIndex : nightIndex;
        src.clip = list[idx % list.Length];
        src.volume = 0f;
        src.Play();
    }

    private void Update()
    {
        if (AudioListener.pause) return;

        // Проверяем оба источника: если трек доиграл — запускаем следующий
        CheckAndAdvance(isDay: true);
        CheckAndAdvance(isDay: false);
    }

    private void CheckAndAdvance(bool isDay)
    {
        // Находим нужный источник
        AudioSource src = isDay
            ? (daySourceIsA ? sourceA : sourceB)
            : (daySourceIsA ? sourceB : sourceA);

        if (src == null) return;

        // Если трек играет — ничего не делаем
        if (src.isPlaying) return;

        // Если трек на паузе (например, из-за меню) — не трогаем
        if (src.clip != null && src.time > 0 && src.time < src.clip.length) return;

        // Если плейлист пуст — выходим
        AudioClip[] list = isDay ? DayList : NightList;
        if (list == null || list.Length == 0) return;

        // Берем следующий индекс
        if (isDay) dayIndex = (dayIndex + 1) % list.Length;
        else nightIndex = (nightIndex + 1) % list.Length;

        int idx = isDay ? dayIndex : nightIndex;

        // Включаем следующий трек
        src.clip = list[idx];
        src.Play();
    }

    public void SetPaused(bool paused)
    {
        if (sourceA == null || sourceB == null) return;
        if (paused) { sourceA.Pause(); sourceB.Pause(); }
        else
        {
            if (sourceA.clip != null) sourceA.UnPause();
            if (sourceB.clip != null) sourceB.UnPause();
        }
    }
}