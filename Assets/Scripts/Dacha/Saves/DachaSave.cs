using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
internal sealed class DachaSave
{
    public int version = 1;
    public DachaTutorial.Step step;
    public string chosenFlower;
    public int firstHive = -1;
    public double clock;
    public bool hasPlayerPosition;
    public Vector3 playerPosition;
    public List<PlacedBed> beds = new List<PlacedBed>();
    public List<PlacedHive> hives = new List<PlacedHive>();
    public List<StockEntry> combs, jars, carried;
    public MarketState market = new MarketState();

    [Serializable]
    internal sealed class PlacedBed
    {
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 flowerPosition;
        public Quaternion flowerRotation;
        public string species;
        public bool starterVisual;
        public int pollen, growthStage, growthWaterings, recoveryWaterings;
        public float watering, refill;
    }

    [Serializable]
    internal sealed class PlacedHive
    {
        public Vector3 position;
        public Quaternion rotation;
        public int bed = -1;
        public int pollen, harvests;
        public bool tutorial;
        public bool inFlight, carryingPollen;
        public float tripProgress, departure;
        public float population, colonyAge, colonySeconds;
    }

    [Serializable]
    internal struct StockEntry
    {
        public string species;
        public int count;
    }

    [Serializable]
    internal sealed class MarketState
    {
        public int coins, maxOrders, slippers, completedOrders, lastTick;
        public bool unlocked, firstStageComplete, largeOrderSeen;
        public List<int> products = new List<int>();
        public List<PriceState> prices = new List<PriceState>();
        public List<OrderState> orders = new List<OrderState>();
    }

    [Serializable]
    internal struct PriceState
    {
        public string species;
        public int combSales, jarSales;
        public float combModifier, jarModifier;
    }

    [Serializable]
    internal sealed class OrderState
    {
        public bool completed;
        public int deliveries;
        public List<LineState> lines = new List<LineState>();
    }

    [Serializable]
    internal struct LineState
    {
        public string species;
        public DachaMarket.OrderKind kind;
        public int amount, reward;
    }
}

internal static class DachaSaveFile
{
    internal static string PathToSave => Path.Combine(Application.persistentDataPath, "honeypaws-save-v1.json");

    internal static bool Exists => File.Exists(PathToSave) || File.Exists(PathToSave + ".bak");

    internal static void Write(string path, DachaSave save)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(save, true));
        // Exchange the files only after the replacement has been fully written.
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else File.Move(temp, path);
    }

    internal static DachaSave Read(string path, Func<DachaSave, bool> validate)
    {
        Exception failure = null;
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            if (!File.Exists(candidate)) continue;
            try
            {
                var save = JsonUtility.FromJson<DachaSave>(File.ReadAllText(candidate));
                if (save != null && save.version == 1 && validate(save)) return save;
                failure = new InvalidDataException("Invalid save data");
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
            {
                failure = error;
            }
        }
        throw new InvalidDataException("No valid HoneyPaws save", failure);
    }
}
