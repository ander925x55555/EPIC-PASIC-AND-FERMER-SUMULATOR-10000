using System.Collections.Generic;
using UnityEngine;

internal sealed class HoneyStock
{
    // Объединяем запасы одного сорта с разных клумб в одну запись.
    private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

    public int Capacity { get; }
    public int TotalCount { get; private set; }

    public HoneyStock(int capacity) => Capacity = capacity;

    public int CountFor(FlowerBed flowers) =>
        flowers != null && !string.IsNullOrEmpty(flowers.FlowerName) &&
        counts.TryGetValue(flowers.FlowerName, out int amount) ? amount : 0;

    public bool TryAdd(FlowerBed flowers)
    {
        if (flowers == null || string.IsNullOrEmpty(flowers.FlowerName) || TotalCount >= Capacity) return false;
        Add(flowers.FlowerName, 1);
        return true;
    }

    public bool TrySpend(FlowerBed flowers, int amount)
    {
        if (amount <= 0 || CountFor(flowers) < amount) return false;
        Remove(flowers.FlowerName, amount);
        return true;
    }

    public bool TrySpendAny(int amount)
    {
        // Проверяем весь запас до списания, чтобы заказ с нехваткой не забрал часть сот.
        if (amount <= 0 || TotalCount < amount) return false;
        Move(amount, null);
        return true;
    }

    public int TransferTo(HoneyStock target)
    {
        if (target == null || target == this) return 0;
        // Если на полке мало места, остаток сохраняется в исходном запасе кота.
        int transferable = Mathf.Min(TotalCount, target.Capacity - target.TotalCount);
        if (transferable > 0) Move(transferable, target);
        return transferable;
    }

    internal List<DachaSave.StockEntry> Capture()
    {
        var entries = new List<DachaSave.StockEntry>();
        foreach (var pair in counts)
            entries.Add(new DachaSave.StockEntry { species = pair.Key, count = pair.Value });
        return entries;
    }

    internal void Restore(List<DachaSave.StockEntry> entries)
    {
        counts.Clear();
        TotalCount = 0;
        foreach (var entry in entries)
        {
            int amount = Mathf.Min(entry.count, Capacity - TotalCount);
            if (amount > 0) Add(entry.species, amount);
        }
    }

    private void Move(int amount, HoneyStock target)
    {
        foreach (string species in new List<string>(counts.Keys))
        {
            int taken = Mathf.Min(counts[species], amount);
            Remove(species, taken);
            target?.Add(species, taken);
            amount -= taken;
            if (amount == 0) break;
        }
    }

    private void Add(string species, int amount)
    {
        counts.TryGetValue(species, out int current);
        counts[species] = current + amount;
        TotalCount += amount;
    }

    private void Remove(string species, int amount)
    {
        int left = counts[species] - amount;
        if (left == 0) counts.Remove(species);
        else counts[species] = left;
        TotalCount -= amount;
    }
}
