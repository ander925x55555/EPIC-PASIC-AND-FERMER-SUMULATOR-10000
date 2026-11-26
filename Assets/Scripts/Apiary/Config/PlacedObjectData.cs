using System;
using UnityEngine;

[Serializable]
public sealed class PlacedObjectData
{
    public string objectType; // "Bed" или "Hive"
    public string flowerName; // Имя цветка на грядке
    public Vector3 position;
    public Quaternion rotation;
}