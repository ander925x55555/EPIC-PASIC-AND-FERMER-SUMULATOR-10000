using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public sealed class DachaTutorial : MonoBehaviour
{
    public enum Step { ChooseFlowers, PlaceBed, PlantSeeds, PlaceHive, Water, Harvest, Deliver, Done }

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

<<<<<<< Updated upstream
=======
    [SerializeField] private AudioClip waterSound;
    [SerializeField] private float waterSoundDuration = 2.0f;
    [SerializeField, Range(0f, 1f)] private float waterVolume = 0.8f;
    private AudioSource waterAudioSource;

>>>>>>> Stashed changes
    private HoneyHive firstHive;
    private DachaPlot tutorialPlot;
    private DachaTutorialView view;
    private DachaWatering watering;
    private int handledRightClick = -1;
    private bool buildMenuClick;
    private (string heading, string detail) feedback;
    private float feedbackUntil;

    internal DachaMarket Market { get; private set; }
    internal DachaExpansion Expansion { get; private set; }
    internal DachaShed Shed => shed;
    public Step CurrentStep { get; private set; }
    public bool OrderDelivered => Market.Unlocked;
    public int Coins => Market.Coins;
    public FlowerBed ChosenFlower => firstHive != null ? firstHive.Bed : null;
    public bool CanDeliver => CurrentStep == Step.Deliver && OrderStock >= FirstOrderAmount;
    public int OrderStock => shed.Stock.CountFor(ChosenFlower);
    public int CarriedCombs => inventory.TotalCount;
    public int StoredCombs => shed.Stock.TotalCount;
    public bool BlocksMovementClick => CurrentStep == Step.ChooseFlowers || builder.ConsumesClick ||
        (Expansion?.IsPlanting ?? false) || (Expansion?.IsMoving ?? false) || buildMenuClick || IsOverHud(Input.mousePosition);
    public bool BlocksWorldInteraction => CurrentStep == Step.ChooseFlowers || builder.IsBuilding ||
        (Expansion?.IsOpen ?? false) || Time.frameCount == handledRightClick || IsOverHud(Input.mousePosition);

    private void Awake()
    {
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
<<<<<<< Updated upstream
=======

        waterAudioSource = gameCamera.gameObject.AddComponent<AudioSource>();
        waterAudioSource.playOnAwake = false;
        waterAudioSource.loop = true;
        waterAudioSource.spatialBlend = 0.6f;

>>>>>>> Stashed changes
        view = new DachaTutorialView(canvas.transform, clock);
        view.Configure(this, startingHives);
        shed.Opened += view.OpenWarehouse;
        builder.IsPointerOverHud = IsOverHud;

        // Загружаем сарай сразу
        if (GameServices.Instance != null && GameServices.Instance.Player != null)
        {
            var p = GameServices.Instance.Player;
            shed.LoadState(p);
        }

        if (GameServices.Instance != null && GameServices.Instance.Player.tutorialStep > 0)
        {
            var p = GameServices.Instance.Player;
            CurrentStep = (Step)p.tutorialStep;

            if (CurrentStep >= Step.PlaceBed)
            {
                firstHive = startingHives[0];
                firstHive.SetClock(clock);
                clock.Begin();
            }
        }

        // Загружаем мир (клумбы и ульи)
        if (GameServices.Instance != null && GameServices.Instance.CurrentSave != null)
        {
            Expansion.LoadWorldState(GameServices.Instance.CurrentSave.placedObjects);

            if (CurrentStep >= Step.PlaceBed)
            {
                var plots = FindObjectsByType<DachaPlot>(FindObjectsSortMode.None);
                if (plots.Length > 0)
                {
                    if (CurrentStep == Step.PlantSeeds)
                    {
                        tutorialPlot = plots[0];
                    }

                    if (plots[0].Flowers != null)
                    {
                        firstHive.PrepareNewHive();
                        firstHive.TryAssignBed(plots[0].Flowers);
                    }
                }
            }
        }

        // === ЗАГРУЗКА РЫНКА ПОСЛЕ ЗАГРУЗКИ МИРА ===
        if (GameServices.Instance != null && GameServices.Instance.Player != null)
        {
            var p = GameServices.Instance.Player;
            Market.LoadState(p);

            var playerMove = FindFirstObjectByType<PlayerMove>();
            if (playerMove != null)
                Market.ApplySlippersSpeedFromLoad(playerMove);
        }
    }

    public void SaveWorldState(SaveGame save)
    {
        if (Expansion != null) Expansion.SaveWorldState(save.placedObjects);
        if (shed != null) shed.SaveState(save.player);
        if (Market != null) Market.SaveState(save.player);
    }

    private void OnDestroy()
    {
        if (builder != null) builder.IsPointerOverHud = null;
        if (shed != null && view != null) shed.Opened -= view.OpenWarehouse;
        view?.Dispose();
    }

    private void Update()
    {
        buildMenuClick = false;
<<<<<<< Updated upstream
        // Следующий шаг открывает запас в сарае. Соты у кота в заказ не входят.
=======
        bool pcOpen = ComputerOrdersScreen.BlocksGameInput;
        view.RefreshSessionMenu(pcOpen);
        if (!pcOpen && UsesDirectUiClicks && Input.GetMouseButtonDown(0))
            view.HandleSessionMouseDown(Input.mousePosition);
        if (view.SessionBlocksInput) return;

        if (CurrentStep == Step.PlantSeeds && Expansion.Selection == null)
        {
            Expansion.SetOpen(false);

            if (tutorialPlot != null && tutorialPlot.Flowers != null)
            {
                firstHive.PrepareNewHive();
                firstHive.TryAssignBed(tutorialPlot.Flowers);

                firstHive.PrepareTutorialProduction();
                CurrentStep = Step.PlaceHive;

                builder.Begin(firstHive.transform, firstHive.transform, new Vector2(.86f, .84f), () =>
                {
                    clock.RegisterSwarm(firstHive.transform);
                    apiaryHud.Register(firstHive.Bed, firstHive);
                    CurrentStep = Step.Water;
                });
            }
            else if (firstHive != null)
            {
                Expansion.BeginTutorialPlanting(firstHive.Bed);
            }
        }

>>>>>>> Stashed changes
        if (CurrentStep == Step.Harvest && OrderStock >= FirstOrderAmount)
            CurrentStep = Step.Deliver;

        bool pcOpen = ComputerOrdersScreen.BlocksGameInput;
        if (!pcOpen) HandlePointer();
        (string heading, string detail)? message = Time.unscaledTime < feedbackUntil ? feedback : null;
        view.Refresh(pcOpen, CurrentStep, OrderStock, Coins, builder.PlacementHint, message, apiaryHud.OpenHiveCard);

        if (GameServices.Instance != null && (int)CurrentStep != GameServices.Instance.Player.tutorialStep)
        {
            GameServices.Instance.Player.tutorialStep = (int)CurrentStep;
            GameServices.Instance.SaveGame();
        }
    }

    private void HandlePointer()
    {
        Vector2 cursor = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
        {
            bool overHud = IsOverHud(cursor);
            if (EventSystem.current == null || !EventSystem.current.isActiveAndEnabled)
                view.HandleMouseDown(cursor);
            if (!overHud && (Expansion.IsPlanting || Expansion.IsMoving && !builder.IsBuilding))
            {
                var ray = gameCamera.ScreenPointToRay(cursor);
                var target = FindTarget(ray);
                if (Expansion.IsPlanting && !Expansion.TryPlant(target == null ? null : target.GetComponentInParent<DachaPlot>()))
                    ShowFeedback("Посадка", "Выбери пустую клумбу.");
                else if (Expansion.IsMoving && !Expansion.TryChooseMove(target))
                    ShowFeedback("Перемещение", "Выбери уже поставленную клумбу или улей.");
            }
        }

        if (!Input.GetMouseButtonDown(1) || IsOverHud(cursor)) return;
        if (Expansion.IsOpen)
        {
<<<<<<< Updated upstream
            feedbackUntil = 0;
            Expansion.CancelSelection();
=======
            if (CurrentStep == Step.PlantSeeds) ShowFeedback("Сначала посади семена!");
            else Expansion.CancelSelection();
>>>>>>> Stashed changes
            return;
        }
        if (!builder.IsBuilding && CurrentStep >= Step.Water && WaterAt(gameCamera.ScreenPointToRay(cursor)))
            handledRightClick = Time.frameCount;
    }

    public void Choose(FlowerBed flower)
    {
        if (CurrentStep != Step.ChooseFlowers) return;
        foreach (var hive in startingHives)
        {
            if (hive.Bed != flower) continue;
            firstHive = hive;
            firstHive.SetClock(clock);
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
        return true;
    }

    internal void ToggleBuildMenu()
    {
        if (!OrderDelivered) return;
        buildMenuClick = true;
        feedbackUntil = 0;
        if (!Expansion.IsOpen && inventory.TryGetComponent<PlayerMove>(out var player))
            player.StopMoving();
        Expansion.SetOpen(!Expansion.IsOpen);
    }

    private void BeginFirstPair()
    {
        CurrentStep = Step.PlaceBed;

        Expansion.BeginBedForTutorial((plot) =>
        {
            tutorialPlot = plot;
            CurrentStep = Step.PlantSeeds;

            Expansion.BeginTutorialPlanting(firstHive.Bed);
            ShowFeedback("ЛКМ по клумбе, чтобы посадить семена.");
        });
    }

    private bool WaterAt(Ray ray)
    {
        var target = FindTarget(ray);
        var plot = target == null ? null : target.GetComponentInParent<DachaPlot>();
        if (plot == null) return false;

        var flowers = plot.Flowers;
        if (flowers == null)
        {
            ShowFeedback("Полив", "Сначала посади семена.");
            return true;
        }

        var bounds = new Bounds(flowers.transform.position, Vector3.zero);
        foreach (var collider in plot.GetComponentsInChildren<Collider>())
            if (collider.enabled && !collider.isTrigger) bounds.Encapsulate(collider.bounds);

        if (!inventory.TryGetComponent<PlayerMove>(out var player) ||
            !player.TryApproach(bounds, () => WaterPlot(plot), WateringReach))
            ShowFeedback("Полив", "К клумбе нет прохода.");
        return true;
    }

    private void WaterPlot(DachaPlot plot)
    {
        if (plot == null || !plot.isActiveAndEnabled) return;
        var flowers = plot.Flowers;
        if (flowers == null || !flowers.isActiveAndEnabled) return;

        if (CurrentStep == Step.Water && flowers == ChosenFlower)
        {
            watering.PourAt(flowers.ForagePosition);
<<<<<<< Updated upstream
=======
            PlayWaterSound();
>>>>>>> Stashed changes
            firstHive.StartTutorialProduction(FirstOrderAmount);
            CurrentStep = Step.Harvest;
        }
        else if (flowers.TryWater())
        {
            watering.PourAt(flowers.ForagePosition);
<<<<<<< Updated upstream
=======
            PlayWaterSound();
>>>>>>> Stashed changes
            if (flowers.GrowthWateringsDone == FlowerBed.GrowthWaterings && flowers.RecoveryWaterings == 0)
                ShowFeedback("Полив", "Цветы распустились.");
            else if (flowers.IsGrowing)
                ShowFeedback("Полив", $"Полито · {flowers.GrowthWateringsDone}/{FlowerBed.GrowthWaterings}. Следующий полив через 20 сек.");
            else
                ShowFeedback("Полив", flowers.RecoveryWaterings == 1
                    ? "Пыльца восстановится в 1,5 раза быстрее."
                    : "Пыльца восстановится в 2 раза быстрее.");
        }
        else if (!flowers.IsGrowing && flowers.RecoveryWaterings >= FlowerBed.MaxRecoveryWaterings)
            ShowFeedback("Полив", "Два полива сделаны. Пыльца восстановится вдвое быстрее.");
        else
            ShowFeedback("Полив", $"Следующий полив через {Mathf.CeilToInt(flowers.WateringRemaining)} сек.");
    }

    private Collider FindTarget(Ray ray)
    {
        return Physics.Raycast(ray, out var hit, gameCamera.farClipPlane,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
            ? hit.collider : null;
    }

    private bool IsOverHud(Vector2 cursor)
    {
        var hiveCard = apiaryHud.OpenHiveCard;
        var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return (view?.ContainsHud(cursor) ?? false) ||
            (hiveCard != null && RectTransformUtility.RectangleContainsScreenPoint(hiveCard, cursor, uiCamera));
    }

    internal void ShowFeedback(string heading, string message)
    {
        feedback = (heading, message);
        feedbackUntil = Time.unscaledTime + 2.5f;
    }
<<<<<<< Updated upstream
}
=======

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
>>>>>>> Stashed changes
