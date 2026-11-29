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
    private Vector3 lastPlayerTarget, travelDirection, dragAnchor;
    private bool sampledPlayer, waitForPlayerMovement;
    public bool FreeCamera { get; private set; }
    public bool IsPanning { get; private set; }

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
        sampledPlayer = false;
        EndPan();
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

    public void SetFreeCamera(bool free)
    {
        if (FreeCamera == free) return;
        FreeCamera = free;
        panVelocity = focusVelocity = Vector3.zero;
        // При возврате слежение мягко подхватит кота, даже если он сейчас стоит.
        waitForPlayerMovement = false;
    }

    private bool GroundPoint(Vector2 screen, out Vector3 point)
    {
        point = default;
        if (view == null) return false;
        var ray = view.ScreenPointToRay(screen);
        if (!new Plane(Vector3.up, Vector3.up * GroundHeight()).Raycast(ray, out float distance)) return false;
        point = ray.GetPoint(distance);
        return true;
    }

    public bool BeginPan(Vector2 screen)
    {
        IsPanning = GroundPoint(screen, out dragAnchor);
        if (IsPanning) panVelocity = focusVelocity = Vector3.zero;
        return IsPanning;
    }

    public void PanTo(Vector2 screen)
    {
        if (!IsPanning || !GroundPoint(screen, out var point)) return;
        // Точка земли остаётся под курсором: скорость сдвига естественно зависит от приближения.
        Vector3 delta = dragAnchor - point;
        delta.y = 0f;
        transform.position += delta;
        focus += delta;
        if (initialHeight > .01f && fence != null) FenceLimits(initialHeight * zoom, true);
    }

    public void EndPan()
    {
        if (IsPanning && !FreeCamera) waitForPlayerMovement = true;
        IsPanning = false;
    }

    private void OnDisable() => EndPan();
    private void OnApplicationFocus(bool focused) { if (!focused) EndPan(); }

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
        Vector3 movement = sampledPlayer ? target - lastPlayerTarget : Vector3.zero;
        movement.y = 0f;
        lastPlayerTarget = target;
        sampledPlayer = true;
        bool moving = movement.sqrMagnitude > .000004f;
        if (moving) waitForPlayerMovement = false;
        travelDirection = Vector3.Lerp(travelDirection, moving ? movement.normalized : Vector3.zero, 1f - Mathf.Exp(-6f * dt));
        bool bounded = initialHeight > .01f && fence != null;
        if (bounded)
        {
            FenceLimits(initialHeight, false);
            targetZoom = Mathf.Clamp(targetZoom, Closest, Farthest);
        }
        float previous = zoom;
        zoom = Mathf.SmoothDamp(zoom, targetZoom, ref zoomVelocity, .13f, Mathf.Infinity, dt);
        if ((fixedFraming || FreeCamera || IsPanning || waitForPlayerMovement) && view != null)
        {
            // Свободное приближение привязано к центру вида, поэтому движение кота не сдвигает камеру.
            Vector3 pivot = target;
            if (FreeCamera || IsPanning || waitForPlayerMovement)
                if (GroundPoint(view.pixelRect.center, out var centre)) pivot = centre;
            transform.position += (transform.position - pivot) * (zoom / previous - 1f);
            if (bounded)
            {
                zoom = Mathf.Min(zoom, Farthest);
                float height = initialHeight * zoom;
                var delta = transform.position - pivot;
                if (delta.y > .01f) transform.position += delta * ((GroundHeight() + height - transform.position.y) / delta.y);
            }
            if (!FreeCamera && !IsPanning && !waitForPlayerMovement)
                PanAtEdge(target + travelDirection * Mathf.Lerp(.25f, .9f, ZoomLevel), dt);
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
        // Вблизи кота держим ближе к центру; издалека даём больше свободы внутри кадра.
        var near = new Rect(.35f, .35f, .30f, .32f);
        var safe = new Rect(Vector2.Lerp(safeViewport.position, near.position, ZoomLevel),
            Vector2.Lerp(safeViewport.size, near.size, ZoomLevel));
        Vector3 viewport = view.WorldToViewportPoint(target);
        Vector2 edge = new Vector2(Mathf.Clamp(viewport.x, safe.xMin, safe.xMax),
            Mathf.Clamp(viewport.y, safe.yMin, safe.yMax));
        if (viewport.z > 0f && safe.Contains((Vector2)viewport))
        {
            panVelocity = Vector3.zero;
            return;
        }

        // Сдвиг по горизонтальной плоскости на уровне кота сохраняет высоту и угол камеры.
        Ray ray = view.ViewportPointToRay(viewport.z > 0f ? edge : safe.center);
        if (!new Plane(Vector3.up, target).Raycast(ray, out float distance)) return;
        Vector3 delta = target - ray.GetPoint(distance);
        delta.y = 0f;
        if (delta.sqrMagnitude < 0.000004f)
        {
            panVelocity = Vector3.zero;
            return;
        }
        transform.position = Vector3.SmoothDamp(transform.position, transform.position + delta,
            ref panVelocity, Mathf.Lerp(.28f, .18f, ZoomLevel), Mathf.Infinity, dt);
    }

    public void ScrollZoom(float scroll) =>
        targetZoom = Mathf.Clamp(targetZoom - scroll * scrollSpeed, Closest, Farthest);
}
