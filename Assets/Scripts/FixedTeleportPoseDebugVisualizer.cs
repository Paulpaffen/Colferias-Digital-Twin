using UnityEngine;

public class FixedTeleportPoseDebugVisualizer : MonoBehaviour
{
    [SerializeField] private FixedTeleportOffsetTracker tracker;
    [SerializeField] private Transform physicalMarker;
    [SerializeField] private Transform virtualMarker;
    [SerializeField] private bool showPhysicalMarker;
    [SerializeField] private bool showVirtualMarker;
    [SerializeField] private bool autoCreateMarkers = true;
    [SerializeField] private bool stabilizePhysicalMarkerAcrossTeleports = true;
    [SerializeField] private Vector3 markerScale = new Vector3(0.2f, 0.2f, 0.2f);
    [SerializeField] private bool projectPhysicalToRigFloor = true;
    [SerializeField] private float physicalVerticalOffset = 0.05f;
    [SerializeField] private float virtualVerticalOffset = 1.6f;
    [SerializeField] private Material physicalMaterial;
    [SerializeField] private Material virtualMaterial;

    private Material runtimePhysicalMaterial;
    private Material runtimeVirtualMaterial;
    private bool physicalMarkerInitialized;
    private Vector3 lastPhysicalLocalPosition;
    private Vector3 integratedPhysicalWorldPosition;

    private void Awake()
    {
        if (!tracker)
        {
            tracker = FindAnyObjectByType<FixedTeleportOffsetTracker>();
        }

        if (autoCreateMarkers)
        {
            if (showPhysicalMarker && !physicalMarker)
            {
                physicalMarker = CreateMarker("PhysicalPoseMarker", new Color(0f, 1f, 0.2f, 0.85f), physicalMaterial, ref runtimePhysicalMaterial);
            }

            if (showVirtualMarker && !virtualMarker)
            {
                virtualMarker = CreateMarker("VirtualPoseMarker", new Color(0.1f, 0.55f, 1f, 0.85f), virtualMaterial, ref runtimeVirtualMaterial);
            }
        }
    }

    private void OnDestroy()
    {
        if (runtimePhysicalMaterial)
        {
            Destroy(runtimePhysicalMaterial);
        }

        if (runtimeVirtualMaterial)
        {
            Destroy(runtimeVirtualMaterial);
        }
    }

    private void LateUpdate()
    {
        if (!tracker)
        {
            return;
        }

        if (physicalMarker)
        {
            physicalMarker.gameObject.SetActive(showPhysicalMarker);
        }

        if (virtualMarker)
        {
            virtualMarker.gameObject.SetActive(showVirtualMarker);
        }

        if (showPhysicalMarker && physicalMarker)
        {
            var physicalPosition = GetPhysicalMarkerPosition();
            if (projectPhysicalToRigFloor && tracker.PhysicalTransform && tracker.PhysicalTransform.parent)
            {
                physicalPosition.y = tracker.PhysicalTransform.parent.position.y;
            }

            physicalPosition.y += physicalVerticalOffset;
            physicalMarker.position = physicalPosition;
        }

        if (showVirtualMarker && virtualMarker)
        {
            var virtualPosition = tracker.VirtualPosition;
            virtualPosition.y += virtualVerticalOffset;
            virtualMarker.position = virtualPosition;
        }
    }

    private Vector3 GetPhysicalMarkerPosition()
    {
        if (!stabilizePhysicalMarkerAcrossTeleports)
        {
            return tracker.PhysicalWorldPosition;
        }

        var currentLocalPosition = tracker.PhysicalPosition;
        if (!physicalMarkerInitialized)
        {
            physicalMarkerInitialized = true;
            lastPhysicalLocalPosition = currentLocalPosition;
            integratedPhysicalWorldPosition = tracker.PhysicalWorldPosition;
            return integratedPhysicalWorldPosition;
        }

        var deltaLocal = currentLocalPosition - lastPhysicalLocalPosition;
        lastPhysicalLocalPosition = currentLocalPosition;
        integratedPhysicalWorldPosition += deltaLocal;
        return integratedPhysicalWorldPosition;
    }

    private Transform CreateMarker(string markerName, Color fallbackColor, Material configuredMaterial, ref Material runtimeMaterial)
    {
        var markerObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        markerObject.name = markerName;
        markerObject.transform.SetParent(transform, false);
        markerObject.transform.localScale = markerScale;

        var collider = markerObject.GetComponent<Collider>();
        if (collider)
        {
            Destroy(collider);
        }

        var renderer = markerObject.GetComponent<Renderer>();
        if (renderer)
        {
            renderer.sharedMaterial = configuredMaterial ? configuredMaterial : GetOrCreateMaterial(fallbackColor, ref runtimeMaterial);
        }

        return markerObject.transform;
    }

    private static Material GetOrCreateMaterial(Color color, ref Material runtimeMaterial)
    {
        if (runtimeMaterial)
        {
            return runtimeMaterial;
        }

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (!shader)
        {
            shader = Shader.Find("Standard");
        }

        runtimeMaterial = new Material(shader)
        {
            color = color
        };

        return runtimeMaterial;
    }
}
