using UnityEngine;

// Formula from Andrey's ColonyTickSystem, independent of the experimental save and genetics systems.
internal sealed class HiveColony
{
    internal const int Capacity = 100;
    internal const int StartingBees = 10;
    private const float BirthRate = .02f;
    private const float DeathRate = .001f;
    private const float Lifespan = 100f;
    private const int Fertility = 4;

    private float bees = StartingBees;
    private float age;
    private float elapsed;

    internal int Bees => Mathf.RoundToInt(bees);

    internal void Capture(DachaSave.PlacedHive state)
    {
        state.population = bees;
        state.colonyAge = age;
        state.colonySeconds = elapsed;
    }

    internal void Restore(DachaSave.PlacedHive state)
    {
        bees = Mathf.Clamp(state.population, 1f, Capacity);
        age = state.colonyAge;
        elapsed = state.colonySeconds;
    }

    internal void Tick(float seconds)
    {
        elapsed += seconds;
        while (elapsed >= 60f)
        {
            elapsed -= 60f;
            float ageRatio = age / Lifespan;
            float births = BirthRate * Fertility * bees * (1f - bees / Capacity) * Mathf.Clamp01(1f - ageRatio);
            float deaths = DeathRate * bees * (1f + ageRatio);
            // Keep the colony established while it remains independent of honey production.
            bees = Mathf.Clamp(bees + births - deaths, 1f, Capacity);
            age += 1f;
        }
    }
}
