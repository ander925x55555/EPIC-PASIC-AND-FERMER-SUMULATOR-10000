using UnityEngine;
using static WorkshopStyle;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

internal sealed partial class DachaTutorialView
{
    private const int TrackHeight = 154;
    private const int ThumbHeight = 20;
    private const int PanelHeight = TrackHeight + 88;
    private FollowPlayer zoomCamera;
    private RectTransform zoomPanel, zoomTrack, zoomThumb, zoomPlus, zoomMinus;
    private bool zoomDragging;
    private Button cameraMode;
    private TMP_Text cameraModeLabel;
    private CameraLockGraphic cameraModeLock;

    internal void BuildZoom(FollowPlayer camera)
    {
        zoomCamera = camera;
        if (camera == null) return;
        var right = new Vector2(1, .5f);
        zoomPanel = Panel("Масштаб камеры", right, right, new Vector2(-21, 0), 48, PanelHeight);
        zoomPlus = ZoomKey("+", 7);
        zoomMinus = ZoomKey("−", PanelHeight - 39);
        zoomTrack = Box(zoomPanel, "Область ползунка", 4, 44, 40, TrackHeight);
        Rounded(Fill(Box(zoomTrack, "Направляющая", 16, 0, 8, TrackHeight), Muted));
        zoomThumb = Box(zoomTrack, "Бегунок", 6, 0, 28, ThumbHeight);
        WorkshopSkin.Button(Fill(zoomThumb, Headline));
        WorkshopSkin.Button(Fill(Box(zoomThumb, "Янтарь", 2, 2, 24, ThumbHeight - 4), Gold));
        Rounded(Fill(Box(zoomThumb, "Насечка", 9, 9, 10, 2), Headline));
        cameraMode = WorkshopButton(zoomPanel, "", -48, PanelHeight + 6, 96, 28, ToggleCameraMode, false, false);
        cameraMode.gameObject.name = "Режим камеры";
        var modeRect = (RectTransform)cameraMode.transform;
        cameraModeLock = Box(modeRect, "Замок камеры", 5, 5, 18, 18).gameObject.AddComponent<CameraLockGraphic>();
        cameraModeLock.raycastTarget = false;
        cameraModeLabel = Text(modeRect, "", 25, 0, 65, 28, 11, Muted);
        RefreshCameraMode();
        zoomPanel.gameObject.SetActive(false);
    }

    private void ToggleCameraMode()
    {
        zoomCamera.SetFreeCamera(!zoomCamera.FreeCamera);
        RefreshCameraMode();
    }

    private void RefreshCameraMode()
    {
        cameraModeLabel.text = zoomCamera.FreeCamera ? "Свободная" : "За котом";
        cameraModeLock.IsOpen = zoomCamera.FreeCamera;
        cameraModeLock.color = zoomCamera.FreeCamera ? new Color32(67, 151, 80, 255) : Tomato;
    }

    private RectTransform ZoomKey(string sign, int y)
    {
        var key = Box(zoomPanel, sign, 7, y, 34, 32);
        WorkshopSkin.Button(Fill(key, ToolIdle));
        Fill(Box(key, "Горизонталь", 10, 15, 14, 2), Headline);
        if (sign == "+") Fill(Box(key, "Вертикаль", 16, 9, 2, 14), Headline);
        return key;
    }

    internal void UpdateZoom(bool available)
    {
        if (zoomCamera == null) return;
        available &= !RemovalDialogOpen && !warehouse.gameObject.activeSelf && !workbench.gameObject.activeSelf;
        zoomPanel.gameObject.SetActive(available);
        if (!available) { zoomDragging = false; zoomCamera.EndPan(); return; }
        float scale = Mathf.Clamp(canvas.rect.height / 548f, .55f, 1f);
        zoomPanel.localScale = Vector3.one * scale;
        bool overlapsBuild = buildPanel.gameObject.activeSelf &&
            canvas.rect.height * .5f - PanelHeight * .5f * scale < 74 + buildPanel.rect.height * buildPanel.localScale.y;
        zoomPanel.anchoredPosition = new Vector2(overlapsBuild ? -31 - buildPanel.rect.width * buildPanel.localScale.x : -21, 0);

        Vector2 mouse = Input.mousePosition;
        if (!Application.isFocused) { zoomDragging = false; zoomCamera.EndPan(); return; }
        if (Input.GetMouseButtonDown(2) && !ContainsHud(mouse)) zoomCamera.BeginPan(mouse);
        if (Input.GetMouseButton(2)) zoomCamera.PanTo(mouse);
        else zoomCamera.EndPan();
        zoomCamera.ScrollZoom(Input.GetAxis("Mouse ScrollWheel"));
        if (Input.GetMouseButtonDown(0))
        {
            if (Contains((RectTransform)cameraMode.transform, mouse))
            {
                if (EventSystem.current == null || !EventSystem.current.isActiveAndEnabled) ToggleCameraMode();
                zoomDragging = false;
            }
            else if (Contains(zoomPlus, mouse)) zoomCamera.SetZoomLevel(zoomCamera.ZoomLevel + .1f);
            else if (Contains(zoomMinus, mouse)) zoomCamera.SetZoomLevel(zoomCamera.ZoomLevel - .1f);
            else zoomDragging = Contains(zoomTrack, mouse);
        }
        if (!Input.GetMouseButton(0)) zoomDragging = false;
        // Координаты направляющей учитывают масштаб Canvas даже при перетаскивании за её пределы.
        if (zoomDragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(zoomTrack, mouse,
                targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera, out var point))
            zoomCamera.SetZoomLevel(Mathf.InverseLerp(-TrackHeight + ThumbHeight * .5f, -ThumbHeight * .5f, point.y));
        zoomThumb.anchoredPosition = new Vector2(6, -(TrackHeight - ThumbHeight) * (1 - zoomCamera.ZoomLevel));
    }
}
