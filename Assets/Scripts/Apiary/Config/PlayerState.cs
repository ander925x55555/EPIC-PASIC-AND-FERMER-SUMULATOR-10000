using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PlayerState
{
    public List<StoredColonyData> capsules = new List<StoredColonyData>();
    public int money;
    public int jarUpgradeLevel;          // 0..3
    public int geneticsLevel;            // 0..3
    public int hiveCapacityUpgradeLevel; // 0..N
    public int supplyLevel;              // 0..8

    public float CollectionLoss => 0.60f - Mathf.Clamp(jarUpgradeLevel, 0, 3) * 0.10f;
    public float GeneticsUpChance => 0.50f + Mathf.Clamp(geneticsLevel, 0, 3) * 0.05f;

    public void AddCapsule(ColonyData colony)
    {
        if (colony == null) return;
        capsules.Add(new StoredColonyData(colony));
        capsules.Sort((a, b) => b.SumStats.CompareTo(a.SumStats));
    }

    public bool RemoveCapsule(StoredColonyData capsule) => capsules.Remove(capsule);

    public void SortCapsules() => capsules.Sort((a, b) => b.SumStats.CompareTo(a.SumStats));

    // ── Прогресс туториала и рынка ──
    public int tutorialStep;
    public bool marketUnlocked;
    public int marketCoins;
    public int plantedBeds;
    public bool firstStageComplete;

    // Запасы в сарае (ключ = FlowerName, значение = количество)
    public List<StockEntry> shedCombs = new List<StockEntry>();
    public List<StockEntry> shedJars = new List<StockEntry>();

    // ── СОСТОЯНИЕ РЫНКА (добавлено для сохранения прокачек, цен и заказов) ──
    public int marketMaxOrdersLevel;
    public int marketSlippersLevel;
    public List<StockEntry> productStocks = new List<StockEntry>();
    public List<FlowerPriceState> flowerPrices = new List<FlowerPriceState>();
    public List<OrderState> orders = new List<OrderState>();
    public int marketLastTickMinutes = -1;
    public bool marketLargeOrderSeen;
}

[Serializable]
public struct StockEntry
{
    public string flowerName;
    public int count;
}

[Serializable]
public struct FlowerPriceState
{
    public string flowerName;
    public float combMod;
    public float jarMod;
    public int combSales;
    public int jarSales;
}

[Serializable]
public sealed class OrderState
{
    public bool completed;
    public int deliveries;
    public List<OrderLineState> lines = new List<OrderLineState>();
}

[Serializable]
public struct OrderLineState
{
    public string flowerName;
    public int kind;
    public int amount;
    public int reward;
}