using UnityEngine;

public enum BergstadtRoadType
{
    Autobahn,
    RingRoad,
    Arterial,
    Local,
    Mountain,
    Service,
    Tram,
    Bike,
    Training
}

[DisallowMultipleComponent]
public sealed class BergstadtRoadSegment : MonoBehaviour
{
    public string roadId;
    public string displayName;
    public BergstadtRoadType roadType;
    public int lanesPerDirection = 1;
    public float speedLimitKmh = 50f;
    public bool rightHandTraffic = true;
    public bool priorityRoad;
    public bool supportsAiTraffic = true;
    [TextArea(2, 5)]
    public string protocolNotes;
}
