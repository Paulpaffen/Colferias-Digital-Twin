using System;
using UnityEngine;

public class FixedTeleportOffsetTracker : MonoBehaviour
{
    private enum PhysicalSpaceMode
    {
        World,
        RoomRelative
    }

    [Tooltip("Physical transform tracked by XR (usually Camera.main).")]
    [SerializeField] private Transform physicalTransform;
    [Tooltip("Optional transform that should follow the computed virtual pose.")]
    [SerializeField] private Transform virtualPoseTarget;
    [SerializeField] private PhysicalSpaceMode physicalSpaceMode = PhysicalSpaceMode.RoomRelative;
    [SerializeField] private string initialAnchorId;
    [SerializeField] private bool includeVerticalDelta = false;

    public Vector3 CurrentOffset { get; private set; }
    public string CurrentAnchorId { get; private set; }

    public event Action<Vector3> OffsetChanged;
    public event Action<string, string, Vector3> AnchorTeleported;

    public Transform PhysicalTransform => ResolvePhysicalTransform();

    public Vector3 PhysicalWorldPosition
    {
        get
        {
            var tracked = ResolvePhysicalTransform();
            return tracked ? tracked.position : Vector3.zero;
        }
    }

    public Vector3 PhysicalPosition
    {
        get
        {
            var tracked = ResolvePhysicalTransform();
            if (!tracked)
            {
                return Vector3.zero;
            }

            if (physicalSpaceMode == PhysicalSpaceMode.RoomRelative && tracked.parent)
            {
                return tracked.localPosition;
            }

            return tracked.position;
        }
    }

    public Vector3 VirtualPosition
    {
        get
        {
            var position = PhysicalPosition + CurrentOffset;
            return position;
        }
    }

    private void Awake()
    {
        ResolvePhysicalTransform();
    }

    private void Start()
    {
        if (!string.IsNullOrWhiteSpace(initialAnchorId))
        {
            InitializeCurrentAnchor(initialAnchorId, true);
        }
    }

    private void LateUpdate()
    {
        ResolvePhysicalTransform();

        if (virtualPoseTarget)
        {
            virtualPoseTarget.position = VirtualPosition;
        }
    }

    private Transform ResolvePhysicalTransform()
    {
        if (!physicalTransform && Camera.main)
        {
            physicalTransform = Camera.main.transform;
        }

        return physicalTransform;
    }

    public bool InitializeCurrentAnchor(string anchorId, bool resetOffset)
    {
        if (string.IsNullOrWhiteSpace(anchorId))
        {
            return false;
        }

        if (!FixedTeleportAnchor.TryGetAnchor(anchorId, out _))
        {
            Debug.LogWarning($"[FixedTeleportOffsetTracker] Anchor '{anchorId}' not found.", this);
            return false;
        }

        CurrentAnchorId = anchorId;

        if (resetOffset)
        {
            CurrentOffset = Vector3.zero;
            OffsetChanged?.Invoke(CurrentOffset);
        }

        return true;
    }

    public bool TeleportToAnchor(string destinationAnchorId)
    {
        if (string.IsNullOrWhiteSpace(destinationAnchorId))
        {
            return false;
        }

        if (!FixedTeleportAnchor.TryGetAnchor(destinationAnchorId, out var destinationAnchor))
        {
            Debug.LogWarning($"[FixedTeleportOffsetTracker] Destination anchor '{destinationAnchorId}' not found.", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(CurrentAnchorId))
        {
            CurrentAnchorId = destinationAnchorId;
            return true;
        }

        if (CurrentAnchorId == destinationAnchorId)
        {
            return true;
        }

        if (!FixedTeleportAnchor.TryGetAnchor(CurrentAnchorId, out var currentAnchor))
        {
            Debug.LogWarning($"[FixedTeleportOffsetTracker] Current anchor '{CurrentAnchorId}' not found. Re-initializing to '{destinationAnchorId}'.", this);
            CurrentAnchorId = destinationAnchorId;
            return true;
        }

        var rawDelta = destinationAnchor.WorldPosition - currentAnchor.WorldPosition;
        var appliedDelta = includeVerticalDelta ? rawDelta : Vector3.ProjectOnPlane(rawDelta, Vector3.up);

        CurrentOffset += appliedDelta;

        var previousAnchorId = CurrentAnchorId;
        CurrentAnchorId = destinationAnchorId;

        OffsetChanged?.Invoke(CurrentOffset);
        AnchorTeleported?.Invoke(previousAnchorId, CurrentAnchorId, appliedDelta);

        return true;
    }

    public void ResetOffset()
    {
        CurrentOffset = Vector3.zero;
        OffsetChanged?.Invoke(CurrentOffset);
    }
}
