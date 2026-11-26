// DiseaseDefinition.cs
using UnityEngine;

[CreateAssetMenu(menuName = "Dacha/Apiary/Disease Definition", fileName = "Disease_")]
public sealed class DiseaseDefinition : ScriptableObject
{
    public DiseaseType type;
    public string displayName;
    public string description;
    [Tooltip("Прибавка к эффекту за каждый уровень (0.05 = +5%)")]
    public float effectPerLevel = 0.05f;
}