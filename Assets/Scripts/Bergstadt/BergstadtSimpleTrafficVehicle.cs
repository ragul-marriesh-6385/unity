using UnityEngine;

[DisallowMultipleComponent]
public sealed class BergstadtSimpleTrafficVehicle : MonoBehaviour
{
    public BergstadtAiRoute route;
    public float speedKmh = 35f;
    public float waypointToleranceMeters = 2f;
    public float turnSpeedDegrees = 180f;

    private int waypointIndex;

    private void Update()
    {
        if (route == null || route.waypoints == null || route.waypoints.Length == 0)
        {
            return;
        }

        var target = route.waypoints[waypointIndex];
        if (target == null)
        {
            AdvanceWaypoint();
            return;
        }

        var toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude <= waypointToleranceMeters)
        {
            AdvanceWaypoint();
            return;
        }

        var desiredRotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRotation, turnSpeedDegrees * Time.deltaTime);
        transform.position += transform.forward * (speedKmh / 3.6f) * Time.deltaTime;
    }

    private void AdvanceWaypoint()
    {
        waypointIndex++;
        if (waypointIndex >= route.waypoints.Length)
        {
            waypointIndex = route.loop ? 0 : route.waypoints.Length - 1;
        }
    }
}
