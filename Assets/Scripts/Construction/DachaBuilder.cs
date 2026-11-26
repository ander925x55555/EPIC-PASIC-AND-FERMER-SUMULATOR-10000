using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

[RequireComponent(typeof(Grid))]
public sealed class DachaBuilder : MonoBehaviour
{
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Terrain terrain;
    [SerializeField] private Transform player;
    [SerializeField] private Material guideMaterial;
    [SerializeField] private RectInt plot = new RectInt(9, -3, 19, 23);
    [SerializeField] private Vector2[] fenceOutline = new Vector2[0];
    [SerializeField] private Collider[] protectedTrees = new Collider[0];

    private Grid grid;
    private TerrainCollider ground;
    private Transform item, anchor;
    private Vector2 halfSize;
    private Vector3 startCenter;
    private float groundOffset;
    private Action finished;
    private bool showPlot, movingExisting;
    private MeshFilter[] previewMeshes;
    private GameObject guides;
    private LineRenderer outline;
    private MaterialPropertyBlock previewProperties;
    private int lastPlacementFrame = -1;
    private readonly Collider[] overlaps = new Collider[32];
    private readonly HashSet<Vector2Int> openCells = new HashSet<Vector2Int>();

    public Func<Vector2, bool> IsPointerOverHud { private get; set; }
    public bool IsBuilding => item != null;
    public bool ConsumesClick => IsBuilding || lastPlacementFrame == Time.frameCount;
    public string PlacementHint { get; private set; }

    private void Awake()
    {
        grid = GetComponent<Grid>();
        ground = terrain.GetComponent<TerrainCollider>();
        previewProperties = new MaterialPropertyBlock();
        BuildCellMask();
    }

    public void Begin(Transform objectRoot, Transform groundAnchor, Vector2 footprint, Action onPlaced, bool relocating = false)
    {
        movingExisting = relocating;
        item = objectRoot;
        anchor = groundAnchor;
        halfSize = footprint * .5f;
        finished = onPlaced;
        startCenter = anchor.position;
        groundOffset = anchor.position.y - GroundY(anchor.position);
        previewMeshes = item.GetComponentsInChildren<MeshFilter>(true);
        // Клик в меню открывает предпросмотр. Установка происходит по следующему клику.
        lastPlacementFrame = Time.frameCount;
        SetGuidesVisible(true);
        PlacementHint = "Выбери клетку на участке";
    }

    public void ShowPlot(bool visible)
    {
        showPlot = visible;
        SetGuidesVisible(IsBuilding || visible);
    }

    public void Cancel()
    {
        if (IsBuilding) ClearPlacement();
    }

    private void SetGuidesVisible(bool visible)
    {
        if (visible && guides == null) BuildGuides();
        if (guides != null) guides.SetActive(visible);
    }

    private void Update()
    {
        if (!IsBuilding) return;
        bool pointerFree = !ComputerOrdersScreen.BlocksGameInput &&
            IsPointerOverHud?.Invoke(Input.mousePosition) != true &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
        var ray = gameCamera.ScreenPointToRay(Input.mousePosition);
        if (!pointerFree || !ground.Raycast(ray, out var hit, gameCamera.farClipPlane))
        {
            outline.enabled = false;
            return;
        }

        Vector3Int cell = grid.WorldToCell(new Vector3(hit.point.x, grid.transform.position.y, hit.point.z));
        var flat = new Vector2Int(cell.x, cell.y);
        if (!openCells.Contains(flat))
        {
            outline.enabled = false;
            PlacementHint = "Выбери свободную клетку справа";
            return;
        }

        Vector3 center = grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
        center.y = GroundY(center) + groundOffset;
        bool valid = CanPlace(center);
        ShowOutline(center, valid);
        PlacementHint = valid ? "ЛКМ — поставить" : "Здесь мало свободного места";
        if (valid)
        {
            DrawPreview(center - startCenter);
            if (Time.frameCount != lastPlacementFrame && Input.GetMouseButtonDown(0)) Place(center);
        }
    }

