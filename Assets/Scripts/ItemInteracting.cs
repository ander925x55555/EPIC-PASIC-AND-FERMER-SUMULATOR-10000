using UnityEngine;

public class BuildingsInteracting : MonoBehaviour
{
    public Camera camera;
    public float clickableDistance = 1f;
    public float outlineWidth = 5f;

    private Outline currentOutline;

    private void LateUpdate()
    {
        if (camera == null) return;
        HandlePointer(camera.ScreenPointToRay(Input.mousePosition), Input.GetMouseButtonDown(1));
    }

    private void HandlePointer(Ray ray, bool clicked)
    {
        var target = GetNearbyTarget(ray);
        SetHighlight(target);
        // Тестовый подбор по ПКМ только убирает предмет со сцены.
        if (target != null && clicked)
            Destroy(target.gameObject);
    }

    private Collider GetNearbyTarget(Ray ray)
    {
        // Учитываем первое попадание луча, чтобы предмет за стеной не подсвечивался.
        if (!Physics.Raycast(ray, out var hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            !hit.collider.CompareTag("Clickable"))
            return null;

        // Проверяем расстояние до ближайшей точки на коллайдере выбранного предмета.
        Vector3 origin = transform.position;
        Vector3 difference = hit.collider.ClosestPoint(origin) - origin;
        return difference.sqrMagnitude <= clickableDistance * clickableDistance ? hit.collider : null;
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
}
