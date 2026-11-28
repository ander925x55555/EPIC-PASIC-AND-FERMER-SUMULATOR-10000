using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class DachaClock : MonoBehaviour
{
    private static readonly int SkyExposure = Shader.PropertyToID("_Exposure");
    private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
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
    private UnityEngine.Rendering.AmbientMode originalAmbientMode;
    private Color originalAmbientSky, originalAmbientEquator, originalAmbientGround, originalFogColor;
    private float originalReflection;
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
        originalAmbientMode = RenderSettings.ambientMode;
        originalAmbientSky = RenderSettings.ambientSkyColor;
        originalAmbientEquator = RenderSettings.ambientEquatorColor;
        originalAmbientGround = RenderSettings.ambientGroundColor;
        originalFogColor = RenderSettings.fogColor;
        originalReflection = RenderSettings.reflectionIntensity;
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
        // Существующие рои регистрируем один раз; новые — при размещении клумбы/улья.
        // Брызги лейки не должны попадать под управление сменой суток.
        foreach (var swarm in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            RegisterSwarm(swarm.transform);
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
            var renderer = swarm.GetComponent<ParticleSystemRenderer>();
            // Пчёлы используют меш модели; вода — billboard. Утро запускает только пчёл.
            if (renderer == null || renderer.renderMode != ParticleSystemRenderMode.Mesh) continue;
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

        elapsed += seconds * AwakeNightSpeed * RestSpeed;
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
        // Свет привязан к непрерывному времени, а не к округлённым минутам HUD.
        // Поэтому загрузка сохранения и ускорение во сне сразу дают правильный оттенок.
        float hour = IsNight
            ? Mathf.Lerp(20f, 30f, (phase - daylightSeconds) / nightSeconds)
            : Mathf.Lerp(6f, 20f, phase / daylightSeconds);
        var lighting = EvaluateLighting(hour);
        if (sunlight != null)
        {
            sunlight.color = lighting.SunColor;
            sunlight.intensity = originalSunIntensity * lighting.Intensity;
            float azimuth = originalSunRotation.eulerAngles.y + 22f * Mathf.Sin(hour / 24f * Mathf.PI * 2f);
            sunlight.transform.rotation = Quaternion.Euler(lighting.Elevation, azimuth, 0f);
        }

        // Trilight меняет окружающий свет в реальном времени без перепекания освещения.
        // Небо даёт прохладный свет, земля — мягкий тёплый отскок; ночью сохраняется читаемость.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = lighting.AmbientSky;
        RenderSettings.ambientEquatorColor = lighting.AmbientSky * .65f;
        RenderSettings.ambientGroundColor = Color.Lerp(lighting.AmbientSky * .3f,
            new Color(.28f, .23f, .16f), lighting.Intensity * .45f);
        RenderSettings.reflectionIntensity = originalReflection * Mathf.Lerp(.3f, 1f, lighting.Intensity);
        if (RenderSettings.fog) RenderSettings.fogColor = lighting.SkyColor;

        // --- БЛОК МУЗЫКИ 4 ---
        if (daySource != null) daySource.volume = daylight * musicVolume * masterVolumeMultiplier;
        if (nightSource != null) nightSource.volume = (1f - daylight) * musicVolume * masterVolumeMultiplier;
        // ------------------------------------------

        if (sky == null) return;
        sky.SetFloat(SkyExposure, originalExposure * lighting.Exposure);
        if (sky.HasProperty(SkyTint))
            sky.SetColor(SkyTint, Color.Lerp(originalSkyColor, lighting.SkyColor, .7f));

        
    }

    private struct LightingState
    {
        public float Hour, Intensity, Elevation, Exposure;
        public Color SunColor, AmbientSky, SkyColor;
        public LightingState(float hour, float intensity, float elevation, float exposure,
            Color sun, Color ambient, Color skyColor)
        {
            Hour = hour; Intensity = intensity; Elevation = elevation; Exposure = exposure;
            SunColor = sun; AmbientSky = ambient; SkyColor = skyColor;
        }
    }

    // Опорные состояния: лунная ночь, розовый рассвет, день и янтарный закат.
    // 00:00 и 24:00 совпадают, чтобы в полночь не было скачка.
    private static readonly LightingState[] LightingKeys =
    {
        new LightingState(0, .16f, 32, .22f, new Color(.58f,.68f,1f), new Color(.13f,.18f,.30f), new Color(.18f,.23f,.43f)),
        new LightingState(4.5f, .14f, 18, .24f, new Color(.63f,.68f,1f), new Color(.14f,.18f,.29f), new Color(.27f,.26f,.43f)),
        new LightingState(6, .32f, 12, .60f, new Color(1f,.68f,.50f), new Color(.40f,.34f,.40f), new Color(.72f,.48f,.49f)),
        new LightingState(8, .85f, 36, .95f, new Color(1f,.91f,.78f), new Color(.48f,.55f,.62f), new Color(.52f,.66f,.79f)),
        new LightingState(12, 1f, 58, 1f, new Color(1f,.96f,.86f), new Color(.53f,.60f,.67f), new Color(.50f,.66f,.82f)),
        new LightingState(16.5f, .90f, 38, .95f, new Color(1f,.89f,.72f), new Color(.49f,.54f,.59f), new Color(.58f,.66f,.76f)),
        new LightingState(19, .55f, 13, .65f, new Color(1f,.57f,.29f), new Color(.40f,.33f,.37f), new Color(.75f,.42f,.35f)),
        new LightingState(20, .28f, 9, .38f, new Color(.86f,.60f,.66f), new Color(.23f,.23f,.35f), new Color(.40f,.29f,.48f)),
        new LightingState(22, .16f, 26, .22f, new Color(.58f,.68f,1f), new Color(.13f,.18f,.30f), new Color(.18f,.23f,.43f)),
        new LightingState(24, .16f, 32, .22f, new Color(.58f,.68f,1f), new Color(.13f,.18f,.30f), new Color(.18f,.23f,.43f))
    };

    private static LightingState EvaluateLighting(float hour)
    {
        hour = Mathf.Repeat(hour, 24f);
        for (int i = 1; i < LightingKeys.Length; i++)
        {
            var to = LightingKeys[i];
            if (hour > to.Hour) continue;
            var from = LightingKeys[i - 1];
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from.Hour, to.Hour, hour));
            return new LightingState(hour, Mathf.Lerp(from.Intensity, to.Intensity, t),
                Mathf.Lerp(from.Elevation, to.Elevation, t), Mathf.Lerp(from.Exposure, to.Exposure, t),
                Color.Lerp(from.SunColor, to.SunColor, t), Color.Lerp(from.AmbientSky, to.AmbientSky, t),
                Color.Lerp(from.SkyColor, to.SkyColor, t));
        }
        return LightingKeys[0];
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
        RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientSkyColor = originalAmbientSky;
        RenderSettings.ambientEquatorColor = originalAmbientEquator;
        RenderSettings.ambientGroundColor = originalAmbientGround;
        RenderSettings.reflectionIntensity = originalReflection;
        RenderSettings.fogColor = originalFogColor;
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
