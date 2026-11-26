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
    [SerializeField] private FlowerBed[] orderFlowers = new FlowerBed[0];

    private const float Width = 668;
    private const float Height = 408;
    private const float ContentWidth = Width - 48;

    private static readonly Color Navy = new Color32(20, 35, 57, 255);
    private static readonly Color Line = new Color32(54, 74, 102, 255);
    private static readonly Color White = new Color32(249, 251, 255, 255);
    private static readonly Color Muted = new Color32(182, 197, 219, 255);
    private static readonly Color ActiveTab = new Color32(138, 180, 233, 255);
    private static readonly Color Reward = new Color32(241, 198, 132, 255);

    private static ComputerOrdersScreen activeScreen;
    private static int lastCloseFrame = -1;
    public static bool BlocksGameInput => activeScreen != null || lastCloseFrame == Time.frameCount;

    private sealed class OrderRow
    {
        public TextMeshProUGUI Name, Stock, Reward;
        public Button Action;
    }

    private sealed class ShopRow
    {
        public TextMeshProUGUI Owned;
        public Button Action;
    }

    private enum Page { Orders, Shop, Honey }

    private readonly List<Button> buttons = new List<Button>();
    private RectTransform overlay, panel, orders, shop, introOrders, repeatOrders;
    private RectTransform ordinaryList, largeOrderArea, firstStageResult;
    private Image ordersUnderline, shopUnderline, honeyUnderline;
    private RectTransform honey, honeyTab;
    private TextMeshProUGUI ordersTabText, shopTabText, honeyTabText, wallet, orderNote, shopNote, stageNote, honeyNote;
    private OrderRow firstOrder, largeOrder;
    private OrderRow[] ordinaryOrders;
    private OrderRow[] jarRows;
    private ShopRow[] products;
    private TMP_FontAsset font;
    private GameObject visitor;
    private string lastDelivery;
    private string lastJarSale;

    public bool CanInteract(GameObject interactor) =>
        isActiveAndEnabled && canvas != null && interactor != null && house != null &&
        house.IsInside(interactor.transform.position);

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor)) return;
        if (activeScreen == this)
        {
            Close();
            return;
        }
        if (activeScreen != null) activeScreen.Close();
        if (overlay == null) BuildScreen();

        visitor = interactor;
        activeScreen = this;
        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        panel.gameObject.SetActive(true);
        firstStageResult?.gameObject.SetActive(false);
        ShowPage(Page.Orders);
        Refresh();
        FitToScreen();
    }

    private void Update()
    {
        if (activeScreen != this) return;
        if (!CanInteract(visitor) || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }
        FitToScreen();

        // В старых сценах EventSystem может быть выключен. Обрабатываем клик одним способом.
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

    private void Close()
    {
        if (activeScreen == this)
        {
            activeScreen = null;
            lastCloseFrame = Time.frameCount;
        }
        visitor = null;
        if (overlay != null) overlay.gameObject.SetActive(false);
    }

    private void OnDisable() => Close();

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay.gameObject);
    }

    private void FitToScreen()
    {
        var size = ((RectTransform)canvas.transform).rect.size;
        float scale = Mathf.Min(1, Mathf.Min((size.x - 28) / Width, (size.y - 24) / Height));
        panel.localScale = Vector3.one * Mathf.Max(.1f, scale);
        if (firstStageResult != null)
        {
            var dimensions = firstStageResult.sizeDelta;
            float resultScale = Mathf.Min(1, Mathf.Min((size.x - 28) / dimensions.x, (size.y - 24) / dimensions.y));
            firstStageResult.localScale = Vector3.one * Mathf.Max(.1f, resultScale);
        }
    }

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
        AddImage(Box(panel, "Тень", 3, 5, Width, Height), new Color32(3, 8, 17, 125));
        AddImage(Box(panel, "Рамка", 0, 0, Width, Height), Line);
        AddImage(Box(panel, "Фон", 1, 1, Width - 2, Height - 2), Navy);

        Caption(panel, "Компьютер пасеки", 24, 14, 400, 33, 21, White, true);
        if (tutorial != null)
            wallet = Caption(panel, "", 416, 14, 171, 33, 15, Reward, true, TextAlignmentOptions.Right);
        var close = Box(panel, "Закрыть", Width - 58, 13, 34, 34);
        ButtonFor(close, AddImage(close, new Color32(37, 55, 80, 255))).onClick.AddListener(Close);
        Caption(close, "×", 0, 0, 34, 32, 22, White, true, TextAlignmentOptions.Center);

        AddImage(Box(panel, "Разделитель вкладок", 24, 98, ContentWidth, 1), Line);
        var ordersTab = Box(panel, "Вкладка заказов", 24, 61, 98, 38);
        var shopTab = Box(panel, "Вкладка магазина", 134, 61, 98, 38);
        ordersTabText = Caption(ordersTab, "Заказы", 0, 0, 98, 35, 15, White, true, TextAlignmentOptions.Center);
        shopTabText = Caption(shopTab, "Магазин", 0, 0, 98, 35, 15, White, true, TextAlignmentOptions.Center);
        ordersUnderline = AddImage(Box(ordersTab, "Активная вкладка", 0, 36, 98, 2), ActiveTab);
        shopUnderline = AddImage(Box(shopTab, "Активная вкладка", 0, 36, 98, 2), ActiveTab);
        ButtonFor(ordersTab, AddImage(ordersTab, Color.clear)).onClick.AddListener(() => ShowPage(Page.Orders));
        ButtonFor(shopTab, AddImage(shopTab, Color.clear)).onClick.AddListener(() => ShowPage(Page.Shop));

        orders = Box(panel, "Заказы", 24, 114, ContentWidth, 270);
        shop = Box(panel, "Магазин", 24, 114, ContentWidth, 270);
        Caption(orders, "Заказ", 10, 0, 232, 30, 14, Muted);
        Caption(orders, "На складе / нужно", 238, 0, 145, 30, 14, Muted, false, TextAlignmentOptions.Center);
        Caption(orders, "Награда", 392, 0, 92, 30, 14, Muted, false, TextAlignmentOptions.Right);
        AddImage(Box(orders, "Разделитель", 0, 30, ContentWidth, 1), Line);

        repeatOrders = Box(orders, "Обычные заказы", 0, 31, ContentWidth, 145);
        if (tutorial != null)
        {
            introOrders = Box(orders, "Учебный заказ", 0, 31, ContentWidth, 49);
            firstOrder = AddOrder(introOrders, "Первый заказ", 0, SubmitFirstOrder);
            BuildMarketPages();
            BuildHoneySales();
            BuildFirstStageResult();
        }
        else
        {
            ordinaryOrders = new OrderRow[orderFlowers.Length];
            for (int i = 0; i < orderFlowers.Length; i++)
                ordinaryOrders[i] = AddOrder(repeatOrders, $"Соты · {orderFlowers[i].FlowerName}", i, null);
            Caption(shop, "Магазин семян появится позже.", 10, 9, 580, 32, 16, White);
        }
        orderNote = Caption(orders, "", 10, 191, 598, 35, 15, Muted);
    }

    private void BuildHoneySales()
    {
        honeyTab = Box(panel, "Вкладка мёда", 244, 61, 98, 38);
        honeyTabText = Caption(honeyTab, "Мёд", 0, 0, 98, 35, 15, Muted, true, TextAlignmentOptions.Center);
        honeyUnderline = AddImage(Box(honeyTab, "Активная вкладка", 0, 36, 98, 2), ActiveTab);
        ButtonFor(honeyTab, AddImage(honeyTab, Color.clear)).onClick.AddListener(() => ShowPage(Page.Honey));
        honey = Box(panel, "Продажа мёда", 24, 114, ContentWidth, 270);
        Caption(honey, "Сорт мёда", 10, 0, 226, 30, 14, Muted);
        Caption(honey, "Банок на полке", 238, 0, 145, 30, 14, Muted, false, TextAlignmentOptions.Center);
        Caption(honey, "За банку", 392, 0, 92, 30, 14, Muted, false, TextAlignmentOptions.Right);
        AddImage(Box(honey, "Разделитель", 0, 30, ContentWidth, 1), Line);
        var list = Box(honey, "Банки по сортам", 0, 31, ContentWidth, 145);
        var orders = tutorial.Market.Orders;
        jarRows = new OrderRow[orders.Count];
        for (int i = 0; i < orders.Count; i++)
        {
            var flowers = orders[i].Flowers;
            jarRows[i] = AddOrder(list, flowers.HoneyName, i, () => SellJar(flowers), "Продать");
        }
        honeyNote = Caption(honey, "", 10, 187, 598, 42, 15, Muted);
    }

    private void BuildMarketPages()
    {
        var market = tutorial.Market;
        stageNote = Caption(orders, "", 10, 176, 598, 25, 15, Reward);
        largeOrderArea = Box(repeatOrders, "Первый этап", 0, 0, ContentWidth, 46);
        AddImage(largeOrderArea, new Color32(48, 56, 75, 255));
        largeOrder = AddOrder(largeOrderArea, "Большой заказ", 0, SubmitLargeOrder);

        ordinaryList = Box(repeatOrders, "Список заказов", 0, 0, ContentWidth, 145);
        ordinaryOrders = new OrderRow[market.Orders.Count];
        for (int i = 0; i < market.Orders.Count; i++)
        {
            var order = market.Orders[i];
            ordinaryOrders[i] = AddOrder(ordinaryList, $"Соты · {order.Flowers.FlowerName}", i, () => Submit(order));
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
        var row = Box(parent, name, 0, index * 46, ContentWidth, 46);
        AddImage(Box(row, "Разделитель", 0, 45, ContentWidth, 1), Line);
        return new OrderRow
        {
            Name = Caption(row, name, 10, 0, 226, 45, 16, White, true),
            Stock = Caption(row, "", 238, 0, 145, 45, 16, White, false, TextAlignmentOptions.Center),
            Reward = Caption(row, "", 392, 0, 92, 45, 15, Reward, true, TextAlignmentOptions.Right),
            Action = AddAction(row, actionName, 509, 7, 99, submit)
        };
    }

    private Button AddAction(RectTransform parent, string text, int x, int y, int width, UnityEngine.Events.UnityAction action)
    {
        var rect = Box(parent, text, x, y, width, 29);
        var button = ButtonFor(rect, AddImage(rect, new Color32(71, 114, 167, 255)));
        var colors = button.colors;
        colors.disabledColor = new Color32(126, 135, 149, 175);
        button.colors = colors;
        button.interactable = action != null;
        if (action != null) button.onClick.AddListener(action);
        Caption(rect, text, 0, 0, width, 29, 14, White, true, TextAlignmentOptions.Center);
        return button;
    }

    private void SubmitFirstOrder()
    {
        if (activeScreen != this || !tutorial.TryDeliver()) return;
        lastDelivery = $"Первый заказ выполнен · +{DachaTutorial.FirstOrderReward} мон.";
        Refresh();
    }

    private void Submit(DachaMarket.Order order)
    {
        int reward = order.Reward;
        if (activeScreen != this || !tutorial.Market.TryDeliver(order)) return;
        lastDelivery = $"Заказ выполнен · +{reward} мон.";
        Refresh();
    }

    private void SubmitLargeOrder()
    {
        if (activeScreen != this || !tutorial.Market.TryDeliverLargeOrder()) return;
        // Итог использует то же окно и закрывается обычным кликом мыши.
        panel.gameObject.SetActive(false);
        firstStageResult.gameObject.SetActive(true);
        lastDelivery = $"Большой заказ выполнен · +{DachaMarket.LargeOrderReward} мон.";
        Refresh();
    }

    private void SellJar(FlowerBed flowers)
    {
        var market = tutorial.Market;
        if (activeScreen != this || !market.TrySellJar(flowers)) return;
        lastJarSale = $"Банка продана · +{market.JarSalePrice(flowers)} мон.";
        Refresh();
    }

    private void Buy(DachaMarket.Product product)
    {
        if (activeScreen != this || !tutorial.Market.TryBuy(product)) return;
        Refresh();
    }

    private void Refresh()
    {
        // Состояние кнопок берём со склада сарая через рынок. В старой сцене без обучения доступен только просмотр.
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
        wallet.text = $"{market.Coins} мон.";
        introOrders.gameObject.SetActive(!market.Unlocked);
        repeatOrders.gameObject.SetActive(market.Unlocked);
        stageNote.gameObject.SetActive(market.Unlocked);
        honeyTab.gameObject.SetActive(market.Unlocked);
        if (!market.Unlocked)
        {
            var choice = tutorial.ChosenFlower;
            firstOrder.Name.text = choice == null ? "Первый заказ" : $"Соты · {choice.FlowerName}";
            SetOrder(firstOrder, tutorial.OrderStock, DachaTutorial.FirstOrderAmount,
                DachaTutorial.FirstOrderReward, tutorial.CanDeliver);
            orderNote.text = tutorial.CanDeliver ? "Три соты на складе. Нажми «Сдать»." : "Отнеси три соты с первого улья в сарай.";
        }
        else
        {
            for (int i = 0; i < ordinaryOrders.Length; i++)
            {
                var order = market.Orders[i];
                int stock = market.StockFor(order);
                SetOrder(ordinaryOrders[i], stock, order.Amount, order.Reward, stock >= order.Amount);
                var jar = jarRows[i];
                int jarCount = market.JarStock(order.Flowers);
                jar.Stock.text = jarCount.ToString();
                jar.Reward.text = $"{market.JarSalePrice(order.Flowers)} мон.";
                jar.Action.interactable = jarCount > 0;
            }
            honeyNote.text = lastJarSale ?? "Собрать банки с мёдом можно на столе в сарае.";
            RefreshFirstStage(market);
        }

        shopNote.text = market.Unlocked ? "Покупки появятся в меню «Строительство»."
            : "Магазин откроется после первого заказа.";
        // ── Магазин ──
        shopNote.text = market.Unlocked
            ? "Покупки появятся в меню «Строительство»."
            : "Магазин откроется после первого заказа.";
        for (int i = 0; i < products.Length; i++)
        {
            var product = market.Products[i];

            // Если это капсула - пишем "В инвентаре", иначе - количество в стройке
            products[i].Owned.text = product.Kind == DachaMarket.Supply.Colony
                ? "В инвентаре"
                : $"В стройке · {product.InStock}";

            products[i].Action.interactable = market.CanBuy(product);
        }
    }

    private void RefreshFirstStage(DachaMarket market)
    {
        bool showOrder = market.HasLargeOrder || market.FirstStageComplete;
        largeOrderArea.gameObject.SetActive(showOrder);
        ordinaryList.anchoredPosition = new Vector2(0, showOrder ? -46 : 0);
        stageNote.rectTransform.anchoredPosition = new Vector2(10, showOrder ? -219 : -174);
        orderNote.rectTransform.anchoredPosition = new Vector2(10, showOrder ? -244 : -200);
        if (showOrder)
        {
            largeOrder.Name.text = market.FirstStageComplete ? "Большой заказ выполнен" : "Большой заказ";
            largeOrder.Action.GetComponentInChildren<TMP_Text>().text = market.FirstStageComplete ? "Сдано" : "Сдать";
            int amount = DachaMarket.LargeOrderAmount;
            int stock = market.FirstStageComplete ? amount : market.LargeOrderStock;
            SetOrder(largeOrder, stock, amount, DachaMarket.LargeOrderReward, market.HasLargeOrder && stock >= amount);
        }

        stageNote.text = market.FirstStageComplete ? "Первый этап пройден."
            : market.HasLargeOrder ? "Для большого заказа подойдут соты любых видов."
            : $"Первый этап · Засажено клумб {market.PlantedBeds}/{DachaMarket.FirstStageBedTarget}";
        orderNote.text = lastDelivery ?? "После сдачи появится следующий заказ.";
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
        ordersUnderline.enabled = page == Page.Orders;
        shopUnderline.enabled = page == Page.Shop;
        ordersTabText.color = page == Page.Orders ? White : Muted;
        shopTabText.color = page == Page.Shop ? White : Muted;
        if (honey == null) return;
        honey.gameObject.SetActive(page == Page.Honey);
        honeyUnderline.enabled = page == Page.Honey;
        honeyTabText.color = page == Page.Honey ? White : Muted;
    }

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
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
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
