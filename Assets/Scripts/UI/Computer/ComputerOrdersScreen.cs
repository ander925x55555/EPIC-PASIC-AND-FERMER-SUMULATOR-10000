using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ComputerOrdersScreen : MonoBehaviour, IInteractable
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private HouseAccess house;
    [SerializeField] private DachaTutorial tutorial;
    [SerializeField] private DachaClock clock;
    [SerializeField] private PlayerMove player;
    [SerializeField] private FlowerBed[] orderFlowers = new FlowerBed[0];

    private const float Width = 668;
    private const float Height = 470;
    private const float ContentWidth = Width - 48;
    private const float ContentHeight = 330;
    private const int MaxOrderRows = 7;
    private const int RowHeight = 33;
    private const int OrderListTop = 36;
    private const int FeaturedOrderHeight = 38;

    private static readonly Color Navy = new Color32(27, 42, 48, 255);
    private static readonly Color Line = new Color32(55, 72, 74, 255);
    private static readonly Color OrderPaper = new Color32(38, 56, 59, 255);
    private static readonly Color OrderButton = new Color32(125, 66, 44, 255);
    private static readonly Color White = new Color32(249, 251, 255, 255);
    private static readonly Color Muted = new Color32(182, 197, 219, 255);
    private static readonly Color ActiveTab = new Color32(222, 165, 90, 255);
    private static readonly Color Reward = new Color32(241, 198, 132, 255);
    private static readonly Color PriceUp = new Color32(120, 220, 130, 255);
    private static readonly Color PriceDown = new Color32(230, 130, 120, 255);
    private static readonly Color TimerColor = new Color32(255, 200, 120, 255);

    private static ComputerOrdersScreen activeScreen;
    private static int lastCloseFrame = -1;
    public static bool BlocksGameInput => activeScreen != null || lastCloseFrame == Time.frameCount;

    private sealed class OrderRow
    {
        public RectTransform Root;
        public DachaMarket.Order Order;
        public TextMeshProUGUI Name, Stock, Reward, ActionText;
        public Button Action;
    }

    private sealed class SaleRow
    {
        public FlowerBed Flower;
        public TextMeshProUGUI Stock, Price;
        public Button Action;
    }

    private sealed class ShopRow
    {
        public TextMeshProUGUI Owned;
        public Button Action;
    }

    private sealed class UpgradeRow
    {
        public TextMeshProUGUI Name, Level, Price, Description, ActionText;
        public Button Action;
    }

    private enum Page { Orders, Shop, Honey, Upgrades }

    private readonly List<Button> buttons = new List<Button>();
    private RectTransform overlay, panel, orders, shop, honey, upgrades;
    private RectTransform introOrders, repeatOrders, ordinaryList, largeOrderArea, firstStageResult;
    private Image ordersUnderline, shopUnderline, honeyUnderline, upgradesUnderline;
    private RectTransform honeyTab, upgradesTab;
    private TextMeshProUGUI ordersTabText, shopTabText, honeyTabText, upgradesTabText;
    private TextMeshProUGUI wallet, orderNote, shopNote, stageNote, honeyNote, upgradesNote, emptyOrdersNote;
    private OrderRow firstOrder, largeOrder;
    private OrderRow[] ordinaryOrders;
    private SaleRow[] combRows, jarRows;
    private ShopRow[] products;
    private UpgradeRow[] upgradeRows;
    private TMP_FontAsset font;
    private GameObject visitor;
    private string lastDelivery;
    private string lastSale;
    private int lastVersion = -1;

    public bool CanInteract(GameObject interactor) =>
        isActiveAndEnabled && canvas != null && interactor != null && house != null &&
        house.IsInside(interactor.transform.position);

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        if (activeScreen == this) { Close(); return; }
        if (activeScreen != null) activeScreen.Close();
        if (overlay == null) BuildScreen();

        visitor = interactor;
        activeScreen = this;
        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        panel.gameObject.SetActive(true);
        firstStageResult?.gameObject.SetActive(false);

        TickClock();
        ShowPage(Page.Orders);
        Refresh();
        FitToScreen();
        UISoundPlayer.Play(UISoundCue.Open);
    }

    private void Update()
    {
        if (activeScreen != this) return;
        if (!CanInteract(visitor) || Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        FitToScreen();

        TickClock();
        if (tutorial != null && tutorial.Market.Version != lastVersion)
        {
            lastVersion = tutorial.Market.Version;
            Refresh();
        }

        if (!Input.GetMouseButtonDown(0) || (EventSystem.current != null && EventSystem.current.isActiveAndEnabled))
            return;
        var cursor = Input.mousePosition;
        var viewCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        foreach (var button in buttons)
        {
            if (!button.isActiveAndEnabled || !button.interactable ||
                !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform, cursor, viewCamera))
                continue;
            button.onClick.Invoke();
            return;
        }
    }

    private void TickClock()
    {
        if (tutorial == null) return;
        if (clock == null) clock = FindFirstObjectByType<DachaClock>();
        if (clock == null) return;

        tutorial.Market.EnsureFreshOrders(clock.MinutesOfDay);
    }

    private void Close()
    {
        if (activeScreen == this) UISoundPlayer.Play(UISoundCue.Close);
        if (activeScreen == this) { activeScreen = null; lastCloseFrame = Time.frameCount; }
        visitor = null;
        if (overlay != null) overlay.gameObject.SetActive(false);
    }

    private void OnDisable() => Close();
    private void OnDestroy() { if (overlay != null) Destroy(overlay.gameObject); }

    private void FitToScreen()
    {
        var size = ((RectTransform)canvas.transform).rect.size;
        float scale = Mathf.Min(1, Mathf.Min((size.x - 28) / Width, (size.y - 24) / Height));
        panel.localScale = Vector3.one * Mathf.Max(.1f, scale);
        if (firstStageResult != null)
        {
            var dim = firstStageResult.sizeDelta;
            float rs = Mathf.Min(1, Mathf.Min((size.x - 28) / dim.x, (size.y - 24) / dim.y));
            firstStageResult.localScale = Vector3.one * Mathf.Max(.1f, rs);
        }
    }

    public void ForceRefreshOrders() => tutorial?.Market.RefreshAllOrders();

    // ── Сборка UI ─────────────────────────────────────────────────────────
    private void BuildScreen()
    {
        font = TMP_Settings.defaultFontAsset;
        overlay = NewRect("Компьютер · интерфейс", canvas.transform);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        AddImage(overlay, new Color32(8, 15, 29, 153)).raycastTarget = true;

        panel = NewRect("Экран компьютера", overlay);
        panel.sizeDelta = new Vector2(Width, Height);
        WorkshopSkin.Sheet(AddImage(Box(panel, "Тень", 3, 5, Width, Height), new Color32(3, 8, 17, 125)));
        WorkshopSkin.Sheet(AddImage(Box(panel, "Рамка", 0, 0, Width, Height), Line));
        WorkshopSkin.Sheet(AddImage(Box(panel, "Фон", 1, 1, Width - 2, Height - 2), Navy));

        Caption(panel, "Компьютер пасеки", 24, 14, 400, 33, 21, White, true);
        if (tutorial != null)
            wallet = Caption(panel, "", 416, 14, 171, 33, 15, Reward, true, TextAlignmentOptions.Right);
        var close = Box(panel, "Закрыть", Width - 58, 13, 34, 34);
        ButtonFor(close, AddImage(close, new Color32(37, 55, 80, 255))).onClick.AddListener(Close);
        Caption(close, "×", 0, 0, 34, 32, 22, White, true, TextAlignmentOptions.Center);

        AddImage(Box(panel, "Разделитель вкладок", 24, 98, ContentWidth, 1), Line);
        var ordersTab = Box(panel, "Вкладка заказов", 24, 61, 98, 38);
        var shopTab = Box(panel, "Вкладка магазина", 134, 61, 98, 38);
        var honeyTabRect = Box(panel, "Вкладка мёда", 244, 61, 98, 38);
        upgradesTab = Box(panel, "Вкладка прокачек", 354, 61, 98, 38);
        honeyTab = honeyTabRect;

        ordersTabText = Caption(ordersTab, "Заказы", 0, 0, 98, 35, 15, White, true, TextAlignmentOptions.Center);
        shopTabText = Caption(shopTab, "Магазин", 0, 0, 98, 35, 15, White, true, TextAlignmentOptions.Center);
        honeyTabText = Caption(honeyTabRect, "Мёд", 0, 0, 98, 35, 15, Muted, true, TextAlignmentOptions.Center);
        upgradesTabText = Caption(upgradesTab, "Прокачки", 0, 0, 98, 35, 15, Muted, true, TextAlignmentOptions.Center);

        ordersUnderline = AddImage(Box(ordersTab, "Подчёркивание", 0, 36, 98, 2), ActiveTab);
        shopUnderline = AddImage(Box(shopTab, "Подчёркивание", 0, 36, 98, 2), ActiveTab);
        honeyUnderline = AddImage(Box(honeyTabRect, "Подчёркивание", 0, 36, 98, 2), ActiveTab);
        upgradesUnderline = AddImage(Box(upgradesTab, "Подчёркивание", 0, 36, 98, 2), ActiveTab);

        ButtonFor(ordersTab, AddImage(ordersTab, Color.clear)).onClick.AddListener(() => ShowPage(Page.Orders));
        ButtonFor(shopTab, AddImage(shopTab, Color.clear)).onClick.AddListener(() => ShowPage(Page.Shop));
        ButtonFor(honeyTabRect, AddImage(honeyTabRect, Color.clear)).onClick.AddListener(() => ShowPage(Page.Honey));
        ButtonFor(upgradesTab, AddImage(upgradesTab, Color.clear)).onClick.AddListener(() => ShowPage(Page.Upgrades));

        orders = Box(panel, "Заказы", 24, 114, ContentWidth, ContentHeight);
        shop = Box(panel, "Магазин", 24, 114, ContentWidth, ContentHeight);
        honey = Box(panel, "Продажа мёда и сот", 24, 114, ContentWidth, ContentHeight);
        upgrades = Box(panel, "Прокачки", 24, 114, ContentWidth, ContentHeight);

        Caption(orders, "Заказ", 17, 0, 232, 30, 14, Muted);
        Caption(orders, "Наличие", 238, 0, 145, 30, 14, Muted, false, TextAlignmentOptions.Center);
        Caption(orders, "Награда", 392, 0, 92, 30, 14, Muted, false, TextAlignmentOptions.Right);
        AddImage(Box(orders, "Разделитель", 0, 30, ContentWidth, 1), Line);

        repeatOrders = Box(orders, "Обычные заказы", 0, OrderListTop, ContentWidth, MaxOrderRows * RowHeight);

        if (tutorial != null)
        {
            introOrders = Box(orders, "Учебный заказ", 0, OrderListTop, ContentWidth, 49);
            firstOrder = AddOrder(introOrders, "Первый заказ", 0, SubmitFirstOrder);
            BuildMarketPages();
            BuildHoneySales();
            BuildUpgradesPage();
            BuildFirstStageResult();
        }
        else
        {
            ordinaryOrders = new OrderRow[orderFlowers.Length];
            for (int i = 0; i < orderFlowers.Length; i++)
                ordinaryOrders[i] = AddOrder(repeatOrders, $"Соты · {orderFlowers[i].FlowerName}", i, null);
            Caption(shop, "Магазин семян появится позже.", 10, 9, 580, 32, 16, White);
        }

        emptyOrdersNote = Caption(orders, "", 10, 60, ContentWidth - 20, 60, 16, TimerColor, true,
            TextAlignmentOptions.Center);
        emptyOrdersNote.textWrappingMode = TextWrappingModes.Normal;

        orderNote = Caption(orders, "", 10, 244, ContentWidth - 20, 24, 14, Muted);
        orderNote.textWrappingMode = TextWrappingModes.Normal;
    }

    // ── Вкладка «Мёд» ─────────────────────────────────────────────────────
    private void BuildHoneySales()
    {
        var flowers = tutorial.Market.SaleableFlowers;
        int n = flowers.Count;

        Caption(honey, "Соты · на складе сарая", 10, 0, 220, 18, 14, White, true);
        Caption(honey, "Шт.", 238, 0, 145, 18, 13, Muted, false, TextAlignmentOptions.Center);
        Caption(honey, "Цена", 392, 0, 110, 18, 13, Muted, false, TextAlignmentOptions.Right);
        AddImage(Box(honey, "Разделитель сот", 0, 19, ContentWidth, 1), Line);

        combRows = new SaleRow[n];
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            combRows[i] = AddSaleRow(honey, flowers[idx], 20 + i * 24, () => SellComb(flowers[idx]));
        }

        int jarY = 20 + n * 24 + 4;
        Caption(honey, "Банки · на полке сарая", 10, jarY, 220, 18, 14, White, true);
        Caption(honey, "Шт.", 238, jarY, 145, 18, 13, Muted, false, TextAlignmentOptions.Center);
        Caption(honey, "Цена", 392, jarY, 110, 18, 13, Muted, false, TextAlignmentOptions.Right);
        AddImage(Box(honey, "Разделитель банок", 0, jarY + 19, ContentWidth, 1), Line);

        jarRows = new SaleRow[n];
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            jarRows[i] = AddSaleRow(honey, flowers[idx], jarY + 20 + i * 24, () => SellJar(flowers[idx]));
        }

        honeyNote = Caption(honey, "", 10, jarY + 20 + n * 24 + 4, ContentWidth - 20, 22, 14, Muted);
    }

    private SaleRow AddSaleRow(RectTransform parent, FlowerBed flower, float y, UnityEngine.Events.UnityAction sell)
    {
        var row = Box(parent, flower.FlowerName, 0, y, ContentWidth, 24);
        AddImage(Box(row, "Разделитель", 0, 23, ContentWidth, 1), Line);

        Caption(row, flower.FlowerName, 10, 0, 220, 24, 15, White, true);
        var stock = Caption(row, "", 238, 0, 145, 24, 14, Muted, false, TextAlignmentOptions.Center);
        var price = Caption(row, "", 392, 0, 110, 24, 14, Reward, true, TextAlignmentOptions.Right);

        var rect = Box(row, "Продать", 509, 1, 99, 22);
        var button = ButtonFor(rect, AddImage(rect, OrderButton));
        WorkshopSkin.HoneyFrame(rect, hoverOnly: true, pale: true);
        var colors = button.colors;
        colors.disabledColor = new Color32(126, 135, 149, 175);
        button.colors = colors;
        button.onClick.AddListener(sell);
        Caption(rect, "Продать", 0, 0, 99, 22, 13, White, true, TextAlignmentOptions.Center);

        return new SaleRow { Flower = flower, Stock = stock, Price = price, Action = button };
    }

    // ── Вкладка «Заказы» ──────────────────────────────────────────────────
    private void BuildMarketPages()
    {
        var market = tutorial.Market;
        stageNote = Caption(orders, "", 10, 240, ContentWidth - 20, 22, 15, Reward);

        largeOrderArea = Box(repeatOrders, "Первый этап", 0, 0, ContentWidth, FeaturedOrderHeight);
        WorkshopSkin.Sheet(AddImage(largeOrderArea, new Color32(68, 59, 43, 255)));
        largeOrder = AddOrder(largeOrderArea, "Большой заказ", 0, SubmitLargeOrder);

        ordinaryList = Box(repeatOrders, "Список заказов", 0, 0, ContentWidth, MaxOrderRows * RowHeight);
        ordinaryOrders = new OrderRow[MaxOrderRows];
        for (int i = 0; i < MaxOrderRows; i++)
        {
            int idx = i;
            ordinaryOrders[i] = AddOrder(ordinaryList, "", i, () => SubmitAt(idx));
        }

        shopNote = Caption(shop, "", 10, 0, 598, 32, 15, Muted);
        products = new ShopRow[market.Products.Count];
        for (int i = 0; i < market.Products.Count; i++)
        {
            var product = market.Products[i];
            var row = Box(shop, product.Name, 0, 38 + i * 38, ContentWidth, 38);
            if (product.Flowers != null)
            {
                Caption(row, product.Name, 10, 0, 242, 20, 15, White);
                Caption(row, "3 полива · раз в 20 сек.", 10, 20, 242, 15, 12, Muted);
            }
            else
                Caption(row, product.Name, 10, 0, 250, 37, 16, White);
            var owned = Caption(row, "", 254, 0, 119, 37, 14, Muted, false, TextAlignmentOptions.Center);
            Caption(row, $"{product.Price} мон.", 392, 0, 92, 37, 15, Reward, true, TextAlignmentOptions.Right);
            var buy = AddAction(row, "Купить", 509, 4, 99, () => Buy(product));
            products[i] = new ShopRow { Owned = owned, Action = buy };
            AddImage(Box(row, "Разделитель", 0, 37, ContentWidth, 1), Line);
        }
    }

    // ── Вкладка «Прокачки» ────────────────────────────────────────────────
    private void BuildUpgradesPage()
    {
        Caption(upgrades, "Название", 10, 0, 280, 24, 14, Muted);
        Caption(upgrades, "Уровень", 290, 0, 90, 24, 14, Muted);
        Caption(upgrades, "Цена", 388, 0, 100, 24, 14, Muted, false, TextAlignmentOptions.Right);
        AddImage(Box(upgrades, "Разделитель", 0, 24, ContentWidth, 1), Line);

        var list = tutorial.Market.Upgrades;
        upgradeRows = new UpgradeRow[list.Count];
        for (int i = 0; i < list.Count; i++)
        {
            var upgrade = list[i];
            const int rowHeight = 52;
            int y = 30 + i * rowHeight;
            var row = Box(upgrades, upgrade.Name, 0, y, ContentWidth, rowHeight);
            AddImage(Box(row, "Разделитель", 0, rowHeight - 1, ContentWidth, 1), Line);

            var name = Caption(row, upgrade.Name, 10, 0, 280, 26, 16, White, true);
            var level = Caption(row, "", 290, 0, 90, 26, 14, White, false, TextAlignmentOptions.Left);
            var price = Caption(row, "", 388, 0, 100, 26, 14, Reward, true, TextAlignmentOptions.Right);
            var desc = Caption(row, upgrade.Description, 10, 26, 480, 20, 12, Muted);

            var rect = Box(row, "Купить", 509, 3, 99, 24);
            var button = ButtonFor(rect, AddImage(rect, OrderButton));
            WorkshopSkin.HoneyFrame(rect, hoverOnly: true, pale: true);
            var colors = button.colors;
            colors.disabledColor = new Color32(126, 135, 149, 175);
            button.colors = colors;
            button.onClick.AddListener(() => BuyUpgrade(upgrade));
            var actionText = Caption(rect, "Купить", 0, 0, 99, 24, 13, White, true, TextAlignmentOptions.Center);

            upgradeRows[i] = new UpgradeRow
            {
                Name = name,
                Level = level,
                Price = price,
                Description = desc,
                Action = button,
                ActionText = actionText
            };
        }

        upgradesNote = Caption(upgrades, "", 10, 30 + list.Count * 52 + 4, ContentWidth - 20, 40, 13, Muted);
        upgradesNote.textWrappingMode = TextWrappingModes.Normal;
        upgradesNote.text = "Прокачки сохраняются навсегда. Тапочки ускоряют игрока на 10% за уровень.";
    }

    private void BuyUpgrade(DachaMarket.Upgrade upgrade)
    {
        if (activeScreen != this || tutorial == null) return;
        if (!tutorial.Market.TryBuyUpgrade(upgrade, player))
        {
            UISoundPlayer.Play(UISoundCue.Error); 
            return;
        }
        UISoundPlayer.Play(UISoundCue.Confirm); 
    }

    private void BuildFirstStageResult()
    {
        const int width = 432;
        const int height = 202;
        firstStageResult = NewRect("Первый этап пройден", overlay);
        firstStageResult.sizeDelta = new Vector2(width, height);
        AddImage(Box(firstStageResult, "Тень", 3, 4, width, height), WorkshopStyle.PanelShadow);
        AddImage(firstStageResult, WorkshopStyle.Border);
        AddImage(Box(firstStageResult, "Бумага", 1, 1, width - 2, height - 2), WorkshopStyle.Paper);
        AddImage(Box(firstStageResult, "Кромка", 1, 1, width - 2, 5), WorkshopStyle.Tomato);
        var title = Caption(firstStageResult, "Первый этап пройден", 20, 20, width - 40, 40, 27,
            WorkshopStyle.Headline, true, TextAlignmentOptions.Center);
        var headline = WorkshopStyle.LoadHeading();
        if (headline != null)
        {
            title.font = headline;
            title.fontStyle = FontStyles.Normal;
        }
        Caption(firstStageResult, "Большой заказ сдан.", 20, 67, width - 40, 27, 16,
            WorkshopStyle.Muted, false, TextAlignmentOptions.Center);
        Caption(firstStageResult, $"+{DachaMarket.LargeOrderReward} мон.", 20, 95, width - 40, 25, 17,
            WorkshopStyle.Headline, true, TextAlignmentOptions.Center);
        var next = Box(firstStageResult, "Продолжить", 130, 143, 172, 37);
        ButtonFor(next, AddImage(next, WorkshopStyle.Headline)).onClick.AddListener(Close);
        Caption(next, "Продолжить", 0, 0, 172, 37, 15, White, true, TextAlignmentOptions.Center);
        firstStageResult.gameObject.SetActive(false);
    }

    private OrderRow AddOrder(RectTransform parent, string name, int index, UnityEngine.Events.UnityAction submit,
        string actionName = "Сдать")
    {
        var rowRect = Box(parent, name, 0, index * RowHeight, ContentWidth, RowHeight);
        WorkshopSkin.Sheet(AddImage(Box(rowRect, "Карточка заказа", 3, 2, ContentWidth - 6, RowHeight - 4),
            parent == largeOrderArea ? new Color32(86, 66, 43, 255) : OrderPaper));

        var nameLabel = Caption(rowRect, name, 17, 0, 219, RowHeight, 13, White, true);
        nameLabel.textWrappingMode = TextWrappingModes.Normal;
        nameLabel.enableAutoSizing = true;
        nameLabel.fontSizeMin = 9;
        nameLabel.fontSizeMax = 13;
        nameLabel.verticalAlignment = VerticalAlignmentOptions.Middle;

        var actionRect = Box(rowRect, actionName, 509, 4, 99, RowHeight - 8);
        var buttonImage = AddImage(actionRect, OrderButton);
        var button = ButtonFor(actionRect, buttonImage);
        WorkshopSkin.HoneyFrame(actionRect, hoverOnly: true, pale: true);
        var colors = button.colors;
        colors.disabledColor = new Color32(126, 135, 149, 175);
        button.colors = colors;
        if (submit != null) button.onClick.AddListener(submit);
        var actionText = Caption(actionRect, actionName, 0, 0, 99, RowHeight - 8, 12, White, true, TextAlignmentOptions.Center);

        return new OrderRow
        {
            Root = rowRect,
            Name = nameLabel,
            Stock = Caption(rowRect, "", 238, 0, 145, RowHeight, 13, White, false, TextAlignmentOptions.Center),
            Reward = Caption(rowRect, "", 392, 0, 92, RowHeight, 13, Reward, true, TextAlignmentOptions.Right),
            Action = button,
            ActionText = actionText
        };
    }

    private Button AddAction(RectTransform parent, string text, int x, int y, int width, UnityEngine.Events.UnityAction action)
    {
        var rect = Box(parent, text, x, y, width, 29);
        var button = ButtonFor(rect, AddImage(rect, OrderButton));
        WorkshopSkin.HoneyFrame(rect, hoverOnly: true, pale: true);
        var colors = button.colors;
        colors.disabledColor = new Color32(126, 135, 149, 175);
        button.colors = colors;
        button.interactable = action != null;
        if (action != null) button.onClick.AddListener(action);
        Caption(rect, text, 0, 0, width, 29, 14, White, true, TextAlignmentOptions.Center);
        return button;
    }

    // ── Обработчики ───────────────────────────────────────────────────────
    private void SubmitFirstOrder()
    {
        if (activeScreen != this || !tutorial.TryDeliver()) return;
        lastDelivery = $"Первый заказ выполнен · +{DachaTutorial.FirstOrderReward} мон.";
        Refresh();
        Close();
    }

    private void SubmitAt(int slot)
    {
        if (activeScreen != this || tutorial == null) return;
        if (slot < 0 || slot >= ordinaryOrders.Length) return;
        var row = ordinaryOrders[slot];
        if (row.Order == null || row.Order.Completed) return;
        Submit(row.Order);
    }

    private void Submit(DachaMarket.Order order)
    {
        if (activeScreen != this) return;
        int before = tutorial.Market.Coins;
        if (!tutorial.Market.TryDeliver(order))
        {
            UISoundPlayer.Play(UISoundCue.Error);
            return;
        }

        int reward = tutorial.Market.Coins - before;
        lastDelivery = $"Заказ выполнен · +{reward} мон.";

        UISoundPlayer.Play(UISoundCue.Confirm); 
        Refresh();
    }

    private void SubmitLargeOrder()
    {
        if (activeScreen != this || !tutorial.Market.TryDeliverLargeOrder()) return;
        panel.gameObject.SetActive(false);
        firstStageResult.gameObject.SetActive(true);
        lastDelivery = $"Большой заказ выполнен · +{DachaMarket.LargeOrderReward} мон.";
        Refresh();
    }

    private void SellComb(FlowerBed flowers)
    {
        if (activeScreen != this || flowers == null) return;
        var market = tutorial.Market;
        int price = market.CombSalePrice(flowers);
        if (!market.TrySellComb(flowers))
        {
            UISoundPlayer.Play(UISoundCue.Error);
            return;
        }
        lastSale = $"Сота · {flowers.FlowerName} · +{price} мон.";

        UISoundPlayer.Play(UISoundCue.Confirm);
        Refresh();
    }

    private void SellJar(FlowerBed flowers)
    {
        if (activeScreen != this || flowers == null) return;
        var market = tutorial.Market;
        int price = market.CombSalePrice(flowers);
        if (!market.TrySellComb(flowers))
        {
            UISoundPlayer.Play(UISoundCue.Error);
            return;
        }
        lastSale = $"Сота · {flowers.FlowerName} · +{price} мон.";

        UISoundPlayer.Play(UISoundCue.Confirm); 
        Refresh();
    }

    private void Buy(DachaMarket.Product product)
    {
        if (activeScreen != this) return;
        if (!tutorial.Market.TryBuy(product))
        {
            UISoundPlayer.Play(UISoundCue.Error); 
            return;
        }
        UISoundPlayer.Play(UISoundCue.Confirm); 
        Refresh();
    }

    // ── Форматирование ────────────────────────────────────────────────────
    private static string FormatTime(int minutes)
    {
        minutes = ((minutes % 1440) + 1440) % 1440;
        if (minutes < 60) return $"{minutes} мин.";
        int h = minutes / 60;
        int m = minutes % 60;
        return m == 0 ? $"{h} ч" : $"{h} ч {m:00} мин";
    }

    // ── Refresh ───────────────────────────────────────────────────────────
    private void Refresh()
    {
        if (tutorial == null)
        {
            var carry = visitor != null ? visitor.GetComponent<HoneycombCarry>() : null;
            for (int i = 0; i < ordinaryOrders.Length; i++)
            {
                ordinaryOrders[i].Stock.text = $"{carry?.CountFor(orderFlowers[i]) ?? 0} / 1";
                ordinaryOrders[i].Reward.text = $"{orderFlowers[i].JarPrice} мон.";
            }
            orderNote.text = "Сдача заказов пока недоступна.";
            return;
        }

        var market = tutorial.Market;
        lastVersion = market.Version;

        wallet.text = $"{market.Coins} мон.";
        introOrders?.gameObject.SetActive(!market.Unlocked);
        repeatOrders.gameObject.SetActive(market.Unlocked);
        stageNote?.gameObject.SetActive(market.Unlocked);
        honeyTab.gameObject.SetActive(market.Unlocked);
        upgradesTab.gameObject.SetActive(market.Unlocked);

        if (!market.Unlocked)
        {
            var choice = tutorial.ChosenFlower;
            firstOrder.Name.text = choice == null ? "Первый заказ" : $"Соты · {choice.FlowerName}";
            SetOrder(firstOrder, tutorial.OrderStock, DachaTutorial.FirstOrderAmount,
                DachaTutorial.FirstOrderReward, tutorial.CanDeliver);
            orderNote.text = tutorial.CanDeliver
                ? "Три соты на складе. Нажми «Сдать»."
                : "Отнеси три соты с первого улья в сарай.";
            if (emptyOrdersNote != null) emptyOrdersNote.text = "";
        }
        else
        {
            int visibleRows = RefreshOrderRows();

            int until = clock != null
                ? market.MinutesUntilRefresh(clock.MinutesOfDay)
                : 0;
            string timer = clock != null ? FormatTime(until) : "—";

            if (!market.HasPendingOrders)
            {
                orderNote.text = lastDelivery ?? "Все заказы сданы.";
                if (emptyOrdersNote != null)
                    emptyOrdersNote.text = $"Все заказы сданы.\nНовые появятся через {timer}";
            }
            else
            {
                orderNote.text = $"Обновление заказов через {timer}.";
                if (emptyOrdersNote != null) emptyOrdersNote.text = "";
            }

            RefreshFirstStage(market, visibleRows);
        }

        // ── Мёд ──
        if (combRows != null)
        {
            for (int i = 0; i < combRows.Length; i++)
            {
                var row = combRows[i];
                int stock = market.CombStock(row.Flower);
                row.Stock.text = stock.ToString();
                int price = market.CombSalePrice(row.Flower);
                float mod = market.CombPriceModifier(row.Flower);
                string arrow = mod > 1.001f ? "▲ " : mod < 0.999f ? "▼ " : "";
                row.Price.text = $"{arrow}{price} мон.";
                row.Price.color = mod > 1.001f ? PriceUp : mod < 0.999f ? PriceDown : Reward;
                row.Action.interactable = stock > 0;
            }
        }
        if (jarRows != null)
        {
            for (int i = 0; i < jarRows.Length; i++)
            {
                var row = jarRows[i];
                int stock = market.JarStock(row.Flower);
                row.Stock.text = stock.ToString();
                int price = market.JarSalePrice(row.Flower);
                float mod = market.JarPriceModifier(row.Flower);
                string arrow = mod > 1.001f ? "▲ " : mod < 0.999f ? "▼ " : "";
                row.Price.text = $"{arrow}{price} мон.";
                row.Price.color = mod > 1.001f ? PriceUp : mod < 0.999f ? PriceDown : Reward;
                row.Action.interactable = stock > 0;
            }
        }
        if (honeyNote != null)
            honeyNote.text = lastSale ?? "Продажа поштучно снижает цену проданного сорта и повышает цену наименее продаваемого.";

        // ── Прокачки ──
        if (upgradeRows != null)
        {
            var list = market.Upgrades;
            for (int i = 0; i < upgradeRows.Length && i < list.Count; i++)
            {
                var row = upgradeRows[i];
                var u = list[i];
                row.Level.text = $"Ур. {u.Level}/{u.MaxLevel}";
                if (u.IsMaxed)
                {
                    row.Price.text = "—";
                    row.ActionText.text = "Макс.";
                    row.Action.interactable = false;
                }
                else
                {
                    row.Price.text = $"{u.CurrentPrice} мон.";
                    row.ActionText.text = "Купить";
                    row.Action.interactable = market.CanBuyUpgrade(u);
                }

                if (u.Id == DachaMarket.UpgradeId.MaxOrders)
                    row.Description.text = $"Максимум заказов: {market.MaxOrders}";
                else if (u.Id == DachaMarket.UpgradeId.Slippers)
                    row.Description.text = $"+{u.Level * 10}% скорости игрока";
            }
        }

        // ── Магазин ──
        shopNote.text = market.Unlocked
            ? "Покупки появятся в меню «Строительство»."
            : "Магазин откроется после первого заказа.";
        for (int i = 0; i < products.Length; i++)
        {
            var product = market.Products[i];
            products[i].Owned.text = $"В стройке · {product.InStock}";
            products[i].Action.interactable = market.CanBuy(product);
        }
    }

    private int RefreshOrderRows()
    {
        var market = tutorial.Market;
        int visible = 0;
        for (int i = 0; i < market.Orders.Count && visible < ordinaryOrders.Length; i++)
        {
            var order = market.Orders[i];
            if (order.Completed) continue;

            var row = ordinaryOrders[visible];
            row.Order = order;
            row.Root.gameObject.SetActive(true);
            row.Name.text = order.Label;
            row.Stock.text = market.StockLabel(order);
            row.Reward.text = $"{order.Reward} мон.";
            row.ActionText.text = "Сдать";
            row.Action.interactable = market.CanDeliver(order);
            row.Name.color = White;
            row.Stock.color = White;
            visible++;
        }
        for (int i = visible; i < ordinaryOrders.Length; i++)
        {
            ordinaryOrders[i].Order = null;
            ordinaryOrders[i].Root.gameObject.SetActive(false);
        }
        return visible;
    }

    private void RefreshFirstStage(DachaMarket market, int visibleRows)
    {
        bool showOrder = market.HasLargeOrder || market.FirstStageComplete;
        int rowArea = visibleRows * RowHeight;
        int repeatHeight = rowArea + (showOrder ? FeaturedOrderHeight : 0);

        repeatOrders.sizeDelta = new Vector2(ContentWidth, repeatHeight);
        ordinaryList.anchoredPosition = new Vector2(0, showOrder ? -FeaturedOrderHeight : 0);
        ordinaryList.sizeDelta = new Vector2(ContentWidth, rowArea);
        largeOrderArea.gameObject.SetActive(showOrder);

        // Оставляем место для сообщения о пустом списке и нижних подписей даже при семи заказах.
        float notesY = Mathf.Max(224, OrderListTop + repeatHeight + 3);
        stageNote.rectTransform.anchoredPosition = new Vector2(10, -notesY);
        orderNote.rectTransform.anchoredPosition = new Vector2(10, -(notesY + 21));

        if (showOrder)
        {
            largeOrder.Name.text = market.FirstStageComplete ? "Большой заказ выполнен" : "Большой заказ";
            largeOrder.ActionText.text = market.FirstStageComplete ? "Сдано" : "Сдать";
            int amount = DachaMarket.LargeOrderAmount;
            int stock = market.FirstStageComplete ? amount : market.LargeOrderStock;
            SetOrder(largeOrder, stock, amount, DachaMarket.LargeOrderReward,
                market.HasLargeOrder && stock >= amount);
        }

        stageNote.text = market.FirstStageComplete ? "Первый этап пройден."
            : market.HasLargeOrder ? "Для большого заказа подойдут соты любых видов."
            : $"Первый этап · Засажено клумб {market.PlantedBeds}/{DachaMarket.FirstStageBedTarget}";
    }

    private static void SetOrder(OrderRow row, int stock, int amount, int reward, bool ready)
    {
        row.Stock.text = $"{stock} / {amount}";
        row.Reward.text = $"{reward} мон.";
        row.Action.interactable = ready;
    }

    private void ShowPage(Page page)
    {
        if (page == Page.Orders && tutorial != null) tutorial.Market.ReadLargeOrder();
        orders.gameObject.SetActive(page == Page.Orders);
        shop.gameObject.SetActive(page == Page.Shop);
        honey.gameObject.SetActive(page == Page.Honey);
        upgrades.gameObject.SetActive(page == Page.Upgrades);

        ordersUnderline.enabled = page == Page.Orders;
        shopUnderline.enabled = page == Page.Shop;
        honeyUnderline.enabled = page == Page.Honey;
        upgradesUnderline.enabled = page == Page.Upgrades;

        ordersTabText.color = page == Page.Orders ? White : Muted;
        shopTabText.color = page == Page.Shop ? White : Muted;
        honeyTabText.color = page == Page.Honey ? White : Muted;
        upgradesTabText.color = page == Page.Upgrades ? White : Muted;
    }

    // ── Утилиты UI ────────────────────────────────────────────────────────
    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height)
    {
        var rect = NewRect(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Button ButtonFor(RectTransform rect, Image image)
    {
        WorkshopSkin.Button(image);
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var accent = image.color == WorkshopStyle.Headline ? Reward : ActiveTab;
        WorkshopButtonFeedback.Attach(image, accent, button);
        buttons.Add(button);
        return button;
    }

    private TextMeshProUGUI Caption(RectTransform parent, string text, float x, float y, float width, float height,
        int size, Color color, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var label = Box(parent, text, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        return label;
    }
}