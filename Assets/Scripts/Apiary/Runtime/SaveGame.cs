using System;
using System.Collections.Generic;

[Serializable]
public sealed class SaveGame
{
    public int saveVersion = 1;
    public PlayerState player = new PlayerState();
    public List<HiveData> hives = new List<HiveData>();
    public List<PlacedObjectData> placedObjects = new List<PlacedObjectData>();
}