using System.Collections.Generic;
using UnityEngine;

internal sealed class HoneyWorkbenchPreview
{
    private const float TrayHeight = .433f;
    private const float DrainHeight = .340f;
    private const float PlungerRestHeight = .613f;
    private static readonly Vector3 PressPosition = new Vector3(-.13f, 0, -.04f);
    private static readonly Vector3 JarPosition = PressPosition + Vector3.up * .018f;
    private static readonly Vector3 FinishedPosition = new Vector3(.04f, .018f, -.08f);
    private static readonly Vector3 PackingPosition = new Vector3(-.072f, .018f, -.03f);
    private readonly GameObject root;
    private readonly Transform press, plunger, comb, jar, fill, stream, decorated, pedestal, lid, sticker;
    private readonly Material tint;
    private readonly float combHeight;
    private readonly DachaShed shed;
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly Dictionary<string, Transform> labelSymbols = new Dictionary<string, Transform>();
    private GameObject finishedJar;

    internal Camera Camera { get; }
    internal RenderTexture Texture { get; }
    internal Vector2 LabelPoint => ProjectJarPoint(new Vector3(0, .107f, -.111f));
    internal Vector2 LidPoint => ProjectJarPoint(new Vector3(0, .307f, 0));

    internal HoneyWorkbenchPreview(DachaShed shed)
    {
        this.shed = shed;
        // Камера снимает отдельно стоящий стол. Освещение и камера участка остаются как были.
        root = new GameObject("Крупный план стола для мёда");
        root.transform.position = new Vector3(0, -160, 0);
        Texture = new RenderTexture(640, 460, 24, RenderTextureFormat.ARGB32)
        {
            name = "Изображение стола для мёда",
            antiAliasing = 4
        };
        Camera = Child("Камера стола", root.transform, new Vector3(-.30f, .96f, -1.67f)).gameObject.AddComponent<Camera>();
        Camera.clearFlags = CameraClearFlags.SolidColor;
        Camera.backgroundColor = new Color32(221, 196, 157, 255);
        Camera.orthographic = true;
        Camera.orthographicSize = .46f;
        Camera.nearClipPlane = .05f;
        Camera.farClipPlane = 5;
        Camera.cullingMask = 1 << 5;
        Camera.targetTexture = Texture;
        Camera.depth = -25;

        var brass = MakeMaterial(new Color32(178, 124, 65, 255), .27f);
        var iron = MakeMaterial(new Color32(74, 58, 42, 255), .2f);
        var honey = MakeMaterial(new Color32(231, 124, 11, 255), .30f);
        var paper = MakeMaterial(new Color32(255, 241, 197, 255));
        tint = MakeMaterial(paper.color);
        var clear = shed.JarGlass;

        var table = PlaceModel(shed.WorkbenchModel, root.transform, new Vector3(0, -.797f * 1.06f, 0), 1.06f);
        table.name = "Рабочий стол";
        pedestal = Shape(root.transform, PrimitiveType.Cylinder, iron, JarPosition + Vector3.down * .01f,
            new Vector3(.25f, .009f, .25f));
        pedestal.name = "Подставка для банки";

        press = Child("Медовый пресс", root.transform, PressPosition);
        foreach (float x in new[] { -.27f, .27f })
        {
            Shape(press, PrimitiveType.Cube, iron, new Vector3(x, .022f, .028f), new Vector3(.117f, .044f, .42f));
            Shape(press, PrimitiveType.Cube, iron, new Vector3(x, .39f, .059f), new Vector3(.054f, .73f, .065f));
            Shape(press, PrimitiveType.Cube, iron, new Vector3(x * .83f, .411f, .055f), new Vector3(.139f, .038f, .14f));
        }
        Shape(press, PrimitiveType.Cube, iron, new Vector3(0, .735f, .015f), new Vector3(.64f, .057f, .155f));
        JarMesh("Чаша пресса", brass, PressPosition, new Vector2(.040f, .38f),
            new Vector2(.212f, .408f), new Vector2(.233f, .428f), new Vector2(.233f, .449f),
            new Vector2(.217f, .449f), new Vector2(.207f, TrayHeight), new Vector2(0, TrayHeight))
            .SetParent(press, true);
        Shape(press, PrimitiveType.Cylinder, brass, new Vector3(0, (DrainHeight + .392f) * .5f, 0),
            new Vector3(.068f, (.392f - DrainHeight) * .5f, .068f)).name = "Носик над банкой";

        plunger = Child("Поршень", press, Vector3.zero);
        Shape(plunger, PrimitiveType.Cylinder, brass, new Vector3(0, PlungerRestHeight + .023f, 0),
            new Vector3(.36f, .023f, .36f));
        Shape(plunger, PrimitiveType.Cylinder, brass, new Vector3(0, .777f, 0), new Vector3(.046f, .135f, .046f));
        Shape(plunger, PrimitiveType.Cube, iron, new Vector3(0, .923f, 0), new Vector3(.31f, .039f, .06f));
        comb = Child("Сота на прессе", press, Vector3.up * TrayHeight);
        var combModel = PlaceModel(shed.CombModel, comb, Vector3.zero, .36f);
        combModel.transform.localRotation = Quaternion.Euler(90, 0, 0) * combModel.transform.localRotation;
        var combRenderers = combModel.GetComponentsInChildren<MeshRenderer>();
        var combBounds = combRenderers[0].bounds;
        foreach (var renderer in combRenderers) combBounds.Encapsulate(renderer.bounds);
        // Кладём соту на дно чаши и центрируем под поршнем по границам импортированной модели.
        combModel.transform.position += comb.position - new Vector3(combBounds.center.x, combBounds.min.y, combBounds.center.z);
        combHeight = combBounds.size.y;

        jar = Child("Банка в работе", root.transform, JarPosition);
        var glass = JarMesh("Пустая банка", clear, JarPosition,
            new Vector2(.082f, 0), new Vector2(.108f, .035f), new Vector2(.112f, .20f),
            new Vector2(.087f, .25f), new Vector2(.087f, .278f), new Vector2(.068f, .278f),
            new Vector2(.068f, .252f));
        Shape(glass, PrimitiveType.Cylinder, clear, new Vector3(0, .022f, 0), new Vector3(.192f, .009f, .192f));
        glass.SetParent(jar, true);
        fill = JarMesh("Мёд в банке", honey, JarPosition + Vector3.up * .027f,
            new Vector2(.083f, 0), new Vector2(.098f, .17f), new Vector2(.089f, .216f), new Vector2(0, .216f));
        fill.SetParent(jar, true);
        stream = Shape(root.transform, PrimitiveType.Cylinder, honey, Vector3.zero, Vector3.one);
        decorated = JarMesh("Бумажная этикетка", paper, JarPosition,
            new Vector2(.114f, .066f), new Vector2(.114f, .153f));
        JarMesh("Нижняя кайма", tint, JarPosition, new Vector2(.116f, .066f), new Vector2(.116f, .079f))
            .SetParent(decorated, true);
        JarMesh("Верхняя кайма", tint, JarPosition, new Vector2(.116f, .141f), new Vector2(.116f, .154f))
            .SetParent(decorated, true);
        DecorateBand(iron);
        decorated.SetParent(jar, true);

        // Подготовленные детали уже окрашены под сорт. Крышка вращается и опускается на горлышко.
        lid = JarMesh("Крышка для банки", tint, JarPosition, new Vector2(.099f, 0),
            new Vector2(.099f, .028f), new Vector2(.085f, .043f), new Vector2(0, .043f));
        Shape(lid, PrimitiveType.Cylinder, paper, new Vector3(0, .044f, 0), new Vector3(.121f, .001f, .121f));
        Shape(lid, PrimitiveType.Sphere, tint, new Vector3(0, .046f, -.042f), new Vector3(.018f, .005f, .018f));
        lid.SetParent(jar, true);
        sticker = Child("Этикетка на столешнице", root.transform, new Vector3(.45f, .013f, -.34f));
        sticker.localRotation = Quaternion.Euler(0, -18, 0);
        Shape(sticker, PrimitiveType.Cube, paper, Vector3.zero, new Vector3(.24f, .003f, .071f));
        Shape(sticker, PrimitiveType.Cube, tint, new Vector3(0, .002f, -.027f), new Vector3(.23f, .003f, .012f));

        AddLight(new Vector3(-1.5f, 1.9f, -1.1f), new Color32(255, 232, 191, 255), 4.3f);
        AddLight(new Vector3(1.1f, 1.3f, .79f), new Color32(240, 246, 255, 255), 3.1f);
        SetOpen(false);
    }

