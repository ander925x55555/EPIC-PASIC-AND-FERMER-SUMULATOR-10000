using System.Collections.Generic;

internal sealed class DachaMarket
{
    internal enum Supply { Bed, Hive, Seeds }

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
        // Награды за первый заказ хватает ровно на полный набор.
        products.Add(new Product(Supply.Bed, 25));
        products.Add(new Product(Supply.Hive, 50));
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

    public bool TryDeliverLargeOrder()
    {
        if (!HasLargeOrder || !inventory.TrySpendAny(LargeOrderAmount)) return false;

        // Большой заказ закрывает этап один раз. Обычные заказы продолжают работать.
        FirstStageComplete = true;
        Coins += LargeOrderReward;
        return true;
    }

    public bool CanBuy(Product product) => Unlocked && product != null && Coins >= product.Price;

    public bool TryBuy(Product product)
    {
        if (!CanBuy(product) || !products.Contains(product)) return false;
        Coins -= product.Price;
        product.InStock++;
        return true;
    }

    public int StockFor(Order order) => inventory.CountFor(order.Flowers);
    internal int JarStock(FlowerBed flowers) => jars.CountFor(flowers);

    // За упаковку добавляем четверть базовой цены, округлённую до целой монеты.
    internal int JarSalePrice(FlowerBed flowers) => flowers.JarPrice + (flowers.JarPrice + 2) / 4;

    internal bool TrySellJar(FlowerBed flowers)
    {
        if (!Unlocked || !jars.TrySpend(flowers, 1)) return false;
        Coins += JarSalePrice(flowers);
        return true;
    }


    public bool TryDeliver(Order order)
    {
        if (!Unlocked || order == null || !orders.Contains(order) ||
            !inventory.TrySpend(order.Flowers, order.Amount)) return false;

        // Начисляем награду за текущий заказ до перехода к следующему объёму поставки.
        Coins += order.Reward;
        order.Advance();
        return true;
    }
}
