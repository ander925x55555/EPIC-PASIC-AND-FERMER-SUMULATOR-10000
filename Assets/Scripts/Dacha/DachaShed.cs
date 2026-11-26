using System;
using UnityEngine;

public sealed class DachaShed : MonoBehaviour, IInteractable
{
    public const int CombCapacity = 10;
    public const int JarCapacity = 10;
    [SerializeField] private Transform entrance;
    [SerializeField] private GameObject workbenchModel;
    [SerializeField] private GameObject combModel;
    // Порядок готовых банок совпадает с порядком стартовых сортов в DachaTutorial.
    [SerializeField] private GameObject[] jarModels;
    [SerializeField] private Material jarGlass;

    internal HoneyStock Stock { get; } = new HoneyStock(CombCapacity);
    internal HoneyStock Jars { get; } = new HoneyStock(JarCapacity);
    internal GameObject WorkbenchModel => workbenchModel;
    internal GameObject CombModel => combModel;
    internal Material JarGlass => jarGlass;
    internal event Action<int> Opened;

    internal GameObject JarModel(int index) => jarModels[index];

    internal bool TryBottle(FlowerBed flowers)
    {
        // Списываем соту только после сборки банки и при наличии места на полке.
        if (Jars.TotalCount >= JarCapacity || !Stock.TrySpend(flowers, 1)) return false;
        Jars.TryAdd(flowers);
        return true;
    }

    public bool CanInteract(GameObject interactor) =>
        isActiveAndEnabled && entrance != null && interactor != null &&
        interactor.TryGetComponent<PlayerMove>(out _) && interactor.TryGetComponent<HoneycombCarry>(out _);

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        var player = interactor.GetComponent<PlayerMove>();
        var carry = interactor.GetComponent<HoneycombCarry>();
        if (!player.TryApproach(new Bounds(entrance.position, Vector3.zero), () => Deposit(carry), .95f))
            player.ShowFeedback("Склад сарая", "К сараю нет прохода.");
    }

    private void Deposit(HoneycombCarry carry)
    {
        if (!isActiveAndEnabled || carry == null) return;
        // При заполненном сарае лишние соты остаются у кота.
        int moved = carry.DepositTo(Stock);
        Opened?.Invoke(moved);
    }

    public void SaveState(PlayerState state)
    {
        Stock.SaveTo(state.shedCombs);
        Jars.SaveTo(state.shedJars);
    }

    public void LoadState(PlayerState state)
    {
        Stock.LoadFrom(state.shedCombs);
        Jars.LoadFrom(state.shedJars);
    }
}
