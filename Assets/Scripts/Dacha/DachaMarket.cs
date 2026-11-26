using System.Collections.Generic;
using UnityEngine;

internal sealed partial class DachaMarket
{
    internal enum Supply { Bed, Hive, Seeds }
    internal enum OrderKind { Combs, Jars }
    internal enum UpgradeId { MaxOrders, Slippers }

    internal sealed class Product
    {
        public Supply Kind { get; }
        public FlowerBed Flowers { get; }
        public int Price { get; }
        public int InStock { get; set; }
        public string Name => Kind switch
        {
            Supply.Bed => "Клумба",
            Supply.Hive => "Улей",
            _ => $"Семена · {Flowers.FlowerName}"
        };

        public Product(Supply kind, int price, FlowerBed flowers = null)
        {
            Kind = kind;
            Price = price;
            Flowers = flowers;
        }
    }

    internal sealed class OrderLine
    {
        public FlowerBed Flowers { get; }
        public OrderKind Kind { get; }
        public int Amount { get; }
        public int Reward { get; }

        public OrderLine(FlowerBed flowers, OrderKind kind, int amount, int reward)
        {
            Flowers = flowers;
            Kind = kind;
            Amount = amount;
            Reward = reward;
        }
    }

    internal sealed class Order
    {
        private readonly List<OrderLine> lines = new List<OrderLine>();
        public IReadOnlyList<OrderLine> Lines => lines;
        public int Reward { get; private set; }
        public int Deliveries { get; private set; }
        public bool Completed { get; private set; }

        public int Amount
        {
            get { int t = 0; foreach (var l in lines) t += l.Amount; return t; }
        }
        public FlowerBed Flowers => lines.Count > 0 ? lines[0].Flowers : null;

        public string Label
        {
            get
            {
                if (lines.Count == 0) return "Пусто";
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < lines.Count; i++)
                {
                    if (i > 0) sb.Append(" + ");
                    var l = lines[i];
                    sb.Append(l.Kind == OrderKind.Jars ? "Банки · " : "Соты · ");
                    sb.Append(l.Flowers.FlowerName);
                    sb.Append(" ×");
                    sb.Append(l.Amount);
                }
                return sb.ToString();
            }
        }

        internal void Configure(IReadOnlyList<OrderLine> newLines)
        {
            lines.Clear();
            for (int i = 0; i < newLines.Count; i++) lines.Add(newLines[i]);
            int r = 0;
            foreach (var l in newLines) r += l.Reward;
            Reward = r;
        }

