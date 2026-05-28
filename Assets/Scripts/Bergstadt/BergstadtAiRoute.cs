using UnityEngine;

[DisallowMultipleComponent]
public sealed class BergstadtAiRoute : MonoBehaviour
{
    public string routeId;
    public string displayName;
    public bool loop = true;
    public float targetSpeedKmh = 35f;
    public Transform[] waypoints;

    private void OnDrawGizmos()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        Gizmos.color = new Color(0.2f, 0.65f, 1f, 0.8f);
        for (var i = 0; i < waypoints.Length - 1; i++)
        {
            if (waypoints[i] != null && waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }

        var lastWaypoint = waypoints[waypoints.Length - 1];
        if (loop && waypoints[0] != null && lastWaypoint != null)
        {
            Gizmos.DrawLine(lastWaypoint.position, waypoints[0].position);
        }
    }
}
