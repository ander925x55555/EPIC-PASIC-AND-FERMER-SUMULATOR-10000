using UnityEngine;

public sealed class DachaPlot : MonoBehaviour
{
    // Пустая клумба уже стоит на сетке, а компонент цветов появится после посадки семян.
    public FlowerBed Flowers { get; internal set; }
}
