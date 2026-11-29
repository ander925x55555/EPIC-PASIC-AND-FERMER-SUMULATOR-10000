using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private readonly List<Button> workbenchButtons = new List<Button>();
    private RectTransform workbench, pressPad, pressInPreview;
    private RawImage workbenchImage;
    private TextMeshProUGUI packingHeading, packingHint, packingFooter, packingError, pressText;
    private Button[] packingChoices;
    private TextMeshProUGUI[] packingChoiceNames, packingChoiceCounts;
    private Image[] packingSwatches, packingSegments;
    private Button packAgain;
    private HoneyPacking packing;
    private HoneyWorkbenchPreview workbenchPreview;
    private int closedModalFrame = -1;
    private bool pressStarted;
    private RectTransform labelSupply, labelTarget, lidGuide;
    private Image labelBorder, labelStripe, lidBar;
    private Image[] labelMarks, lidMarks;
    private TextMeshProUGUI labelName, lidPercent;
    private Vector2 labelSupplyPosition, labelCenter, lidCenter;
    private static readonly Vector2 LidGuideRadius = new Vector2(57, 33);
    private bool gestureActive;
    private float? previousSample;

    private void BuildWorkbench()
    {
        packing = new HoneyPacking(tutorial.Shed);
        workbench = Panel("Стол для мёда", Center, Center, Vector2.zero, 680, 412);
        Heading(workbench, "Стол для мёда", 20, 13, 500, 38);
        packingFooter = Text(workbench, "", 21, 365, 630, 32, 15, Muted);
        workbenchButtons.Add(WorkshopButton(workbench, "×", 626, 15, 33, 32, CloseWorkbench, false));

        Fill(Box(workbench, "Рамка столешницы", 19, 63, 404, 291), Rule);
        workbenchImage = Box(workbench, "Столешница", 20, 64, 402, 289).gameObject.AddComponent<RawImage>();
        workbenchImage.raycastTarget = false;
        BuildPackingGestures();
        pressInPreview = Box(workbench, "Пресс на столе", 68, 75, 238, 243);
        var pressTarget = Fill(pressInPreview, Color.clear, true);
        packingHeading = Heading(workbench, "", 442, 60, 219, 39);
        packingHeading.fontSize = 21;
        packingHint = Text(workbench, "", 442, 99, 215, 42, 14, Muted, alignment: TextAlignmentOptions.TopLeft);
        packingHint.textWrappingMode = TextWrappingModes.Normal;
        packingError = Text(workbench, "", 442, 306, 215, 47, 14, Headline, alignment: TextAlignmentOptions.TopLeft);
        packingError.textWrappingMode = TextWrappingModes.Normal;

        packingChoices = new Button[choices.Length];
        packingChoiceNames = new TextMeshProUGUI[choices.Length];
        packingChoiceCounts = new TextMeshProUGUI[choices.Length];
        packingSwatches = new Image[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            var button = WorkshopButton(workbench, choices[i].Bed.FlowerName, 442, 144 + i * 52, 216, 44,
                () => ChooseComb(index), false, false);
            var rect = (RectTransform)button.transform;
            packingChoices[i] = button;
            packingSwatches[i] = Fill(Box(rect, "Цвет", 8, 9, 26, 26), Gold);
            Rounded(packingSwatches[i]);
            packingChoiceNames[i] = Text(rect, "", 43, 0, 128, 44, 15, Ink, true);
            packingChoiceCounts[i] = Text(rect, "", 169, 0, 37, 44, 15, Muted, alignment: TextAlignmentOptions.Right);
            workbenchButtons.Add(button);
        }

        pressPad = Box(workbench, "Нажать пресс", 442, 156, 216, 55);
        var pressFace = Fill(pressPad, Headline, true);
        WorkshopSkin.Button(pressFace);
        WorkshopButtonFeedback.Attach(pressFace, Gold, alternateTarget: pressTarget);
        pressText = Text(pressPad, "Зажми ЛКМ", 0, 0, 216, 55, 16, Color.white, true, TextAlignmentOptions.Center);
        packingSegments = new Image[3];
        for (int i = 0; i < packingSegments.Length; i++)
        {
            var track = Box(pressPad, "Нажим " + (i + 1), i * 73, 68, 70, 9);
            Fill(track, Rule);
            packingSegments[i] = Fill(Box(track, "Заполнение", 0, 0, 70, 9), new Color32(213, 139, 36, 255));
            packingSegments[i].type = Image.Type.Filled;
            packingSegments[i].fillMethod = Image.FillMethod.Horizontal;
            // Для режима Filled нужен спрайт. Используем уже созданную форму кнопок.
            packingSegments[i].sprite = rounded;
        }
        packAgain = WorkshopButton(workbench, "Следующая банка", 442, 163, 216, 38, ResetPacking);
        workbenchButtons.Add(packAgain);
        workbench.gameObject.SetActive(false);
    }

    private void BuildPackingGestures()
    {
        labelTarget = PreviewOverlay("Место для этикетки", 126, 43);
        labelBorder = Fill(labelTarget, new Color32(255, 247, 225, 126));
        Rounded(labelBorder);
        labelMarks = new Image[HoneyPacking.LabelSections];
        for (int i = 0; i < labelMarks.Length; i++)
        {
            float offset = 126f * (i + .5f) / labelMarks.Length;
            labelMarks[i] = Fill(Box(labelTarget, "Участок этикетки", offset - 4, 17, 8, 8), Headline);
            Rounded(labelMarks[i]);
        }

        labelSupply = PreviewOverlay("Готовая этикетка", 108, 37);
        var labelFace = Fill(labelSupply, Paper, true);
        Rounded(labelFace);
        WorkshopButtonFeedback.Attach(labelFace, Tomato);
        labelStripe = Fill(Box(labelSupply, "Цвет сорта", 5, 4, 98, 5), Tomato);
        labelName = Text(labelSupply, "", 2, 8, 104, 26, 13, Ink, true, TextAlignmentOptions.Center);

        lidGuide = PreviewOverlay("След кругового движения", 114, 66);
        lidMarks = new Image[12];
        for (int i = 0; i < lidMarks.Length; i++)
        {
            float angle = Mathf.PI * (.5f - 2f * i / lidMarks.Length);
            float x = LidGuideRadius.x * (1 + Mathf.Cos(angle));
            float y = LidGuideRadius.y * (1 - Mathf.Sin(angle));
            lidMarks[i] = Fill(Box(lidGuide, "Поворот крышки", x - 3, y - 3, 6, 6), Paper);
            Rounded(lidMarks[i]);
        }

        var track = Box(workbench, "Натяжение крышки", 442, 183, 216, 10);
        Fill(track, Rule);
        lidBar = Fill(Box(track, "Поворот", 0, 0, 216, 10), Tomato);
        lidBar.sprite = rounded;
        lidBar.type = Image.Type.Filled;
        lidBar.fillMethod = Image.FillMethod.Horizontal;
        lidPercent = Text(track, "", 0, 13, 216, 24, 14, Ink, true);
    }

    private RectTransform PreviewOverlay(string name, float width, float height) =>
        Rect(workbenchImage.rectTransform, name, Vector2.zero, Center, Vector2.zero, new Vector2(width, height));

    private Button WorkshopButton(RectTransform parent, string text, int x, int y, int width, int height,
        UnityAction action, bool primary = true, bool showText = true, bool honey = false)
    {
        var rect = Box(parent, text, x, y, width, height);
        var face = Fill(rect, primary ? Headline : ToolIdle, true);
        var button = AddButton(face, primary ? Gold : Tomato);
        if (honey) WorkshopSkin.HoneyFrame(rect, pale: primary);
        button.transition = Selectable.Transition.ColorTint;
        button.onClick.AddListener(action);
        if (showText)
            Text(rect, text, 0, 0, width, height, 15, primary ? Color.white : Headline, true, TextAlignmentOptions.Center);
        return button;
    }

    private void OpenWorkbench()
    {
        if (!tutorial.OrderDelivered) return;
        warehouse.gameObject.SetActive(false);
        warehousePreview?.SetOpen(false);
        workbench.gameObject.SetActive(true);
        workbenchPreview ??= new HoneyWorkbenchPreview(tutorial.Shed);
        workbenchPreview.SetOpen(true);
        workbenchImage.texture = workbenchPreview.Texture;
        ResetPacking();
    }

    private void CloseWorkbench()
    {
        packing.Reset();
        pressStarted = false;
        workbenchPreview.SetOpen(false);
        workbench.gameObject.SetActive(false);
        closedModalFrame = Time.frameCount;
        warehouse.gameObject.SetActive(true);
        warehousePreview?.SetOpen(true);
        warehouseNote.text = "Готовый мёд можно продать на компьютере.";
        RefreshWarehouseStock();
    }

    private void ResetPacking()
    {
        packing.Reset();
        pressStarted = false;
        packingError.text = "";
        RenderPackingStage();
    }

    private void ChooseComb(int index)
    {
        if (!packing.Begin(choices[index].Bed))
        {
            if (packing.Current == HoneyPacking.Stage.Choose)
                packingError.text = "Проверь соты и свободные места на складе.";
            return;
        }
        packingError.text = "";
        RenderPackingStage();
    }

    private void RefreshWorkbench()
    {
        if (!workbench.gameObject.activeInHierarchy) return;
        float scale = Fit(canvas.rect.size - new Vector2(32, 28), workbench.sizeDelta);
        workbench.localScale = new Vector3(scale, scale, 1);
        if (packing.Current == HoneyPacking.Stage.Press)
        {
            bool overPress = Contains(pressPad, Input.mousePosition) || Contains(pressInPreview, Input.mousePosition);
            if (Input.GetMouseButtonDown(0)) pressStarted = overPress;
            if (!Input.GetMouseButton(0) || !overPress) pressStarted = false;
            UpdatePackingPress(pressStarted, Time.unscaledDeltaTime);
        }
        else if (packing.Current == HoneyPacking.Stage.Label || packing.Current == HoneyPacking.Stage.Lid)
        {
            var preview = workbenchImage.rectTransform;
            var camera = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera;
            // Считаем жесты в координатах окна стола, чтобы масштаб интерфейса не менял зоны клика.
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(preview, Input.mousePosition, camera, out var local))
                UpdatePackingGesture(local - preview.rect.min, Input.GetMouseButtonDown(0),
                    Input.GetMouseButton(0), Input.GetMouseButtonUp(0));
        }
    }

    private void UpdatePackingGesture(Vector2 point, bool down, bool held, bool up)
    {
        if (packing.Current == HoneyPacking.Stage.Label)
        {
            if (packing.LabelAttached) SmoothLabelAt(point, down, held);
            else DragLabel(point, down, held, up);
        }
        else if (packing.Current == HoneyPacking.Stage.Lid)
            RotateLidAt(point, down, held);
    }

    private void DragLabel(Vector2 point, bool down, bool held, bool up)
    {
        if (down) gestureActive = OnLabel(labelSupply, point);
        if (!gestureActive) return;
        if (held)
        {
            var bounds = workbenchImage.rectTransform.rect.size;
            labelSupply.anchoredPosition = new Vector2(
                Mathf.Clamp(point.x, 54, bounds.x - 54), Mathf.Clamp(point.y, 19, bounds.y - 19));
            return;
        }
        gestureActive = false;
        labelSupply.anchoredPosition = labelSupplyPosition;
        if (!up || !OnLabel(labelTarget, point)) return;

        packing.AttachLabel();
        workbenchPreview.AttachLabel();
        labelSupply.gameObject.SetActive(false);
        labelBorder.color = Color.clear;
        packingHint.text = "Зажми ЛКМ и проведи по всей этикетке.";
    }

    private void SmoothLabelAt(Vector2 point, bool down, bool held)
    {
        bool over = OnLabel(labelTarget, point);
        if (down) gestureActive = over;
        if (!held) gestureActive = false;
        if (!over || !gestureActive)
        {
            previousSample = null;
            return;
        }

        float x = .5f + (point.x - labelCenter.x) / labelTarget.rect.width;
        if (previousSample.HasValue) packing.SmoothLabel(previousSample.Value, x);
        previousSample = x;
        if (packing.Current == HoneyPacking.Stage.Lid)
        {
            RenderPackingStage();
            return;
        }
        for (int i = 0; i < labelMarks.Length; i++)
            labelMarks[i].color = packing.IsSectionSmooth(i) ? Color.clear : Headline;
    }

    private void RotateLidAt(Vector2 point, bool down, bool held)
    {
        var relative = point - lidCenter;
        relative = new Vector2(relative.x / LidGuideRadius.x, relative.y / LidGuideRadius.y);
        bool onRim = relative.sqrMagnitude >= .16f && relative.sqrMagnitude <= 2.25f;
        if (down) gestureActive = onRim;
        if (!held) gestureActive = false;
        if (!onRim || !gestureActive)
        {
            previousSample = null;
            return;
        }

        float angle = Mathf.Atan2(relative.y, relative.x) * Mathf.Rad2Deg;
        if (previousSample.HasValue)
        {
            // При перепрыгивании через центр начинаем новый отрезок, чтобы рывок не засчитался.
            float clockwise = Mathf.DeltaAngle(angle, previousSample.Value);
            if (Mathf.Abs(clockwise) < 100) packing.TurnLid(clockwise);
        }
        previousSample = angle;
        if (packing.Current == HoneyPacking.Stage.Done)
        {
            RenderPackingStage();
            return;
        }
        float progress = packing.LidDegrees / HoneyPacking.FullTurn;
        workbenchPreview.TurnLid(packing.LidDegrees);
        lidBar.fillAmount = progress;
        lidPercent.text = $"{Mathf.FloorToInt(progress * 100)}%";
        for (int i = 0; i < lidMarks.Length; i++)
            lidMarks[i].color = i < progress * lidMarks.Length ? Tomato : Paper;
    }

    private static bool OnLabel(RectTransform rect, Vector2 point) =>
        rect.rect.Contains(point - rect.anchoredPosition);

    private void UpdatePackingPress(bool held, float seconds)
    {
        packing.UpdatePress(held, seconds);
        if (packing.Current != HoneyPacking.Stage.Press)
        {
            RenderPackingStage();
            return;
        }
        for (int i = 0; i < packingSegments.Length; i++)
            packingSegments[i].fillAmount = Mathf.Clamp01(packing.Fill * packingSegments.Length - i);
        pressText.text = held && packing.Pressure == 0 ? "Отпусти пресс" : "Зажми ЛКМ";
        workbenchPreview.UpdatePress(packing.Fill, packing.Pressure);
    }

    private void RenderPackingStage()
    {
        var stage = packing.Current;
        gestureActive = false;
        previousSample = null;
        bool choosing = stage == HoneyPacking.Stage.Choose;
        bool labeling = stage == HoneyPacking.Stage.Label;
        bool closing = stage == HoneyPacking.Stage.Lid;
        bool done = stage == HoneyPacking.Stage.Done;
        bool full = tutorial.Shed.Jars.TotalCount >= DachaShed.JarCapacity;
        bool hasStock = tutorial.StoredCombs > 0;
        (packingHeading.text, packingHint.text) = stage switch
        {
            HoneyPacking.Stage.Press => ("Выжми мёд", "Три раза зажми и отпусти пресс."),
            HoneyPacking.Stage.Label => ("Приклей этикетку", "Перетащи этикетку на банку."),
            HoneyPacking.Stage.Lid => ("Закрути крышку", "Зажми ЛКМ у края крышки и веди по часовой стрелке."),
            HoneyPacking.Stage.Done => ("Банка готова", "Мёд уже на полке в сарае."),
            _ => ("Выбери соту", full ? "Полка полна. Продай банки на ПК."
                : hasStock ? "Возьми одну соту со склада." : "Принеси соты из улья в сарай.")
        };
        string shelf = $"Банки на полке · {tutorial.Shed.Jars.TotalCount}/{DachaShed.JarCapacity}";
        packingFooter.text = choosing ? shelf : $"{packing.Flowers.HoneyName}    /    {shelf}";
        pressPad.gameObject.SetActive(stage == HoneyPacking.Stage.Press);
        pressInPreview.gameObject.SetActive(stage == HoneyPacking.Stage.Press);
        labelSupply.gameObject.SetActive(labeling);
        labelTarget.gameObject.SetActive(labeling);
        lidGuide.gameObject.SetActive(closing);
        lidBar.transform.parent.gameObject.SetActive(closing);
        packAgain.gameObject.SetActive(done && hasStock && !full);
        if (done)
            packingError.text = full ? "Полка полна. Продай банки на ПК." : "Продажа на ПК во вкладке «Мёд».";

        int selected = -1;
        for (int i = 0; i < choices.Length; i++)
        {
            var flowers = choices[i].Bed;
            if (flowers == packing.Flowers) selected = i;
            int stock = tutorial.Shed.Stock.CountFor(flowers);
            packingChoices[i].gameObject.SetActive(choosing);
            packingChoices[i].interactable = choosing && stock > 0 && !full;
            packingSwatches[i].color = DecorationColor(flowers);
            packingChoiceNames[i].text = flowers.FlowerName;
            packingChoiceCounts[i].text = choosing ? $"×{stock}" : "";
        }
        workbenchPreview.Show(stage, selected, packing.Flowers, DecorationColor(packing.Flowers));
        if (stage == HoneyPacking.Stage.Press) UpdatePackingPress(false, 0);
        if (labeling)
        {
            var size = workbenchImage.rectTransform.rect.size;
            labelCenter = Vector2.Scale(size, workbenchPreview.LabelPoint);
            labelTarget.anchoredPosition = labelCenter;
            labelSupplyPosition = new Vector2(size.x - 72, 94);
            labelSupply.anchoredPosition = labelSupplyPosition;
            labelName.text = packing.Flowers.FlowerName;
            labelStripe.color = DecorationColor(packing.Flowers);
            labelBorder.color = new Color32(255, 247, 225, 126);
            foreach (var mark in labelMarks) mark.color = Headline;
        }
        if (closing)
        {
            lidCenter = Vector2.Scale(workbenchImage.rectTransform.rect.size, workbenchPreview.LidPoint);
            lidGuide.anchoredPosition = lidCenter;
            lidBar.fillAmount = 0;
            lidPercent.text = "0%";
            foreach (var mark in lidMarks) mark.color = Paper;
        }
    }

    private static Color DecorationColor(FlowerBed flower) => flower?.FlowerName switch
    {
        "Клевер" => new Color32(191, 105, 144, 255),
        "Василёк" => new Color32(103, 140, 214, 255),
        "Подсолнух" => new Color32(214, 153, 51, 255),
        _ => Gold
    };
}
