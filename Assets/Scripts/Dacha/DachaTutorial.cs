using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public sealed partial class DachaTutorial : MonoBehaviour
{
    public enum Step { ChooseFlowers, PlaceBed, PlaceHive, Water, Harvest, Deliver, Done }

    public const int FirstOrderAmount = 3;
    public const int FirstOrderReward = 90;
    private const float WateringReach = .90f;

    [SerializeField] private DachaBuilder builder;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Camera gameCamera;
    [SerializeField] private HoneycombCarry inventory;
    [SerializeField] private DachaShed shed;
    [SerializeField] private ApiaryHud apiaryHud;
    [SerializeField] private DachaClock clock;
    [SerializeField] private HoneyHive[] startingHives;
    [SerializeField] private GameObject wateringCan;
    [SerializeField] private Material waterMaterial;

    [SerializeField] private AudioClip waterSound;
    [SerializeField] private float waterSoundDuration = 2.0f;
    [SerializeField, Range(0f, 1f)] private float waterVolume = 0.8f;
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup sfxGroup;
    private AudioSource waterAudioSource;

    private HoneyHive firstHive;
    private DachaTutorialView view;
    private DachaWatering watering;
    private int handledRightClick = -1;
    private bool buildMenuClick;
    private string feedback;
    private float feedbackUntil;

    internal DachaMarket Market { get; private set; }
    internal DachaExpansion Expansion { get; private set; }
    internal DachaShed Shed => shed;
    public Step CurrentStep { get; private set; }
    public bool OrderDelivered => Market.Unlocked;
    public int Coins => Market.Coins;
    internal HoneyHive TutorialHive => firstHive;
    public FlowerBed ChosenFlower => firstHive != null ? firstHive.Bed : null;
    internal bool PreviewingMove => Expansion.IsMoving && builder.IsBuilding;
    internal bool TutorialNeedsDeposit => CurrentStep == Step.Harvest &&
        (CarriedCombs >= HoneycombCarry.Capacity || OrderStock + CarriedCombs >= FirstOrderAmount);

    internal void DismissTina()
    {
        var tina = FindAnyObjectByType<GrandmaGuide>();
        if (tina != null) tina.gameObject.SetActive(false);
    }

    public bool CanDeliver => CurrentStep == Step.Deliver && OrderStock >= FirstOrderAmount;
    public int OrderStock => shed.Stock.CountFor(ChosenFlower);
    public int CarriedCombs => inventory.TotalCount;
    public int StoredCombs => shed.Stock.TotalCount;
    public bool BlocksMovementClick => CurrentStep == Step.ChooseFlowers || builder.ConsumesClick ||
        (Expansion != null && (Expansion.IsPlanting || Expansion.IsRemoving || Expansion.IsMoving)) || buildMenuClick || IsOverHud(Input.mousePosition);
    public bool BlocksWorldInteraction => CurrentStep == Step.ChooseFlowers || builder.IsBuilding ||
        (Expansion?.IsOpen ?? false) || Time.frameCount == handledRightClick || IsOverHud(Input.mousePosition);

    private void Awake()
    {
        // Модели остаются в сцене для редактирования и появляются в игре только после установки.
        foreach (var hive in startingHives)
        {
            hive.gameObject.SetActive(false);
            hive.Bed.transform.parent.gameObject.SetActive(false);
        }
        Market = new DachaMarket(shed, startingHives);
        Expansion = new DachaExpansion(builder, apiaryHud, startingHives, clock);
        Expansion.PlantingCountChanged += Market.RecordPlantingCount;
    }

    private void Start()
    {
        watering = gameObject.AddComponent<DachaWatering>();
        watering.SetModel(wateringCan, waterMaterial);

        // --- БЛОК ЗВУКА ВОДЫ ---
        waterAudioSource = gameCamera.gameObject.AddComponent<AudioSource>();
        waterAudioSource.playOnAwake = false;
        waterAudioSource.loop = true; // Зацикливаем, чтобы звук лился, пока льем
        waterAudioSource.spatialBlend = 0.6f; // типа 2D звук
        waterAudioSource.outputAudioMixerGroup = sfxGroup;
        // -------------------------

        view = new DachaTutorialView(canvas.transform, clock);
        view.Configure(this, startingHives);
        view.BuildZoom(gameCamera.GetComponent<FollowPlayer>());
        view.BuildSessionMenu();
        shed.Opened += view.OpenWarehouse;
        builder.IsPointerOverHud = IsOverHud;
    }

    private void OnDestroy()
    {
        if (builder != null) builder.IsPointerOverHud = null;
        if (shed != null && view != null) shed.Opened -= view.OpenWarehouse;
        view?.Dispose();
    }

    private static bool UsesDirectUiClicks =>
        EventSystem.current == null || !EventSystem.current.isActiveAndEnabled;

    private void Update()
    {
        buildMenuClick = false;
        bool pcOpen = ComputerOrdersScreen.BlocksGameInput;
        view.RefreshSessionMenu(pcOpen);
        // Кнопки меню должны принимать клики и во время паузы, даже без EventSystem.
        if (!pcOpen && UsesDirectUiClicks && Input.GetMouseButtonDown(0))
            view.HandleSessionMouseDown(Input.mousePosition);
        view.UpdateZoom(!pcOpen && !view.SessionBlocksInput && CurrentStep != Step.ChooseFlowers);
        if (view.SessionBlocksInput) return;

        // Следующий шаг открывает запас в сарае. Соты у кота в заказ не входят.
        if (CurrentStep == Step.Harvest && OrderStock >= FirstOrderAmount)
            CurrentStep = Step.Deliver;

        if (!pcOpen) HandlePointer();
        string message = Time.unscaledTime < feedbackUntil ? feedback : null;
        view.Refresh(pcOpen, CurrentStep, OrderStock, Coins, builder.PlacementHint, message, apiaryHud.OpenHiveCard);
    }

    private void HandlePointer()
    {
        Vector2 cursor = Input.mousePosition;
        bool overHud = IsOverHud(cursor);
        bool leftClick = Input.GetMouseButtonDown(0);
        if (view.RemovalDialogOpen)
        {
            if (leftClick && UsesDirectUiClicks) view.HandleMouseDown(cursor);
            if (Input.GetMouseButtonDown(1)) view.CloseRemovalWarning();
            return;
        }
        if ((Expansion.IsRemoving || Expansion.IsMoving) && !builder.IsBuilding)
        {
            var target = overHud ? null : FindPlacedObject(gameCamera.ScreenPointToRay(cursor));
            builder.HighlightTool(target, Expansion.IsMoving);
            if (leftClick && target != null)
            {
                if (Expansion.IsMoving) Expansion.BeginMove(target);
                else view.OpenRemovalWarning(target);
                return;
            }
        }
        if (leftClick)
        {
            if (UsesDirectUiClicks) view.HandleMouseDown(cursor);
            if (!overHud && Expansion.IsPlanting && !Expansion.TryPlant(FindPlot(gameCamera.ScreenPointToRay(cursor))))
                ShowFeedback("Выбери пустую клумбу.");
        }

        if (!Input.GetMouseButtonDown(1) || IsOverHud(cursor)) return;
        if (Expansion.IsOpen)
        {
            Expansion.CancelSelection();
            return;
        }
        // Помечаем клик полива до того, как другой скрипт проверит взаимодействия с миром.
        if (!builder.IsBuilding && CurrentStep >= Step.Water && WaterAt(gameCamera.ScreenPointToRay(cursor)))
            handledRightClick = Time.frameCount;
    }

    public void Choose(FlowerBed flower)
    {
        if (CurrentStep != Step.ChooseFlowers) return;
        foreach (var hive in startingHives)
        {
            if (hive.Bed != flower) continue;
            // Сорта и образцы остаются в сцене, даже если игрок потом уберёт учебную пару.
            var source = flower.transform.parent;
            var bedCopy = Instantiate(source, source.parent, true);
            bedCopy.name = source.name;
            var liveFlowers = bedCopy.GetComponentInChildren<FlowerBed>(true);
            firstHive = Instantiate(hive, hive.transform.parent, true);
            firstHive.name = hive.name;
            firstHive.PrepareNewHive();
            firstHive.SetClock(clock);
            firstHive.TryAssignBed(liveFlowers);
            clock.Begin();
            BeginFirstPair();
            return;
        }
    }

    public bool TryDeliver()
    {
        if (!CanDeliver || !shed.Stock.TrySpend(ChosenFlower, FirstOrderAmount)) return false;
        firstHive.EndTutorialProduction();
        Market.OpenAfterTutorial(FirstOrderReward);
        CurrentStep = Step.Done;
        view.ShowTinaFarewell();
        return true;
    }

    internal void ToggleBuildMenu()
    {
        if (!OrderDelivered) return;
        buildMenuClick = true;
        feedbackUntil = 0;
        Expansion.SetOpen(!Expansion.IsOpen);
    }

    private void BeginFirstPair()
    {
        var flowers = firstHive.Bed;
        CurrentStep = Step.PlaceBed;
        builder.Begin(flowers.transform.parent, flowers.transform, new Vector2(1.58f, 1.45f), () =>
        {
            var plot = flowers.transform.parent.gameObject.AddComponent<DachaPlot>();
            plot.Flowers = flowers;
            Expansion.RegisterPlot(plot);
            clock.RegisterSwarm(plot.transform);
            // Учебная клумба уже связана с ульем и тоже учитывается в заказе.
            Expansion.RegisterPlanting(flowers);
            BeginFirstHivePlacement();
        });
    }

    private void BeginFirstHivePlacement()
    {
        firstHive.PrepareTutorialProduction();
        CurrentStep = Step.PlaceHive;
        builder.Begin(firstHive.transform, firstHive.transform, new Vector2(.86f, .84f), () =>
        {
            Expansion.RegisterHive(firstHive);
            CurrentStep = Step.Water;
        });
    }

    private bool WaterAt(Ray ray)
    {
        var plot = FindPlot(ray);
        if (plot == null) return false;

        var flowers = plot.Flowers;
        if (flowers == null)
        {
            ShowFeedback("Сначала посади семена.");
            return true;
        }

        // Центр группы учебной клумбы смещён. Берём позицию цветов и границы коллизии.
        var bounds = new Bounds(flowers.transform.position, Vector3.zero);
        foreach (var collider in plot.GetComponentsInChildren<Collider>())
            if (collider.enabled && !collider.isTrigger) bounds.Encapsulate(collider.bounds);

        if (!inventory.TryGetComponent<PlayerMove>(out var player) ||
            !player.TryApproach(bounds, () => WaterPlot(plot), WateringReach))
            ShowFeedback("К клумбе нет прохода.");
        return true;
    }

    private void WaterPlot(DachaPlot plot)
    {
        if (plot == null || !plot.isActiveAndEnabled) return;
        var flowers = plot.Flowers;
        if (flowers == null || !flowers.isActiveAndEnabled) return;

        // Полив и проверка таймера происходят после подхода к клумбе.
        if (CurrentStep == Step.Water && flowers == ChosenFlower)
        {
            // Учебная клумба уже выросла. Её первый полив запускает ускоренный сбор для заказа.
            watering.PourAt(flowers.ForagePosition);
            PlayWaterSound(); 
            firstHive.StartTutorialProduction(FirstOrderAmount);
            CurrentStep = Step.Harvest;
        }
        else if (flowers.TryWater())
        {
            watering.PourAt(flowers.ForagePosition);
            PlayWaterSound(); 
            if (flowers.GrowthWateringsDone == FlowerBed.GrowthWaterings && flowers.RecoveryWaterings == 0)
                ShowFeedback("Цветы распустились.");
            else if (flowers.IsGrowing)
                ShowFeedback($"Полито · {flowers.GrowthWateringsDone}/{FlowerBed.GrowthWaterings}. Следующий полив через 20 сек.");
            else
                ShowFeedback(flowers.RecoveryWaterings == 1
                    ? "Пыльца восстановится в 1,5 раза быстрее."
                    : "Пыльца восстановится в 2 раза быстрее.");
        }
        else if (!flowers.IsGrowing && flowers.RecoveryWaterings >= FlowerBed.MaxRecoveryWaterings)
            ShowFeedback("Два полива сделаны. Пыльца восстановится вдвое быстрее.");
        else
            ShowFeedback($"Следующий полив через {Mathf.CeilToInt(flowers.WateringRemaining)} сек.");
    }

    private DachaPlot FindPlot(Ray ray)
    {
        return Physics.Raycast(ray, out var hit, gameCamera.farClipPlane,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
            ? hit.collider.GetComponentInParent<DachaPlot>() : null;
    }

    private Component FindPlacedObject(Ray ray)
    {
        if (!Physics.Raycast(ray, out var hit, gameCamera.farClipPlane,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return null;
        Component target = hit.collider.GetComponentInParent<DachaPlot>();
        if (target == null) target = hit.collider.GetComponentInParent<HoneyHive>();
        return Expansion.IsPlaced(target) ? target : null;
    }

    private bool IsOverHud(Vector2 cursor)
    {
        var hiveCard = apiaryHud.OpenHiveCard;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return (view?.ContainsHud(cursor) ?? false) ||
            (hiveCard != null && RectTransformUtility.RectangleContainsScreenPoint(hiveCard, cursor, uiCamera));
    }

    internal void ShowFeedback(string message)
    {
        feedback = message;
        feedbackUntil = Time.unscaledTime + 2.5f;
    }

    // ВОДАААААААААА
    private void PlayWaterSound()
    {
        if (waterSound != null && waterAudioSource != null)
        {
            waterAudioSource.clip = waterSound;
            waterAudioSource.volume = waterVolume; 
            waterAudioSource.Play();

            CancelInvoke(nameof(StopWaterSound));
            Invoke(nameof(StopWaterSound), waterSoundDuration);
        }
    }

    private void StopWaterSound()
    {
        if (waterAudioSource != null && waterAudioSource.isPlaying)
        {
            waterAudioSource.Stop();
        }
    }

}
