using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    public Vector3 offset = new Vector3(5, 2, 3);
    public GameObject player;
    public float scrollSpeed = 1f;
    public float maxDistantingLimit = 5f;
    public Vector3 focusOffset;

    [Tooltip("Сохранять угол и масштаб камеры. Сдвигать её, когда кот подходит к краю кадра.")]
    [SerializeField] private bool fixedFraming;
    [SerializeField] private Rect safeViewport = new Rect(0.18f, 0.20f, 0.64f, 0.55f);

    private Vector3 focus;
    private Vector3 focusVelocity;
    private Vector3 panVelocity;
    private Camera view;
    private float zoom = 1f;
    private float targetZoom = 1f;
    private float zoomVelocity;
    private bool initialized;

    private System.Collections.Generic.IReadOnlyList<Vector2> fence;
    private Vector2 fenceCenter;
    private readonly Vector2[] corners = new Vector2[4];
    private float initialHeight, fenceZoom = float.PositiveInfinity;
    private float Closest => Mathf.Min(.65f, Farthest * .78f);
    private float Farthest => Mathf.Clamp(fenceZoom, 1f, Mathf.Max(1f, maxDistantingLimit));
    public float ZoomLevel => Mathf.InverseLerp(Farthest, Closest, targetZoom);
    public void SetZoomLevel(float level) => targetZoom = Mathf.Lerp(Farthest, Closest, level);

    private void OnEnable()
    {
        initialized = false;
        panVelocity = Vector3.zero;
        view = GetComponent<Camera>();
    }

    private void Start()
    {
        if (!fixedFraming || view == null) return;
        fence = FindAnyObjectByType<DachaBuilder>()?.FenceOutline;
        if (fence == null || fence.Count < 3) return;
        foreach (Vector2 vertex in fence) fenceCenter += vertex;
        fenceCenter /= fence.Count;
        initialHeight = transform.position.y - GroundHeight();
    }

    private float GroundHeight() => Terrain.activeTerrain != null ? Terrain.activeTerrain.transform.position.y : 0f;

    // Центральная часть кадра задаёт размер участка. По краям оставляем место для окружения.
    private Vector2 MeasureFootprint(float height)
    {
        var low = Vector2.positiveInfinity;
        var high = Vector2.negativeInfinity;
        for (int i = 0; i < 4; i++)
        {
            var ray = view.ViewportPointToRay(new Vector3(.12f + .76f * (i % 2), .12f + .76f * (i / 2), 0));
            var point = ray.origin + ray.direction * ((transform.position.y - height - ray.origin.y) / ray.direction.y);
            corners[i] = new Vector2(point.x - transform.position.x, point.z - transform.position.z);
            low = Vector2.Min(low, corners[i]);
            high = Vector2.Max(high, corners[i]);
        }
        return (low + high) * .5f;
    }

    private void FenceLimits(float height, bool move)
    {
        Vector2 middle = move ? Vector2.zero : MeasureFootprint(height);
        Vector2 pan = Vector2.zero;
        if (move)
        {
            var ray = view.ViewportPointToRay(new Vector3(.5f, .5f, 0));
            if (!new Plane(Vector3.up, Vector3.up * GroundHeight()).Raycast(ray, out float distance)) return;
            var center = ray.GetPoint(distance);
            pan = new Vector2(center.x, center.z) - fenceCenter;
        }
        float factor = 1f, limit = 1f + 1.35f / initialHeight;
        for (int i = 0; i < fence.Count; i++)
        {
            var vertex = fence[i];
            var edge = fence[(i + 1) % fence.Count] - vertex;
            var normal = new Vector2(edge.y, -edge.x).normalized;
            if (Vector2.Dot(normal, vertex - fenceCenter) < 0) normal = -normal;
            float room = Vector2.Dot(normal, vertex - fenceCenter) - .12f;
            if (move)
            {
                float shift = Vector2.Dot(normal, pan);
                if (shift > .001f) factor = Mathf.Min(factor, Mathf.Clamp01(room / shift));
            }
            else
            {
                float extent = 0;
                foreach (var corner in corners)
                    extent = Mathf.Max(extent, Vector2.Dot(normal, corner - middle));
                if (extent > .001f) limit = Mathf.Min(limit, room / extent);
            }
        }
        if (move) transform.position += new Vector3(pan.x, 0, pan.y) * (factor - 1f);
        else fenceZoom = limit;
    }

    private void LateUpdate() => UpdateCamera(Time.deltaTime);

    private void UpdateCamera(float dt)
    {
        if (player == null || dt <= 0f) return;

        Vector3 target = player.transform.position + focusOffset;
        bool bounded = initialHeight > .01f && fence != null;
        if (bounded)
        {
            FenceLimits(initialHeight, false);
            targetZoom = Mathf.Clamp(targetZoom, Closest, Farthest);
        }
        float previous = zoom;
        zoom = Mathf.SmoothDamp(zoom, targetZoom, ref zoomVelocity, .13f, Mathf.Infinity, dt);
        if (fixedFraming && view != null)
        {
            // Двигаемся вдоль луча к коту, сохраняя исходный наклон и положение кота в кадре.
            transform.position += (transform.position - target) * (zoom / previous - 1f);
            if (bounded)
            {
                zoom = Mathf.Min(zoom, Farthest);
                float height = initialHeight * zoom;
                var delta = transform.position - target;
                if (delta.y > .01f) transform.position += delta * ((GroundHeight() + height - transform.position.y) / delta.y);
            }
            PanAtEdge(target, dt);
            if (bounded) FenceLimits(initialHeight * zoom, true);
            return;
        }
        if (offset.sqrMagnitude < 0.0001f) return;

        if (!initialized)
        {
            focus = target;
            focusVelocity = Vector3.zero;
            initialized = true;
        }
        // В обычном режиме сглаживаем и движение за котом, и приближение колёсиком.
        focus = Vector3.SmoothDamp(focus, target, ref focusVelocity, 0.12f);
        transform.SetPositionAndRotation(focus + offset * zoom, Quaternion.LookRotation(-offset));
    }

    private void PanAtEdge(Vector3 target, float dt)
    {
        // В пределах внутренней области экрана камера стоит на месте.
        Vector3 viewport = view.WorldToViewportPoint(target);
        Vector2 edge = new Vector2(Mathf.Clamp(viewport.x, safeViewport.xMin, safeViewport.xMax),
            Mathf.Clamp(viewport.y, safeViewport.yMin, safeViewport.yMax));
        if (viewport.z > 0f && safeViewport.Contains((Vector2)viewport))
        {
            panVelocity = Vector3.zero;
            return;
        }

        // Сдвиг по горизонтальной плоскости на уровне кота сохраняет высоту и угол камеры.
        Ray ray = view.ViewportPointToRay(viewport.z > 0f ? edge : safeViewport.center);
        if (!new Plane(Vector3.up, target).Raycast(ray, out float distance)) return;
        Vector3 delta = target - ray.GetPoint(distance);
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.000004f)
        {
            panVelocity = Vector3.zero;
            return;
        }
        transform.position = Vector3.SmoothDamp(transform.position, transform.position + delta,
            ref panVelocity, 0.24f, Mathf.Infinity, dt);
    }

    public void ScrollZoom(float scroll) =>
        targetZoom = Mathf.Clamp(targetZoom - scroll * scrollSpeed, Closest, Farthest);
}