    internal void SetOpen(bool open) => root.SetActive(open);

    internal void Show(HoneyPacking.Stage stage, int modelIndex, FlowerBed flowers, Color color)
    {
        bool done = stage == HoneyPacking.Stage.Done;
        bool closeUp = stage == HoneyPacking.Stage.Label || stage == HoneyPacking.Stage.Lid;
        bool pressing = stage == HoneyPacking.Stage.Press;
        bool showPress = !done && !closeUp;
        Camera.orthographicSize = showPress ? .54f : .46f;
        Camera.transform.LookAt(root.transform.TransformPoint(
            showPress ? new Vector3(-.057f, .434f, -.01f) : new Vector3(-.02f, closeUp ? .33f : .18f, -.02f)));
        jar.localPosition = closeUp ? PackingPosition : JarPosition;
        jar.localScale = Vector3.one * (closeUp ? 1.87f : 1);
        pedestal.localPosition = (done ? FinishedPosition : jar.localPosition) + Vector3.down * .01f;
        float baseWidth = done || closeUp ? .43f : .25f;
        pedestal.localScale = new Vector3(baseWidth, .009f, baseWidth);
        press.gameObject.SetActive(showPress);
        jar.gameObject.SetActive(!done);
        comb.gameObject.SetActive(stage == HoneyPacking.Stage.Press);
        decorated.gameObject.SetActive(stage == HoneyPacking.Stage.Lid);
        tint.color = color;
        foreach (var symbol in labelSymbols)
            symbol.Value.gameObject.SetActive(symbol.Key == flowers?.FlowerName);
        sticker.gameObject.SetActive(pressing);
        lid.gameObject.SetActive(pressing || stage == HoneyPacking.Stage.Lid);
        if (pressing)
        {
            lid.localPosition = new Vector3(.51f, -.013f, .17f);
            lid.localRotation = Quaternion.identity;
        }
        if (stage == HoneyPacking.Stage.Lid) TurnLid(0);
        UpdatePress(stage >= HoneyPacking.Stage.Label && !done ? 1 : 0, 0);
        if (finishedJar != null)
        {
            finishedJar.SetActive(false);
            Object.Destroy(finishedJar);
            finishedJar = null;
        }
        if (done)
        {
            finishedJar = PlaceModel(shed.JarModel(modelIndex), root.transform, FinishedPosition, 2.18f);
            finishedJar.transform.localRotation = Quaternion.Euler(0, 176, 0) * finishedJar.transform.localRotation;
        }
    }

