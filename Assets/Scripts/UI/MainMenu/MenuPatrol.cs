using UnityEngine;

public sealed class MenuPatrol : MonoBehaviour
{
    [SerializeField] private Transform[] points;
    [SerializeField] private Animator animator;
    [SerializeField, Min(.05f)] private float speed = .8f;
    [SerializeField, Min(0)] private float restSeconds = 1.6f;
    [SerializeField] private Vector3 facingEuler;
    private static readonly int Moving = Animator.StringToHash("Moving");
    private int target;
    private float rest;
    private bool hasMoving;

    private void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var p in animator.parameters) if (p.nameHash == Moving) hasMoving = true;
        }
    }

    private void Update()
    {
        if (points == null || points.Length < 2) { SetMoving(false); return; }
        if (rest > 0) { rest -= Time.deltaTime; SetMoving(false); return; }
        // Точки задаются в сцене и не зависят от управления игроком или игровых сохранений.
        int skipped = 0;
        while (points[target] == null && skipped++ < points.Length) target = (target + 1) % points.Length;
        if (points[target] == null) { SetMoving(false); return; }
        var direction = points[target].position - transform.position;
        direction.y = 0;
        if (direction.sqrMagnitude < .0036f)
        {
            target = (target + 1) % points.Length;
            rest = restSeconds;
            SetMoving(false);
            return;
        }
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(direction) * Quaternion.Euler(facingEuler), 180 * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, points[target].position, speed * Time.deltaTime);
        SetMoving(true);
    }
    private void SetMoving(bool moving) { if (hasMoving && animator != null) animator.SetBool(Moving, moving); }
    private void OnDisable() => SetMoving(false);
}
