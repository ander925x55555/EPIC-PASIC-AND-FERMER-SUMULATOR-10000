// DiseaseInstance.cs
using System;

[Serializable]
public sealed class DiseaseInstance
{
    public DiseaseType type;
    public int level; // 1..5

    public DiseaseInstance() { }
    public DiseaseInstance(DiseaseType type, int level) { this.type = type; this.level = level; }
    public DiseaseInstance Clone() => new DiseaseInstance(type, level);
}