    internal void AttachLabel() => decorated.gameObject.SetActive(true);

    internal void TurnLid(float degrees)
    {
        float progress = degrees / HoneyPacking.FullTurn;
        lid.localPosition = Vector3.up * Mathf.Lerp(.343f, .265f, progress);
        lid.localRotation = Quaternion.Euler(0, degrees, 0);
    }

    private Vector2 ProjectJarPoint(Vector3 local) => Camera.WorldToViewportPoint(jar.TransformPoint(local));

    internal void UpdatePress(float amount, float pressure)
    {
        float compression = 1 - .28f * amount;
        float combTop = TrayHeight + combHeight * compression;
        plunger.localPosition = Vector3.down * ((PlungerRestHeight - combTop) * pressure);
        comb.localScale = new Vector3(1, compression, 1);
        fill.gameObject.SetActive(amount > .001f);
        fill.localScale = new Vector3(1, Mathf.Max(.001f, amount), 1);
        stream.gameObject.SetActive(pressure > .06f);
        float bottom = JarPosition.y + .027f + amount * .216f;
        stream.localPosition = new Vector3(JarPosition.x, (DrainHeight + bottom) * .5f, JarPosition.z);
        stream.localScale = new Vector3(.017f, (DrainHeight - bottom) * .5f, .017f);
    }

