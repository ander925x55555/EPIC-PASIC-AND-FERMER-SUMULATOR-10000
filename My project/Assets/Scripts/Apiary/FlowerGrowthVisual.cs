using UnityEngine;

public sealed class FlowerGrowthVisual : MonoBehaviour
{
    [SerializeField] private MeshRenderer[] stages;

    public void Show(int stage)
    {
        // В FlowerBed этапы начинаются с единицы. В массиве модели лежат от ростка до цветения.
        for (int i = 0; i < stages.Length; i++)
            stages[i].enabled = i == stage - 1;
    }
}
