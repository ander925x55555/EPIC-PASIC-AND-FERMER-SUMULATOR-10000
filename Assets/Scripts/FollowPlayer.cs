using UnityEngine;

public class FollowPlayer : MonoBehaviour
{
    public Vector3 offset = new Vector3(5, 2, 3);
    public GameObject player;
    public float scrollSpeed = 1f;
    public float maxDistantingLimit = 5f;
    public Vector3 focusOffset;

    [Tooltip("Keep the scene camera's angle and zoom. Pan only as the player approaches a screen edge.")]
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

    private void OnEnable()
    {
        initialized = false;
        panVelocity = Vector3.zero;
        view = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (player == null) return;

        Vector3 target = player.transform.position + focusOffset;
        // В режиме фиксированного ракурса камера только сдвигается по горизонтали у края кадра.
        if (fixedFraming && view != null)
        {
            PanAtEdge(target);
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
        HandleZoom(Input.GetAxis("Mouse ScrollWheel"));
        zoom = Mathf.SmoothDamp(zoom, targetZoom, ref zoomVelocity, 0.13f);
        focus = Vector3.SmoothDamp(focus, target, ref focusVelocity, 0.12f);
        transform.SetPositionAndRotation(focus + offset * zoom, Quaternion.LookRotation(-offset));
    }

    private void PanAtEdge(Vector3 target)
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

        // Panning in the plane through the player preserves the camera height and angle.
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
            ref panVelocity, 0.24f);
    }

    private void HandleZoom(float scroll)
    {
        targetZoom = Mathf.Clamp(targetZoom - scroll * scrollSpeed, 1f, Mathf.Max(1f, maxDistantingLimit));
    }
}
