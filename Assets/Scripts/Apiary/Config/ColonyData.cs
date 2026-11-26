// ColonyData.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ColonyData
{
    public const int StatCount = 5;
    public const int MaxStat = 10;

    public int[] stats = new int[StatCount]; // индекс = (int)StatType
    public int bees;
    public float age; // «пчелиные годы»
    public List<DiseaseInstance> diseases = new List<DiseaseInstance>();
    public bool hasStimulator;

    // ── Статы ──
    public int GetStat(StatType type) => stats[(int)type];
    public void SetStat(StatType type, int value) => stats[(int)type] = Mathf.Clamp(value, 0, MaxStat);
    public int SumStats() { int s = 0; for (int i = 0; i < StatCount; i++) s += stats[i]; return s; }

    // ── Болезни ──
    public int GetDiseaseLevel(DiseaseType type)
    {
        for (int i = 0; i < diseases.Count; i++)
            if (diseases[i].type == type) return diseases[i].level;
        return 0;
    }
    public void SetDiseaseLevel(DiseaseType type, int level)
    {
        level = Mathf.Clamp(level, 0, 5);
        for (int i = 0; i < diseases.Count; i++)
        {
            if (diseases[i].type != type) continue;
            if (level == 0) diseases.RemoveAt(i);
            else diseases[i].level = level;
            return;
        }
        if (level > 0) diseases.Add(new DiseaseInstance(type, level));
    }
    public bool HasAnyDisease => diseases.Count > 0;

    // ── Возраст ──
    private static float LifespanBase => GameServices.Instance?.Config != null
    ? GameServices.Instance.Config.lifespanBase : 100f;

    public float LifespanEff => LifespanBase * (1f + 0.1f * GetStat(StatType.LONGEVITY));
    public float AgeMult => Mathf.Clamp01(1f - age / Mathf.Max(1f, LifespanEff));
    public AgeStage AgeStage
    {
        get
        {
            float r = age / Mathf.Max(1f, LifespanEff);
            if (r < 0.25f) return AgeStage.YOUNG;
            if (r < 0.50f) return AgeStage.ADULT;
            if (r < 0.75f) return AgeStage.OLD;
            return AgeStage.FRAIL;
        }
    }

    // ── Копия ──
    public ColonyData Clone()
    {
        var copy = new ColonyData
        {
            stats = (int[])stats.Clone(),
            bees = bees,
            age = age,
            hasStimulator = hasStimulator,
            diseases = new List<DiseaseInstance>(diseases.Count)
        };
        for (int i = 0; i < diseases.Count; i++) copy.diseases.Add(diseases[i].Clone());
        return copy;
    }
}