using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using GraphicOutline = UnityEngine.UI.Outline;

[DisallowMultipleComponent]
internal sealed class WorkshopButtonFeedback : BaseMeshEffect
{
    private static readonly PointerEventData Pointer = new PointerEventData(null);
    private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
    private static GraphicRaycaster lastRaycaster;
    private static GameObject hoverTarget;
    private static int hoverFrame = -1;

    private GraphicOutline outline;
    private Selectable control;
    private GraphicRaycaster raycaster;
    private GameObject alternateTarget;
    private Color accent;
    private float highlight;
    private float scale = 1f;

    internal static void Attach(Image face, Color accent, Selectable control = null, Graphic alternateTarget = null)
    {
        var feedback = face.gameObject.AddComponent<WorkshopButtonFeedback>();
        feedback.accent = accent;
        feedback.control = control;
        feedback.raycaster = face.GetComponentInParent<GraphicRaycaster>();
        feedback.alternateTarget = alternateTarget != null ? alternateTarget.gameObject : null;
        feedback.outline = face.gameObject.AddComponent<GraphicOutline>();
        feedback.outline.effectDistance = new Vector2(1.5f, 1.5f);
        feedback.outline.enabled = false;
    }

    private void LateUpdate()
    {
        bool canInteract = control == null || (control.isActiveAndEnabled && control.IsInteractable());
        var target = canInteract ? TargetUnderMouse(raycaster) : null;
        bool hovered = target != null && (target == gameObject || target == alternateTarget);
        bool pressed = hovered && Input.GetMouseButton(0);
        float step = 1f - Mathf.Exp(-23f * Time.unscaledDeltaTime);
        float nextHighlight = Damp(highlight, hovered ? 1f : 0f, step);
        float nextScale = Damp(scale, pressed ? .975f : hovered ? 1.036f : 1f, step);
        if (highlight == nextHighlight && scale == nextScale) return;

        highlight = nextHighlight;
        scale = nextScale;
        outline.enabled = highlight > 0f && graphic.color.a > .9f;
        if (outline.enabled)
        {
            Color rim = accent;
            rim.a = highlight * (pressed ? .75f : .48f);
            outline.effectColor = rim;
        }
        graphic.SetVerticesDirty();
    }

    private static float Damp(float current, float target, float step)
    {
        float value = Mathf.Lerp(current, target, step);
        return Mathf.Abs(target - value) < .001f ? target : value;
    }

    private static GameObject TargetUnderMouse(GraphicRaycaster raycaster)
    {
        if (!Application.isFocused || raycaster == null || !raycaster.isActiveAndEnabled) return null;
        if (lastRaycaster == raycaster && hoverFrame == Time.frameCount) return hoverTarget;

        // В сцене мышь работает без EventSystem. Луч всё равно учитывает верхний слой и перекрытия.
        lastRaycaster = raycaster;
        hoverFrame = Time.frameCount;
        Pointer.position = Input.mousePosition;
        Hits.Clear();
        raycaster.Raycast(Pointer, Hits);
        hoverTarget = Hits.Count > 0 ? Hits[0].gameObject : null;
        Hits.Clear();
        return hoverTarget;
    }

    protected override void OnDisable()
    {
        highlight = 0f;
        scale = 1f;
        if (outline != null) outline.enabled = false;
        base.OnDisable();
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || (highlight == 0f && scale == 1f)) return;

        // Меняем только вершины рисунка, оставляя исходный RectTransform для кликов.
        Vector2 center = graphic.rectTransform.rect.center;
        float colorMix = highlight * .19f;
        var vertex = new UIVertex();
        for (int i = 0; i < vertices.currentVertCount; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            vertex.position.x = center.x + (vertex.position.x - center.x) * scale;
            vertex.position.y = center.y + (vertex.position.y - center.y) * scale;
            Color color = vertex.color;
            vertex.color = color.a < .01f
                ? new Color(accent.r, accent.g, accent.b, highlight * .21f)
                : Color.Lerp(color, new Color(accent.r, accent.g, accent.b, color.a), colorMix);
            vertices.SetUIVertex(vertex, i);
        }
    }
}
