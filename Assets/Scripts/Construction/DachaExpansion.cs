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

    public void BeginBedForTutorial(System.Action<DachaPlot> onPlaced)
    {
        var referenceHive = FreeTemplate();
        var referenceGroup = referenceHive.Bed.transform.parent;

        var bedGroup = Object.Instantiate(referenceGroup.gameObject, null, true);
        bedGroup.name = "Клумба (Учебная)";
        bedGroup.SetActive(false);

        var plot = bedGroup.GetComponent<DachaPlot>();
        if (plot == null) plot = bedGroup.AddComponent<DachaPlot>();

        var originalFlower = bedGroup.GetComponentInChildren<FlowerBed>(true);
        var anchor = new GameObject("PlacementAnchor").transform;
        anchor.SetParent(bedGroup.transform);

        if (originalFlower != null)
        {
            anchor.position = originalFlower.transform.position;
            plot.FlowerLocalPos = originalFlower.transform.localPosition;
            plot.FlowerLocalRot = originalFlower.transform.localRotation;
            plot.FlowerLocalScale = originalFlower.transform.localScale;
            Object.Destroy(originalFlower.gameObject);
        }

        var col = bedGroup.GetComponent<BoxCollider>();
        if (col == null) col = bedGroup.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = anchor.localPosition + new Vector3(0, 0.5f, 0);
        col.size = new Vector3(1.5f, 1f, 1.4f);

        foreach (var swarm in bedGroup.GetComponentsInChildren<ParticleSystem>(true))
            swarm.gameObject.SetActive(false);

        pendingObject = bedGroup;

        builder.Begin(bedGroup.transform, anchor, BedFootprint, () =>
        {
            pendingObject = null;
            bedGroup.SetActive(true);
            onPlaced?.Invoke(plot);
        });
    }

    public void BeginTutorialPlanting(FlowerBed flower)
    {
        IsOpen = true;
        Selection = new DachaMarket.Product(DachaMarket.Supply.Seeds, 0, flower) { InStock = 1 };
        builder.ShowPlot(false);
    }

    public bool TryPlant(DachaPlot plot)
    {
        var product = Selection;
        if (!IsOpen || !IsPlanting || product.InStock <= 0 || plot == null || plot.Flowers != null)
            return false;

        var source = product.Flowers;
        var flowers = Object.Instantiate(source, plot.transform, false);

        flowers.transform.localPosition = plot.FlowerLocalPos;
        flowers.transform.localRotation = plot.FlowerLocalRot;
        flowers.transform.localScale = plot.FlowerLocalScale;

        flowers.gameObject.SetActive(true);
        flowers.BeginGrowth();

        plot.Flowers = flowers;
        product.InStock--;
        Selection = null;
        RegisterPlanting(flowers);

        if (GameServices.Instance != null) GameServices.Instance.SaveGame();
        return true;
    }

    internal void RegisterPlanting(FlowerBed flowers)
    {
        if (plantings.Contains(flowers)) return;
        plantings.Add(flowers);
        hud.Register(flowers);
        PairHivesAndBeds();
        PlantingCountChanged?.Invoke(plantings.Count);
    }

    private void BeginBed(DachaMarket.Product product)
    {
        var referenceHive = FreeTemplate();
        var referenceGroup = referenceHive.Bed.transform.parent;

        var bedGroup = Object.Instantiate(referenceGroup.gameObject, null, true);
        bedGroup.name = "Клумба";
        bedGroup.SetActive(false);

        var plot = bedGroup.GetComponent<DachaPlot>();
        if (plot == null) plot = bedGroup.AddComponent<DachaPlot>();

        var originalFlower = bedGroup.GetComponentInChildren<FlowerBed>(true);
        var anchor = new GameObject("PlacementAnchor").transform;
        anchor.SetParent(bedGroup.transform);

        if (originalFlower != null)
        {
            anchor.position = originalFlower.transform.position;
            plot.FlowerLocalPos = originalFlower.transform.localPosition;
            plot.FlowerLocalRot = originalFlower.transform.localRotation;
            plot.FlowerLocalScale = originalFlower.transform.localScale;
            Object.Destroy(originalFlower.gameObject);
        }

        var col = bedGroup.GetComponent<BoxCollider>();
        if (col == null) col = bedGroup.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = anchor.localPosition + new Vector3(0, 0.5f, 0);
        col.size = new Vector3(1.5f, 1f, 1.4f);

        foreach (var swarm in bedGroup.GetComponentsInChildren<ParticleSystem>(true))
            swarm.gameObject.SetActive(false);

        pendingObject = bedGroup;
        builder.Begin(bedGroup.transform, anchor, BedFootprint, () => CompletePlacement(product));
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
        if (GameServices.Instance != null) GameServices.Instance.SaveGame();
    }

    private void PairHivesAndBeds()
    {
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

    public void SaveWorldState(List<PlacedObjectData> list)
    {
        list.Clear();

        var allPlots = Object.FindObjectsByType<DachaPlot>(FindObjectsSortMode.None);
        foreach (var plot in allPlots)
        {
            if (plot == null || !plot.gameObject.activeInHierarchy) continue;

            var data = new PlacedObjectData
            {
                objectType = "Bed",
                position = plot.transform.position,
                rotation = plot.transform.rotation
            };
            if (plot.Flowers != null) data.flowerName = plot.Flowers.FlowerName;

            list.Add(data);
        }

        var allHives = Object.FindObjectsByType<HoneyHive>(FindObjectsSortMode.None);
        foreach (var hive in allHives)
        {
            if (hive == null || !hive.gameObject.activeInHierarchy) continue;

            list.Add(new PlacedObjectData
            {
                objectType = "Hive",
                position = hive.transform.position,
                rotation = hive.transform.rotation
            });
        }
    }

    public void LoadWorldState(List<PlacedObjectData> list)
    {
        if (list == null || list.Count == 0) return;

        PlantingCountChanged = null;

        foreach (var data in list)
        {
            if (data.objectType == "Bed")
            {
                // --- ВОТ ТА САМАЯ ОЧИСТКА ---
                if (Terrain.activeTerrain != null)
                {
                    float groundY = Terrain.activeTerrain.SampleHeight(data.position) + Terrain.activeTerrain.transform.position.y;
                    if (Mathf.Abs(data.position.y - groundY) > 1.5f)
                    {
                        Debug.LogWarning($"[Cleanup] Удалена сломанная летающая грядка на позиции {data.position}");
                        continue;
                    }
                }
                // -----------------------------

                var referenceHive = FreeTemplate();
                var referenceGroup = referenceHive.Bed.transform.parent;

                var bedGroup = Object.Instantiate(referenceGroup.gameObject, null, true);
                bedGroup.name = "Клумба (Загруженная)";

                bedGroup.transform.position = data.position;
                bedGroup.transform.rotation = data.rotation;

                var plot = bedGroup.GetComponent<DachaPlot>();
                if (plot == null) plot = bedGroup.AddComponent<DachaPlot>();

                var originalFlower = bedGroup.GetComponentInChildren<FlowerBed>(true);

                if (originalFlower != null)
                {
                    plot.FlowerLocalPos = originalFlower.transform.localPosition;
                    plot.FlowerLocalRot = originalFlower.transform.localRotation;
                    plot.FlowerLocalScale = originalFlower.transform.localScale;
                    Object.Destroy(originalFlower.gameObject);
                }

                var col = bedGroup.GetComponent<BoxCollider>();
                if (col == null) col = bedGroup.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = plot.FlowerLocalPos + new Vector3(0, 0.5f, 0);
                col.size = new Vector3(1.5f, 1f, 1.4f);

                foreach (var swarm in bedGroup.GetComponentsInChildren<ParticleSystem>(true))
                    swarm.gameObject.SetActive(false);

                if (!string.IsNullOrEmpty(data.flowerName))
                {
                    FlowerBed sourceFlower = null;
                    foreach (var t in templates)
                    {
                        if (t.Bed != null && t.Bed.FlowerName == data.flowerName)
                        {
                            sourceFlower = t.Bed; break;
                        }
                    }

                    if (sourceFlower != null)
                    {
                        var flowers = Object.Instantiate(sourceFlower, bedGroup.transform, false);

                        flowers.transform.localPosition = plot.FlowerLocalPos;
                        flowers.transform.localRotation = plot.FlowerLocalRot;
                        flowers.transform.localScale = plot.FlowerLocalScale;

                        flowers.gameObject.SetActive(true);
                        plot.Flowers = flowers;
                        if (plantings != null) plantings.Add(flowers);
                        hud.Register(flowers);
                    }
                }
                bedGroup.SetActive(true);
            }
            else if (data.objectType == "Hive")
            {
                var template = FreeTemplate();
                var hive = Object.Instantiate(template, template.transform.parent);
                hive.name = "Улей";
                hive.transform.position = data.position;
                hive.transform.rotation = data.rotation;
                hive.PrepareNewHive();
                hive.SetClock(clock);
                hive.gameObject.SetActive(true);

                newHives.Add(hive);
                clock.RegisterSwarm(hive.transform);
                hud.Register(hive.Bed, hive);
                PairHivesAndBeds();
            }
        }
    }
}