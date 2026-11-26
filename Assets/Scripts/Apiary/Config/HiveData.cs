using System;
using UnityEngine;

[Serializable]
public sealed class HiveData
{
    public int hiveId;
    public int capacity = 100;
    public float nectar;
    public string nectarType;
    public ColonyData colony;
    public float spawnCooldownRemaining;

    // Скрытое поле для накопления дробной части пчел (не сохраняется в JSON)
    [System.NonSerialized] public float beesFloat = -1f;

    public bool IsEmpty => colony == null;
    public int Bees => colony != null ? colony.bees : 0;

    public HiveData Clone() => new HiveData
    {
        hiveId = hiveId,
        capacity = capacity,
        nectar = nectar,
        nectarType = nectarType,
        colony = colony?.Clone(),
        spawnCooldownRemaining = spawnCooldownRemaining
        // beesFloat не клонируем, он сбросится в -1 при инициализации
    };
}