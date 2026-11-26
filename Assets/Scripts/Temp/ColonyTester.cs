using UnityEngine;

public sealed class ColonyTester : MonoBehaviour
{
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            SeedNearestHive();
        }
    }

    private void SeedNearestHive()
    {
        var services = GameServices.Instance;
        if (services == null || services.Player.capsules.Count == 0)
        {
            Debug.LogWarning("[Tester] Нет доступных банок с колониями!");
            return;
        }

        var hives = FindObjectsByType<HiveRuntime>(FindObjectsSortMode.None);
        foreach (var hive in hives)
        {
            if (hive.Data != null && hive.Data.colony == null)
            {
                var capsule = services.Player.capsules[0];
                services.Player.RemoveCapsule(capsule);

                hive.Data.colony = capsule.colony;
                hive.Data.beesFloat = -1f; // СБРОС при заселении!

                Debug.Log($"[Tester] Улей {hive.HiveId} успешно заселен! Пчел: {hive.Data.colony.bees}");
                return;
            }
        }

        Debug.LogWarning("[Tester] Все ульи уже заняты, или на сцене нет ульев!");
    }
}