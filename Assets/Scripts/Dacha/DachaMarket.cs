using System.Collections.Generic;

internal sealed class DachaMarket
{
<<<<<<< Updated upstream
    internal enum Supply { Bed, Hive, Seeds }
=======
    internal enum Supply { Bed, Hive, Seeds, Colony } // Добавлено Colony
    internal enum OrderKind { Combs, Jars }
    internal enum UpgradeId { MaxOrders, Slippers }
>>>>>>> Stashed changes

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
            Supply.Colony => "Капсула с пчелами",
            _ => $"Семена · {Flowers.FlowerName}"
        };

        public Product(Supply kind, int price, FlowerBed flowers = null)
        {
            Kind = kind;
            Price = price;
            Flowers = flowers;
        }
    }

    internal sealed class Order
    {
        public FlowerBed Flowers { get; }
        // После каждой сдачи объём заказа этого сорта меняется по кругу: 1, 2, 3 соты.
        public int Amount => 1 + deliveries % 3;
        public int Reward => Amount * Flowers.JarPrice;

        private int deliveries;

        public Order(FlowerBed flowers) => Flowers = flowers;

        public void Advance() => deliveries++;
    }

    public const int FirstStageBedTarget = 5;
    public const int LargeOrderAmount = 10;
    public const int LargeOrderReward = LargeOrderAmount * 75;

    private readonly HoneyStock inventory;
    private readonly HoneyStock jars;
    private readonly List<Product> products = new List<Product>();
    private readonly List<Order> orders = new List<Order>();
<<<<<<< Updated upstream
=======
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

    private int lastTickMinutes = -1;
>>>>>>> Stashed changes

    public IReadOnlyList<Product> Products => products;
    public IReadOnlyList<Order> Orders => orders;
    public int Coins { get; private set; }
    public bool Unlocked { get; private set; }
    public int PlantedBeds { get; private set; }
    public bool FirstStageComplete { get; private set; }
    public bool HasLargeOrder => Unlocked && PlantedBeds >= FirstStageBedTarget && !FirstStageComplete;
    public bool HasUnreadLargeOrder => HasLargeOrder && !largeOrderSeen;
    public int LargeOrderStock => inventory.TotalCount;

    private bool largeOrderSeen;

    public DachaMarket(DachaShed shed, HoneyHive[] starters)
    {
        inventory = shed.Stock;
        jars = shed.Jars;
<<<<<<< Updated upstream
        // Награды за первый заказ хватает ровно на полный набор.
        products.Add(new Product(Supply.Bed, 25));
        products.Add(new Product(Supply.Hive, 50));
=======

        upgrades.Add(new Upgrade(UpgradeId.MaxOrders, "Поток заказов",
            "Больше заказов одновременно", 6, new[] { 50, 120, 250, 450, 700, 1000 }));
        upgrades.Add(new Upgrade(UpgradeId.Slippers, "Тапочки",
            "+10% скорости ходьбы за уровень", 5, new[] { 40, 80, 150, 250, 400 }));

        products.Add(new Product(Supply.Bed, 25));
        products.Add(new Product(Supply.Hive, 50));
        products.Add(new Product(Supply.Colony, 150)); // НОВОЕ: Капсула в магазине

>>>>>>> Stashed changes
        foreach (var hive in starters)
        {
            var flowers = hive.Bed;
            products.Add(new Product(Supply.Seeds, 15, flowers));
            orders.Add(new Order(flowers));
        }
    }

    public void OpenAfterTutorial(int reward)
    {
        if (Unlocked) return;
        Coins += reward;
        Unlocked = true;
    }

    public void RecordPlantingCount(int count) => PlantedBeds = count;

    public void ReadLargeOrder()
    {
        if (HasLargeOrder) largeOrderSeen = true;
    }

