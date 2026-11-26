// ShopCatalog.cs
using System;
using System.Collections.Generic;
using UnityEngine;

public enum ShopItemType { JarUpgrade, Genetics, HiveCapacity, Medicine, Colony }

[CreateAssetMenu(menuName = "Dacha/Apiary/Shop Catalog", fileName = "ApiaryShopCatalog")]
public sealed class ShopCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Item
    {
        public string id;
        public ShopItemType type;
        public string displayName;
        public string description;
        public int price;
        public int level;               // для апгрейдов
        public MedicineType medicine;   // для Medicine
    }

    public List<Item> items = new List<Item>();

    public List<Item> ForType(ShopItemType type)
    {
        var result = new List<Item>();
        for (int i = 0; i < items.Count; i++)
            if (items[i].type == type) result.Add(items[i]);
        return result;
    }
}