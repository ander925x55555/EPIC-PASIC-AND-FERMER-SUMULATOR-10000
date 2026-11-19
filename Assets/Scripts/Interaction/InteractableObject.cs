using UnityEngine;
using UnityEngine.Events;

public class InteractableObject : MonoBehaviour, IInteractable
{
    public enum ScriptAction { Enable, Disable, Toggle, CallInteract }

    [Tooltip("Разрешает взаимодействие с этим объектом на любом расстоянии.")]
    [SerializeField] private bool allowRemoteInteraction;
    public bool AllowsRemoteInteraction => allowRemoteInteraction;

    [Header("UI — префаб из папки проекта")]
    [Tooltip("Префаб из Project-вью (Assets/.../UI/...). Не объект со сцены!")]
    [SerializeField] private GameObject uiPrefab;

    [Tooltip("Куда создавать экземпляр. Если пусто — ищется Canvas в сцене")]
    [SerializeField] private Transform uiParent;

    [Tooltip("Уничтожать экземпляр при повторном взаимодействии (закрытие)")]
    [SerializeField] private bool destroyOnRepeat = true;

    [Tooltip("Не создавать второй экземпляр, пока жив первый")]
    [SerializeField] private bool singleInstance = true;

    [Header("Скрипт (опционально)")]
    [SerializeField] private MonoBehaviour targetScript;
    [SerializeField] private ScriptAction scriptAction = ScriptAction.Enable;

    [Header("События")]
    [SerializeField] private UnityEvent onInteract;
    [SerializeField] private UnityEvent<GameObject> onInteractWithSource;

    [Header("Подсказка")]
    [SerializeField] private string hoverHint = "";
    public string HoverHint => hoverHint;

    private GameObject currentInstance;

    // ---------- IInteractable ----------

    public bool CanInteract(GameObject interactor) => isActiveAndEnabled;

    public void Interact(GameObject interactor)
    {
        HandleUI();
        HandleScript(interactor);
        onInteract?.Invoke();
        onInteractWithSource?.Invoke(interactor);
    }

    // ---------- UI ----------

    private void HandleUI()
    {
        if (uiPrefab == null) return;

        // Если экземпляр уже есть — либо закрываем, либо игнорируем
        if (currentInstance != null)
        {
            if (destroyOnRepeat)
            {
                Destroy(currentInstance);
                currentInstance = null;
            }
            else if (singleInstance)
            {
                // уже открыт — ничего не делаем
                return;
            }
            return;
        }

        Transform parent = uiParent != null ? uiParent : FindCanvasTransform();
        if (parent == null)
        {
            Debug.LogError($"{name}: не найден Canvas для UI. Назначьте uiParent в инспекторе.", this);
            return;
        }

        currentInstance = Instantiate(uiPrefab, parent);
    }

    private Transform FindCanvasTransform()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        return canvas != null ? canvas.transform : null;
    }

    // ---------- Скрипт ----------

    private void HandleScript(GameObject interactor)
    {
        if (targetScript == null) return;

        switch (scriptAction)
        {
            case ScriptAction.Enable: targetScript.enabled = true; break;
            case ScriptAction.Disable: targetScript.enabled = false; break;
            case ScriptAction.Toggle: targetScript.enabled = !targetScript.enabled; break;
            case ScriptAction.CallInteract:
                if (targetScript is IInteractable other) other.Interact(interactor);
                else Debug.LogWarning($"{name}: {targetScript.GetType().Name} не реализует IInteractable", this);
                break;
        }
    }

    private void OnDestroy()
    {
        if (currentInstance != null) Destroy(currentInstance);
    }

    private void OnValidate()
    {
        if (uiPrefab != null && uiPrefab.scene.IsValid())
            Debug.LogWarning($"{name}: в поле UI Prefab лежит объект СО СЦЕНЫ. Нужен префаб из папки Assets.", this);
    }
}
