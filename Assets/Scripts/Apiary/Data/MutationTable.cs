// MutationTable.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Dacha/Apiary/Mutation Table", fileName = "ApiaryMutationTable")]
public sealed class MutationTable : ScriptableObject
{
    [Serializable]
    public sealed class Row
    {
        public int level;              // 1..10
        public float w1 = 1f, w2, w3, w4; // веса амплитуд ±1..±4
    }

    public List<Row> rows = new List<Row>();

    public Row RowFor(int mutationLevel)
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].level == mutationLevel) return rows[i];
        return rows.Count > 0 ? rows[rows.Count - 1] : null;
    }

    public int RollAmplitude(int mutationLevel, System.Random rng)
    {
        var row = RowFor(mutationLevel);
        if (row == null) return 1;
        double total = row.w1 + row.w2 + row.w3 + row.w4;
        if (total <= 0) return 1;
        double r = rng.NextDouble() * total;
        if (r < row.w1) return 1;
        if (r < row.w1 + row.w2) return 2;
        if (r < row.w1 + row.w2 + row.w3) return 3;
        return 4;
    }
}