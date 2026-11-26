using UnityEngine;

public sealed class ColonyTickSystem
{
    private float tickTimer = 0f;
    private const float TickInterval = 60f; // 1 игровая минута

    public void Update(float deltaTime)
    {
        if (deltaTime <= 0f) return;

        tickTimer += deltaTime;
        if (tickTimer < TickInterval) return;

        float minutes = tickTimer / 60f;
        tickTimer = 0f;

        var services = GameServices.Instance;
        if (services == null || services.Config == null || services.CurrentSave == null) return;

        var config = services.Config;
        var save = services.CurrentSave;

        foreach (var hiveData in save.hives)
        {
            if (hiveData != null && hiveData.colony != null && hiveData.colony.bees > 0)
            {
                ProcessColony(hiveData, config, minutes);
            }
        }
    }

    private void ProcessColony(HiveData hive, GameConfig config, float dtMinutes)
    {
        var colony = hive.colony;
        int cap = hive.capacity > 0 ? hive.capacity : config.defaultHiveCapacity;

        if (hive.beesFloat < 0f) hive.beesFloat = colony.bees;
        float bees = hive.beesFloat;

        int fertility = colony.GetStat(StatType.FERTILITY);
        int longevity = colony.GetStat(StatType.LONGEVITY);
        int sleepiness = colony.GetDiseaseLevel(DiseaseType.SLEEPINESS);
        int mortality = colony.GetDiseaseLevel(DiseaseType.MORTALITY);

        float lifespan_eff = config.lifespanBase * (1f + 0.1f * longevity);
        float age_mult = Mathf.Clamp01(1f - (colony.age / lifespan_eff));

        float births = config.kBirth * fertility * bees * (1f - (bees / cap)) * age_mult * (1f - 0.05f * sleepiness);
        float deaths = config.kDeath * bees * (1f + (colony.age / lifespan_eff)) * (1f + 0.05f * mortality);

        float net = births - deaths;

        hive.beesFloat = Mathf.Clamp(bees + net * dtMinutes, 0, cap);
        colony.bees = Mathf.RoundToInt(hive.beesFloat);
        colony.age += dtMinutes;

        // ЛОГ ДЛЯ ОТЛАДКИ (смотри в консоли Unity)
        Debug.Log($"[ColonyTick] Улей {hive.hiveId}: Пчел {colony.bees} (float={hive.beesFloat:F2}), Fertility={fertility}, Births={births:F3}, Deaths={deaths:F3}, Net={net:F3}");

        if (colony.bees <= 0)
        {
            colony.bees = 0;
            hive.colony = null;
            hive.beesFloat = -1f;
            Debug.Log($"[ColonyTick] Улей {hive.hiveId} погиб.");
        }
    }
}