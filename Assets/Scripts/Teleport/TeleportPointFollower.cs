using Unity.XR.CoreUtils;
using UnityEngine;

public class TeleportPointFollower : MonoBehaviour
{
    private enum WorldCardinalDirection
    {
        West,
        East,
        North,
        South
    }

    [Tooltip("Rig transform to follow. If empty, tries XROrigin first, then Camera.main.")]
    [SerializeField] private Transform target;
    [SerializeField] private float leftDistance = 6f;
    [SerializeField] private float verticalOffset = 0f;
    [SerializeField] private bool useWorldCardinalDirection = true;
    [SerializeField] private WorldCardinalDirection worldCardinalDirection = WorldCardinalDirection.West;

    private XROrigin cachedXROrigin;

    private void LateUpdate()
    {
        if (!target)
        {
            if (!cachedXROrigin)
            {
                cachedXROrigin = FindAnyObjectByType<XROrigin>();
            }

            if (cachedXROrigin)
            {
                target = cachedXROrigin.transform;
            }
            else if (Camera.main)
            {
                target = Camera.main.transform;
            }
        }

        if (!target)
        {
            return;
        }

        var position = GetFollowPosition();
        if (useWorldCardinalDirection)
        {
            var distance = Mathf.Abs(leftDistance);
            position += worldCardinalDirection switch
            {
                WorldCardinalDirection.West => Vector3.left * distance,
                WorldCardinalDirection.East => Vector3.right * distance,
                WorldCardinalDirection.North => Vector3.forward * distance,
                _ => Vector3.back * distance,
            };

            position.y += verticalOffset;
            transform.position = position;

            transform.rotation = worldCardinalDirection switch
            {
                WorldCardinalDirection.West => Quaternion.LookRotation(Vector3.right, Vector3.up),
                WorldCardinalDirection.East => Quaternion.LookRotation(Vector3.left, Vector3.up),
                WorldCardinalDirection.North => Quaternion.LookRotation(Vector3.back, Vector3.up),
                _ => Quaternion.LookRotation(Vector3.forward, Vector3.up),
            };

            return;
        }

        var right = Vector3.ProjectOnPlane(target.right, Vector3.up);
        if (right.sqrMagnitude < 0.0001f)
        {
            right = target.right;
        }

        right.Normalize();

        position -= right * leftDistance;
        position.y += verticalOffset;
        transform.position = position;

        var forward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = target.forward;
        }

        if (forward.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
        }
    }

    private Vector3 GetFollowPosition()
    {
        var position = target.position;

        if (!cachedXROrigin)
        {
            cachedXROrigin = target.GetComponent<XROrigin>() ?? FindAnyObjectByType<XROrigin>();
        }

        if (cachedXROrigin && target == cachedXROrigin.transform && Camera.main)
        {
            var cameraPosition = Camera.main.transform.position;
            position.x = cameraPosition.x;
            position.z = cameraPosition.z;
        }

        return position;
    }
}