    private bool CanPlace(Vector3 center)
    {
        // Оставляем проход вдоль построек и не ставим объекты на кота.
        Vector2 clearance = halfSize + Vector2.one * .27f;
        if (!InsidePlot(center + new Vector3(-halfSize.x, 0, -halfSize.y)) ||
            !InsidePlot(center + new Vector3(-halfSize.x, 0, halfSize.y)) ||
            !InsidePlot(center + new Vector3(halfSize.x, 0, -halfSize.y)) ||
            !InsidePlot(center + new Vector3(halfSize.x, 0, halfSize.y)))
            return false;
        if (player != null && Mathf.Abs(center.x - player.position.x) < clearance.x + .3f &&
            Mathf.Abs(center.z - player.position.z) < clearance.y + .3f)
            return false;

        int count = Physics.OverlapBoxNonAlloc(center + Vector3.up * .55f,
            new Vector3(clearance.x, .49f, clearance.y), overlaps, Quaternion.identity,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length) return false;
        for (int i = 0; i < count; i++)
            if (overlaps[i] != ground && !(movingExisting && overlaps[i].transform.IsChildOf(item))) return false;
        return true;
    }

    private bool InsidePlot(Vector3 position)
    {
        position.y = grid.transform.position.y;
        var cell = grid.WorldToCell(position);
        return openCells.Contains(new Vector2Int(cell.x, cell.y));
    }

    private void Place(Vector3 center)
    {
        item.position += center - anchor.position;
        // При переносе препятствие уже едет вместе с объектом.
        if (!movingExisting) AddNavigationObstacle(item, center, halfSize * 2f);
        item.gameObject.SetActive(true);
        Physics.SyncTransforms();

        var onPlaced = finished;
        ClearPlacement();
        onPlaced?.Invoke();
    }

    internal static void AddNavigationObstacle(Transform root, Vector3 center, Vector2 footprint)
    {
        var blocker = new GameObject("Препятствие для навигации");
        blocker.transform.position = center;
        blocker.transform.SetParent(root, true);
        var obstacle = blocker.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = new Vector3(0, .5f, 0);
        obstacle.size = new Vector3(footprint.x, 1f, footprint.y);
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
    }

    private void ClearPlacement()
    {
        item = anchor = null;
        previewMeshes = null;
        finished = null;
        lastPlacementFrame = Time.frameCount;
        outline.enabled = false;
        SetGuidesVisible(showPlot);
    }

    private float GroundY(Vector3 point) => terrain.transform.position.y + terrain.SampleHeight(point);

    private Vector3 GuidePoint(float x, float z)
    {
        var point = new Vector3(x, 0, z);
        point.y = GroundY(point) + .035f;
        return point;
    }

    private void BuildGuides()
    {
        guides = new GameObject("Подсветка клеток");
        guides.transform.SetParent(transform, false);
        var color = new Color(.86f, 1f, .79f, .58f);
        for (int x = plot.xMin; x <= plot.xMax; x++)
            DrawGridRuns(x, plot.yMin, plot.yMax, true, color);
        for (int z = plot.yMin; z <= plot.yMax; z++)
            DrawGridRuns(z, plot.xMin, plot.xMax, false, color);
        outline = NewLine(.065f, Color.white, 4);
        outline.loop = true;
        outline.enabled = false;
    }

    private void BuildCellMask()
    {
        // Разрешаем клетку целиком: её углы должны быть внутри забора, а площадь — вне зоны стволов.
        for (int z = plot.yMin; z < plot.yMax; z++)
        for (int x = plot.xMin; x < plot.xMax; x++)
        {
            var low = grid.CellToWorld(new Vector3Int(x, z, 0));
            var high = grid.CellToWorld(new Vector3Int(x + 1, z + 1, 0));
            if (!InsideFence(low.x, low.z) || !InsideFence(low.x, high.z) ||
                !InsideFence(high.x, low.z) || !InsideFence(high.x, high.z)) continue;

            bool tree = false;
            foreach (var trunk in protectedTrees)
            {
                if (trunk == null) continue;
                Bounds groundSpace = trunk.bounds;
                groundSpace.Expand(new Vector3(1.2f, 0, 1.2f));
                if (low.x >= groundSpace.max.x || high.x <= groundSpace.min.x ||
                    low.z >= groundSpace.max.z || high.z <= groundSpace.min.z) continue;
                tree = true;
                break;
            }
            if (!tree) openCells.Add(new Vector2Int(x, z));
        }
    }

