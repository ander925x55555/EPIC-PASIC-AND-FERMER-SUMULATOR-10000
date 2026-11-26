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

    // Улей полон, только если в нем есть КОЛОНИЯ и набрался мед
    public bool IsFull => HasColony && flowerBed != null && PollenInHive >= NeededPollen;
    public float Fill => Mathf.Clamp01((float)PollenInHive / NeededPollen);
    public bool IsGathering => inFlight;
    public bool IsRestingAtNight => clock != null && clock.IsNight && !inFlight;

    private DachaClock clock;
    private Transform courier;
    private bool tutorialProduction;
    private int tutorialHarvestsLeft;
    private bool inFlight;
    private bool carryingPollen;
    private float tripProgress;
    private double nextDeparture;

    private HiveRuntime runtime;
    private ParticleSystem[] swarmParticles;

    // Проверяем, есть ли реальная логическая колония внутри улья
    public bool HasColony
    {
        get
        {
            if (runtime == null)
            {
                runtime = GetComponent<HiveRuntime>() ?? GetComponentInParent<HiveRuntime>() ?? GetComponentInChildren<HiveRuntime>();
            }
            return runtime != null && runtime.Data != null && runtime.Data.colony != null;
        }
    }

    private void Awake()
    {
        runtime = GetComponent<HiveRuntime>() ?? GetComponentInParent<HiveRuntime>() ?? GetComponentInChildren<HiveRuntime>();
        // Собираем все фоновые частицы (пчелок), которые висят на улье
        swarmParticles = GetComponentsInChildren<ParticleSystem>(true);
    }

    private void OnEnable() => nextDeparture = Time.timeAsDouble + .75;

    internal void PrepareNewHive() => flowerBed = null;

    internal void SetClock(DachaClock time) => clock = time;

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

    private void Update()
    {
        UpdateVisualSwarms();

        // Если логической колонии нет — сбрасываем мед, останавливаем полеты
        if (!HasColony)
        {
            if (PollenInHive > 0) PollenInHive = 0;
            if (inFlight)
            {
                inFlight = false;
                carryingPollen = false;
                if (courier != null) courier.gameObject.SetActive(false);
            }
            return;
        }

        if (flowerBed == null || IsFull || (tutorialProduction && tutorialHarvestsLeft <= 0)) return;
        if (!inFlight && !TryStartTrip()) return;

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
            nextDeparture = Time.timeAsDouble + (tutorialProduction ? .1 : PauseBetweenTrips);
            if (courier != null) courier.gameObject.SetActive(false);
            return;
        }

        MoveCourier();
    }

    private void UpdateVisualSwarms()
    {
        // Включаем частицы только если есть колония и сейчас день
        bool shouldPlay = HasColony && (clock == null || !clock.IsNight);

        foreach (var ps in swarmParticles)
        {
            if (ps == null) continue;
            if (shouldPlay && !ps.isPlaying)
                ps.Play();
            else if (!shouldPlay && ps.isPlaying)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private bool TryStartTrip()
    {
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

        // Точки вылета обновляются, если улей или клумбу перенесли в полёте.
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

    public bool CanInteract(GameObject interactor) =>
        isActiveAndEnabled && hud != null && interactor != null;

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;

        var carry = interactor.GetComponent<HoneycombCarry>();
        var player = interactor.GetComponent<PlayerMove>();

        // Всегда открываем меню
        hud.Toggle(this, carry);

        // Если улей пуст, не полон или руки заняты — выходим
        if (!IsFull || carry == null || player == null || carry.IsFull)
        {
<<<<<<< Updated upstream:Assets/Scripts/Apiary/HoneyHive.cs
            hud.Toggle(this, carry);
            return;
        }
        if (carry.IsFull)
        {
            player.ShowFeedback("Сбор сот", "У кота уже две соты. Отнеси их в сарай.");
=======
            if (carry != null && carry.IsFull && IsFull)
                player?.ShowFeedback("У кота уже две соты. Отнеси их в сарай.");
>>>>>>> Stashed changes:Assets/Scripts/Apiary/Data/HoneyHive.cs
            return;
        }

        var bounds = new Bounds(transform.position, Vector3.zero);
        foreach (var collider in GetComponentsInChildren<Collider>())
            if (collider.enabled && !collider.isTrigger) bounds.Encapsulate(collider.bounds);
        if (!player.TryApproach(bounds, () => Harvest(carry, player)))
            player.ShowFeedback("Сбор сот", "К улью нет прохода.");
    }

    private void Harvest(HoneycombCarry carry, PlayerMove player)
    {
        if (!isActiveAndEnabled || !IsFull || carry == null) return;
        if (!carry.TryReceive(flowerBed))
        {
            player.ShowFeedback("Сбор сот", "У кота уже две соты. Отнеси их в сарай.");
            return;
        }

        PollenInHive = 0;
        if (tutorialProduction) tutorialHarvestsLeft--;
        nextDeparture = Time.timeAsDouble + (tutorialProduction ? .15 : .75);
        if (carry.IsFull) player.ShowFeedback("Сбор сот", "Две соты собраны. Отнеси их в сарай.");
    }
}