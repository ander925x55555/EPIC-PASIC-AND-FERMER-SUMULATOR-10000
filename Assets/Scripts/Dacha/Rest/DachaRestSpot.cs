using UnityEngine;

public sealed class DachaRestSpot : MonoBehaviour
{
    [SerializeField] private bool bed;
    [SerializeField] private Transform pose;
    [SerializeField] private BoxCollider hitArea;

    internal bool IsBed => bed;
    internal Transform Pose => pose;
    internal Bounds Bounds => hitArea.bounds;
}
