using System;
using UnityEngine;

public class LocalTeleportOffsetTracker : MonoBehaviour
{
    [Tooltip("Transform that represents the local user position. If empty, tries Camera.main.")]
    [SerializeField] private Transform trackedTransform;
    [SerializeField] private float minTeleportDistance = 2f;
    [SerializeField] private float expectedStepDistance = 6f;
    [SerializeField] private float stepDistanceTolerance = 1f;
    [SerializeField] private bool snapToWorldCardinals = true;

    private bool initialized;
    private Vector3 lastPosition;

    public Vector3 CurrentOffset { get; private set; }
    public event Action<Vector3> OffsetChanged;

    private void LateUpdate()
    {
        if (!trackedTransform && Camera.main)
        {
            trackedTransform = Camera.main.transform;
        }

        if (!trackedTransform)
        {
            return;
        }

        var currentPosition = trackedTransform.position;
        if (!initialized)
        {
            initialized = true;
            lastPosition = currentPosition;
            return;
        }

        var delta = currentPosition - lastPosition;
        lastPosition = currentPosition;

        var horizontalDelta = Vector3.ProjectOnPlane(delta, Vector3.up);
        if (horizontalDelta.sqrMagnitude < (minTeleportDistance * minTeleportDistance))
        {
            return;
        }

        if (!TrySnapTeleportDelta(horizontalDelta, out var snappedDelta))
        {
            return;
        }

        CurrentOffset += snappedDelta;
        OffsetChanged?.Invoke(CurrentOffset);
    }

    private bool TrySnapTeleportDelta(Vector3 horizontalDelta, out Vector3 snappedDelta)
    {
        snappedDelta = horizontalDelta;

        if (expectedStepDistance <= 0.001f)
        {
            return true;
        }

        var magnitude = horizontalDelta.magnitude;
        var steps = Mathf.Max(1, Mathf.RoundToInt(magnitude / expectedStepDistance));
        var snappedMagnitude = steps * expectedStepDistance;

        if (Mathf.Abs(magnitude - snappedMagnitude) > Mathf.Max(0.01f, stepDistanceTolerance))
        {
            return false;
        }

        var direction = horizontalDelta.normalized;
        if (snapToWorldCardinals)
        {
            var x = Mathf.Abs(direction.x);
            var z = Mathf.Abs(direction.z);

            if (x >= z)
            {
                direction = new Vector3(Mathf.Sign(direction.x), 0f, 0f);
            }
            else
            {
                direction = new Vector3(0f, 0f, Mathf.Sign(direction.z));
            }
        }

        snappedDelta = direction * snappedMagnitude;
        return true;
    }

    public void ResetOffset()
    {
        CurrentOffset = Vector3.zero;
        OffsetChanged?.Invoke(CurrentOffset);
    }
}
