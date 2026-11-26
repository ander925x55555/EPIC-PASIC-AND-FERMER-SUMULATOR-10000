using UnityEngine;

public sealed class DachaPlot : MonoBehaviour
{
    public FlowerBed Flowers { get; internal set; }

    // Запоминаем оригинальные координаты цветка внутри префаба
    public Vector3 FlowerLocalPos = Vector3.zero;
    public Quaternion FlowerLocalRot = Quaternion.identity;
    public Vector3 FlowerLocalScale = Vector3.one;
}