        internal void Advance() => Deliveries++;
        internal void RestoreDeliveries(int count) => Deliveries = count;
        internal void MarkCompleted() => Completed = true;
        internal void MarkAvailable() => Completed = false;
    }

    internal sealed class Upgrade
    {
        public UpgradeId Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int MaxLevel { get; }
        public int Level { get; private set; }
        private readonly int[] prices;

        public Upgrade(UpgradeId id, string name, string description, int maxLevel, int[] prices)
        {
            Id = id;
            Name = name;
            Description = description;
            MaxLevel = maxLevel;
            this.prices = prices;
        }

        public bool IsMaxed => Level >= MaxLevel;
        public int CurrentPrice => IsMaxed ? 0 : prices[Mathf.Min(Level, prices.Length - 1)];
        public void LevelUp() { if (!IsMaxed) Level++; }
    }

    public const int FirstStageBedTarget = 5;
    public const int LargeOrderAmount = 10;
    public const int LargeOrderReward = LargeOrderAmount * 75;

    private const float PriceModMin = 0.5f;
    private const float PriceModMax = 2.0f;
    private const float PriceDropOnSingleSale = 0.06f;
    private const float PriceRiseOnLeastSold = 0.04f;
    private const float QuestCombMultiplier = 0.70f;
    private const float QuestJarMultiplier = 0.80f;

    private readonly HoneyStock inventory;
    private readonly HoneyStock jars;
    private readonly List<Product> products = new List<Product>();
    private readonly List<Order> orders = new List<Order>();
    private readonly List<Upgrade> upgrades = new List<Upgrade>();
    private readonly List<FlowerBed> flowerTypes = new List<FlowerBed>();
    private readonly Dictionary<FlowerBed, int> combSales = new Dictionary<FlowerBed, int>();
    private readonly Dictionary<FlowerBed, float> combPriceMod = new Dictionary<FlowerBed, float>();
    private readonly Dictionary<FlowerBed, int> jarSales = new Dictionary<FlowerBed, int>();
    private readonly Dictionary<FlowerBed, float> jarPriceMod = new Dictionary<FlowerBed, float>();
    private readonly System.Random rng = new System.Random();

    private int completedOrders;
    private bool largeOrderSeen;
    private float basePlayerSpeed = -1f;
    private PlayerMove cachedPlayer;
    private int version;

    // ── Состояние ежедневного обновления ──
    private int lastTickMinutes = -1;

    public IReadOnlyList<Product> Products => products;
    public IReadOnlyList<Order> Orders => orders;
    public IReadOnlyList<Upgrade> Upgrades => upgrades;
    public IReadOnlyList<FlowerBed> SaleableFlowers => flowerTypes;
    public int Coins { get; private set; }
    public bool Unlocked { get; private set; }
    public int PlantedBeds { get; private set; }
    public bool FirstStageComplete { get; private set; }
    public bool HasLargeOrder => Unlocked && PlantedBeds >= FirstStageBedTarget && !FirstStageComplete;
    public bool HasUnreadLargeOrder => HasLargeOrder && !largeOrderSeen;
    public int LargeOrderStock => inventory.TotalCount;
    public int Version => version;
    public int MaxOrders => Mathf.Clamp(1 + GetUpgrade(UpgradeId.MaxOrders).Level, 1, 7);
    public bool HasPendingOrders
    {
        get { foreach (var o in orders) if (!o.Completed) return true; return false; }
    }

    public DachaMarket(DachaShed shed, HoneyHive[] starters)
    {
        inventory = shed.Stock;
        jars = shed.Jars;

        upgrades.Add(new Upgrade(UpgradeId.MaxOrders, "Склад заказов",
            "Больше заказов одновременно", 6, new[] { 50, 120, 250, 450, 700, 1000 }));
        upgrades.Add(new Upgrade(UpgradeId.Slippers, "Тапочки",
            "+10% скорости ходьбы за уровень", 5, new[] { 40, 80, 150, 250, 400 }));

        products.Add(new Product(Supply.Bed, 25));
        products.Add(new Product(Supply.Hive, 50));

        foreach (var hive in starters)
        {
            var flowers = hive.Bed;
            if (flowers == null || flowerTypes.Contains(flowers)) continue;

            flowerTypes.Add(flowers);
            combSales[flowers] = 0;
            combPriceMod[flowers] = 1f;
            jarSales[flowers] = 0;
            jarPriceMod[flowers] = 1f;
            products.Add(new Product(Supply.Seeds, 15, flowers));
        }

        EnsureOrderCount();
    }

    private Upgrade GetUpgrade(UpgradeId id)
    {
        foreach (var u in upgrades) if (u.Id == id) return u;
        return null;
    }

    private void BumpVersion() => version++;

    private void EnsureOrderCount()
    {
        while (orders.Count < MaxOrders)
        {
            var order = new Order();
            RollOrder(order);
            orders.Add(order);
        }
        while (orders.Count > MaxOrders)
            orders.RemoveAt(orders.Count - 1);
    }

    public void OpenAfterTutorial(int reward)
    {
        if (Unlocked) return;
        Coins += reward;
        Unlocked = true;
        BumpVersion();
    }

    public void RecordPlantingCount(int count) => PlantedBeds = count;

    public void ReadLargeOrder()
    {
        if (HasLargeOrder) largeOrderSeen = true;
    }

    // ── Ежедневное обновление ─────────────────────────────────────────────

    /// <summary>Вызывайте каждый кадр. Отслеживает переход через полночь (новый день).</summary>
    public void EnsureFreshOrders(int currentMinutes)
    {
        if (lastTickMinutes < 0)
        {
            lastTickMinutes = currentMinutes;
            return;
        }

        // Пересечение полуночи: было ~1439, стало ~0.
        if (currentMinutes < lastTickMinutes - 720)
        {
            RefreshAllOrders();
        }

        lastTickMinutes = currentMinutes;
    }

    /// <summary>Ручное обновление всех заказов.</summary>
    public void RefreshAllOrders()
    {
        EnsureOrderCount();
        foreach (var order in orders)
        {
            order.MarkAvailable();
            RollOrder(order);
        }
        BumpVersion();
    }

    /// <summary>Сколько минут осталось до утра (по умолчанию 6:00).</summary>
    public int MinutesUntilRefresh(int currentMinutes)
    {
        // Если сделаете DachaClock.Sunrise публичным, можете передавать его сюда вместо 360.
        const int sunriseMinute = 360; // 6:00 утра
        int diff = sunriseMinute - currentMinutes;
        if (diff <= 0) diff += 24 * 60;
        return diff;
    }

    public bool TryDeliverLargeOrder()
    {
        if (!HasLargeOrder) return false;
        int before = inventory.TotalCount;
        if (before < LargeOrderAmount) return false;
        if (!inventory.TrySpendAny(LargeOrderAmount)) return false;
        int after = inventory.TotalCount;
        if (after != before - LargeOrderAmount)
        {
            Debug.LogError($"[DachaMarket] TrySpendAny сломан: было {before}, стало {after}, ожидалось {before - LargeOrderAmount}.");
            return false;
        }
        FirstStageComplete = true;
        Coins += LargeOrderReward;
        BumpVersion();
        return true;
    }

    public bool CanBuy(Product product) => Unlocked && product != null && Coins >= product.Price;

    public bool TryBuy(Product product)
    {
        if (!CanBuy(product) || !products.Contains(product)) return false;
        Coins -= product.Price;
        product.InStock++;
        BumpVersion();
        return true;
    }

    // ── Прокачки ──────────────────────────────────────────────────────────
    public bool CanBuyUpgrade(Upgrade u) => Unlocked && u != null && !u.IsMaxed && Coins >= u.CurrentPrice;

    public bool TryBuyUpgrade(Upgrade upgrade, PlayerMove player = null)
    {
        if (!CanBuyUpgrade(upgrade)) return false;
        Coins -= upgrade.CurrentPrice;
        upgrade.LevelUp();

        switch (upgrade.Id)
        {
            case UpgradeId.MaxOrders: EnsureOrderCount(); break;
            case UpgradeId.Slippers: ApplySlippersSpeed(upgrade.Level, player); break;
        }
        BumpVersion();
        return true;
    }

    private void ApplySlippersSpeed(int level, PlayerMove player)
    {
        if (player == null) player = cachedPlayer;
        if (player == null) player = UnityEngine.Object.FindFirstObjectByType<PlayerMove>();
        if (player == null)
        {
            Debug.LogWarning("[DachaMarket] PlayerMove не найден — скорость тапочек не применена.");
            return;
        }
        if (cachedPlayer != player || basePlayerSpeed < 0f)
        {
            cachedPlayer = player;
            basePlayerSpeed = player.playerSpeed;
        }
        player.playerSpeed = basePlayerSpeed * (1f + level * 0.1f);
    }

    // ── Сток ──────────────────────────────────────────────────────────────
    public int StockFor(OrderLine line) => line.Kind == OrderKind.Jars
        ? jars.CountFor(line.Flowers)
        : inventory.CountFor(line.Flowers);

    public int StockFor(Order order)
    {
        if (order == null) return 0;
        int min = int.MaxValue;
        foreach (var line in order.Lines) min = Mathf.Min(min, StockFor(line));
        return min == int.MaxValue ? 0 : min;
    }

    public bool CanDeliver(Order order)
    {
        if (order == null || order.Lines.Count == 0 || order.Completed) return false;
        foreach (var line in order.Lines)
            if (StockFor(line) < line.Amount) return false;
        return true;
    }

    public string StockLabel(Order order)
    {
        if (order == null) return "";
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < order.Lines.Count; i++)
        {
            if (i > 0) sb.Append(" · ");
            var l = order.Lines[i];
            sb.Append(StockFor(l));
            sb.Append('/');
            sb.Append(l.Amount);
        }
        return sb.ToString();
    }

    internal int JarStock(FlowerBed flowers) => jars.CountFor(flowers);
    internal int CombStock(FlowerBed flowers) => inventory.CountFor(flowers);

    // ── Цены ──────────────────────────────────────────────────────────────
    internal int BaseCombPrice(FlowerBed flowers) => flowers == null ? 0 : flowers.JarPrice;
    internal int BaseJarPrice(FlowerBed flowers) =>
        flowers == null ? 0 : flowers.JarPrice + (flowers.JarPrice + 2) / 4;

    internal int CombSalePrice(FlowerBed flowers)
    {
        if (flowers == null) return 0;
        float mod = combPriceMod.TryGetValue(flowers, out var m) ? m : 1f;
        return Mathf.Max(1, Mathf.RoundToInt(BaseCombPrice(flowers) * mod));
    }

    internal int JarSalePrice(FlowerBed flowers)
    {
        if (flowers == null) return 0;
        float mod = jarPriceMod.TryGetValue(flowers, out var m) ? m : 1f;
        return Mathf.Max(1, Mathf.RoundToInt(BaseJarPrice(flowers) * mod));
    }

    public float CombPriceModifier(FlowerBed flowers) =>
        flowers != null && combPriceMod.TryGetValue(flowers, out var m) ? m : 1f;
    public float JarPriceModifier(FlowerBed flowers) =>
        flowers != null && jarPriceMod.TryGetValue(flowers, out var m) ? m : 1f;

    // ── Кросс-проверка HoneyStock ─────────────────────────────────────────
    private Dictionary<FlowerBed, int> Snapshot(HoneyStock stock)
    {
        var snap = new Dictionary<FlowerBed, int>(flowerTypes.Count);
        foreach (var f in flowerTypes) snap[f] = stock.CountFor(f);
        return snap;
    }

    private bool VerifyOnlyTargetChanged(HoneyStock stock, Dictionary<FlowerBed, int> before,
        FlowerBed target, int amount)
    {
        foreach (var f in flowerTypes)
        {
            int expected = before[f] - (f == target ? amount : 0);
            int actual = stock.CountFor(f);
            if (actual != expected)
            {
                Debug.LogError(
                    "[DachaMarket] ❌ HoneyStock не различает сорта!\n" +
                    $"Списывали '{target?.FlowerName}' ×{amount}.\n" +
                    $"'{f?.FlowerName}': было {before[f]}, ожидалось {expected}, стало {actual}.\n" +
                    "Почините HoneyStock.TrySpend.");
                return false;
            }
        }
        return true;
    }

    // ── Разовая продажа ───────────────────────────────────────────────────
    internal bool TrySellComb(FlowerBed flowers)
    {
        if (!Unlocked || flowers == null) return false;
        var snap = Snapshot(inventory);
        if (!snap.TryGetValue(flowers, out var before) || before < 1) return false;
        if (!inventory.TrySpend(flowers, 1)) return false;
        if (!VerifyOnlyTargetChanged(inventory, snap, flowers, 1)) return false;

        Coins += CombSalePrice(flowers);
        RegisterSale(flowers, OrderKind.Combs, 1);
        RebalanceAfterSingleSale(flowers, OrderKind.Combs);
        BumpVersion();
        return true;
    }

    internal bool TrySellJar(FlowerBed flowers)
    {
        if (!Unlocked || flowers == null) return false;
        var snap = Snapshot(jars);
        if (!snap.TryGetValue(flowers, out var before) || before < 1) return false;
        if (!jars.TrySpend(flowers, 1)) return false;
        if (!VerifyOnlyTargetChanged(jars, snap, flowers, 1)) return false;

        Coins += JarSalePrice(flowers);
        RegisterSale(flowers, OrderKind.Jars, 1);
        RebalanceAfterSingleSale(flowers, OrderKind.Jars);
        BumpVersion();
        return true;
    }

    // ── Сдача заказа ──────────────────────────────────────────────────────
    public bool TryDeliver(Order order)
    {
        if (!Unlocked || order == null || !orders.Contains(order)) return false;
        if (order.Completed) return false;
        if (!CanDeliver(order))
        {
            Debug.LogWarning($"[DachaMarket] TryDeliver отклонён: '{order.Label}' не готов.");
            return false;
        }

        foreach (var line in order.Lines)
        {
            var stock = line.Kind == OrderKind.Jars ? jars : inventory;
            var snap = Snapshot(stock);
            if (!stock.TrySpend(line.Flowers, line.Amount))
            {
                Debug.LogError($"[DachaMarket] TrySpend=false для '{line.Flowers?.FlowerName}' ×{line.Amount}.");
                return false;
            }
            if (!VerifyOnlyTargetChanged(stock, snap, line.Flowers, line.Amount)) return false;
        }

        foreach (var line in order.Lines)
            RegisterSale(line.Flowers, line.Kind, line.Amount);

        Coins += order.Reward;
        completedOrders++;
        order.Advance();
        order.MarkCompleted();
        BumpVersion();
        return true;
    }

    // ── Генерация ─────────────────────────────────────────────────────────
    private void RollOrder(Order order)
    {
        if (order == null || flowerTypes.Count == 0) return;

        int tier = 1 + completedOrders / 3;
        int maxAmount = Mathf.Clamp(1 + (tier - 1) / 3, 1, 4);
        int maxLines = Mathf.Clamp(1 + (tier - 1) / 3, 1, Mathf.Min(3, flowerTypes.Count));
        int lineCount = rng.Next(1, maxLines + 1);

        float jarChance = FirstStageComplete
            ? Mathf.Clamp(0.25f + 0.05f * (tier - 1), 0.25f, 0.60f)
            : 0f;

        var pool = new List<FlowerBed>(flowerTypes);
        var lines = new List<OrderLine>(lineCount);

        for (int i = 0; i < lineCount && pool.Count > 0; i++)
        {
            int pick = rng.Next(pool.Count);
            var flower = pool[pick];
            pool.RemoveAt(pick);

            bool jar = rng.NextDouble() < jarChance;
            OrderKind kind = jar ? OrderKind.Jars : OrderKind.Combs;

            int stock = kind == OrderKind.Jars ? jars.CountFor(flower) : inventory.CountFor(flower);
            int lineMax = Mathf.Max(1, Mathf.Min(stock, maxAmount));
            int amount = rng.Next(1, lineMax + 1);

            int unit = kind == OrderKind.Jars
                ? Mathf.RoundToInt(BaseJarPrice(flower) * QuestJarMultiplier)
                : Mathf.RoundToInt(BaseCombPrice(flower) * QuestCombMultiplier);
            int reward = Mathf.Max(1, unit * amount);

            lines.Add(new OrderLine(flower, kind, amount, reward));
        }

        if (lines.Count > 0) order.Configure(lines);
    }

    // ── Динамика цен ──────────────────────────────────────────────────────
    private void RegisterSale(FlowerBed flowers, OrderKind kind, int amount)
    {
        if (flowers == null || amount <= 0) return;
        var counter = kind == OrderKind.Jars ? jarSales : combSales;
        int prev;
        counter.TryGetValue(flowers, out prev);
        counter[flowers] = prev + amount;
    }

    private void RebalanceAfterSingleSale(FlowerBed sold, OrderKind kind)
    {
        AdjustModifier(kind, sold, -PriceDropOnSingleSale);
        var least = LeastSoldFlower(kind, exclude: sold);
        if (least != null) AdjustModifier(kind, least, +PriceRiseOnLeastSold);
    }

    private void AdjustModifier(OrderKind kind, FlowerBed flowers, float delta)
    {
        if (flowers == null) return;
        var dict = kind == OrderKind.Jars ? jarPriceMod : combPriceMod;
        float current;
        if (!dict.TryGetValue(flowers, out current)) current = 1f;
        dict[flowers] = Mathf.Clamp(current + delta, PriceModMin, PriceModMax);
    }

    private FlowerBed LeastSoldFlower(OrderKind kind, FlowerBed exclude)
    {
        var counter = kind == OrderKind.Jars ? jarSales : combSales;
        FlowerBed best = null;
        int bestSales = int.MaxValue;
        foreach (var f in flowerTypes)
        {
            if (f == null || f == exclude) continue;
            int sales;
            if (!counter.TryGetValue(f, out sales)) sales = 0;
            if (sales < bestSales) { bestSales = sales; best = f; }
        }
        return best;
    }
}