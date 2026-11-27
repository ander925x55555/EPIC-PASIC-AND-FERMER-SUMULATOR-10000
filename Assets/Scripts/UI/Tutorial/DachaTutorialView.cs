using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private const int ChoiceWidth = 420;
    private const int PromptWidth = 380;
    private const int BalanceWidth = 106;
    private const int ClockWidth = 168;
    private static readonly Color Gold = new Color32(255, 224, 138, 255);
    private static readonly Color GoldInk = new Color32(83, 65, 37, 255);
    private static readonly Color ToolIdle = new Color32(255, 245, 220, 255);
    private static readonly Color Selected = new Color32(255, 220, 207, 255);

    private static readonly Vector2 TopRight = Vector2.one;
    private static readonly Vector2 Center = Vector2.one * .5f;

    private readonly RectTransform canvas;
    private readonly Canvas targetCanvas;
    private readonly DachaClock clock;
    private readonly RectTransform root, choice, prompt, toolbar, balance, buildPanel, clockPanel;
    private readonly RectTransform carryPanel, warehouse, warehouseClose;
    private readonly Image warehouseBackdrop;
    private readonly Image[] combSlots = new Image[DachaShed.CombCapacity];
    private readonly Image[] jarSlots = new Image[DachaShed.JarCapacity];
    private readonly Button openWorkbench;
    private readonly TextMeshProUGUI carryAmount, storedAmount, jarAmount, warehouseNote;
    private readonly TextMeshProUGUI clockFace, clockPhase;
    private readonly Image backdrop, buildToggle;
    private Image buildToggleFrame;
    private readonly TextMeshProUGUI title, instruction, wallet, buildToggleText, buildHint;
    private Image[] buildRows;
    private TextMeshProUGUI[] buildAmounts;
    private readonly Sprite rounded;
    private readonly TMP_FontAsset headingFont;
    private DachaTutorial tutorial;
    private HoneyHive[] choices;
    private Image[] choiceFaces;

    public DachaTutorialView(Transform canvasTransform, DachaClock clock)
    {
        this.clock = clock;
        canvas = (RectTransform)canvasTransform;
        targetCanvas = canvas.GetComponent<Canvas>();
        headingFont = LoadHeading();
        rounded = MakeToolCorners();
        root = Rect(canvas, "Обучение пасеке", Center, Center, Vector2.zero, Vector2.zero);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        backdrop = Fill(root, new Color32(73, 54, 41, 137), true);

        choice = Panel("Выбор первых цветов", Center, Center, Vector2.zero, ChoiceWidth, 400);
        Heading(choice, "Тина", 21, 16, 75, 38);
        var welcome = Text(choice, "Этот участок теперь твой. Начнём с пасеки: выбери цветы, а первую клумбу и улей я тебе подарю.", 22, 74, 376, 64, 16, Ink);
        welcome.textWrappingMode = TextWrappingModes.Normal;
        Picture(Box(choice, "Портрет Тины", 108, 13, 44, 44), "Portraits/Tina Portrait", Color.white);
        Fill(Box(choice, "Линия над списком", 22, 151, 376, 1), Rule);

        prompt = Panel("Подсказка", Vector2.up, Vector2.up, new Vector2(22, -22), PromptWidth, 96);
        WorkshopSkin.Sheet(Fill(Box(prompt, "Красная закладка", 9, 15, 5, 64), Tomato));
        title = Heading(prompt, "", 23, 12, PromptWidth - 43, 33);
        title.enableAutoSizing = true;
        title.fontSizeMin = 19;
        title.fontSizeMax = 26;
        instruction = Text(prompt, "", 24, 52, PromptWidth - 45, 37, 15, Muted,
            alignment: TextAlignmentOptions.TopLeft);
        instruction.textWrappingMode = TextWrappingModes.Normal;
        BuildGrandmaGuide();

        toolbar = Rect(root, "Инструменты", Vector2.zero, Vector2.zero, new Vector2(22, 20), new Vector2(172, 45));
        Rounded(Fill(toolbar, Border));
        var toolFace = Box(toolbar, "Лейка", 1, 1, 170, 43);
        Rounded(Fill(toolFace, ToolIdle));
        Picture(Box(toolFace, "Модель лейки", 9, 7, 47, 24), "Лейка", Color.white);
        Text(toolFace, "Лейка", 63, 0, 51, 38, 15, Ink, true);
        var toolKey = Box(toolFace, "Правая кнопка мыши", 120, 8, 40, 23);
        Rounded(Fill(toolKey, new Color32(185, 137, 113, 255)));
        Rounded(Fill(Box(toolKey, "Бумага", 1, 1, 38, 21), new Color32(255, 249, 229, 255)));
        Text(toolKey, "ПКМ", 0, 0, 40, 23, 13, Headline, true, TextAlignmentOptions.Center);
        Fill(Box(toolFace, "Красный край", 0, 38, 170, 5), Tomato);

        carryPanel = Panel("Соты у кота", Vector2.zero, Vector2.zero, new Vector2(22, 73), 172, 33);
        carryAmount = Text(carryPanel, "", 8, 0, 156, 33, 14, Headline, true, TextAlignmentOptions.Center);

        balance = Rect(root, "Баланс", TopRight, TopRight, new Vector2(-21, -22), new Vector2(BalanceWidth, 45));
        Rounded(Fill(balance, Border));
        Rounded(Fill(Box(balance, "Фон баланса", 1, 1, BalanceWidth - 2, 43), Gold));
        Picture(Box(balance, "Монета", 11, 13, 18, 18), "Монета", GoldInk);
        wallet = Text(balance, "0 мон.", 38, 0, 58, 45, 15, GoldInk, true);

        clockPanel = Panel("Время суток", TopRight, TopRight, new Vector2(-21, -22), ClockWidth, 52);
        clockFace = Text(clockPanel, "", 15, 5, ClockWidth - 30, 22, 15, Headline, true);
        clockPhase = Text(clockPanel, "", 15, 27, ClockWidth - 30, 19, 12, Muted);

        var corner = Vector2.right;
        var toggleRect = Rect(root, "Кнопка строительства", corner, corner,
            new Vector2(-21, 20), new Vector2(174, 45));

        buildToggle = Fill(Box(toggleRect, "Строительство", 1, 1, 172, 43), Paper, true);
        buildToggleText = Text(buildToggle.rectTransform, "Строительство", 0, 0, 172, 43, 15,
            Headline, true, TextAlignmentOptions.Center);
        buildPanel = Panel("Режим строительства", corner, corner, new Vector2(-21, 74), 293, 324);
        Heading(buildPanel, "Строительство", 18, 10, 250, 31);
        buildHint = Text(buildPanel, "", 19, 45, 254, 43, 13, Muted, alignment: TextAlignmentOptions.TopLeft);
        buildHint.textWrappingMode = TextWrappingModes.Normal;

        var veil = Rect(root, "Фон склада", Center, Center, Vector2.zero, Vector2.zero);
        veil.anchorMin = Vector2.zero;
        veil.anchorMax = Vector2.one;
        warehouseBackdrop = Fill(veil, new Color32(57, 39, 29, 128), true);
        warehouse = Panel("Склад сарая", Center, Center, Vector2.zero, 437, 280);
        Heading(warehouse, "Склад сарая", 19, 13, 327, 35);
        warehouseClose = Box(warehouse, "Закрыть склад", 385, 15, 33, 32);
        var closeFace = Fill(warehouseClose, ToolIdle, true);
        Text(warehouseClose, "×", 0, 0, 33, 32, 23, Headline, true, TextAlignmentOptions.Center);
        AddButton(closeFace).onClick.AddListener(CloseWarehouse);

        storedAmount = Text(warehouse, "", 21, 57, 395, 22, 15, Ink, true);
        for (int i = 0; i < combSlots.Length; i++)
            combSlots[i] = MakeSlot("Сота", i, 83);
        jarAmount = Text(warehouse, "", 21, 132, 395, 22, 15, Muted, true);
        for (int i = 0; i < jarSlots.Length; i++)
            jarSlots[i] = MakeSlot("Банка", i, 158);
        warehouseNote = Text(warehouse, "", 21, 197, 395, 24, 14, Muted);
        openWorkbench = WorkshopButton(warehouse, "К столу для мёда", 21, 232, 395, 34, OpenWorkbench, honey: true);
        CloseWarehouse();
    }

    private Image MakeSlot(string name, int index, int y)
    {
        var cell = Box(warehouse, name + " " + (index + 1), 21 + 40 * index, y, 30, 30);
        Fill(cell, Rule);
        return Fill(Box(cell, "Содержимое", 1, 1, 28, 28), ToolIdle);
    }

    public void OpenWarehouse(int deposited)
    {
        warehouse.gameObject.SetActive(true);
        warehouseBackdrop.gameObject.SetActive(true);
        RefreshWarehouseStock();
        warehouseNote.text = tutorial.CarriedCombs > 0
            ? $"Склад полон. У кота осталось {tutorial.CarriedCombs}."
            : deposited > 0 ? "Соты сложены."
            : tutorial.OrderDelivered ? "Из одной соты получится одна банка мёда."
            : "Отсюда компьютер берёт соты для заказов.";
    }

    private void RefreshWarehouseStock()
    {
        int total = tutorial.StoredCombs;
        storedAmount.text = $"Соты · {total}/{DachaShed.CombCapacity}";
        for (int i = 0; i < combSlots.Length; i++)
            combSlots[i].color = i < total ? Gold : ToolIdle;
        var jars = tutorial.Shed.Jars;
        jarAmount.text = $"Банки · {jars.TotalCount}/{DachaShed.JarCapacity}";
        int slot = 0;
        foreach (var hive in choices)
        {
            int count = jars.CountFor(hive.Bed);
            for (int i = 0; i < count; i++) jarSlots[slot++].color = DecorationColor(hive.Bed);
        }
        while (slot < jarSlots.Length) jarSlots[slot++].color = ToolIdle;
        openWorkbench.gameObject.SetActive(tutorial.OrderDelivered);
    }

    private void CloseWarehouse()
    {
        warehouse.gameObject.SetActive(false);
        warehouseBackdrop.gameObject.SetActive(false);
        closedModalFrame = Time.frameCount;
    }

    public void Configure(DachaTutorial tutorial, HoneyHive[] hives)
    {
        this.tutorial = tutorial;
        choices = hives;
        BuildWorkbench();
        choiceFaces = new Image[choices.Length];
        BuildInventory();
        for (int i = 0; i < choices.Length; i++)
        {
            var flowers = choices[i].Bed;
            var row = Box(choice, flowers.FlowerName, 22, 160 + i * 70, 376, 70);
            var face = choiceFaces[i] = Fill(row, Paper, true);
            var photo = Box(row, "Карточка растения", 0, 7, 88, 56);
            Fill(photo, FlowerPaper(flowers.FlowerColor));
            Picture(Box(photo, "Модель цветов", 5, 5, 78, 46), flowers.FlowerName, Color.white);
            Text(row, flowers.FlowerName, 102, 8, 223, 28, 18, Ink, true);
            Text(row, $"Пыльца · {flowers.Capacity}    Мёд · {flowers.JarPrice} мон.", 102, 35, 234, 23, 13, Muted);
            var arrow = Heading(row, headingFont != null ? "›" : ">", 342, 0, 33, 68);
            arrow.color = Tomato;
            arrow.alignment = TextAlignmentOptions.Center;
            Fill(Box(row, "Разделитель", 0, 69, 376, 1), Rule);
            AddButton(face).onClick.AddListener(() => tutorial.Choose(flowers));
        }
        Refresh(false, DachaTutorial.Step.ChooseFlowers, 0, 0, "", null, null);
    }

    private void BuildInventory()
    {
        AddButton(buildToggle).onClick.AddListener(tutorial.ToggleBuildMenu);
        buildToggleFrame = WorkshopSkin.HoneyFrame(buildToggle.rectTransform);
        BuildRemovalControls();
        var products = tutorial.Market.Products;
        buildRows = new Image[products.Count];
        buildAmounts = new TextMeshProUGUI[products.Count];
        for (int i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var item = Box(buildPanel, product.Name, 18, 91 + i * 36, 257, 32);
            var face = buildRows[i] = Fill(item, Paper, true);
            Fill(Box(item, "Разделитель", 0, 31, 257, 1), Rule);
            Text(item, product.Name, 7, 0, 198, 31, 14, Ink, true);
            buildAmounts[i] = Text(item, "", 211, 0, 39, 31, 13, Headline, true, TextAlignmentOptions.Right);
            AddButton(face).onClick.AddListener(() => tutorial.Expansion.Select(product));
        }
    }

    public void Refresh(bool pcOpen, DachaTutorial.Step step, int stock, int coins,
        string placementHint, string feedback, RectTransform hiveCard)
    {
        root.gameObject.SetActive(!pcOpen);
        if (pcOpen) return;

        bool choosing = step == DachaTutorial.Step.ChooseFlowers;
        backdrop.enabled = choosing;
        choice.gameObject.SetActive(choosing);
        bool building = tutorial.Expansion.IsOpen;
        RefreshGrandmaGuide(step, building);
        bool removing = tutorial.Expansion.IsRemoving;
        bool moving = tutorial.Expansion.IsMoving;
        var selection = tutorial.Expansion.Selection;
        bool newOrder = tutorial.Market.HasUnreadLargeOrder;
        prompt.gameObject.SetActive(!choosing && (building ? selection != null || removing || moving :
            step != DachaTutorial.Step.Done || !tutorial.Market.FirstStageComplete || feedback != null));
        bool toolsAvailable = step >= DachaTutorial.Step.Water;
        toolbar.gameObject.SetActive(toolsAvailable);
        carryPanel.gameObject.SetActive(toolsAvailable);
        carryAmount.text = $"У кота · {tutorial.CarriedCombs}/{HoneycombCarry.Capacity}";
        balance.gameObject.SetActive(toolsAvailable);
        clockPanel.gameObject.SetActive(!choosing);
        buildToggle.transform.parent.gameObject.SetActive(tutorial.OrderDelivered);
        // Как только предмет выбран, освобождаем область сетки для установки.
        buildPanel.gameObject.SetActive(building && selection == null);
        if (choosing)
        {
            var size = canvas.rect.size - new Vector2(28, 24);
            float scale = Fit(size, choice.sizeDelta);
            choice.localScale = new Vector3(scale, scale, 1);
            return;
        }

        RefreshBuildMenu();
        FitHud(hiveCard);
        if (RemovalDialogOpen) FitRemovalCard();
        RefreshWorkbench();
        RefreshClock();
        wallet.text = $"{coins} мон.";
        (string heading, string detail) = step switch
        {
            DachaTutorial.Step.PlaceBed => ("Поставь первую клумбу", placementHint),
            DachaTutorial.Step.PlaceHive => ("Поставь связанный с ней улей", placementHint),
            DachaTutorial.Step.Water => ("Полей клумбу", "ПКМ по клумбе. Кот подойдёт и польёт цветы."),
            DachaTutorial.Step.Harvest => ($"Соты на складе · {stock}/{DachaTutorial.FirstOrderAmount}",
                tutorial.CarriedCombs >= HoneycombCarry.Capacity || stock + tutorial.CarriedCombs >= DachaTutorial.FirstOrderAmount
                    ? "ПКМ по сараю. Кот отнесёт туда соты."
                    : "ПКМ по готовому улью. Кот подойдёт и заберёт соты."),
            DachaTutorial.Step.Deliver => ("Сдай первый заказ",
                "Двойной ЛКМ по двери дома, затем ПКМ по компьютеру."),
            _ when tutorial.Market.HasLargeOrder => ("Собери 10 сот",
                $"На складе {tutorial.Market.LargeOrderStock}/{DachaMarket.LargeOrderAmount}. Сдай заказ на компьютере."),
            _ when !tutorial.Market.FirstStageComplete => ("Засади 5 клумб",
                $"С цветами {tutorial.Market.PlantedBeds}/{DachaMarket.FirstStageBedTarget}. Затем откроется большой заказ."),
            _ => ("Пасека", "")
        };
        if (moving)
        {
            title.text = "Перемещение";
            instruction.text = placementHint != null && tutorial.PreviewingMove
                ? $"{placementHint} · ПКМ — отмена" : "ЛКМ по клумбе или улью · ПКМ — выйти";
        }
        else if (removing)
        {
            title.text = "Удаление объектов";
            instruction.text = feedback ?? "ЛКМ по клумбе или улью · ПКМ — выйти";
        }
        else if (building && selection != null)
        {
            title.text = selection.Name;
            instruction.text = tutorial.Expansion.IsPlanting
                ? feedback ?? "ЛКМ по пустой клумбе · ПКМ — отмена"
                : $"{placementHint} · ПКМ — отмена";
        }
        else if (newOrder && step == DachaTutorial.Step.Done)
        {
            title.text = "Пришёл большой заказ";
            instruction.text = $"На складе {tutorial.Market.LargeOrderStock}/{DachaMarket.LargeOrderAmount} сот. Заказ — на компьютере.";
        }
        else
        {
            title.text = heading;
            instruction.text = feedback ?? detail;
        }
    }

    private void FitHud(RectTransform hiveCard)
    {
        var size = canvas.rect.size;
        float scale = Fit(size - new Vector2(68, 38), new Vector2(PromptWidth + BalanceWidth + ClockWidth, 176));
        var scaled = new Vector3(scale, scale, 1);
        prompt.localScale = toolbar.localScale = balance.localScale = clockPanel.localScale = scaled;
        buildToggle.transform.parent.localScale = carryPanel.localScale = scaled;
        float warehouseScale = Fit(size - new Vector2(28, 24), warehouse.sizeDelta);
        warehouse.localScale = new Vector3(warehouseScale, warehouseScale, 1);
        carryPanel.anchoredPosition = new Vector2(22, 28 + toolbar.sizeDelta.y * scale);
        float clockOffset = balance.gameObject.activeSelf ? BalanceWidth * scale + 8 : 0;
        clockPanel.anchoredPosition = new Vector2(-21 - clockOffset, -22);
        float listScale = Fit(size - new Vector2(36, 92), buildPanel.sizeDelta);
        buildPanel.localScale = new Vector3(listScale, listScale, 1);
        Vector2 offset = new Vector2(22, -22);

        // При открытой карточке улья оставляем видимыми подсказку и кнопку закрытия.
        if (hiveCard != null)
        {
            var cardSize = Vector2.Scale(hiveCard.rect.size, hiveCard.localScale);
            float nextX = hiveCard.anchoredPosition.x + cardSize.x + 14;
            if (nextX + (PromptWidth + BalanceWidth + ClockWidth) * scale + 45 <= size.x)
                offset.x = nextX;
            else
            {
                offset.y = hiveCard.anchoredPosition.y - cardSize.y - 12;
                float heightLeft = size.y + offset.y - toolbar.sizeDelta.y * scale - 30;
                float promptScale = Mathf.Clamp(heightLeft / prompt.sizeDelta.y, .2f, scale);
                prompt.localScale = new Vector3(promptScale, promptScale, 1);
            }
        }
        prompt.anchoredPosition = offset;
    }

    private void RefreshClock()
    {
        int minute = clock.MinutesOfDay;
        clockFace.text = $"День {clock.DayNumber} · {minute / 60:00}:{minute % 60:00}";
        clockPhase.text = clock.IsNight ? "Ночь · пора спать" : clock.RestSpeed == 2f ? "На лавочке · ×2" : "Светлое время";
    }

    private void RefreshBuildMenu()
    {
        var expansion = tutorial.Expansion;
        bool open = expansion.IsOpen;
        buildToggle.color = open ? Tomato : Paper;
        buildToggleFrame.sprite = WorkshopSkin.ButtonFrame(open);
        buildToggleText.color = open ? Color.white : Headline;
        buildToggleText.text = open ? "Закрыть стройку" : "Строительство";
        if (!buildPanel.gameObject.activeSelf) return;

        int displayed = 0;
        var products = tutorial.Market.Products;
        for (int i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var row = buildRows[i];
            row.gameObject.SetActive(product.InStock > 0);
            if (product.InStock <= 0) continue;
            row.rectTransform.anchoredPosition = new Vector2(18, -91 - displayed++ * 36);
            row.color = expansion.Selection == product ? Selected : Paper;
            buildAmounts[i].text = $"×{product.InStock}";
        }

        float toolY = 88 + displayed * 36;
        buildPanel.sizeDelta = new Vector2(buildPanel.sizeDelta.x, toolY + 51);
        ((RectTransform)moveToggle.transform).anchoredPosition = new Vector2(18, -toolY);
        ((RectTransform)removalToggle.transform).anchoredPosition = new Vector2(69, -toolY);
        ((Image)removalToggle.targetGraphic).color = expansion.IsRemoving ? new Color32(134, 44, 29, 255) : Tomato;
        ((Image)moveToggle.targetGraphic).color = expansion.IsMoving ? new Color32(46, 82, 62, 255) : new Color32(84, 113, 88, 255);
        buildHint.text = expansion.IsMoving ? (tutorial.PreviewingMove ? "Выбери свободную клетку." : "Выбери объект для переноса.")
            : expansion.IsRemoving ? "Щёлкни по объекту на участке."
            : tutorial.Market.HasUnreadLargeOrder ? "Пришёл большой заказ. Загляни на компьютер."
            : displayed == 0 ? "Купи предметы в магазине на компьютере."
            : "Выбери купленный предмет или семена.";
    }

    public void HandleMouseDown(Vector2 cursor)
    {
        if (RemovalDialogOpen)
        {
            HandleRemovalDialogClick(cursor);
            return;
        }
        if (workbench.gameObject.activeInHierarchy)
        {
            foreach (var button in workbenchButtons)
            {
                if (!button.interactable || !Contains((RectTransform)button.transform, cursor)) continue;
                button.onClick.Invoke();
                break;
            }
            return;
        }
        if (warehouse.gameObject.activeInHierarchy)
        {
            if (Contains(warehouseClose, cursor)) CloseWarehouse();
            else if (openWorkbench.interactable && Contains((RectTransform)openWorkbench.transform, cursor))
                OpenWorkbench();
            return;
        }
        if (choice.gameObject.activeInHierarchy)
        {
            for (int i = 0; i < choiceFaces.Length; i++)
            {
                if (!Contains(choiceFaces[i].rectTransform, cursor)) continue;
                tutorial.Choose(choices[i].Bed);
                return;
            }
        }
        if (Contains(buildToggle.rectTransform, cursor))
        {
            tutorial.ToggleBuildMenu();
            return;
        }
        if (Contains((RectTransform)moveToggle.transform, cursor))
        {
            tutorial.Expansion.ToggleMove();
            return;
        }
        if (Contains((RectTransform)removalToggle.transform, cursor))
        {
            tutorial.Expansion.ToggleRemoval();
            return;
        }
        var products = tutorial.Market.Products;
        for (int i = 0; i < buildRows.Length; i++)
            if (Contains(buildRows[i].rectTransform, cursor))
            {
                tutorial.Expansion.Select(products[i]);
                return;
            }
    }

    public bool ContainsHud(Vector2 cursor) =>
        SessionBlocksInput || RemovalDialogOpen || zoomDragging || (zoomPanel != null && Contains(zoomPanel, cursor)) || Contains(menuToggle, cursor) || closedModalFrame == Time.frameCount ||
        workbench.gameObject.activeInHierarchy ||
        warehouse.gameObject.activeInHierarchy || Contains(carryPanel, cursor) ||
        Contains(prompt, cursor) || Contains(toolbar, cursor) || Contains(balance, cursor) || Contains(choice, cursor) ||
        Contains(buildToggle.rectTransform, cursor) || Contains(buildPanel, cursor) || Contains(clockPanel, cursor);

    private bool Contains(RectTransform rect, Vector2 cursor) =>
        rect != null && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, cursor,
            targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera);

    public void Dispose()
    {
        ReleaseSessionPause();
        if (sessionLayer != null) Object.Destroy(sessionLayer.gameObject);
        workbenchPreview?.Dispose();
        if (root != null) Object.Destroy(root.gameObject);
        Object.Destroy(rounded.texture);
        Object.Destroy(rounded);
    }

    private RectTransform Panel(string name, Vector2 anchor, Vector2 pivot, Vector2 position, int width, int height)
    {
        var panel = Rect(root, name, anchor, pivot, position, new Vector2(width, height));
        WorkshopSkin.Sheet(Fill(Box(panel, "Тень", 2, 4, width, height), PanelShadow));
        WorkshopSkin.Sheet(Fill(Box(panel, "Рамка", 0, 0, width, height), Border, true));
        WorkshopSkin.Sheet(Fill(Box(panel, "Бумага", 1, 1, width - 2, height - 2), Paper));
        foreach (RectTransform layer in panel)
        {
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.sizeDelta -= panel.sizeDelta;
        }
        return panel;
    }

    private static float Fit(Vector2 available, Vector2 contents) =>
        Mathf.Clamp(Mathf.Min(available.x / contents.x, available.y / contents.y), .25f, 1);

    private static Color FlowerPaper(Color flower)
    {
        Color.RGBToHSV(flower, out float hue, out float saturation, out _);
        return Color.HSVToRGB(hue, Mathf.Clamp(saturation * .3f, .1f, .28f), .99f);
    }

    private static RectTransform Rect(RectTransform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 at, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = at;
        rect.sizeDelta = size;
        return rect;
    }

    private static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height) =>
        Rect(parent, name, Vector2.up, Vector2.up, new Vector2(x, -y), new Vector2(width, height));

    private static Image Fill(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static void Picture(RectTransform rect, string name, Color color)
    {
        var image = Fill(rect, color);
        image.sprite = Resources.Load<Sprite>(Art + name);
        image.preserveAspect = true;
        image.enabled = image.sprite != null;
    }

    private void Rounded(Image image)
    {
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
    }

    private static Button AddButton(Image face, Color? hoverAccent = null)
    {
        WorkshopSkin.Button(face);
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        button.transition = Selectable.Transition.None;
        WorkshopButtonFeedback.Attach(face, hoverAccent ?? Tomato, button);
        return button;
    }

    private static Sprite MakeToolCorners()
    {
        const int size = 14;
        const float radius = 4f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Скругления кнопок мастерской",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius));
            float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));
            float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Center, 100, 0,
            SpriteMeshType.FullRect, Vector4.one * (radius + 1f));
    }

    private TextMeshProUGUI Heading(RectTransform parent, string value, int x, int y, int width, int height)
    {
        var label = Text(parent, value, x, y, width, height, 26, Headline, headingFont == null);
        if (headingFont != null) label.font = headingFont;
        return label;
    }

    private static TextMeshProUGUI Text(RectTransform parent, string value, int x, int y, int width, int height,
        int size, Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        var label = Box(parent, "Текст", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }
}
