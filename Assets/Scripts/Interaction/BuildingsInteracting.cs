using UnityEngine;

public class BuildingsInteracting : MonoBehaviour
{
    public Camera camera;
    public float clickableDistance = 1f;
    public float outlineWidth = 5f;
    [SerializeField] private DachaTutorial tutorial;

    private Outline currentOutline;

    private void LateUpdate()
    {
        if (camera == null)
        {
            SetHighlight(null);
            return;
        }
        if (ComputerOrdersScreen.BlocksGameInput || (tutorial != null && tutorial.BlocksWorldInteraction))
        {
            SetHighlight(null);
            return;
        }
        if (TryGetComponent<PlayerMove>(out var player) && player.BlocksRestInteraction)
        {
            // При посадке/подъёме луч временно не обновляется. Убираем прошлую обводку сразу.
            SetHighlight(null);
            return;
        }
        HandlePointer(camera.ScreenPointToRay(Input.mousePosition), Input.GetMouseButtonDown(1));
    }

    private void HandlePointer(Ray ray, bool clicked)
    {
        var target = GetPointerTarget(ray);
        SetHighlight(target);
        if (target != null && clicked)
            TryInteract(target.gameObject);
    }

    private Collider GetPointerTarget(Ray ray)
    {
        var hits = Physics.RaycastAll(ray, Mathf.Infinity,
                                      Physics.DefaultRaycastLayers,
                                      QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Vector3 origin = transform.position;

        foreach (var hit in hits)
        {
            if (hit.collider.GetComponent<DachaRestSpot>() != null) return hit.collider;
            if (!hit.collider.CompareTag("Clickable")) continue;

            // Ульи и клумбы с этой настройкой доступны по ПКМ из любой точки карты.
            if (hit.collider.TryGetComponent<InteractableObject>(out var interactable) &&
                interactable.AllowsRemoteInteraction)
                return hit.collider;

            Vector3 diff = hit.collider.ClosestPoint(origin) - origin;
            if (diff.sqrMagnitude <= clickableDistance * clickableDistance)
                return hit.collider;
        }
        return null;
    }

    private void SetHighlight(Collider target)
    {
        Outline outline = target != null ? target.GetComponentInParent<Outline>() : null;
        if (outline == null && target != null) outline = target.GetComponentInChildren<Outline>();
        if (outline == currentOutline) return;
        if (currentOutline != null) currentOutline.enabled = false;
        currentOutline = outline;
        if (currentOutline == null) return;
        currentOutline.OutlineColor = Color.white;
        currentOutline.OutlineWidth = outlineWidth;
        currentOutline.enabled = true;
    }

    private void OnDisable() => SetHighlight(null);

    private void TryInteract(GameObject obj)
    {
        if (obj == null) return;

        if (obj.TryGetComponent<DachaRestSpot>(out var spot) && TryGetComponent<PlayerMove>(out var player) && player.TryRest(spot)) return;

        if (obj.TryGetComponent<InteractableObject>(out var target))
        {
            target.Interact(gameObject);
        }
    }
}
