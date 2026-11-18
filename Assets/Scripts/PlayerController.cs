using System.Collections.Generic;
using UnityEngine;

public class PlayerMove : MonoBehaviour
{
    public pathfinder pathfinder;
    public Camera camera;
    public float playerSpeed = 10f;
    public float playerSize = 0.5f;
    public int clickFrames = 5;
    public Terrain terrain;
    public float groundOffset = 0.35f;
    public Vector3 facingEuler = new Vector3(-90f, 0f, 0f);
    public Animator animator;
    public HouseAccess house;
    public Collider[] raisedGround;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private float lastClickTime = float.NegativeInfinity;
    private Vector2 lastClickPosition;
    private List<Vector3> currentPath;
    private int pathIndex;

    private void Awake()
    {
        if (pathfinder == null) pathfinder = GetComponent<pathfinder>();
        if (pathfinder == null) pathfinder = FindAnyObjectByType<pathfinder>();
        if (camera == null) camera = Camera.main;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            HandleClick(Input.mousePosition, Time.unscaledTime);

        // Пока есть точки маршрута, Animator проигрывает ходьбу. В конце возвращается к Idle.
        bool moving = currentPath != null && pathIndex < currentPath.Count;
        if (animator != null) animator.SetBool(Moving, moving);
        if (!moving) return;

        Vector3 start = transform.position;
        Vector3 target = currentPath[pathIndex];
        // Двигаемся по XZ, а высоту берём с поверхности под котом после каждого шага.
        target.y = start.y;
        Vector3 direction = target - start;
        if (direction.sqrMagnitude > 0.0001f)
        {
            Quaternion facing = Quaternion.LookRotation(direction) * Quaternion.Euler(facingEuler);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 720f * Time.deltaTime);
        }

        Vector3 step = Vector3.MoveTowards(start, target, playerSpeed * Time.deltaTime);
        if ((step - target).sqrMagnitude <= 0.0004f) pathIndex++;
        step.y = GroundHeight(step);
        transform.position = step;
    }

    private void HandleClick(Vector2 position, float time)
    {
        // Переводим старую настройку в кадрах физики в секунды. Оба клика должны быть рядом на экране.
        float doubleClickWindow = Mathf.Max(1, clickFrames) * Time.fixedDeltaTime;
        bool doubleClick = time - lastClickTime <= doubleClickWindow &&
            (position - lastClickPosition).sqrMagnitude <= 24f * 24f;
        if (doubleClick)
        {
            lastClickTime = float.NegativeInfinity;
            if (camera != null &&
                Physics.Raycast(camera.ScreenPointToRay(position), out var hit, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // Клик по двери ведёт к заданной точке внутри дома, клик по земле — к точке попадания луча.
                if (house != null && house.TryGetEntrance(hit.collider, out var entrance))
                    TryMoveTo(entrance);
                else if (hit.collider.CompareTag("Ground"))
                    TryMoveTo(hit.point);
            }
            return;
        }
        lastClickTime = time;
        lastClickPosition = position;
    }

    public bool TryMoveTo(Vector3 destination)
    {
        var path = pathfinder != null ? pathfinder.FindPath(transform.position, destination) : null;
        if (path == null || path.Count == 0) return false;
        currentPath = path;
        pathIndex = 0;
        return true;
    }

    private float GroundHeight(Vector3 point)
    {
        if (terrain != null)
        {
            // Берём самую высокую опору под котом среди земли, пола и прохода по ступенькам.
            float surfaceY = terrain.transform.position.y + terrain.SampleHeight(point);
            if (raisedGround != null)
            {
                foreach (var surface in raisedGround)
                {
                    if (surface == null || !surface.enabled) continue;
                    Bounds bounds = surface.bounds;
                    if (point.x < bounds.min.x || point.x > bounds.max.x ||
                        point.z < bounds.min.z || point.z > bounds.max.z) continue;
                    var ray = new Ray(new Vector3(point.x, bounds.max.y + 1f, point.z), Vector3.down);
                    if (surface.Raycast(ray, out var ground, bounds.size.y + 2f))
                        surfaceY = Mathf.Max(surfaceY, ground.point.y);
                }
            }
            return surfaceY + groundOffset;
        }

        RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 2f, Vector3.down,
            Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float height = point.y;
        float nearest = float.PositiveInfinity;
        foreach (var hit in hits)
        {
            if (!hit.collider.CompareTag("Ground") || hit.distance >= nearest) continue;
            nearest = hit.distance;
            height = hit.point.y + groundOffset;
        }
        return height;
    }
}
