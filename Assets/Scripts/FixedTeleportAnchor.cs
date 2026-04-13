using System.Collections.Generic;
using UnityEngine;

public class FixedTeleportAnchor : MonoBehaviour
{
    [SerializeField] private string anchorId;
    [SerializeField] private Transform anchorTransform;

    private static readonly Dictionary<string, FixedTeleportAnchor> AnchorsById = new Dictionary<string, FixedTeleportAnchor>();

    public string AnchorId => anchorId;

    public Vector3 WorldPosition
    {
        get
        {
            var t = anchorTransform ? anchorTransform : transform;
            return t.position;
        }
    }

    private void OnEnable()
    {
        Register();
    }

    private void OnDisable()
    {
        Unregister();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        Register();
    }

    private void Register()
    {
        if (string.IsNullOrWhiteSpace(anchorId))
        {
            return;
        }

        if (AnchorsById.TryGetValue(anchorId, out var existing) && existing && existing != this)
        {
            Debug.LogWarning($"[FixedTeleportAnchor] Duplicate anchor id '{anchorId}'. Keeping first registered.", this);
            return;
        }

        AnchorsById[anchorId] = this;
    }

    private void Unregister()
    {
        if (string.IsNullOrWhiteSpace(anchorId))
        {
            return;
        }

        if (AnchorsById.TryGetValue(anchorId, out var existing) && existing == this)
        {
            AnchorsById.Remove(anchorId);
        }
    }

    public static bool TryGetAnchor(string id, out FixedTeleportAnchor anchor)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            anchor = null;
            return false;
        }

        return AnchorsById.TryGetValue(id, out anchor) && anchor;
    }

    public static bool TryGetNearestAnchor(Vector3 worldPosition, out FixedTeleportAnchor nearestAnchor, out float sqrDistance)
    {
        nearestAnchor = null;
        sqrDistance = float.PositiveInfinity;

        foreach (var pair in AnchorsById)
        {
            var anchor = pair.Value;
            if (!anchor)
            {
                continue;
            }

            var distance = (anchor.WorldPosition - worldPosition).sqrMagnitude;
            if (distance >= sqrDistance)
            {
                continue;
            }

            sqrDistance = distance;
            nearestAnchor = anchor;
        }

        return nearestAnchor;
    }
}
