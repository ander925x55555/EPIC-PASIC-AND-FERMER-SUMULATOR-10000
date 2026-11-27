using System.Collections.Generic;
using UnityEngine;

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

    private void Start()
    {
        navigation = player.GetComponent<pathfinder>();
        house = FindAnyObjectByType<HouseAccess>();
        var terrain = Terrain.activeTerrain;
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
            Vector3 target = route[waypoint] + Vector3.up * footOffset;
            Vector3 direction = target - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 240 * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, target, .85f * Time.deltaTime);
            if ((target - transform.position).sqrMagnitude < .006f) waypoint++;
            walking = waypoint < route.Count;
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
