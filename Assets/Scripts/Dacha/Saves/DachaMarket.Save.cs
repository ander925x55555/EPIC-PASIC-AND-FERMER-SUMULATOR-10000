using System.Collections.Generic;
using UnityEngine;

internal sealed partial class DachaMarket
{
    internal DachaSave.MarketState Capture()
    {
        var data = new DachaSave.MarketState
        {
            coins = Coins, unlocked = Unlocked, firstStageComplete = FirstStageComplete,
            largeOrderSeen = largeOrderSeen, maxOrders = GetUpgrade(UpgradeId.MaxOrders).Level,
            slippers = GetUpgrade(UpgradeId.Slippers).Level, completedOrders = completedOrders,
            lastTick = lastTickMinutes
        };
        foreach (var product in products) data.products.Add(product.InStock);
        foreach (var flower in flowerTypes)
        {
            data.prices.Add(new DachaSave.PriceState
            {
                species = flower.FlowerName, combSales = combSales[flower], jarSales = jarSales[flower],
                combModifier = combPriceMod[flower], jarModifier = jarPriceMod[flower]
            });
        }
        foreach (var order in orders)
        {
            var saved = new DachaSave.OrderState { completed = order.Completed, deliveries = order.Deliveries };
            foreach (var line in order.Lines)
                saved.lines.Add(new DachaSave.LineState
                {
                    species = line.Flowers.FlowerName, kind = line.Kind, amount = line.Amount, reward = line.Reward
                });
            data.orders.Add(saved);
        }
        return data;
    }

    internal void Restore(DachaSave.MarketState data, IReadOnlyDictionary<string, HoneyHive> species, PlayerMove player)
    {
        Coins = data.coins;
        Unlocked = data.unlocked;
        FirstStageComplete = data.firstStageComplete;
        largeOrderSeen = data.largeOrderSeen;
        completedOrders = data.completedOrders;
        lastTickMinutes = data.lastTick;
        RestoreUpgrade(GetUpgrade(UpgradeId.MaxOrders), data.maxOrders);
        RestoreUpgrade(GetUpgrade(UpgradeId.Slippers), data.slippers);
        if (player != null) ApplySlippersSpeed(GetUpgrade(UpgradeId.Slippers).Level, player);

        for (int i = 0; i < products.Count; i++) products[i].InStock = data.products[i];
        foreach (var price in data.prices)
        {
            var flower = species[price.species].Bed;
            combSales[flower] = price.combSales;
            jarSales[flower] = price.jarSales;
            combPriceMod[flower] = Mathf.Clamp(price.combModifier, PriceModMin, PriceModMax);
            jarPriceMod[flower] = Mathf.Clamp(price.jarModifier, PriceModMin, PriceModMax);
        }

        orders.Clear();
        foreach (var saved in data.orders)
        {
            var lines = new List<OrderLine>();
            foreach (var line in saved.lines)
                lines.Add(new OrderLine(species[line.species].Bed, line.kind, line.amount, line.reward));
            var order = new Order();
            order.Configure(lines);
            order.RestoreDeliveries(saved.deliveries);
            if (saved.completed) order.MarkCompleted();
            orders.Add(order);
        }
        BumpVersion();
    }

    private static void RestoreUpgrade(Upgrade upgrade, int level)
    {
        while (upgrade.Level < level && !upgrade.IsMaxed) upgrade.LevelUp();
    }
}
