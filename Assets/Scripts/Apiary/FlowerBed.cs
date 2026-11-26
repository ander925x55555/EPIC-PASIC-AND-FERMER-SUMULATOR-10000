using UnityEngine;

public sealed class FlowerBed : MonoBehaviour
{
    [Header("Цветы и мёд")]
    [SerializeField] private string flowerName;
    [SerializeField] private string honeyName;
    [SerializeField] private Color flowerColor = Color.white;
    [SerializeField, Min(1)] private int capacity = 36;
    [SerializeField, Min(1)] private int pollenPerJar = 6;
    [SerializeField, Min(1)] private float refillSeconds = 60;
    [SerializeField, Min(1)] private float honeySeconds = 16;
    [SerializeField, Min(1)] private int jarPrice = 36;
    public const int GrowthWaterings = 3;
    public const float GrowthWateringInterval = 20;
    public const int MaxRecoveryWaterings = 2;
    public const float RecoveryWateringInterval = 60;

    [Header("Интерфейс")]
    [SerializeField] private Vector3 markerOffset;

    public string FlowerName => flowerName;
    public string HoneyName => honeyName;
    public Color FlowerColor => flowerColor;
    public int Capacity => capacity;
    public int PollenPerJar => Mathf.Min(capacity, pollenPerJar);
    public float RefillSeconds => refillSeconds;
    public float HoneySeconds => honeySeconds;
    public int JarPrice => jarPrice;
    public int Pollen { get; private set; }
    public bool IsRefilling => !IsGrowing && Pollen == 0;
    public int GrowthStage { get; private set; } = 3;
    public bool IsGrowing => GrowthStage < 3;
    public int GrowthWateringsDone { get; private set; }
    public int RecoveryWaterings { get; private set; }
    public float WateringRemaining => Mathf.Max(0, (float)(nextWatering - Time.timeAsDouble));
    public bool NeedsWater => IsGrowing && WateringRemaining <= 0;
    public float RecoverySpeed => 1f + RecoveryWaterings * .5f;
    public float RefillRemaining => IsRefilling ? refillWork / RecoverySpeed : 0;
    public Vector3 MarkerPosition => transform.TransformPoint(markerOffset);
    public Vector3 ForagePosition => transform.position + Vector3.up * forageHeight;
    public bool CanGather => isActiveAndEnabled && !IsGrowing && Pollen > 0;
    internal bool HasHive => linkedHive != null;

    private float forageHeight;
    private float refillWork;
    private double nextWatering;
    private HoneyHive linkedHive;
    private FlowerGrowthVisual growthVisual;

    private void Awake()
    {
        Pollen = IsGrowing ? 0 : Capacity;
        forageHeight = TryGetComponent<MeshFilter>(out var flowers) && flowers.sharedMesh != null
            ? transform.TransformVector(Vector3.up * flowers.sharedMesh.bounds.max.y).y + .12f
            : .7f;
    }

    private void Update()
    {
        if (!IsRefilling) return;

        // Учитываем уже восстановленную часть при смене скорости после полива.
        refillWork = Mathf.Max(0, refillWork - Time.deltaTime * RecoverySpeed);
        if (refillWork > 0) return;
        Pollen = Capacity;
        RecoveryWaterings = 0;
    }

    internal void BeginGrowth()
    {
        nextWatering = 0;
        GrowthWateringsDone = 0;
        Pollen = 0;
        var prefab = Resources.Load<FlowerGrowthVisual>($"ApiaryGrowth/{FlowerName}");
        if (prefab != null)
        {
            growthVisual = Instantiate(prefab, transform, false);
            if (TryGetComponent<MeshRenderer>(out var matureModel)) matureModel.enabled = false;
        }
        SetGrowthStage(1);
    }

    private void SetGrowthStage(int stage)
    {
        GrowthStage = stage;
        if (growthVisual != null) growthVisual.Show(stage);
    }

    public bool TryWater()
    {
        if (IsGrowing)
        {
            if (!NeedsWater) return false;
            GrowthWateringsDone++;
            nextWatering = Time.timeAsDouble + GrowthWateringInterval;
            // Созревание ждёт третьего полива, даже если игрок подошёл гораздо позже.
            SetGrowthStage(GrowthWateringsDone == GrowthWaterings ? 3 : GrowthWateringsDone);
            if (!IsGrowing)
            {
                Pollen = Capacity;
                nextWatering = 0;
            }
            return true;
        }
        if (WateringRemaining > 0 || RecoveryWaterings >= MaxRecoveryWaterings) return false;
        RecoveryWaterings++;
        nextWatering = Time.timeAsDouble + RecoveryWateringInterval;
        return true;
    }

    internal void Capture(DachaSave.PlacedBed state)
    {
        state.species = FlowerName;
        state.flowerPosition = transform.position;
        state.flowerRotation = transform.rotation;
        state.growthStage = GrowthStage;
        state.growthWaterings = GrowthWateringsDone;
        state.recoveryWaterings = RecoveryWaterings;
        state.pollen = Pollen;
        state.watering = WateringRemaining;
        state.refill = refillWork;
    }

    internal void Restore(DachaSave.PlacedBed state)
    {
        if (state.growthStage < 3) BeginGrowth();
        SetGrowthStage(state.growthStage);
        GrowthWateringsDone = state.growthWaterings;
        RecoveryWaterings = state.recoveryWaterings;
        Pollen = Mathf.Clamp(state.pollen, 0, Capacity);
        nextWatering = Time.timeAsDouble + state.watering;
        refillWork = state.refill;
    }

    internal bool TryLink(HoneyHive hive)
    {
        if (linkedHive != null && linkedHive != hive) return false;
        linkedHive = hive;
        return true;
    }

    internal void Unlink(HoneyHive hive)
    {
        if (linkedHive == hive) linkedHive = null;
    }

    internal bool TryTakePollen(HoneyHive hive)
    {
        if (linkedHive != hive || !CanGather) return false;

        // За один вылет пчела забирает одну единицу пыльцы.
        Pollen--;
        if (IsRefilling) refillWork = RefillSeconds;
        return true;
    }
}
