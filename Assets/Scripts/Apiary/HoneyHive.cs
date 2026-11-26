using UnityEngine;
using UnityEngine.Rendering;

public sealed class HoneyHive : MonoBehaviour, IInteractable
{
    private const double PauseBetweenTrips = 10;
    [SerializeField] private FlowerBed flowerBed;
    [SerializeField] private ApiaryHud hud;

    [Header("Пчела-сборщица")]
    [SerializeField] private Mesh courierMesh;
    [SerializeField] private Material courierMaterial;

    public FlowerBed Bed => flowerBed;
    public int PollenInHive { get; private set; }
    public int NeededPollen => flowerBed == null ? 1 : flowerBed.PollenPerJar;
    public bool IsFull => flowerBed != null && PollenInHive >= NeededPollen;
    public float Fill => Mathf.Clamp01((float)PollenInHive / NeededPollen);
    public bool IsGathering => inFlight;
    public bool IsRestingAtNight => clock != null && clock.IsNight && !inFlight;

    private readonly HiveColony colony = new HiveColony();
    internal int ColonyBees => colony.Bees;

    private DachaClock clock;
    private Transform courier;
    private bool tutorialProduction;
    private int tutorialHarvestsLeft;
    private bool inFlight;
    private bool carryingPollen;
    private float tripProgress;
    private double nextDeparture;

    private void OnEnable() => nextDeparture = Time.timeAsDouble + .75;

    internal void PrepareNewHive() => flowerBed = null;

    internal void SetClock(DachaClock time) => clock = time;

    internal void ClearBed()
    {
        if (flowerBed != null) flowerBed.Unlink(this);
        flowerBed = null;
        inFlight = carryingPollen = false;
        PollenInHive = 0;
        if (courier != null) courier.gameObject.SetActive(false);
    }

    internal bool TryAssignBed(FlowerBed bed)
    {
        if (flowerBed != null || bed == null || !bed.TryLink(this)) return false;
        flowerBed = bed;
        nextDeparture = Time.timeAsDouble + .75;
        return true;
    }

    public void PrepareTutorialProduction() => tutorialProduction = true;

    public void StartTutorialProduction(int harvests)
    {
        tutorialHarvestsLeft = harvests;
        nextDeparture = Time.timeAsDouble;
    }

    public void EndTutorialProduction()
    {
        tutorialProduction = false;
        nextDeparture = Time.timeAsDouble + PauseBetweenTrips;
    }

    internal void Capture(DachaSave.PlacedHive state)
    {
        state.pollen = PollenInHive;
        state.tutorial = tutorialProduction;
        state.harvests = tutorialHarvestsLeft;
        state.inFlight = inFlight;
        state.carryingPollen = carryingPollen;
        state.tripProgress = tripProgress;
        state.departure = Mathf.Max(0, (float)(nextDeparture - Time.timeAsDouble));
        colony.Capture(state);
    }

    internal void Restore(DachaSave.PlacedHive state)
    {
        PollenInHive = Mathf.Clamp(state.pollen, 0, NeededPollen);
        tutorialProduction = state.tutorial;
        tutorialHarvestsLeft = state.harvests;
        inFlight = Bed != null && state.inFlight;
        carryingPollen = inFlight && state.carryingPollen;
        tripProgress = Mathf.Clamp01(state.tripProgress);
        nextDeparture = Time.timeAsDouble + state.departure;
        colony.Restore(state);
    }

