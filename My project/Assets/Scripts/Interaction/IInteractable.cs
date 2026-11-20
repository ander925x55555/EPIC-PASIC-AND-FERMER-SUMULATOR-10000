using UnityEngine;

// Объекты получают того, кто их активировал, чтобы проверить его позицию или инвентарь.
public interface IInteractable
{
    bool CanInteract(GameObject interactor);
    void Interact(GameObject interactor);
}