<<<<<<< Updated upstream
    public bool TryDeliverLargeOrder()
    {
        if (!HasLargeOrder || !inventory.TrySpendAny(LargeOrderAmount)) return false;

        // Большой заказ закрывает этап один раз. Обычные заказы продолжают работать.
=======
    public void EnsureFreshOrders(int currentMinutes)
    {
        if (lastTickMinutes < 0)
        {
            lastTickMinutes = currentMinutes;
            return;
        }
        if (currentMinutes < lastTickMinutes - 720)
        {
            RefreshAllOrders();
        }
        lastTickMinutes = currentMinutes;
    }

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

    public int MinutesUntilRefresh(int currentMinutes)
    {
        const int sunriseMinute = 360;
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

>>>>>>> Stashed changes
        FirstStageComplete = true;
        Coins += LargeOrderReward;
        return true;
    }

    public bool CanBuy(Product product) => Unlocked && product != null && Coins >= product.Price;

    public bool TryBuy(Product product)
    {
        if (!CanBuy(product) || !products.Contains(product)) return false;
        Coins -= product.Price;
<<<<<<< Updated upstream
        product.InStock++;
        return true;
    }

    public int StockFor(Order order) => inventory.CountFor(order.Flowers);
=======

        // ИСПРАВЛЕНИЕ: Если покупаем капсулу, добавляем её в инвентарь игрока
        if (product.Kind == Supply.Colony)
        {
            var newColony = new ColonyData { bees = 10 };
            // Даем случайный стат от 1 до 3
            int randomStat = rng.Next(0, 5);
            newColony.SetStat((StatType)randomStat, rng.Next(1, 4));

            GameServices.Instance.Player.AddCapsule(newColony);
        }
        else
        {
            product.InStock++;
        }

        BumpVersion();
        return true;
    }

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

    internal void ApplySlippersSpeedFromLoad(PlayerMove player)
    {
        var u = GetUpgrade(UpgradeId.Slippers);
        if (u != null && u.Level > 0)
            ApplySlippersSpeed(u.Level, player);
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

>>>>>>> Stashed changes
    internal int JarStock(FlowerBed flowers) => jars.CountFor(flowers);

<<<<<<< Updated upstream
    // За упаковку добавляем четверть базовой цены, округлённую до целой монеты.
    internal int JarSalePrice(FlowerBed flowers) => flowers.JarPrice + (flowers.JarPrice + 2) / 4;
=======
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
>>>>>>> Stashed changes

    internal bool TrySellJar(FlowerBed flowers)
    {
        if (!Unlocked || !jars.TrySpend(flowers, 1)) return false;
        Coins += JarSalePrice(flowers);
        return true;
    }

<<<<<<< Updated upstream

    public bool TryDeliver(Order order)
    {
        if (!Unlocked || order == null || !orders.Contains(order) ||
            !inventory.TrySpend(order.Flowers, order.Amount)) return false;
=======
    public bool TryDeliver(Order order)
    {
        if (!Unlocked || order == null || !orders.Contains(order)) return false;
        if (order.Completed) return false;
        if (!CanDeliver(order)) return false;

        foreach (var line in order.Lines)
        {
            var stock = line.Kind == OrderKind.Jars ? jars : inventory;
            var snap = Snapshot(stock);
            if (!stock.TrySpend(line.Flowers, line.Amount)) return false;
            if (!VerifyOnlyTargetChanged(stock, snap, line.Flowers, line.Amount)) return false;
        }

        foreach (var line in order.Lines)
            RegisterSale(line.Flowers, line.Kind, line.Amount);
>>>>>>> Stashed changes

        // Начисляем награду за текущий заказ до перехода к следующему объёму поставки.
        Coins += order.Reward;
        order.Advance();
        return true;
    }
<<<<<<< Updated upstream
}
=======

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

    public void SaveState(PlayerState state)
    {
        if (state == null) return;
        state.marketUnlocked = Unlocked;
        state.marketCoins = Coins;
        state.plantedBeds = PlantedBeds;
        state.firstStageComplete = FirstStageComplete;
        state.marketLargeOrderSeen = largeOrderSeen;
        state.marketLastTickMinutes = lastTickMinutes;

        var maxOrders = GetUpgrade(UpgradeId.MaxOrders);
        var slippers = GetUpgrade(UpgradeId.Slippers);
        state.marketMaxOrdersLevel = maxOrders != null ? maxOrders.Level : 0;
        state.marketSlippersLevel = slippers != null ? slippers.Level : 0;

        state.productStocks.Clear();
        for (int i = 0; i < products.Count; i++)
            state.productStocks.Add(new StockEntry { flowerName = i.ToString(), count = products[i].InStock });

        state.flowerPrices.Clear();
        foreach (var f in flowerTypes)
        {
            state.flowerPrices.Add(new FlowerPriceState
            {
                flowerName = f.FlowerName,
                combMod = combPriceMod.TryGetValue(f, out var cm) ? cm : 1f,
                jarMod = jarPriceMod.TryGetValue(f, out var jm) ? jm : 1f,
                combSales = combSales.TryGetValue(f, out var cs) ? cs : 0,
                jarSales = jarSales.TryGetValue(f, out var js) ? js : 0,
            });
        }

        state.orders.Clear();
        foreach (var o in orders)
        {
            var os = new OrderState { completed = o.Completed, deliveries = o.Deliveries };
            foreach (var l in o.Lines)
                os.lines.Add(new OrderLineState
                {
                    flowerName = l.Flowers?.FlowerName,
                    kind = (int)l.Kind,
                    amount = l.Amount,
                    reward = l.Reward,
                });
            state.orders.Add(os);
        }
    }

    public void LoadState(PlayerState state)
    {
        if (state == null) return;
        if (state.marketUnlocked) Unlocked = true;
        Coins = state.marketCoins;
        PlantedBeds = state.plantedBeds;
        FirstStageComplete = state.firstStageComplete;
        largeOrderSeen = state.marketLargeOrderSeen;
        lastTickMinutes = state.marketLastTickMinutes;

        ApplySavedLevel(GetUpgrade(UpgradeId.MaxOrders), state.marketMaxOrdersLevel);
        ApplySavedLevel(GetUpgrade(UpgradeId.Slippers), state.marketSlippersLevel);

        for (int i = 0; i < products.Count && i < state.productStocks.Count; i++)
            if (int.TryParse(state.productStocks[i].flowerName, out int idx) && idx == i)
                products[i].InStock = state.productStocks[i].count;

        combPriceMod.Clear(); jarPriceMod.Clear(); combSales.Clear(); jarSales.Clear();
        foreach (var fp in state.flowerPrices)
        {
            var flower = FindFlower(fp.flowerName);
            if (flower == null) continue;
            combPriceMod[flower] = fp.combMod;
            jarPriceMod[flower] = fp.jarMod;
            combSales[flower] = fp.combSales;
            jarSales[flower] = fp.jarSales;
        }

        if (Unlocked)
        {
            if (state.orders == null || state.orders.Count == 0)
            {
                EnsureOrderCount();
            }
            else
            {
                EnsureOrderCountForLoad(state.orders.Count);
                int i = 0;
                foreach (var os in state.orders)
                {
                    if (i >= orders.Count) break;
                    var o = orders[i++];
                    var lines = new List<OrderLine>();
                    foreach (var ls in os.lines)
                    {
                        var flower = FindFlower(ls.flowerName);
                        if (flower == null) continue;
                        lines.Add(new OrderLine(flower, (OrderKind)ls.kind, ls.amount, ls.reward));
                    }
                    if (lines.Count > 0)
                    {
                        o.Configure(lines);
                        if (os.completed) o.MarkCompleted();
                    }
                }
            }
        }
        BumpVersion();
    }

    private void ApplySavedLevel(Upgrade u, int level)
    {
        if (u == null) return;
        while (u.Level < level && !u.IsMaxed) u.LevelUp();
    }

    private FlowerBed FindFlower(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (var f in flowerTypes) if (f.FlowerName == name) return f;
        return null;
    }

    private void EnsureOrderCountForLoad(int count)
    {
        while (orders.Count < count) orders.Add(new Order());
        while (orders.Count > count) orders.RemoveAt(orders.Count - 1);
    }
}
>>>>>>> Stashed changes
