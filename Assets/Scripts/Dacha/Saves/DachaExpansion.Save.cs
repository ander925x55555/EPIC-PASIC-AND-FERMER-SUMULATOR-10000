using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed partial class DachaExpansion
{
    internal void Capture(DachaSave save, HoneyHive firstHive)
    {
        var bedIndices = new Dictionary<FlowerBed, int>();
        foreach (var plot in plots)
        {
            var bed = new DachaSave.PlacedBed
            {
                position = plot.transform.position,
                rotation = plot.transform.rotation,
                starterVisual = plot.Flowers != null && plot.Flowers.transform.parent == plot.transform
            };
            if (plot.Flowers != null)
            {
                bedIndices.Add(plot.Flowers, save.beds.Count);
                plot.Flowers.Capture(bed);
            }
            save.beds.Add(bed);
        }

        foreach (var hive in hives)
        {
            if (hive == firstHive) save.firstHive = save.hives.Count;
            var entry = new DachaSave.PlacedHive
            {
                position = hive.transform.position,
                rotation = hive.transform.rotation,
                bed = hive.Bed != null && bedIndices.TryGetValue(hive.Bed, out int index) ? index : -1
            };
            hive.Capture(entry);
            save.hives.Add(entry);
        }
    }

    internal HoneyHive Restore(DachaSave save, IReadOnlyDictionary<string, HoneyHive> species)
    {
        var restoredBeds = new List<FlowerBed>();
        foreach (var bed in save.beds)
        {
            HoneyHive template = string.IsNullOrEmpty(bed.species) ? null : species[bed.species];
            DachaPlot plot;
            FlowerBed flowers = null;
            if (bed.starterVisual && template != null)
            {
                var source = template.Bed.transform.parent;
                var copy = Object.Instantiate(source, source.parent, true);
                plot = copy.gameObject.AddComponent<DachaPlot>();
                flowers = copy.GetComponentInChildren<FlowerBed>(true);
            }
            else
            {
                plot = CreateEmptyBed().GetComponent<DachaPlot>();
            }

            plot.transform.SetPositionAndRotation(bed.position, bed.rotation);
            DachaBuilder.AddNavigationObstacle(plot.transform,
                template != null && bed.starterVisual ? bed.flowerPosition : bed.position, BedFootprint);
            plot.gameObject.SetActive(true);
            if (template != null)
            {
                if (flowers == null)
                    flowers = AddFlower(plot, template.Bed, bed.flowerPosition, bed.flowerRotation, false);
                else
                    flowers.transform.SetPositionAndRotation(bed.flowerPosition, bed.flowerRotation);
                plot.Flowers = flowers;
                flowers.Restore(bed);
                RegisterPlanting(flowers);
            }
            RegisterPlot(plot);
            clock.RegisterSwarm(plot.transform);
            restoredBeds.Add(flowers);
        }

        HoneyHive first = null;
        // Register all hives after linking by saved index, so nearby moved objects keep their pairing.
        for (int i = 0; i < save.hives.Count; i++)
        {
            var entry = save.hives[i];
            var hive = CreateHive(i == save.firstHive && !string.IsNullOrEmpty(save.chosenFlower)
                ? species[save.chosenFlower] : FreeTemplate());
            hive.transform.SetPositionAndRotation(entry.position, entry.rotation);
            DachaBuilder.AddNavigationObstacle(hive.transform, entry.position, HiveFootprint);
            if (entry.bed >= 0) hive.TryAssignBed(restoredBeds[entry.bed]);
            hive.gameObject.SetActive(true);
            hive.Restore(entry);
            hives.Add(hive);
            clock.RegisterSwarm(hive.transform);
            hud.Register(hive.Bed, hive);
            if (i == save.firstHive) first = hive;
        }
        Physics.SyncTransforms();

        if (save.step == DachaTutorial.Step.PlaceHive)
        {
            first = CreateHive(species[save.chosenFlower]);
            first.TryAssignBed(restoredBeds[0]);
            first.PrepareTutorialProduction();
        }

        return first;
    }
}
