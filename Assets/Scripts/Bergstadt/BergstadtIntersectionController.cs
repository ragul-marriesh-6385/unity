using UnityEngine;

public enum BergstadtTrafficControlType
{
    TrafficLight,
    Roundabout,
    RightBeforeLeft,
    ZebraCrossing,
    PriorityRoad,
    TrainingGate
}

[DisallowMultipleComponent]
public sealed class BergstadtIntersectionController : MonoBehaviour
{
    public string intersectionId;
    public string displayName;
    public BergstadtTrafficControlType controlType;
    public string[] connectedRoadIds;
    public float speedLimitKmh = 50f;
    public bool tramPriority;
    public bool emergencyOverride;
    [TextArea(2, 6)]
    public string protocolNotes;
}
