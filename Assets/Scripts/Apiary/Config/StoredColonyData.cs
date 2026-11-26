// StoredColonyData.cs — капсула с роем
using System;

[Serializable]
public sealed class StoredColonyData
{
    public ColonyData colony;

    public StoredColonyData() { }
    public StoredColonyData(ColonyData colony) { this.colony = colony; }

    public int SumStats => colony != null ? colony.SumStats() : 0;
    public StoredColonyData Clone() => new StoredColonyData(colony?.Clone());
}