// GameConfig.cs
using UnityEngine;

[CreateAssetMenu(menuName = "Dacha/Apiary/Game Config", fileName = "ApiaryGameConfig")]
public sealed class GameConfig : ScriptableObject
{
    [Header("Тик колонии")]
    public float kBirth = 0.02f;
    public float kDeath = 0.001f;
    public float kNectar = 0.5f;
    public float baseThreshold = 100f;

    [Header("Возраст")]
    public float lifespanBase = 100f;
    public float secondsPerBeeYear = 60f;

    [Header("Расселение")]
    public int minSwarm = 50;
    public float dispersalRadius = 30f;
    public float dispersalBaseChance = 0.10f;
    public int minAfterDispersal = 30;
    public float spawnCooldownMinutes = 5f;
    public float swarmLossPercent = 0.30f;
    public float newHiveGainPercent = 0.25f;

    [Header("Болезни")]
    public float diseaseBaseChance = 0.005f;
    public float diseaseCheckIntervalMinutes = 1f;
    public float diseaseProgressionChance = 0.10f;
    public float diseaseProgressionIntervalMinutes = 5f;
    public float stimulatorMult = 0.5f;

    [Header("Мутации")]
    public float mutationChangeBase = 0.15f;
    public float mutationChangePerLevel = 0.05f;
    public float geneticsUpBase = 0.50f;
    public float geneticsUpPerLevel = 0.05f;

    [Header("Капсулы")]
    public float collectionLossBase = 0.60f;
    public float collectionLossPerUpgrade = 0.10f;

    [Header("Старт")]
    public int defaultHiveCapacity = 100;
    public int startingColonyBees = 10;
}