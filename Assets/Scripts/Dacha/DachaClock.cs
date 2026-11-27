using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DachaClock : MonoBehaviour
{
    private static readonly int SkyExposure = Shader.PropertyToID("_Exposure");
    private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
    private static readonly Color Moonlight = new Color32(149, 176, 249, 255);
    private static readonly Color Sunset = new Color32(255, 182, 122, 255);
    private const float AwakeNightSpeed = .08f;
    private const int Sunrise = 6 * 60;
    private const int SunsetHour = 20 * 60;

    [SerializeField] private Light sunlight;
    [SerializeField, Min(5f)] private float daylightSeconds = 240;
    [SerializeField, Min(5f)] private float nightSeconds = 60;
    [SerializeField, Min(0f)] private float transitionSeconds = 12;

    // ==========================================
    // БЛОК МУЗЫКИ
    [Header("Музыка")]
    [SerializeField] private AudioClip[] dayPlaylist;
    [SerializeField] private AudioClip[] nightPlaylist;
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup musicGroup;
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup sfxGroup;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
    [SerializeField, Min(0.1f)] private float fadeInSeconds = 4f;

    private AudioSource daySource, nightSource;
    private float masterVolumeMultiplier = 0f;
    private int dayIndex, nightIndex;
    // ==========================================



    public int DayNumber => 1 + (int)(elapsed / CycleLength);
    public bool IsNight => CycleTime >= daylightSeconds;
    public int MinutesOfDay
    {
        get
        {
            float phase = CycleTime;
            // Короткий реальный цикл отображаем на часах как сутки с переходом через полночь.
            float minutes = IsNight
                ? Mathf.Lerp(SunsetHour, 24 * 60 + Sunrise, (phase - daylightSeconds) / nightSeconds)
                : Mathf.Lerp(Sunrise, SunsetHour, phase / daylightSeconds);
            return Mathf.FloorToInt(minutes) % (24 * 60);
        }
    }

    private float CycleLength => daylightSeconds + nightSeconds;
    private float CycleTime => (float)(elapsed % CycleLength);

    private readonly List<ParticleSystem> swarms = new List<ParticleSystem>();
    private Material originalSky, sky;
    private Color originalSunColor, originalSkyColor;
    private Quaternion originalSunRotation;
    private float originalSunIntensity, originalAmbient, originalExposure;
    private bool running, lastNight;
    private double elapsed;
    internal float RestSpeed { get; set; } = 1f;

    private void OnEnable()
    {

        // --- БЛОК МУЗЫКИ 2 ---
        daySource = gameObject.AddComponent<AudioSource>();
        nightSource = gameObject.AddComponent<AudioSource>();
        foreach (var src in new[] { daySource, nightSource })
        {
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.outputAudioMixerGroup = musicGroup;
        }
        // -------------------------------------

        originalAmbient = RenderSettings.ambientIntensity;
        if (sunlight != null)
        {
            originalSunColor = sunlight.color;
            originalSunRotation = sunlight.transform.rotation;
            originalSunIntensity = sunlight.intensity;
        }

        originalSky = RenderSettings.skybox;
        if (originalSky != null && originalSky.HasProperty(SkyExposure))
        {
            sky = new Material(originalSky) { name = "Небо дачи" };
            originalExposure = sky.GetFloat(SkyExposure);
            if (sky.HasProperty(SkyTint)) originalSkyColor = sky.GetColor(SkyTint);
            RenderSettings.skybox = sky;
        }

        lastNight = IsNight;
        ApplyLighting();
        StartCoroutine(FadeInMusic());
    }

    // Время запускается после выбора первых цветов, чтобы меню не отнимало часть дня.
    internal double CaptureTime() => elapsed;

    internal void RestoreTime(double time)
    {
        elapsed = time;
        ApplyLighting();
    }

    internal void Begin()
    {
        running = true;
    }

    internal void RegisterSwarm(Transform root)
    {
        foreach (var swarm in root.GetComponentsInChildren<ParticleSystem>())
        {
            if (swarms.Contains(swarm)) continue;
            swarms.Add(swarm);
            if (IsNight) SetSwarmActive(swarm, false);
        }
    }

    internal void Advance(float seconds)
    {
        if (RestSpeed > 2f)
        {
            elapsed += System.Math.Min(seconds * RestSpeed, CycleLength - CycleTime + .001f);
            return;
        }

        // Ночь продолжается без сна, но заметно медленнее дня.
        if (!IsNight)
        {
            double dayStep = System.Math.Min(seconds * RestSpeed, daylightSeconds - CycleTime);
            elapsed += dayStep;
            seconds -= (float)(dayStep / RestSpeed);
        }

        elapsed += seconds * AwakeNightSpeed;
    }

    private void Update()
    {
        if (!running) return;
        Advance(Time.deltaTime);
        ApplyLighting();

        // --- БЛОК МУЗЫКИ 3 ---
        CheckMusic(daySource, dayPlaylist, ref dayIndex);
        CheckMusic(nightSource, nightPlaylist, ref nightIndex);
        // ------------------------------

        var allSwarms = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        foreach (var s in allSwarms)
        {
            // Если это пчелы (у тебя на них висит ParticleSystem) и их нет в списке
            if (!swarms.Contains(s))
            {
                // Регистрируем их
                RegisterSwarm(s.transform);
            }
        }
        if (IsNight == lastNight) return;
        lastNight = IsNight;
        FindFirstObjectByType<DachaTutorial>()?.Market.RefreshAllOrders();

       // ПЧЁЛКИ ДОЛЖНЫ СПАТЬ (проверка)
        if (IsNight)
        {
            var allAudios = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
            foreach (var a in allAudios)
            {
                // Если в имени объекта есть "Bee", "Pchela", "Swarm" или "Улей" — выключаем звук
                if (a.gameObject.name.ToLower().Contains("bee") ||
                    a.gameObject.name.ToLower().Contains("swarm") ||
                    a.gameObject.name.ToLower().Contains("pchela") ||
                    a.gameObject.name.ToLower().Contains("улей"))
                {
                    a.Stop();
                }
            }
        }

        // Фоновый рой прячется на ночь. Пчёлы-сборщицы заканчивают начатый рейс сами.
        for (int i = swarms.Count - 1; i >= 0; i--)
        {
            if (swarms[i] == null) swarms.RemoveAt(i);
            else SetSwarmActive(swarms[i], !lastNight);
        }
    }

    private void ApplyLighting()
    {
        float phase = CycleTime;
        float transition = Mathf.Min(transitionSeconds, Mathf.Min(nightSeconds, daylightSeconds) * .45f);
        float daylight = IsNight ? 0 : 1;
        if (transition > 0)
        {
            // Последние секунды ночи постепенно переходят в тот же свет, с которого начинается день.
            daylight = IsNight
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(CycleLength - transition, CycleLength, phase))
                : Mathf.SmoothStep(1, 0, Mathf.InverseLerp(daylightSeconds - transition, daylightSeconds, phase));
        }
        {
            float warmth = IsNight ? .18f : .48f;
            Color tint = Color.Lerp(Moonlight, originalSunColor, daylight);
            sunlight.color = Color.Lerp(tint, Sunset, Mathf.Sin(Mathf.PI * daylight) * warmth);
            sunlight.intensity = originalSunIntensity * Mathf.Lerp(.23f, 1, daylight);
            float angle = 14f * Mathf.Sin(2 * Mathf.PI * phase / CycleLength);
            sunlight.transform.rotation = Quaternion.AngleAxis(angle, Vector3.up) * originalSunRotation;
        }
        RenderSettings.ambientIntensity = originalAmbient * Mathf.Lerp(.42f, 1, daylight);

        // --- БЛОК МУЗЫКИ 4 ---
        if (daySource != null) daySource.volume = daylight * musicVolume * masterVolumeMultiplier;
        if (nightSource != null) nightSource.volume = (1f - daylight) * musicVolume * masterVolumeMultiplier;
        // ------------------------------------------

        if (sky == null) return;
        sky.SetFloat(SkyExposure, originalExposure * Mathf.Lerp(.34f, 1, daylight));
        if (sky.HasProperty(SkyTint))
            sky.SetColor(SkyTint, Color.Lerp(new Color(.28f, .34f, .56f), originalSkyColor, daylight));

        
    }

    private static void SetSwarmActive(ParticleSystem swarm, bool active)
    {
        if (!swarm.gameObject.activeInHierarchy) return;

        // Управляем частицами
        if (active) swarm.Play(false);
        else swarm.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Управляем звуком пчел (ищем на самом объекте и на всех детях)
        AudioSource[] audios = swarm.GetComponentsInChildren<AudioSource>(true);
        foreach (var audio in audios)
        {
            if (active)
            {
                if (!audio.isPlaying) audio.Play();
            }
            else
            {
                audio.Stop(); // Глушим звук
            }
        }
    }

    private void OnDisable()
    {
        if (sunlight != null)
        {
            sunlight.color = originalSunColor;
            sunlight.intensity = originalSunIntensity;
            sunlight.transform.rotation = originalSunRotation;
        }
        RenderSettings.ambientIntensity = originalAmbient;
        if (sky == null) return;
        if (RenderSettings.skybox == sky) RenderSettings.skybox = originalSky;
        Destroy(sky);
        sky = null;
    }

    // МЕТОДЫ ТОЖЕ ДЛЯ МУЗЫКИ
    private IEnumerator FadeInMusic()
    {
        masterVolumeMultiplier = 0f;

        if (dayPlaylist != null && dayPlaylist.Length > 0)
        {
            daySource.clip = dayPlaylist[dayIndex];
            daySource.Play();
        }
        if (nightPlaylist != null && nightPlaylist.Length > 0)
        {
            nightSource.clip = nightPlaylist[nightIndex];
            nightSource.Play();
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / fadeInSeconds;
            masterVolumeMultiplier = Mathf.Lerp(0f, 1f, t);
            yield return null;
        }
        masterVolumeMultiplier = 1f;
    }

    private void CheckMusic(AudioSource src, AudioClip[] playlist, ref int index)
    {
        if (playlist == null || playlist.Length == 0) return;
        if (src == null || src.isPlaying) return;

        index = (index + 1) % playlist.Length;
        src.clip = playlist[index];
        src.Play();
    }
    // ==========================================
}
