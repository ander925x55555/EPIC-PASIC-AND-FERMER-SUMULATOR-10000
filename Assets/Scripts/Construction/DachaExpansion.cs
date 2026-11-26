using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed partial class DachaExpansion
{
    public event System.Action<int> PlantingCountChanged;
    private static readonly Vector2 BedFootprint = new Vector2(1.58f, 1.45f);
    private static readonly Vector2 HiveFootprint = new Vector2(.86f, .84f);

    private readonly DachaBuilder builder;
    private readonly ApiaryHud hud;
    private readonly DachaClock clock;
    private readonly HoneyHive[] templates;
    private readonly List<HoneyHive> hives = new List<HoneyHive>();
    private readonly HashSet<DachaPlot> plots = new HashSet<DachaPlot>();
    private readonly List<FlowerBed> plantings = new List<FlowerBed>();
    private GameObject pendingObject;

    public bool IsOpen { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsRemoving { get; private set; }
    public DachaMarket.Product Selection { get; private set; }
    public bool IsPlanting => Selection?.Kind == DachaMarket.Supply.Seeds;

    public DachaExpansion(DachaBuilder builder, ApiaryHud hud, HoneyHive[] templates, DachaClock clock)
    {
        this.builder = builder;
        this.hud = hud;
        this.templates = templates;
        this.clock = clock;
    }

    public void SetOpen(bool open)
    {
        IsOpen = open;
        if (!open) CancelSelection();
        builder.ShowPlot(open);
    }

    public void Select(DachaMarket.Product product)
    {
        if (!IsOpen || product == null || product.InStock <= 0) return;
        bool sameProduct = Selection == product;
        CancelSelection();
        if (sameProduct) return;

        // Предмет остаётся в запасе до подтверждённой установки или посадки.
        Selection = product;
        switch (product.Kind)
        {
            case DachaMarket.Supply.Bed:
                BeginBed(product);
                break;
            case DachaMarket.Supply.Hive:
                BeginHive(product);
                break;
        }
    }

    public void CancelSelection()
    {
        if (IsMoving && builder.IsBuilding) builder.Cancel();
        if (IsRemoving || IsMoving) builder.HighlightTool(null);
        IsMoving = false;
        IsRemoving = false;
        if (pendingObject != null)
        {
            builder.Cancel();
            Object.Destroy(pendingObject);
            pendingObject = null;
        }
        Selection = null;
    }

    public bool TryPlant(DachaPlot plot)
    {
        var product = Selection;
        if (!IsOpen || !IsPlanting || product.InStock <= 0 || plot == null || plot.Flowers != null)
            return false;

        var source = product.Flowers;
        var flowers = AddFlower(plot, source, plot.transform.position, source.transform.rotation, true);
        product.InStock--;
        Selection = null;
        RegisterPlanting(flowers);
        return true;
    }

    private static FlowerBed AddFlower(DachaPlot plot, FlowerBed source, Vector3 position, Quaternion rotation, bool plant)
    {
        // Настраиваем модель до её первого кадра, чтобы на грядке сразу появился росток.
        var holder = new GameObject(source.FlowerName);
        holder.SetActive(false);
        holder.transform.SetParent(plot.transform, false);
        var flowers = Object.Instantiate(source, holder.transform, false);
        flowers.transform.SetPositionAndRotation(position, rotation);
        flowers.transform.localScale = source.transform.lossyScale;
        if (plant) flowers.BeginGrowth();
        flowers.gameObject.SetActive(true);
        plot.Flowers = flowers;
        holder.SetActive(true);
        return flowers;
    }

    internal void RegisterPlot(DachaPlot plot) => plots.Add(plot);

    internal void RegisterHive(HoneyHive hive)
    {
        hives.Add(hive);
        clock.RegisterSwarm(hive.transform);
        PairHivesAndBeds();
        hud.Register(hive.Bed, hive);
    }

    internal void ToggleRemoval()
    {
        if (!IsOpen) return;
        bool turnOn = !IsRemoving;
        CancelSelection();
        IsRemoving = turnOn;
    }

    internal void ToggleMove()
    {
        if (!IsOpen) return;
        bool turnOn = !IsMoving;
        CancelSelection();
        IsMoving = turnOn;
    }

    internal bool BeginMove(Component target)
    {
        if (!IsMoving || builder.IsBuilding || !IsPlaced(target)) return false;
        var plot = target as DachaPlot;
        var anchor = plot != null && plot.Flowers != null ? plot.Flowers.transform : target.transform;
        // Существующий объект остаётся на месте до выбора клетки. Его запасы и связи сохраняются.
        builder.Begin(target.transform, anchor, plot != null ? BedFootprint : HiveFootprint,
            () => IsMoving = false, relocating: true);
        return true;
    }

    internal bool IsPlaced(Component target)
    {
        if (!IsOpen || target == null || !target.gameObject.activeInHierarchy) return false;
        return target switch
        {
            DachaPlot plot => plots.Contains(plot),
            HoneyHive hive => hives.Contains(hive),
            _ => false
        };
    }

    internal bool TryRemove(Component target)
    {
        if (!IsRemoving || !IsPlaced(target)) return false;

        if (target is HoneyHive hive)
        {
            hives.Remove(hive);
            hud.Unregister(hive);
            hive.ClearBed();
        }
        else if (target is DachaPlot plot)
        {
            plots.Remove(plot);
            if (plot.Flowers != null)
            {
                plantings.Remove(plot.Flowers);
                hud.Unregister(plot.Flowers);
                foreach (var linked in hives)
                    if (linked.Bed == plot.Flowers) linked.ClearBed();
                PlantingCountChanged?.Invoke(plantings.Count);
            }
        }

        // Выключаем коллайдеры сразу, чтобы освободить клетку до конца кадра.
        target.gameObject.SetActive(false);
        Object.Destroy(target.gameObject);
        builder.HighlightTool(null);
        PairHivesAndBeds();
        return true;
    }

    internal void RegisterPlanting(FlowerBed flowers)
    {
        if (plantings.Contains(flowers)) return;
        plantings.Add(flowers);
        hud.Register(flowers);
        PairHivesAndBeds();
        // Для большого заказа считается сама посадка. Цветения ждать не нужно.
        PlantingCountChanged?.Invoke(plantings.Count);
    }

    private GameObject CreateEmptyBed()
    {
        var reference = FreeTemplate().Bed;
        var bed = new GameObject("Клумба", typeof(DachaPlot));
        bed.SetActive(false);
        bed.transform.position = reference.transform.position;
        bed.transform.SetParent(reference.transform.parent.parent, true);
        foreach (Transform part in reference.transform.parent)
        {
            if (part == reference.transform || part.GetComponentInChildren<MeshRenderer>(true) == null) continue;
            var copy = Object.Instantiate(part, bed.transform, true);
            foreach (var swarm in copy.GetComponentsInChildren<ParticleSystem>(true))
                swarm.gameObject.SetActive(false);
        }

        return bed;
    }

    private void BeginBed(DachaMarket.Product product)
    {
        var bed = CreateEmptyBed();
        pendingObject = bed;
        builder.Begin(bed.transform, bed.transform, BedFootprint, () =>
        {
            CompletePlacement(product);
            RegisterPlot(bed.GetComponent<DachaPlot>());
        });
    }

    private void BeginHive(DachaMarket.Product product)
    {
        var hive = CreateHive(FreeTemplate());
        pendingObject = hive.gameObject;
        builder.Begin(hive.transform, hive.transform, HiveFootprint, () =>
        {
            CompletePlacement(product);
            RegisterHive(hive);
        });
    }

    private HoneyHive CreateHive(HoneyHive template)
    {
        var hive = Object.Instantiate(template, template.transform.parent);
        hive.name = "Улей";
        hive.PrepareNewHive();
        hive.SetClock(clock);
        return hive;
    }

    // Исходные модели остаются выключенными и используются как шаблоны.
    private HoneyHive FreeTemplate() => templates[0];

    private void CompletePlacement(DachaMarket.Product product)
    {
        product.InStock--;
        pendingObject = null;
        Selection = null;
    }

    private void PairHivesAndBeds()
    {
        // Среди свободных ульев и засаженных клумб сначала соединяем ближайшую пару.
        while (true)
        {
            HoneyHive closestHive = null;
            FlowerBed closestBed = null;
            float shortest = float.PositiveInfinity;
            foreach (var hive in hives)
            {
                if (hive.Bed != null) continue;
                foreach (var bed in plantings)
                {
                    if (bed.HasHive) continue;
                    Vector3 offset = hive.transform.position - bed.transform.position;
                    offset.y = 0;
                    if (offset.sqrMagnitude >= shortest) continue;
                    shortest = offset.sqrMagnitude;
                    closestHive = hive;
                    closestBed = bed;
                }
            }
            if (closestHive == null || !closestHive.TryAssignBed(closestBed)) return;
        }
    }
}
