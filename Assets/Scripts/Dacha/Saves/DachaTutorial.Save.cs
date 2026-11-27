using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

public sealed partial class DachaTutorial
{
    internal bool HasSessionProgress => CurrentStep != Step.ChooseFlowers;

    internal bool TrySaveProgress()
    {
        if (!HasSessionProgress) return false;
        try
        {
            WriteProgress(DachaSaveFile.PathToSave);
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Сохранение HoneyPaws: {error.Message}");
            return false;
        }
    }

    private void WriteProgress(string path)
    {
        var save = new DachaSave
        {
            step = CurrentStep,
            chosenFlower = ChosenFlower != null ? ChosenFlower.FlowerName : null,
            clock = clock.CaptureTime(),
            combs = shed.Stock.Capture(),
            jars = shed.Jars.Capture(),
            carried = inventory.Capture(),
            market = Market.Capture()
        };
        if (inventory.TryGetComponent<NavMeshAgent>(out var agent) && agent.isOnNavMesh)
        {
            save.hasPlayerPosition = true;
            save.playerPosition = agent.transform.position;
        }
        Expansion.Capture(save, firstHive);
        DachaSaveFile.Write(path, save);
    }

    internal bool TryLoadProgress() => LoadProgress(DachaSaveFile.PathToSave);

    private bool LoadProgress(string path)
    {
        if (CurrentStep != Step.ChooseFlowers) return false;
        var species = new Dictionary<string, HoneyHive>();
        foreach (var hive in startingHives) species.Add(hive.Bed.FlowerName, hive);

        DachaSave save;
        try
        {
            save = DachaSaveFile.Read(path, data => ValidateSave(data, species));
        }
        catch (InvalidDataException error)
        {
            Debug.LogWarning($"Загрузка HoneyPaws: {error.Message}");
            return false;
        }

        if (save.step == Step.PlaceBed)
        {
            Choose(species[save.chosenFlower].Bed);
            clock.RestoreTime(save.clock);
        }
        else
        {
            clock.Begin();
            clock.RestoreTime(save.clock);
            firstHive = Expansion.Restore(save, species);
            CurrentStep = save.step;
            if (CurrentStep == Step.PlaceHive) BeginFirstHivePlacement();
        }

        shed.Stock.Restore(save.combs);
        shed.Jars.Restore(save.jars);
        inventory.Restore(save.carried);
        Market.Restore(save.market, species, FindAnyObjectByType<PlayerMove>());
        if (save.hasPlayerPosition && inventory.TryGetComponent<NavMeshAgent>(out var agent) && agent.isOnNavMesh &&
            NavMesh.SamplePosition(save.playerPosition, out var hit, .5f, agent.areaMask))
            agent.Warp(hit.position);
        if (CurrentStep == Step.Done) DismissTina();
        return true;
    }

    private bool ValidateSave(DachaSave save, IReadOnlyDictionary<string, HoneyHive> species)
    {
        bool Known(string name) => !string.IsNullOrEmpty(name) && species.ContainsKey(name);
        bool StockValid(List<DachaSave.StockEntry> stock) =>
            stock != null && stock.TrueForAll(entry => Known(entry.species) && entry.count >= 0);

        if (save.step < Step.PlaceBed || save.step > Step.Done || save.beds == null || save.hives == null ||
            save.firstHive < -1 || save.firstHive >= save.hives.Count || !Finite(save.clock) || save.clock < 0 ||
            !StockValid(save.combs) || !StockValid(save.jars) || !StockValid(save.carried) ||
            (save.hasPlayerPosition && !FiniteVector(save.playerPosition)))
            return false;
        if (save.step < Step.Done && !Known(save.chosenFlower)) return false;
        if (save.step == Step.PlaceBed && (save.beds.Count != 0 || save.hives.Count != 0)) return false;
        if (save.step == Step.PlaceHive && (save.beds.Count != 1 || save.beds[0]?.species != save.chosenFlower || save.hives.Count != 0))
            return false;
        if (!save.beds.TrueForAll(bed => bed != null && FiniteVector(bed.position) && FiniteRotation(bed.rotation) &&
                (string.IsNullOrEmpty(bed.species) || (Known(bed.species) && FiniteVector(bed.flowerPosition) &&
                    FiniteRotation(bed.flowerRotation) && bed.growthStage >= 0 && bed.growthStage <= 3 &&
                    Finite(bed.watering) && Finite(bed.refill)))))
            return false;

        var occupied = new HashSet<int>();
        foreach (var hive in save.hives)
        {
            if (hive == null || hive.bed < -1 || hive.bed >= save.beds.Count || !FiniteVector(hive.position) ||
                !FiniteRotation(hive.rotation) || !Finite(hive.population) || !Finite(hive.colonyAge) ||
                !Finite(hive.colonySeconds) || hive.colonySeconds < 0 || hive.colonySeconds >= 60 ||
                !Finite(hive.tripProgress) || !Finite(hive.departure))
                return false;
            if (hive.bed >= 0 && (!Known(save.beds[hive.bed].species) || !occupied.Add(hive.bed))) return false;
        }

        if (save.step >= Step.Water && save.step < Step.Done &&
            (save.firstHive < 0 || save.hives[save.firstHive].bed < 0 ||
                save.beds[save.hives[save.firstHive].bed].species != save.chosenFlower))
            return false;

        var market = save.market;
        return market != null && market.unlocked == (save.step == Step.Done) && market.coins >= 0 &&
            market.products != null && market.products.Count == Market.Products.Count && market.products.TrueForAll(amount => amount >= 0) &&
            market.prices != null && market.prices.TrueForAll(price => Known(price.species) && Finite(price.combModifier) && Finite(price.jarModifier)) &&
            market.orders != null && market.orders.Count > 0 && market.orders.Count <= 7 &&
            market.orders.TrueForAll(order => order != null && order.deliveries >= 0 &&
                order.lines != null && order.lines.Count > 0 && order.lines.TrueForAll(line => Known(line.species) &&
                    (line.kind == DachaMarket.OrderKind.Combs || line.kind == DachaMarket.OrderKind.Jars) &&
                    line.amount > 0 && line.reward >= 0));
    }

    private static bool Finite(double number) => !double.IsNaN(number) && !double.IsInfinity(number);
    private static bool FiniteVector(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    private static bool FiniteRotation(Quaternion q) => Finite(q.x) && Finite(q.y) && Finite(q.z) && Finite(q.w);
}
