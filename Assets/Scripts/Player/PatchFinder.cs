using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

public class pathfinder : MonoBehaviour
{
    public float checkRadius = 5f;
    public float minAvoidDistance = 2f;
    public float maxAvoidDistance = 2f;
    public int maxSteps = 10;
    public LayerMask obstacleMask;
    public NavMeshSurface navigationSurface;

    private void Start()
    {
        // Если навигационная сетка не запечена в редакторе, строим её при запуске сцены.
        if (navigationSurface != null && navigationSurface.navMeshData == null)
            navigationSurface.BuildNavMesh();
    }

    public List<Vector3> FindPath(Vector3 from, Vector3 to)
    {
        if (navigationSurface != null) return FindOnNavMesh(from, to);
        // В сценах без NavMeshSurface используем обход через проверки коллайдеров.
        return FindWithPhysics(from, to);
    }

    private List<Vector3> FindOnNavMesh(Vector3 from, Vector3 to)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = navigationSurface.agentTypeID, areaMask = NavMesh.AllAreas };
        // Привязываем начало и цель к ближайшим точкам на навигационной сетке.
        if (!NavMesh.SamplePosition(from, out var start, 1f, filter) ||
            !NavMesh.SamplePosition(to, out var goal, 1f, filter))
            return null;

        // Принимаем только полный маршрут, чтобы кот не останавливался на полпути к недоступной цели.
        var route = new NavMeshPath();
        if (!NavMesh.CalculatePath(start.position, goal.position, filter, route) ||
            route.status != NavMeshPathStatus.PathComplete)
            return null;

        var path = new List<Vector3>(route.corners);
        if (path.Count > 1 && FlatDistanceSquared(from, path[0]) < 0.01f) path.RemoveAt(0);
        return path;
    }

    private List<Vector3> FindWithPhysics(Vector3 from, Vector3 to)
    {
        if (Physics.CheckSphere(to, checkRadius, obstacleMask))
            to = fixPossition(from, to, 0.1f);

        from.y = to.y;
        var path = new List<Vector3>();
        float minDistance = Mathf.Max(0.05f, minAvoidDistance);
        for (float distance = minDistance; distance <= maxAvoidDistance; distance += minDistance)
        {
            Vector3 current = from;
            path.Clear();
            for (int step = 0; step < maxSteps; step++)
            {
                if (IsClear(current, to))
                {
                    path.Add(to);
                    return path;
                }
                var waypoint = FindDetour(current, to, distance, path);
                if (!waypoint.HasValue) break;
                current = waypoint.Value;
                path.Add(current);
            }
        }
        return IsClear(from, to) ? new List<Vector3> { to } : null;
    }

    private Vector3? FindDetour(Vector3 from, Vector3 to, float distance, List<Vector3> path)
    {
        // Ищем свободную точку обхода по обе стороны от направления к цели.
        Vector3 direction = (to - from).normalized;
        for (int angle = 15; angle <= 180; angle += 5)
        {
            Vector3 left = from + Quaternion.Euler(0, -angle, 0) * direction * distance;
            if (IsNewWaypoint(left, path) && IsClear(from, left)) return left;
            Vector3 right = from + Quaternion.Euler(0, angle, 0) * direction * distance;
            if (IsNewWaypoint(right, path) && IsClear(from, right)) return right;
        }
        return null;
    }

    private static bool IsNewWaypoint(Vector3 waypoint, List<Vector3> path)
        => !path.Exists(p => FlatDistanceSquared(p, waypoint) < 0.01f);

    private bool IsClear(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        direction.y = 0f;
        float distance = direction.magnitude;
        return distance < 0.01f || !Physics.SphereCast(from + Vector3.up * 0.5f,
            checkRadius, direction / distance, out _, distance, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    public Vector3 fixPossition(Vector3 from, Vector3 to, float stepSize)
    {
        from.y = to.y;
        float distance = Vector3.Distance(from, to);
        Vector3 direction = (from - to).normalized;
        float step = Mathf.Max(stepSize, 0.01f);
        for (float travelled = 0f; travelled < distance; travelled += step)
        {
            Vector3 candidate = to + direction * travelled;
            if (!Physics.CheckSphere(candidate, checkRadius, obstacleMask)) return candidate;
        }
        return from;
    }

    private static float FlatDistanceSquared(Vector3 a, Vector3 b)
        => (a.x-b.x) * (a.x-b.x) + (a.z-b.z) * (a.z-b.z);
}
