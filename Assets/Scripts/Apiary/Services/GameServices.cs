using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-200)]
public sealed class GameServices : MonoBehaviour
{
    public static GameServices Instance { get; private set; }

    [Header("Конфиги")]
    [SerializeField] private GameConfig config;
    [SerializeField] private MutationTable mutationTable;
    [SerializeField] private SuppliesTable suppliesTable;
    [SerializeField] private ShopCatalog shopCatalog;
    [SerializeField] private DiseaseDefinition[] diseaseDefinitions = new DiseaseDefinition[0];

    public GameConfig Config => config;
    public MutationTable MutationTable => mutationTable;
    public SuppliesTable SuppliesTable => suppliesTable;
    public ShopCatalog ShopCatalog => shopCatalog;

    public PlayerState Player { get; private set; }
    public SaveGame CurrentSave { get; private set; }

    public event Action OnHiveTick;
    public void NotifyHiveTick() => OnHiveTick?.Invoke();

    private readonly List<HiveRuntime> activeHives = new List<HiveRuntime>();
    private ColonyTickSystem tickSystem;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        LoadOrCreateSave();
        tickSystem = new ColonyTickSystem();
    }

    private void Update()
    {
        if (tickSystem != null) tickSystem.Update(Time.deltaTime);
    }

    private void LoadOrCreateSave()
    {
        var loaded = SaveSystem.Load();

        if (loaded != null)
        {
            CurrentSave = loaded;
            Player = CurrentSave.player ?? new PlayerState();
            CurrentSave.player = Player;
        }
        else
        {
            CurrentSave = new SaveGame();
            Player = CurrentSave.player;
            Debug.Log("[GameServices] Создана новая игра.");

            // Стартовая колония: все статы 0, 10 пчел (по ТЗ)
            var startColony = new ColonyData { bees = config != null ? config.startingColonyBees : 10 };
            Player.AddCapsule(startColony);
            Debug.Log("[GameServices] Выдана стартовая колония в банке.");
        }
    }

    public void SaveGame()
    {
        if (CurrentSave == null || Player == null) return;

        var tutorial = FindAnyObjectByType<DachaTutorial>();
        if (tutorial != null)
        {
            tutorial.SaveWorldState(CurrentSave);
            Player.tutorialStep = (int)tutorial.CurrentStep;
        }

        CurrentSave.player = Player;
        SaveSystem.Save(CurrentSave);
    }

    public void RegisterHive(HiveRuntime hive)
    {
        if (!activeHives.Contains(hive))
            activeHives.Add(hive);

        HiveData data = CurrentSave.hives.Find(h => h.hiveId == hive.HiveId);

        if (data == null)
        {
            data = new HiveData
            {
                hiveId = hive.HiveId,
                capacity = config != null ? config.defaultHiveCapacity : 100
            };
            CurrentSave.hives.Add(data);
        }

        hive.Initialize(data);
    }

    public void UnregisterHive(HiveRuntime hive)
    {
        if (activeHives.Contains(hive)) activeHives.Remove(hive);
    }

    private void OnApplicationQuit() => SaveGame();

    public DiseaseDefinition GetDiseaseDefinition(DiseaseType type)
    {
        for (int i = 0; i < diseaseDefinitions.Length; i++)
            if (diseaseDefinitions[i] != null && diseaseDefinitions[i].type == type)
                return diseaseDefinitions[i];
        return null;
    }
}