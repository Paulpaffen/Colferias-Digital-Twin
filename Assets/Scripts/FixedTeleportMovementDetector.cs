using UnityEngine;

public class FixedTeleportMovementDetector : MonoBehaviour
{
    [SerializeField] private FixedTeleportOffsetTracker tracker;
    [SerializeField] private Transform physicalTransform;
    [SerializeField] private float minTeleportDistance = 1.5f;
    [SerializeField] private float maxAnchorSnapDistance = 4f;
    [SerializeField] private bool ignoreVerticalDelta = true;

    private bool initialized;
    private Vector3 lastPosition;

    private void Awake()
    {
        if (!tracker)
        {
            tracker = FindAnyObjectByType<FixedTeleportOffsetTracker>();
        }

        if (!physicalTransform && Camera.main)
        {
            physicalTransform = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (!tracker)
        {
            return;
        }

        if (!physicalTransform && Camera.main)
        {
            physicalTransform = Camera.main.transform;
        }

        if (!physicalTransform)
        {
            return;
        }

        var currentPosition = physicalTransform.position;

        if (!initialized)
        {
            initialized = true;
            lastPosition = currentPosition;

            if (string.IsNullOrWhiteSpace(tracker.CurrentAnchorId)
                && FixedTeleportAnchor.TryGetNearestAnchor(currentPosition, out var initialAnchor, out _)
                && initialAnchor)
            {
                tracker.InitializeCurrentAnchor(initialAnchor.AnchorId, false);
            }

            return;
        }

        var delta = currentPosition - lastPosition;
        if (ignoreVerticalDelta)
        {
            delta = Vector3.ProjectOnPlane(delta, Vector3.up);
        }

        var minDistance = Mathf.Max(0f, minTeleportDistance);
        if (delta.sqrMagnitude < minDistance * minDistance)
        {
            lastPosition = currentPosition;
            return;
        }

        if (FixedTeleportAnchor.TryGetNearestAnchor(currentPosition, out var destinationAnchor, out var destinationSqrDistance)
            && destinationAnchor)
        {
            if (maxAnchorSnapDistance <= 0f || destinationSqrDistance <= (maxAnchorSnapDistance * maxAnchorSnapDistance))
            {
                tracker.TeleportToAnchor(destinationAnchor.AnchorId);
            }
        }

        lastPosition = currentPosition;
    }
}