    private void Update()
    {
        colony.Tick(Time.deltaTime);
        if (flowerBed == null || IsFull || (tutorialProduction && tutorialHarvestsLeft <= 0)) return;
        if (!inFlight && !TryStartTrip()) return;

        // Пыльца уходит с клумбы при прилёте пчелы, улей заполняется только по её возвращении.
        float flightSeconds = tutorialProduction ? .65f : flowerBed.HoneySeconds / NeededPollen;
        float next = Mathf.Min(1, tripProgress + Time.deltaTime / flightSeconds);
        if (tripProgress < .5f && next >= .5f)
            carryingPollen = flowerBed.TryLink(this) && flowerBed.TryTakePollen(this);

        tripProgress = next;
        if (tripProgress >= 1)
        {
            if (carryingPollen) PollenInHive++;
            carryingPollen = false;
            inFlight = false;
            // После возвращения пчела отдыхает перед следующим вылетом.
            nextDeparture = Time.timeAsDouble + (tutorialProduction ? .1 : PauseBetweenTrips);
            if (courier != null) courier.gameObject.SetActive(false);
            return;
        }

        MoveCourier();
    }

    private bool TryStartTrip()
    {
        // Смена времени суток проверяется перед вылетом. Начатый рейс продолжится.
        if (IsRestingAtNight || Time.timeAsDouble < nextDeparture || !flowerBed.CanGather || !flowerBed.TryLink(this))
            return false;

        tripProgress = 0;
        inFlight = true;
        return true;
    }

    private void MoveCourier()
    {
        if (courier == null)
        {
            if (courierMesh == null || courierMaterial == null) return;
            var bee = new GameObject("Пчела-сборщица", typeof(MeshFilter), typeof(MeshRenderer));
            bee.GetComponent<MeshFilter>().sharedMesh = courierMesh;
            var renderer = bee.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = courierMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            courier = bee.transform;
            courier.localScale = Vector3.one * .77f;
        }

        // Обе точки могут переместиться во время рейса в режиме строительства.
        Vector3 hivePoint = transform.position + Vector3.up * .95f;
        Vector3 flowerPoint = flowerBed.ForagePosition;
        bool returning = tripProgress >= .5f;
        Vector3 from = returning ? flowerPoint : hivePoint;
        Vector3 to = returning ? hivePoint : flowerPoint;
        float leg = returning ? (tripProgress - .5f) * 2 : tripProgress * 2;
        Vector3 offset = Vector3.Cross(Vector3.up, (to - from).normalized) * .24f + Vector3.up * .58f;
        Vector3 position = Vector3.Lerp(from, to, leg) + offset * Mathf.Sin(leg * Mathf.PI);
        Vector3 direction = to - from + offset * (Mathf.PI * Mathf.Cos(leg * Mathf.PI));
        courier.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
        if (!courier.gameObject.activeSelf) courier.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (flowerBed != null) flowerBed.Unlink(this);
        if (courier != null) courier.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (courier != null) Destroy(courier.gameObject);
    }

    public bool CanInteract(GameObject interactor) => isActiveAndEnabled && flowerBed != null && hud != null && interactor != null;

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;

        var carry = interactor.GetComponent<HoneycombCarry>();
        var player = interactor.GetComponent<PlayerMove>();
        if (!IsFull || carry == null || player == null)
        {
            hud.Toggle(this, carry);
            return;
        }
        if (carry.IsFull)
        {
            player.ShowFeedback("У кота уже две соты. Отнеси их в сарай.");
            return;
        }

        var bounds = new Bounds(transform.position, Vector3.zero);
        foreach (var collider in GetComponentsInChildren<Collider>())
            if (collider.enabled && !collider.isTrigger) bounds.Encapsulate(collider.bounds);
        if (!player.TryApproach(bounds, () => Harvest(carry, player)))
            player.ShowFeedback("К улью нет прохода.");
    }

    private void Harvest(HoneycombCarry carry, PlayerMove player)
    {
        // Улей освобождается только после подхода кота и успешного сбора.
        if (!isActiveAndEnabled || !IsFull || carry == null) return;
        if (!carry.TryReceive(flowerBed))
        {
            player.ShowFeedback("У кота уже две соты. Отнеси их в сарай.");
            return;
        }

        PollenInHive = 0;
        if (tutorialProduction) tutorialHarvestsLeft--;
        nextDeparture = Time.timeAsDouble + (tutorialProduction ? .15 : .75);
        if (carry.IsFull) player.ShowFeedback("Две соты собраны. Отнеси их в сарай.");
    }
}
