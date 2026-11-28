using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class GrandmaGuide : MonoBehaviour
{
    [SerializeField] private DachaTutorial tutorial;
    [SerializeField] private Transform player;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform welcomePosition;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private List<Vector3> route;
    private int waypoint;
    private Vector3 lastDestination;
    private float nextRouteCheck;
    private float footOffset;
    private DachaTutorial.Step lastStep = (DachaTutorial.Step)(-1);
    private pathfinder navigation;
    private HouseAccess house;
    private bool lastDepositTask;

    private NavMeshObstacle navigationObstacle;
    private int avoidPlayerSide;
    private Terrain groundTerrain;

    private void Awake()
    {
        // Тина движется через Transform, поэтому её тело отдельно вырезается из NavMesh.
        // Размеры задаём в мировых метрах, независимо от масштаба импортированной модели.
        navigationObstacle = GetComponent<NavMeshObstacle>();
        if (navigationObstacle == null) navigationObstacle = gameObject.AddComponent<NavMeshObstacle>();
        float horizontalScale = Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        float verticalScale = Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.y));
        navigationObstacle.shape = NavMeshObstacleShape.Capsule;
        navigationObstacle.radius = .32f / horizontalScale;
        navigationObstacle.height = 1.5f / verticalScale;
        navigationObstacle.center = Vector3.up * (.2f / verticalScale);
        navigationObstacle.carving = true;
        navigationObstacle.carveOnlyStationary = false;
        navigationObstacle.carvingMoveThreshold = .08f;
    }

    private void OnEnable()
    {
        if (navigationObstacle != null) navigationObstacle.enabled = true;
    }

    private void OnDisable()
    {
        // После прощания с Тиной на участке не должно остаться невидимого препятствия.
        if (navigationObstacle != null) navigationObstacle.enabled = false;
    }

    private void Start()
    {
        navigation = player.GetComponent<pathfinder>();
        house = FindAnyObjectByType<HouseAccess>();
        var terrain = groundTerrain = Terrain.activeTerrain;
        footOffset = terrain != null
            ? transform.position.y - terrain.transform.position.y - terrain.SampleHeight(transform.position) : .5f;
    }

    private Vector3 Destination()
    {
        switch (tutorial.CurrentStep)
        {
            case DachaTutorial.Step.PlaceBed:
                return welcomePosition.position + Vector3.right * .6f;
            case DachaTutorial.Step.PlaceHive:
            case DachaTutorial.Step.Water:
                return tutorial.ChosenFlower != null ? tutorial.ChosenFlower.transform.position : welcomePosition.position;
            case DachaTutorial.Step.Harvest:
                if (tutorial.TutorialNeedsDeposit) return tutorial.Shed.EntrancePoint;
                var hive = tutorial.TutorialHive;
                return hive != null ? hive.transform.position : welcomePosition.position;
            case DachaTutorial.Step.Deliver:
                return house != null ? house.transform.TransformPoint(new Vector3(0, .36f, 3.1f)) : welcomePosition.position;
            default:
                return welcomePosition.position;
        }
    }

    private void PlanRoute(Vector3 destination)
    {
        route = null;
        waypoint = 0;
        if (navigation == null) return;
        if (tutorial.TutorialNeedsDeposit)
        {
            var direct = navigation.FindPath(transform.position - Vector3.up * footOffset, destination);
            if (direct != null && direct.Count > 0 &&
                Vector3.ProjectOnPlane(direct[direct.Count - 1] - destination, Vector3.up).sqrMagnitude < .36f)
            {
                route = direct;
                return;
            }
        }
        // Ищем доступную точку возле предмета через ту же навигацию, что использует кот.
        float best = float.PositiveInfinity;
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            var candidate = destination + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 1.5f;
            var path = navigation.FindPath(transform.position - Vector3.up * footOffset, candidate);
            if (path == null || path.Count == 0) continue;
            float length = 0;
            Vector3 previous = transform.position - Vector3.up * footOffset;
            foreach (var point in path)
            {
                length += Vector3.Distance(previous, point);
                previous = point;
            }
            if (length >= best) continue;
            best = length;
            route = path;
        }
    }

    private bool TryStepAroundPlayer(Vector3 goal, out Vector3 step)
    {
        step = transform.position;
        if (navigation == null) return false;
        if (Vector3.ProjectOnPlane(goal - player.position, Vector3.up).sqrMagnitude < .64f &&
            Vector3.ProjectOnPlane(transform.position - player.position, Vector3.up).sqrMagnitude < 1.44f)
            return false; // Кот занял конечную точку: ждём рядом вместо бесконечного кружения.
        if (avoidPlayerSide == 0)
        {
            Vector3 left = AvoidanceTarget(transform.position, goal, player.position, 1);
            Vector3 right = AvoidanceTarget(transform.position, goal, player.position, -1);
            avoidPlayerSide = (left - goal).sqrMagnitude <= (right - goal).sqrMagnitude ? 1 : -1;
        }
        // Держимся выбранной стороны, чтобы Тина не металась перед стоящим котом.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int side = attempt == 0 ? avoidPlayerSide : -avoidPlayerSide;
            Vector3 target = AvoidanceTarget(transform.position, goal, player.position, side);
            Vector3 candidate = Vector3.MoveTowards(transform.position, target, .85f * Time.deltaTime);
            if (PlayerMove.GuideBlocksStep(transform.position, candidate, player.position, .8f)) continue;
            if (groundTerrain != null)
            {
                Vector3 local = candidate - groundTerrain.transform.position;
                Vector3 size = groundTerrain.terrainData.size;
                if (local.x < 0 || local.z < 0 || local.x > size.x || local.z > size.z) continue;
                candidate.y = groundTerrain.transform.position.y + groundTerrain.SampleHeight(candidate) + footOffset;
            }
            Vector3 delta = candidate - transform.position;
            Vector3 centre = candidate + Vector3.up * .1f;
            // Проверяем и стены/забор: обход кота не должен проталкивать Тину в декорации.
            if (Physics.CheckSphere(centre, .28f, navigation.obstacleMask, QueryTriggerInteraction.Ignore) ||
                (delta.sqrMagnitude > .000001f && Physics.SphereCast(transform.position + Vector3.up * .1f,
                    .28f, delta.normalized, out _, delta.magnitude, navigation.obstacleMask, QueryTriggerInteraction.Ignore)))
                continue;
            avoidPlayerSide = side;
            step = candidate;
            return true;
        }
        // Если оба края закрыты, стоим с Idle до освобождения прохода.
        return false;
    }

    private static Vector3 AvoidanceTarget(Vector3 from, Vector3 goal, Vector3 playerPosition, int side)
    {
        Vector3 radial = from - playerPosition;
        radial.y = 0;
        if (radial.sqrMagnitude < .0001f)
        {
            radial = from - goal;
            radial.y = 0;
            if (radial.sqrMagnitude < .0001f) radial = Vector3.forward;
        }
        radial.Normalize();
        Vector3 tangent = Vector3.Cross(Vector3.up, radial) * side;
        Vector3 result = playerPosition + radial * 1.1f + tangent * .85f;
        result.y = from.y;
        return result;
    }

    private void Update()
    {
        if (Time.timeScale <= 0 || tutorial == null) return;
        if (tutorial.CurrentStep == DachaTutorial.Step.ChooseFlowers)
        {
            animator.SetBool(Moving, false);
            return;
        }

        Vector3 destination = Destination();
        if (tutorial.CurrentStep != lastStep || tutorial.TutorialNeedsDeposit != lastDepositTask ||
            (Time.time >= nextRouteCheck && (destination - lastDestination).sqrMagnitude > .5f))
        {
            PlanRoute(destination);
            lastDestination = destination;
            lastStep = tutorial.CurrentStep;
            lastDepositTask = tutorial.TutorialNeedsDeposit;
            nextRouteCheck = Time.time + 1f;
        }

        bool walking = route != null && waypoint < route.Count;
        if (walking)
        {
            // Промежуточный угол маршрута может оказаться прямо под котом.
            while (player != null && waypoint < route.Count - 1 &&
                Vector3.ProjectOnPlane(route[waypoint] - player.position, Vector3.up).sqrMagnitude < .64f)
                waypoint++;
            Vector3 target = route[waypoint] + Vector3.up * footOffset;
            Vector3 step = Vector3.MoveTowards(transform.position, target, .85f * Time.deltaTime);
            if (player != null && PlayerMove.GuideBlocksStep(transform.position, target, player.position, .8f))
                walking = TryStepAroundPlayer(target, out step);
            else avoidPlayerSide = 0;

            if (walking)
            {
                Vector3 direction = step - transform.position;
                direction.y = 0;
                if (direction.sqrMagnitude > .000001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 240 * Time.deltaTime);
                transform.position = step;
                if ((target - transform.position).sqrMagnitude < .006f) waypoint++;
                walking = waypoint < route.Count;
            }
        }
        animator.SetBool(Moving, walking);
        if (!walking && player != null)
        {
            Vector3 direction = player.position - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .2f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 90 * Time.deltaTime);
        }
    }
}
