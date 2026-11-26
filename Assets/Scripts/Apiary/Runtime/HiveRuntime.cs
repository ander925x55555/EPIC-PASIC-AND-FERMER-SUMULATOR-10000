using UnityEngine;

public sealed class HiveRuntime : MonoBehaviour
{
    private static int nextId = 1;

    [Header("Уникальный ID улья")]
    [Tooltip("Для ульев, которые уже стоят в сцене, задай 1, 2, 3... Новым он выдастся сам.")]
    [SerializeField] private int hiveId;

    public int HiveId => hiveId;
    public HiveData Data { get; private set; }

    private void Awake()
    {
        if (hiveId <= 0 || IsDuplicate())
        {
            hiveId = nextId++;
        }
        else
        {
            if (hiveId >= nextId) nextId = hiveId + 1;
        }

        if (GameServices.Instance != null)
            GameServices.Instance.RegisterHive(this);
    }

    private bool IsDuplicate()
    {
        // Исправлено устаревшее FindObjectsByType
        var all = FindObjectsByType<HiveRuntime>(FindObjectsInactive.Exclude);
        int count = 0;
        foreach (var h in all)
            if (h.hiveId == hiveId && h != this) count++;

        return count > 0;
    }

    private void OnDestroy()
    {
        if (GameServices.Instance != null)
            GameServices.Instance.UnregisterHive(this);
    }

    public void Initialize(HiveData data)
    {
        if (data != null)
        {
            Data = data;
            Data.beesFloat = -1f; // Сброс при загрузке/создании
        }
        else
        {
            Data = new HiveData
            {
                hiveId = hiveId,
                capacity = GameServices.Instance?.Config != null ? GameServices.Instance.Config.defaultHiveCapacity : 100,
                nectar = 0f,
                beesFloat = -1f
            };
        }
    }
}