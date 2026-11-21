using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

internal sealed class DachaExpansion
{
    public event System.Action<int> PlantingCountChanged;
    private static readonly Vector2 BedFootprint = new Vector2(1.58f, 1.45f);
    private static readonly Vector2 HiveFootprint = new Vector2(.86f, .84f);

    private readonly DachaBuilder builder;
    private readonly ApiaryHud hud;
    private readonly DachaClock clock;
    private readonly HoneyHive[] templates;
    private readonly List<HoneyHive> newHives = new List<HoneyHive>();
    private readonly List<FlowerBed> plantings = new List<FlowerBed>();
    private GameObject pendingObject;

    public bool IsOpen { get; private set; }
    public DachaMarket.Product Selection { get; private set; }
    public bool IsPlanting => Selection?.Kind == DachaMarket.Supply.Seeds;
    public bool IsMoving { get; private set; }
    public string MoveHeading { get; private set; }
    public bool IsChoosingMove => IsMoving && !builder.IsBuilding;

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
        if (IsMoving || pendingObject != null) builder.Cancel();
        if (pendingObject != null)
        {
            Object.Destroy(pendingObject);
            pendingObject = null;
        }
        Selection = null;
        IsMoving = false;
        MoveHeading = null;
    }

    public void BeginMove()
    {
        if (!IsOpen) return;
        CancelSelection();
        IsMoving = true;
        MoveHeading = "Выбери постройку";
    }

    public bool TryChooseMove(Collider target)
    {
        if (!IsMoving || builder.IsBuilding || target == null) return false;
        var hive = target.GetComponentInParent<HoneyHive>();
        var plot = target.GetComponentInParent<DachaPlot>();
        if (hive == null && plot == null) return false;

        var root = hive != null ? hive.transform : plot.transform;
        var anchor = hive == null && plot.Flowers != null ? plot.Flowers.transform : root;
        MoveHeading = hive != null ? "Перемести улей" : "Перемести клумбу";
        builder.Begin(root, anchor, hive != null ? HiveFootprint : BedFootprint, CancelSelection, moveExisting: true);
        return true;
    }

    public bool TryPlant(DachaPlot plot)
    {
        var product = Selection;
        if (!IsOpen || !IsPlanting || product.InStock <= 0 || plot == null || plot.Flowers != null)
            return false;

        var source = product.Flowers;
        // Настраиваем модель до её первого кадра, чтобы на грядке сразу появился росток.
        var holder = new GameObject(source.FlowerName);
        holder.SetActive(false);
        holder.transform.SetParent(plot.transform, false);
        var flowers = Object.Instantiate(source, holder.transform, false);
        flowers.transform.SetPositionAndRotation(plot.transform.position, source.transform.rotation);
        flowers.transform.localScale = source.transform.lossyScale;
        flowers.BeginGrowth();
        flowers.gameObject.SetActive(true);
        plot.Flowers = flowers;
        holder.SetActive(true);
        product.InStock--;
        Selection = null;
        RegisterPlanting(flowers);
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

    private void BeginBed(DachaMarket.Product product)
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

        pendingObject = bed;
        builder.Begin(bed.transform, bed.transform, BedFootprint, () => CompletePlacement(product));
    }

    private void BeginHive(DachaMarket.Product product)
    {
        var template = FreeTemplate();
        var hive = Object.Instantiate(template, template.transform.parent);
        hive.name = "Улей";
        hive.PrepareNewHive();
        hive.SetClock(clock);
        pendingObject = hive.gameObject;
        builder.Begin(hive.transform, hive.transform, HiveFootprint, () =>
        {
            CompletePlacement(product);
            newHives.Add(hive);
            clock.RegisterSwarm(hive.transform);
            PairHivesAndBeds();
            hud.Register(hive.Bed, hive);
        });
    }

    // Обучение использует одну пару. Остальные две остаются образцами для строительства.
    private HoneyHive FreeTemplate()
    {
        foreach (var hive in templates)
            if (!hive.gameObject.activeSelf) return hive;
        throw new System.InvalidOperationException("No inactive apiary template.");
    }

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
            foreach (var hive in newHives)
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
