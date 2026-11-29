using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
internal sealed class WorkshopButtonFeedback : BaseMeshEffect
{
    private static readonly PointerEventData Pointer = new PointerEventData(null);
    private static readonly List<RaycastResult> Hits = new List<RaycastResult>();
    private static GraphicRaycaster lastRaycaster;
    private static GameObject hoverTarget;
    private static int hoverFrame = -1;

    private Image hoverArt;
    private bool growsOnHover;
    private Selectable control;
    private GraphicRaycaster raycaster;
    private GameObject alternateTarget;
    private Color accent;
    private float highlight;
    private float scale = 1f;
    private bool wasHovered;

    internal static void Attach(Image face, Color accent, Selectable control = null, Graphic alternateTarget = null)
    {
        var feedback = face.gameObject.AddComponent<WorkshopButtonFeedback>();
        feedback.accent = accent;
        feedback.control = control;
        feedback.raycaster = face.GetComponentInParent<GraphicRaycaster>();
        feedback.alternateTarget = alternateTarget != null ? alternateTarget.gameObject : null;
    }

    internal void SetHoverArt(Image art, bool grow)
    {
        hoverArt = art;
        growsOnHover = grow;
        hoverArt.canvasRenderer.SetAlpha(0f);
    }

    private void LateUpdate()
    {
        bool canInteract = control == null || (control.isActiveAndEnabled && control.IsInteractable());
        var target = canInteract ? TargetUnderMouse(raycaster) : null;
        bool hovered = target != null && (target == gameObject || target == alternateTarget);
        if (hovered && !wasHovered) UISoundPlayer.Play(UISoundCue.Hover);
        if (hovered && Input.GetMouseButtonDown(0)) UISoundPlayer.Play(UISoundCue.Click);
        wasHovered = hovered;
        bool pressed = hovered && Input.GetMouseButton(0);
        float step = 1f - Mathf.Exp(-23f * Time.unscaledDeltaTime);
        float nextHighlight = Damp(highlight, hovered ? 1f : 0f, step);
        float nextScale = Damp(scale, growsOnHover && hovered ? (pressed ? .985f : 1.035f) : 1f, step);
        if (highlight == nextHighlight && scale == nextScale) return;

        highlight = nextHighlight;
        scale = nextScale;
        if (hoverArt != null) hoverArt.canvasRenderer.SetAlpha(highlight);
        if (growsOnHover) transform.localScale = Vector3.one * scale;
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
        wasHovered = false;
        scale = 1f;
        if (hoverArt != null) hoverArt.canvasRenderer.SetAlpha(0f);
        if (growsOnHover) transform.localScale = Vector3.one;
        base.OnDisable();
    }

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || (highlight == 0f && scale == 1f)) return;

        float colorMix = hoverArt != null ? 0f : highlight * .12f;
        if (colorMix == 0f) return;
        var vertex = new UIVertex();
        for (int i = 0; i < vertices.currentVertCount; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            Color color = vertex.color;
            vertex.color = color.a < .01f
                ? new Color(accent.r, accent.g, accent.b, highlight * .21f)
                : Color.Lerp(color, new Color(accent.r, accent.g, accent.b, color.a), colorMix);
            vertices.SetUIVertex(vertex, i);
        }
    }
}
