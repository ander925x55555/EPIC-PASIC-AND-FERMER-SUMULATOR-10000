using UnityEngine;
using UnityEngine.Rendering;

// Отдельные декоративные сутки меню. Игровое время, пчёлы и сохранения здесь не запускаются.
public sealed class MenuAtmosphere : MonoBehaviour
{
    [SerializeField] private Light sunlight;
    [SerializeField] private Light moonlight;
    [SerializeField] private Light foregroundFill;
    [SerializeField] private Light[] lanterns;
    [SerializeField] private Material skyTemplate;
    [SerializeField, Min(30f)] private float cycleSeconds = 240f;
    [SerializeField, Range(0, 24)] private float startHour = 11f;
    [SerializeField, Range(15f, 65f)] private float middaySunElevation = 42f;
    private Camera menuCamera;
    private double elapsed;
    private Material sky, previousSky;
    private AmbientMode previousAmbientMode;
    private Color previousSkyLight, previousEquator, previousGround, previousFogColor;
    private float previousReflection, previousFogDensity;
    private bool previousFog;
    private FogMode previousFogMode;
    public float Hour => Mathf.Repeat(startHour + (float)(elapsed % Mathf.Max(30f, cycleSeconds)) / Mathf.Max(30f, cycleSeconds) * 24f, 24f);

    private void OnEnable()
    {
        menuCamera = Camera.main;
        previousSky = RenderSettings.skybox;
        previousAmbientMode = RenderSettings.ambientMode;
        previousSkyLight = RenderSettings.ambientSkyColor;
        previousEquator = RenderSettings.ambientEquatorColor;
        previousGround = RenderSettings.ambientGroundColor;
        previousReflection = RenderSettings.reflectionIntensity;
        previousFog = RenderSettings.fog; previousFogMode = RenderSettings.fogMode;
        previousFogColor = RenderSettings.fogColor; previousFogDensity = RenderSettings.fogDensity;
        if (skyTemplate != null)
        {
            sky = new Material(skyTemplate) { name = "Небо меню · runtime" };
            RenderSettings.skybox = sky;
        }
        ApplyLighting();
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        float hour = Hour;
        float elevation = Mathf.Sin((hour - 6f) * Mathf.PI / 12f);
        float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.12f, .35f, elevation));
        float warmth = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .65f, Mathf.Max(0f, elevation)));
        Color sun = Color.Lerp(new Color(1f, .95f, .82f), new Color(1f, .48f, .24f), warmth);
        Color ambient = Color.Lerp(new Color(.24f, .29f, .40f),
            Color.Lerp(new Color(.64f, .71f, .79f), new Color(.59f, .41f, .43f), warmth * .7f), day);
        if (sunlight != null)
        {
            // Низкая дуга со стороны камеры освещает мордочку и фасады, а не только крыши.
            // Высота меняется вместе с часами; ночью солнце по-прежнему уходит под горизонт.
            float azimuth = menuCamera != null ? menuCamera.transform.eulerAngles.y - 8f : -38f;
            sunlight.transform.rotation = Quaternion.Euler(elevation * middaySunElevation, azimuth, 0f);
            sunlight.color = sun;
            sunlight.intensity = Mathf.Lerp(0f, 1.38f, day) * Mathf.Lerp(.45f, 1f, Mathf.Clamp01(elevation * 1.5f));
        }
        if (moonlight != null) moonlight.intensity = Mathf.Lerp(.36f, 0f, day);
        if (foregroundFill != null) foregroundFill.intensity = Mathf.Lerp(.44f, .16f, day);
        if (lanterns != null) foreach (var lantern in lanterns)
            if (lantern != null) lantern.intensity = Mathf.Lerp(1.25f, .35f, day);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambient;
        RenderSettings.ambientEquatorColor = ambient * .8f;
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(.07f, .09f, .13f), new Color(.32f, .31f, .19f), day);
        RenderSettings.reflectionIntensity = Mathf.Lerp(.22f, .85f, day);
        // Лёгкая дымка скрывает дальний край участка при низкой камере.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .012f;
        RenderSettings.fogColor = Color.Lerp(new Color(.065f, .09f, .16f),
            Color.Lerp(new Color(.66f, .77f, .82f), new Color(.78f, .49f, .36f), warmth), day);
        if (sky != null)
        {
            sky.SetFloat("_Daylight", day);
            sky.SetColor("_Zenith", Color.Lerp(new Color(.06f,.095f,.19f),
                Color.Lerp(new Color(.27f,.45f,.71f),new Color(.32f,.32f,.46f),warmth*.75f),day));
            sky.SetColor("_Horizon", Color.Lerp(new Color(.1f,.145f,.25f),
                Color.Lerp(new Color(.7f,.8f,.85f),new Color(.92f,.53f,.32f),warmth),day));
            sky.SetColor("_Ground", Color.Lerp(new Color(.05f,.07f,.09f),new Color(.35f,.4f,.26f),day));
            sky.SetColor("_SunColor", sun);
            if (sunlight != null) sky.SetVector("_SunDirection", -sunlight.transform.forward);
            sky.SetVector("_MoonDirection", Quaternion.Euler(22f,110f,0f) * Vector3.back);
        }
    }

    private void OnDisable()
    {
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientSkyColor = previousSkyLight;
        RenderSettings.ambientEquatorColor = previousEquator;
        RenderSettings.ambientGroundColor = previousGround;
        RenderSettings.reflectionIntensity = previousReflection;
        RenderSettings.fog = previousFog; RenderSettings.fogMode = previousFogMode;
        RenderSettings.fogColor = previousFogColor; RenderSettings.fogDensity = previousFogDensity;
        if (RenderSettings.skybox == sky) RenderSettings.skybox = previousSky;
        if (sky != null) Destroy(sky);
    }
}
