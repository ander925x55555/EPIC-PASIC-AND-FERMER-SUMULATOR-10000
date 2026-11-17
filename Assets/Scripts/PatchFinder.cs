using System.Collections.Generic;
using UnityEngine;

public class pathfinder : MonoBehaviour
{
    
    public float checkRadius = 5;     // радиус проверки (размер юнита)
    public float minAvoidDistance = 2f;     // насколько далеко пробуем обойти
    public float maxAvoidDistance = 2f;
    public int maxSteps = 10;
    public LayerMask obstacleMask;


    public List<Vector3> FindPath(Vector3 from, Vector3 to)
    {
        var path = new List<Vector3>();

        if (Physics.CheckSphere(to, checkRadius , obstacleMask)) // проверяем тыкнул ли игрок в стену
        {
            to = fixPossition(from, to, 0.1f);
        }
        
        Vector3 current = from;

        for (float avoidDistance = minAvoidDistance; avoidDistance <= maxAvoidDistance; avoidDistance += minAvoidDistance)
        {
            for (int step = 0; step < maxSteps; step++)
            {
                // Прямой путь до цели свободен — закончили
                if (IsClear(current, to))
                {
                    path.Add(to);
                    return path;
                }

                
                Vector3? detour = FindDetour(current, to, avoidDistance);
                
                if (detour == null)
                {
                    //Debug.LogWarning($"Обход не найден на шаге {step} из {current}");
                    // return null;
                    break;
                }

                path.Add(detour.Value);
                current = detour.Value;
            }
            path.Clear();
        }

        Debug.LogWarning("Слишком много шагов обхода — путь не найден");
        return null;
    }

    private Vector3? FindDetour(Vector3 from, Vector3 to, float avoidDistance)
    {
        Vector3 dir = (to - from).normalized;
        
        for (float angle = 15f; angle <= 330f; angle += 5f)
        {
            foreach (float sign in new[] { 1f, -1f })
            {
                Vector3 rotated = Quaternion.Euler(0, angle * sign, 0) * dir;
                Vector3 wp = from + rotated * avoidDistance;
                wp.y = from.y;
                if (IsClear(from, wp))
                    return wp;
            }
        }

        return null;

    }

   
    private bool IsClear(Vector3 a, Vector3 b) // проверяет свободен ли путь
    {
        Vector3 dir = b - a;
        float dist = new Vector2(dir.x, dir.z).magnitude;
        if (dist < 0.01f) return true;


        return !Physics.SphereCast(
            a + Vector3.up * 0.5f,
            checkRadius,
            new Vector3(dir.x, 0, dir.z).normalized,
            out _,
            dist,
            obstacleMask);
    }

    public Vector3 fixPossition(Vector3 from, Vector3 to, float stepSize) // пытаемся достать точку из стены
    {        
        
        float currentDistance = 0;
        Vector3 currentPossition = to;

        from.y = to.y;
        Vector3 direction = (from - to).normalized;

        float distance = Vector3.Distance(to, from);

        while (currentDistance <= distance)
        {
            if (!Physics.CheckSphere(currentPossition, checkRadius, obstacleMask))
            {
                return currentPossition;
            }

            currentPossition =  to + currentDistance * direction;
            currentDistance += stepSize;
        }

        Debug.LogWarning("точка в стене, но другая не найдена");
        return from;
    }
}