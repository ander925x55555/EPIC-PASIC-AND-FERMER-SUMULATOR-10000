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
    [SerializeField] private DachaTutorial tutorial;
    public Collider[] raisedGround;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private float lastClickTime = float.NegativeInfinity;
    private Vector2 lastClickPosition;
    private List<Vector3> currentPath;
    private int pathIndex;
    private System.Action onArrival;

    private AudioSource footstepSource;
    private GrandmaGuide guide;
    private float nextGuideRouteCheck;

    private void Awake()
    {
        if (pathfinder == null) pathfinder = GetComponent<pathfinder>();
        if (pathfinder == null) pathfinder = FindAnyObjectByType<pathfinder>();
        if (camera == null) camera = Camera.main;
        footstepSource = GetComponent<AudioSource>();
        guide = FindAnyObjectByType<GrandmaGuide>();
    }

    private void Update()
    {
        UpdateRest();
        if (Input.GetMouseButtonDown(0))
        {
            if (ComputerOrdersScreen.BlocksGameInput || (tutorial != null && tutorial.BlocksMovementClick))
                lastClickTime = float.NegativeInfinity;
            else
                HandleClick(Input.mousePosition, Time.unscaledTime);
        }

        // Во время сидения слушаем двойной ЛКМ, но не запускаем движение до подъёма.
        if (IsResting) return;

        // Пока NavMesh обновляет движущееся препятствие, не шагаем внутрь Тины.
        bool waitingForGuide = UpdateGuideAvoidance();

        // 1. Проверяем, есть ли у нас маршрут
        bool moving = !waitingForGuide && currentPath != null && pathIndex < currentPath.Count;

        if (animator != null) animator.SetBool(Moving, moving);

        // 2. Управляем звуком шагов (до выхода из метода!)
        if (footstepSource != null)
        {
            if (moving && !footstepSource.isPlaying)
                footstepSource.Play();
            else if (!moving && footstepSource.isPlaying)
                footstepSource.Stop();
        }

        // 3. Если пути нет — выходим, дальше двигать нечего
        if (!moving) return;

        // 4. Движение по маршруту 
        Vector3 start = transform.position;
        Vector3 target = currentPath[pathIndex];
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

        if (pathIndex >= currentPath.Count) Arrive();
    }

    private bool UpdateGuideAvoidance()
    {
        if (guide == null || !guide.isActiveAndEnabled || currentPath == null || pathIndex >= currentPath.Count)
            return false;
        const float clearance = .72f;
        Vector3 from = transform.position;
        if (!GuideBlocksStep(from, currentPath[pathIndex], guide.transform.position, clearance)) return false;

        // Пересчитываем путь к прежней цели, сохраняя действие по прибытии (сбор, полив).
        // Карвинг обновляется не мгновенно: при старом маршруте кот ждёт, а не проходит сквозь NPC.
        if (Time.time >= nextGuideRouteCheck && pathfinder != null)
        {
            nextGuideRouteCheck = Time.time + .25f;
            var route = pathfinder.FindPath(from, currentPath[currentPath.Count - 1]);
            if (route != null && route.Count > 0)
            {
                currentPath = route;
                pathIndex = 0;
            }
        }
        return GuideBlocksStep(from, currentPath[pathIndex], guide.transform.position, clearance);
    }

    internal static bool GuideBlocksStep(Vector3 from, Vector3 to, Vector3 centre, float radius)
    {
        from.y = to.y = centre.y = 0f;
        Vector3 delta = to - from;
        float lengthSquared = delta.sqrMagnitude;
        if (lengthSquared < .000001f) return false;
        float startDistance = (from - centre).sqrMagnitude;
        float projection = Vector3.Dot(centre - from, delta);
        // Если Тина подошла вплотную, разрешаем коту выйти наружу, но не углубляться в её тело.
        if (startDistance < radius * radius && projection <= 0f) return false;
        Vector3 nearest = from + delta * Mathf.Clamp01(projection / lengthSquared);
        return (nearest - centre).sqrMagnitude < radius * radius;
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
                // Встаём с лавочки только после двойного клика по допустимой цели.
                // Одиночный клик и нажатия по интерфейсу не прерывают отдых.
                Vector3 destination;
                if (house != null && house.TryGetEntrance(hit.collider, out var entrance))
                    destination = entrance;
                else if (hit.collider.CompareTag("Ground"))
                    destination = hit.point;
                else return;
                if (IsResting)
                {
                    if (restSpot.IsBed) return;
                    StopRest();
                }
                TryMoveTo(destination);
            }
            return;
        }
        lastClickTime = time;
        lastClickPosition = position;
    }

    public bool TryMoveTo(Vector3 destination)
    {
        if (IsResting) return false;
        var path = pathfinder != null ? pathfinder.FindPath(transform.position, destination) : null;
        if (path == null || path.Count == 0) return false;
        Follow(path, null);
        return true;
    }

    internal bool TryApproach(Bounds target, System.Action reached, float maxDistance = 1.12f)
    {
        if (IsResting) return false;
        if (DistanceTo(target, transform.position) <= maxDistance)
        {
            currentPath = null;
            onArrival = null;
            reached();
            return true;
        }
        if (pathfinder == null) return false;

        // Пробуем подойти с разных сторон, чтобы клумба или забор не перекрывали сбор.
        List<Vector3> best = null;
        float shortest = float.PositiveInfinity;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4;
            var direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            Vector3 edge = target.ClosestPoint(target.center + direction * (target.size.magnitude + 2));
            Vector3 point = edge + direction * .65f;
            point.y = GroundHeight(point);
            var route = pathfinder.FindPath(transform.position, point);
            if (route == null || route.Count == 0 || DistanceTo(target, route[route.Count - 1]) > maxDistance)
                continue;
            float length = 0;
            Vector3 previous = transform.position;
            foreach (var vertex in route)
            {
                length += Vector3.Distance(previous, vertex);
                previous = vertex;
            }
            if (length >= shortest) continue;
            shortest = length;
            best = route;
        }

        if (best == null) return false;
        Follow(best, () =>
        {
            if (!IsResting && DistanceTo(target, transform.position) <= maxDistance) reached();
        });
        return true;
    }

    internal void ShowFeedback(string message) => tutorial?.ShowFeedback(message);

    private static float DistanceTo(Bounds target, Vector3 point)
    {
        Vector3 delta = point - target.ClosestPoint(point);
        delta.y = 0;
        return delta.magnitude;
    }

    private void Follow(List<Vector3> path, System.Action reached)
    {
        // Новая цель заменяет маршрут вместе с действием, запланированным по прибытии.
        currentPath = path;
        pathIndex = 0;
        onArrival = reached;
        lastClickTime = float.NegativeInfinity;
    }

    private void Arrive()
    {
        currentPath = null;
        var action = onArrival;
        onArrival = null;
        action?.Invoke();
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
    [SerializeField] private DachaClock restClock;
    private DachaRestSpot restSpot;
    private Vector3 standingPosition;
    private Quaternion standingRotation;
    private static readonly int Sitting = Animator.StringToHash("Sit");
    private static readonly int Sleeping = Animator.StringToHash("Sleep");
    private static readonly int Idle = Animator.StringToHash("Idle");

    private int lastRestFrame = -1;
    internal bool BlocksRestInteraction => IsResting || lastRestFrame == Time.frameCount;
    internal bool IsResting => restSpot != null;

    internal bool TryRest(DachaRestSpot spot)
    {
        if (restClock == null || spot == null) return false;
        if (IsResting)
        {
            StopRest();
            return true;
        }
        if (!CanRestAt(spot)) return true;
        if (!TryApproach(spot.Bounds, () => StartRest(spot))) ShowFeedback("Сюда не получается подойти.");
        return true;
    }

    private bool CanRestAt(DachaRestSpot spot)
    {
        if (!spot.IsBed || restClock.IsNight) return true;
        ShowFeedback("Спать можно ночью.");
        return false;
    }

    private void StartRest(DachaRestSpot spot)
    {
        if (!CanRestAt(spot)) return;
        standingPosition = transform.position;
        standingRotation = transform.rotation;
        transform.SetPositionAndRotation(spot.Pose.position, spot.Pose.rotation * Quaternion.Euler(facingEuler));
        restSpot = spot;
        restClock.RestSpeed = spot.IsBed ? 24f : 2f;
        animator.SetBool(Moving, false);
        animator.CrossFadeInFixedTime(spot.IsBed ? Sleeping : Sitting, .12f);
        ShowFeedback(spot.IsBed ? "Кот спит до утра." : "Время ×2 · ПКМ — встать, двойной ЛКМ — идти");
    }

    private bool UpdateRest()
    {
        if (!IsResting) return false;
        if ((restSpot.IsBed && !restClock.IsNight) ||
            (Time.timeScale > 0f && Input.GetMouseButtonDown(1) && !ComputerOrdersScreen.BlocksGameInput &&
                (tutorial == null || !tutorial.BlocksWorldInteraction)))
            StopRest();
        return true;
    }

    private void StopRest()
    {
        lastRestFrame = Time.frameCount;
        restSpot = null;
        restClock.RestSpeed = 1f;
        transform.SetPositionAndRotation(standingPosition, standingRotation);
        animator.CrossFadeInFixedTime(Idle, .12f);
    }
}
