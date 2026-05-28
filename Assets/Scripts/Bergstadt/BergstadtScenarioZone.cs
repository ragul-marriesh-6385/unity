using UnityEngine;

public enum BergstadtScenarioType
{
    SchoolZone,
    PedestrianCrossing,
    AutobahnMerge,
    Roundabout,
    Parking,
    EmergencyVehicle,
    Tunnel,
    MountainHairpin,
    WetBraking,
    TruckYard,
    TrainingCourse
}

[DisallowMultipleComponent]
public sealed class BergstadtScenarioZone : MonoBehaviour
{
    public string scenarioId;
    public string displayName;
    public BergstadtScenarioType scenarioType;
    public float targetSpeedKmh = 30f;
    public Color gizmoColor = new Color(1f, 0.72f, 0.24f, 0.28f);
    [TextArea(2, 6)]
    public string trainingGoal;

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(Vector3.zero, Vector3.one);
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.85f);
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
}