    internal System.Collections.Generic.IReadOnlyList<Vector2> FenceOutline => fenceOutline;

    private bool InsideFence(float x, float z)
    {
        if (fenceOutline.Length < 3) return true;
        bool inside = false;
        for (int i = 0, last = fenceOutline.Length - 1; i < fenceOutline.Length; last = i++)
        {
            var a = fenceOutline[i];
            var b = fenceOutline[last];
            if ((a.y > z) != (b.y > z) && x < a.x + (b.x - a.x) * (z - a.y) / (b.y - a.y))
                inside = !inside;
        }
        return inside;
    }

    private void DrawGridRuns(int fixedCoordinate, int min, int max, bool vertical, Color color)
    {
        // Рисуем общие рёбра разрешённых клеток. Вокруг стволов и за забором остаются вырезы.
        int start = min;
        for (int position = min; position <= max; position++)
        {
            var positive = vertical ? new Vector2Int(fixedCoordinate, position)
                : new Vector2Int(position, fixedCoordinate);
            var negative = positive - (vertical ? Vector2Int.right : Vector2Int.up);
            if (position < max && (openCells.Contains(positive) || openCells.Contains(negative))) continue;

            if (position > start)
            {
                var line = NewLine(.025f, color, position - start + 1);
                for (int edge = start; edge <= position; edge++)
                    line.SetPosition(edge - start, vertical ? GridPoint(fixedCoordinate, edge)
                        : GridPoint(edge, fixedCoordinate));
            }
            start = position + 1;
        }
    }

    private Vector3 GridPoint(int x, int z)
    {
        var point = grid.CellToWorld(new Vector3Int(x, z, 0));
        return GuidePoint(point.x, point.z);
    }

    private LineRenderer NewLine(float width, Color color, int points)
    {
        var line = new GameObject("Линия сетки", typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.transform.SetParent(guides.transform, false);
        line.sharedMaterial = guideMaterial;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.positionCount = points;
        return line;
    }

    internal void HighlightTool(Component target, bool moving = false)
    {
        if (IsBuilding) return;
        if (target == null)
        {
            outline.enabled = false;
            return;
        }
        Vector3 center = target is DachaPlot plot && plot.Flowers != null
            ? plot.Flowers.transform.position : target.transform.position;
        Vector2 size = target is DachaPlot ? new Vector2(.85f, .78f) : new Vector2(.54f, .52f);
        ShowOutline(center, size, moving ? new Color(.55f, .95f, .73f) : new Color(1f, .42f, .26f));
    }

    private void ShowOutline(Vector3 center, bool valid) =>
        ShowOutline(center, halfSize, valid ? new Color(.53f, 1f, .42f) : new Color(1f, .37f, .29f));

    private void ShowOutline(Vector3 center, Vector2 size, Color color)
    {
        float x = center.x;
        float z = center.z;
        outline.enabled = true;
        outline.startColor = outline.endColor = color;
        Vector3 lift = Vector3.up * .035f;
        outline.SetPosition(0, GuidePoint(x - size.x, z - size.y) + lift);
        outline.SetPosition(1, GuidePoint(x - size.x, z + size.y) + lift);
        outline.SetPosition(2, GuidePoint(x + size.x, z + size.y) + lift);
        outline.SetPosition(3, GuidePoint(x + size.x, z - size.y) + lift);
    }

    private void DrawPreview(Vector3 offset)
    {
        if (previewMeshes == null) return;

        // Рисуем меши предпросмотра, пока сам объект выключен и его коллайдеры не мешают установке.
        var translation = Matrix4x4.Translate(offset);
        foreach (var filter in previewMeshes)
        {
            if (filter == null || (movingExisting && !filter.gameObject.activeInHierarchy) ||
                filter.sharedMesh == null || !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)
                continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < filter.sharedMesh.subMeshCount && i < materials.Length; i++)
            {
                if (materials[i] == null) continue;
                Graphics.DrawMesh(filter.sharedMesh, translation * filter.transform.localToWorldMatrix,
                    materials[i], item.gameObject.layer, gameCamera, i, previewProperties, ShadowCastingMode.Off, false);
            }
        }
    }
}