    internal void Dispose()
    {
        Object.Destroy(root);
        Object.Destroy(Texture);
        foreach (Mesh mesh in meshes) Object.Destroy(mesh);
        foreach (Material material in materials) Object.Destroy(material);
    }

    private void DecorateBand(Material iron)
    {
        // Те же знаки сортов, что и на готовых банках.
        var center = new Vector3(0, .11f, -.117f);
        var clover = labelSymbols["Клевер"] = Child("Клевер", decorated, center);
        foreach (var point in new[] { new Vector3(-.013f, -.01f, 0), new Vector3(.013f, -.01f, 0),
            new Vector3(0, .013f, 0) })
            Shape(clover, PrimitiveType.Sphere, tint, point, new Vector3(.019f, .019f, .004f));

        var cornflower = labelSymbols["Василёк"] = Child("Василёк", decorated, center);
        var sunflower = labelSymbols["Подсолнух"] = Child("Подсолнух", decorated, center);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4;
            var point = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            var petal = Shape(cornflower, PrimitiveType.Cube, tint, point * .012f, new Vector3(.022f, .008f, .004f));
            petal.localRotation = Quaternion.Euler(0, 0, i * 45);
            Shape(sunflower, PrimitiveType.Sphere, tint, point * .014f, new Vector3(.016f, .016f, .004f));
        }
        Shape(sunflower, PrimitiveType.Sphere, iron, Vector3.back * .003f, new Vector3(.019f, .019f, .005f));
    }

    private Transform JarMesh(string name, Material material, Vector3 at, params Vector2[] rings)
    {
        const int sides = 12;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int ring = 1; ring < rings.Length; ring++)
        for (int side = 0; side < sides; side++)
        {
            int index = vertices.Count;
            float angle = (side + .5f) * 2 * Mathf.PI / sides;
            float next = angle + 2 * Mathf.PI / sides;
            vertices.Add(RingVertex(rings[ring - 1], angle));
            vertices.Add(RingVertex(rings[ring], angle));
            vertices.Add(RingVertex(rings[ring - 1], next));
            vertices.Add(RingVertex(rings[ring], next));
            triangles.AddRange(new[] { index, index + 1, index + 2, index + 2, index + 1, index + 3 });
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        meshes.Add(mesh);
        var piece = Child(name, root.transform, at);
        piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return piece;
    }

    private static Vector3 RingVertex(Vector2 ring, float angle) =>
        new Vector3(Mathf.Cos(angle) * ring.x, ring.y, Mathf.Sin(angle) * ring.x);

    private static GameObject PlaceModel(GameObject asset, Transform parent, Vector3 at, float scale)
    {
        var model = Object.Instantiate(asset, parent, false);
        model.transform.localPosition = at;
        model.transform.localScale *= scale;
        foreach (var part in model.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = 5;
        return model;
    }

    private static Transform Child(string name, Transform parent, Vector3 at)
    {
        var child = new GameObject(name) { layer = 5 };
        child.transform.SetParent(parent, false);
        child.transform.localPosition = at;
        return child.transform;
    }

    private static Transform Shape(Transform parent, PrimitiveType type, Material material, Vector3 at, Vector3 scale)
    {
        var shape = GameObject.CreatePrimitive(type);
        shape.layer = 5;
        shape.transform.SetParent(parent, false);
        shape.transform.localPosition = at;
        shape.transform.localScale = scale;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        Object.Destroy(shape.GetComponent<Collider>());
        return shape.transform;
    }

    private Material MakeMaterial(Color color, float smoothness = .1f)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        material.SetFloat("_Smoothness", smoothness);
        materials.Add(material);
        return material;
    }

    private void AddLight(Vector3 at, Color color, float intensity)
    {
        var light = Child("Свет стола", root.transform, at).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = 4;
        light.cullingMask = 1 << 5;
    }
}
