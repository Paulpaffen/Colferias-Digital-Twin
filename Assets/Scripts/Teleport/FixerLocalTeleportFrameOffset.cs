using System;
using UnityEngine;

public class FixerLocalTeleportFrameOffset : MonoBehaviour
{
    [Tooltip("Transform used to detect local virtual jumps. Recomendado: XR Rig/XROrigin transform. Si está vacío, intenta XR Origin por nombre y luego Camera.main.")]
    [SerializeField] private Transform trackedTransform;
    [SerializeField] private float minTeleportDistance = 2f;
    [Tooltip("Si es <= 0, no fuerza magnitud esperada y acepta TPs de cualquier distancia.")]
    [SerializeField] private float expectedStepDistance = 0f;
    [SerializeField] private float stepDistanceTolerance = 1f;
    [Tooltip("Si está activo, fuerza el delta de TP a ejes X/Z cardinales. Para TP libre (incluye diagonales), dejar en false.")]
    [SerializeField] private bool snapToWorldCardinals = false;

    private bool initialized;
    private Vector3 lastWorldPosition;

    public Vector3 CurrentOffset { get; private set; }
    public event Action<Vector3> OffsetChanged;

    private void LateUpdate()
    {
        if (!TryResolveTrackedTransform(out var currentTrackedTransform))
        {
            return;
        }

        var currentPosition = currentTrackedTransform.position;
        if (!initialized)
        {
            initialized = true;
            lastWorldPosition = currentPosition;
            return;
        }

        var delta = currentPosition - lastWorldPosition;
        lastWorldPosition = currentPosition;

        if (!FixerTeleportMath.TrySnapHorizontalTeleportDelta(
                delta,
                minTeleportDistance,
                expectedStepDistance,
                stepDistanceTolerance,
                snapToWorldCardinals,
                out var snappedDelta))
        {
            return;
        }

        CurrentOffset += snappedDelta;
        OffsetChanged?.Invoke(CurrentOffset);
    }

    public void ResetOffset()
    {
        CurrentOffset = Vector3.zero;
        OffsetChanged?.Invoke(CurrentOffset);
    }

    private bool TryResolveTrackedTransform(out Transform resolved)
    {
        if (!trackedTransform)
        {
            var xrOrigin = GameObject.Find("XR Origin") ?? GameObject.Find("XROrigin");
            if (xrOrigin)
            {
                trackedTransform = xrOrigin.transform;
            }

            else if (Camera.main)
            {
                trackedTransform = Camera.main.transform;
            }
        }

        resolved = trackedTransform;
        return resolved;
    }
}
