using UnityEngine;

public sealed class HoneycombCarry : MonoBehaviour
{
    public const int Capacity = 2;
    [SerializeField] private GameObject combVisual;

    private readonly HoneyStock stock = new HoneyStock(Capacity);

    public int TotalCount => stock.TotalCount;
    public bool IsFull => TotalCount >= Capacity;
    public int CountFor(FlowerBed flowers) => stock.CountFor(flowers);

    public bool TryReceive(FlowerBed flowers)
    {
        if (!stock.TryAdd(flowers)) return false;
        UpdateVisual();
        return true;
    }

    internal int DepositTo(HoneyStock target)
    {
        int deposited = stock.TransferTo(target);
        UpdateVisual();
        return deposited;
    }

    internal System.Collections.Generic.List<DachaSave.StockEntry> Capture() => stock.Capture();

    internal void Restore(System.Collections.Generic.List<DachaSave.StockEntry> entries)
    {
        stock.Restore(entries);
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (combVisual != null) combVisual.SetActive(TotalCount > 0);
    }
}
