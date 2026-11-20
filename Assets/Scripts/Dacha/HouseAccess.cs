using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

public sealed class HouseAccess : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Collider doorwayTarget;
    [SerializeField] private GameObject animationRoot;
    [SerializeField] private AnimationClip doorOpening;
    [SerializeField] private MeshRenderer roof;
    [SerializeField] private Material transparentRoof;
    // Точка назначения на полу. Координаты заданы относительно дома.
    [SerializeField] private Vector3 destination = new Vector3(0f, .36f, .26f);

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private Material[] solidMaterials;
    private Material[] fadeMaterials;
    private Color[] solidColors;
    private ShadowCastingMode solidShadowMode;
    private PlayableGraph doorGraph;
    private AnimationClipPlayable doorClip;
    private float doorTime;
    private float roofFade;

    public bool TryGetEntrance(Collider target, out Vector3 point)
    {
        point = transform.TransformPoint(destination);
        return target == doorwayTarget;
    }

    private void Update()
    {
        if (player == null) return;
        // Проверяем две зоны относительно дома: комнату для крыши и подход к двери.
        Vector3 local = transform.InverseTransformPoint(player.position);
        bool inside = IsInsideLocal(local);
        bool nearDoor = Mathf.Abs(local.x) < .86f && local.z >= 1.55f && local.z < 3.82f && local.y < 1.7f;
        UpdateDoor(inside || nearDoor);
        UpdateRoof(inside);
    }

    public bool IsInside(Vector3 worldPosition) => IsInsideLocal(transform.InverseTransformPoint(worldPosition));

    private static bool IsInsideLocal(Vector3 local) =>
        Mathf.Abs(local.x) < 1.41f && local.z > -1.62f && local.z < 1.72f && local.y < 1.7f;

    private void UpdateDoor(bool open)
    {
        if (doorOpening == null || animationRoot == null) return;
        // Для закрытия прокручиваем исходный клип открытия назад от текущего кадра.
        float nextTime = Mathf.MoveTowards(doorTime, open ? doorOpening.length : 0f, Time.deltaTime * 1.55f);
        if (nextTime == doorTime) return;
        doorTime = nextTime;
        EvaluateDoor();
    }

    private void EvaluateDoor()
    {
        if (!doorGraph.IsValid())
        {
            // Импортированный клип проигрывается через Animator и в редакторе, и в билде.
            if (!animationRoot.TryGetComponent<Animator>(out var animator))
                animator = animationRoot.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            doorGraph = PlayableGraph.Create("Дверь дома");
            doorGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            doorClip = AnimationClipPlayable.Create(doorGraph, doorOpening);
            doorClip.SetSpeed(0);
            doorClip.SetApplyFootIK(false);
            var output = AnimationPlayableOutput.Create(doorGraph, "Дверь", animator);
            output.SetSourcePlayable(doorClip);
            doorGraph.Play();
        }

        // На последнем кадре держим дверь открытой, даже если клип импортирован с зацикливанием.
        doorClip.SetTime(Mathf.Min(doorTime, Mathf.Max(0, doorOpening.length - .0001f)));
        doorGraph.Evaluate(0);
    }

    private void UpdateRoof(bool inside)
    {
        if (roof == null || transparentRoof == null) return;
        float nextFade = Mathf.MoveTowards(roofFade, inside ? 1f : 0f, Time.deltaTime * 3.4f);
        if (nextFade == roofFade) return;
        if (nextFade == 0f)
        {
            RestoreRoof();
            return;
        }
        if (fadeMaterials == null || fadeMaterials.Length == 0) CreateFadeMaterials();
        // При начале перехода подменяем материалы крыши и убираем её тень с интерьера.
        if (roofFade == 0f)
        {
            roof.sharedMaterials = fadeMaterials;
            roof.shadowCastingMode = ShadowCastingMode.Off;
        }
        roofFade = nextFade;
        for (int i = 0; i < fadeMaterials.Length; i++)
        {
            Color tint = solidColors[i];
            // Внутри дома оставляем 6% от исходной непрозрачности крыши.
            tint.a *= Mathf.Lerp(1f, .06f, roofFade);
            fadeMaterials[i].SetColor(BaseColor, tint);
        }
    }

    private void CreateFadeMaterials()
    {
        // Храним исходные материалы, а прозрачность меняем на временных копиях.
        solidMaterials = roof.sharedMaterials;
        solidShadowMode = roof.shadowCastingMode;
        fadeMaterials = new Material[solidMaterials.Length];
        solidColors = new Color[solidMaterials.Length];
        for (int i = 0; i < solidMaterials.Length; i++)
        {
            solidColors[i] = solidMaterials[i].GetColor(BaseColor);
            fadeMaterials[i] = new Material(transparentRoof) { hideFlags = HideFlags.DontSave };
        }
    }

    private void RestoreRoof()
    {
        if (roof != null && roofFade > 0f && solidMaterials != null)
        {
            roof.sharedMaterials = solidMaterials;
            roof.shadowCastingMode = solidShadowMode;
        }
        roofFade = 0f;
    }

    private void OnDisable()
    {
        RestoreRoof();
        doorTime = 0f;
        if (doorGraph.IsValid())
        {
            if (animationRoot != null) EvaluateDoor();
            doorGraph.Destroy();
        }
    }

    private void OnDestroy()
    {
        if (fadeMaterials == null) return;
        foreach (var material in fadeMaterials) Destroy(material);
    }
}
