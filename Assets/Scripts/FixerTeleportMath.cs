using UnityEngine;

public static class FixerTeleportMath
{
    public static bool TrySnapHorizontalTeleportDelta(
        Vector3 worldDelta,
        float minTeleportDistance,
        float expectedStepDistance,
        float stepDistanceTolerance,
        bool snapToWorldCardinals,
        out Vector3 snappedHorizontalDelta)
    {
        snappedHorizontalDelta = Vector3.zero;

        var horizontalDelta = Vector3.ProjectOnPlane(worldDelta, Vector3.up);
        var minDistance = Mathf.Max(0f, minTeleportDistance);
        if (horizontalDelta.sqrMagnitude < (minDistance * minDistance))
        {
            return false;
        }

        var magnitude = horizontalDelta.magnitude;
        var direction = horizontalDelta.normalized;

        if (expectedStepDistance > 0.001f)
        {
            var steps = Mathf.Max(1, Mathf.RoundToInt(magnitude / expectedStepDistance));
            var snappedMagnitude = steps * expectedStepDistance;
            var tolerance = Mathf.Max(0.01f, stepDistanceTolerance);
            if (Mathf.Abs(magnitude - snappedMagnitude) > tolerance)
            {
                return false;
            }

            magnitude = snappedMagnitude;
        }

        if (snapToWorldCardinals)
        {
            var absX = Mathf.Abs(direction.x);
            var absZ = Mathf.Abs(direction.z);
            direction = absX >= absZ
                ? new Vector3(Mathf.Sign(direction.x), 0f, 0f)
                : new Vector3(0f, 0f, Mathf.Sign(direction.z));
        }

        snappedHorizontalDelta = direction * magnitude;
        return true;
    }
}
