// SuppliesTable.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Dacha/Apiary/Supplies Table", fileName = "ApiarySuppliesTable")]
public sealed class SuppliesTable : ScriptableObject
{
    [Serializable]
    public sealed class Row
    {
        public int level;
        public int coloniesRequired;
        public int minStat;
    }

    public List<Row> rows = new List<Row>();

    public Row ForLevel(int level)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].level == level) return rows[i];
        return null;
    }
}