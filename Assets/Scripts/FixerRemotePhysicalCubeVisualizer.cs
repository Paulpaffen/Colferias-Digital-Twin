using System.Collections.Generic;
using UbiqAvatar = Ubiq.Avatars.Avatar;
using UnityEngine;

public class FixerRemotePhysicalCubeVisualizer : MonoBehaviour
{
    [SerializeField] private FixerLocalTeleportFrameOffset localFrameOffset;
    [SerializeField] private Transform localUserTransform;
    [SerializeField] private bool includeUbiqRemoteAvatars = true;
    [SerializeField] private List<Transform> manualTargets = new();
    [SerializeField] private bool includeTargetsByTag;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private float refreshInterval = 0.5f;

    [Header("Cube")]
    [SerializeField] private float verticalOffset = 1.6f;
    [SerializeField] private Vector3 cubeScale = new(0.25f, 0.25f, 0.25f);
    [SerializeField] private Material cubeMaterial;

    [Header("Teleport Detection")]
    [SerializeField] private bool compensateRemoteTeleports = true;
    [SerializeField] private float remoteMinTeleportDistance = 2f;
    [Tooltip("Si es <= 0, no fuerza magnitud esperada y acepta TPs remotos de cualquier distancia.")]
    [SerializeField] private float remoteExpectedStepDistance = 0f;
    [SerializeField] private float remoteStepDistanceTolerance = 1f;
    [Tooltip("Si está activo, fuerza compensación remota a ejes X/Z cardinales. Para TP libre (incluye diagonales), dejar en false.")]
    [SerializeField] private bool snapRemoteTeleportsToWorldCardinals = false;
    [SerializeField] private bool applyLocalFrameOffset = true;

    private readonly Dictionary<string, RemoteTargetState> statesByKey = new();
    private readonly HashSet<string> activeKeys = new();

    private float nextRefreshAt;
    private Material runtimeFallbackMaterial;

    private sealed class RemoteTargetState
    {
        public Transform target;
        public Transform cube;
        public bool hasLastVirtualPosition;
        public Vector3 lastVirtualPosition;
        public Vector3 cumulativeTeleportOffset;
    }

    private void Awake()
    {
        if (!localFrameOffset)
        {
            localFrameOffset = FindAnyObjectByType<FixerLocalTeleportFrameOffset>();
        }

        if (!localUserTransform && Camera.main)
        {
            localUserTransform = Camera.main.transform;
        }
    }

    private void OnDestroy()
    {
        if (runtimeFallbackMaterial)
        {
            Destroy(runtimeFallbackMaterial);
        }
    }

    private void Update()
    {
        if (Time.time >= nextRefreshAt)
        {
            nextRefreshAt = Time.time + Mathf.Max(0.1f, refreshInterval);
            RefreshTargets();
        }

        UpdateCubes();
    }

    private void RefreshTargets()
    {
        activeKeys.Clear();

        if (includeUbiqRemoteAvatars)
        {
            foreach (var avatar in FindObjectsByType<UbiqAvatar>(FindObjectsSortMode.None))
            {
                if (!avatar || avatar.IsLocal || !avatar.gameObject.activeInHierarchy || avatar.Peer == null || string.IsNullOrEmpty(avatar.Peer.uuid))
                {
                    continue;
                }

                var trackingTransform = ResolveAvatarTrackingTransform(avatar);
                RegisterOrUpdateTarget("peer:" + avatar.Peer.uuid, trackingTransform, trackingTransform.name + "_PhysicalCube");
            }
        }

        foreach (var target in manualTargets)
        {
            if (!target)
            {
                continue;
            }

            RegisterOrUpdateTarget("manual:" + target.GetInstanceID(), target, target.name + "_PhysicalCube");
        }

        if (includeTargetsByTag && !string.IsNullOrWhiteSpace(targetTag))
        {
            try
            {
                foreach (var go in GameObject.FindGameObjectsWithTag(targetTag))
                {
                    if (!go)
                    {
                        continue;
                    }

                    RegisterOrUpdateTarget("tag:" + go.GetInstanceID(), go.transform, go.name + "_PhysicalCube");
                }
            }
            catch (UnityException)
            {
                includeTargetsByTag = false;
                Debug.LogWarning($"[FixerRemotePhysicalCubeVisualizer] Tag '{targetTag}' no existe. Se desactiva includeTargetsByTag.");
            }
        }

        RemoveStaleTargets();
    }

    private void RegisterOrUpdateTarget(string key, Transform target, string cubeName)
    {
        if (!target || target == localUserTransform)
        {
            return;
        }

        activeKeys.Add(key);

        if (!statesByKey.TryGetValue(key, out var state))
        {
            state = new RemoteTargetState
            {
                target = target,
                cube = CreateCube(cubeName)
            };
            statesByKey[key] = state;
            return;
        }

        state.target = target;
    }

    private void RemoveStaleTargets()
    {
        List<string> keysToRemove = null;

        foreach (var pair in statesByKey)
        {
            if (activeKeys.Contains(pair.Key) && pair.Value.target)
            {
                continue;
            }

            keysToRemove ??= new List<string>();
            keysToRemove.Add(pair.Key);

            if (pair.Value.cube)
            {
                Destroy(pair.Value.cube.gameObject);
            }
        }

        if (keysToRemove == null)
        {
            return;
        }

        foreach (var key in keysToRemove)
        {
            statesByKey.Remove(key);
        }
    }

    private void UpdateCubes()
    {
        var localOffset = applyLocalFrameOffset && localFrameOffset ? localFrameOffset.CurrentOffset : Vector3.zero;

        foreach (var pair in statesByKey)
        {
            var state = pair.Value;
            if (!state.target || !state.cube)
            {
                continue;
            }

            var virtualPosition = state.target.position;
            if (state.hasLastVirtualPosition && compensateRemoteTeleports)
            {
                var delta = virtualPosition - state.lastVirtualPosition;
                if (FixerTeleportMath.TrySnapHorizontalTeleportDelta(
                        delta,
                        remoteMinTeleportDistance,
                        remoteExpectedStepDistance,
                        remoteStepDistanceTolerance,
                        snapRemoteTeleportsToWorldCardinals,
                        out var snappedDelta))
                {
                    state.cumulativeTeleportOffset += snappedDelta;
                }
            }

            state.lastVirtualPosition = virtualPosition;
            state.hasLastVirtualPosition = true;

            var estimatedPhysicalPosition = virtualPosition - state.cumulativeTeleportOffset + localOffset;
            state.cube.position = estimatedPhysicalPosition + (Vector3.up * verticalOffset);
            state.cube.localScale = cubeScale;
        }
    }

    private Transform ResolveAvatarTrackingTransform(UbiqAvatar avatar)
    {
        var animator = avatar.GetComponentInChildren<Animator>();
        if (animator && animator.isHuman)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head)
            {
                return head;
            }
        }

        foreach (var child in avatar.GetComponentsInChildren<Transform>(true))
        {
            var nameLower = child.name.ToLowerInvariant();
            if (nameLower.Contains("head") || nameLower.Contains("eye") || nameLower.Contains("camera"))
            {
                return child;
            }
        }

        return avatar.transform;
    }

    private Transform CreateCube(string cubeName)
    {
        var cubeObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubeObject.name = cubeName;
        cubeObject.transform.SetParent(transform, true);
        cubeObject.transform.localScale = cubeScale;

        var collider = cubeObject.GetComponent<Collider>();
        if (collider)
        {
            Destroy(collider);
        }

        var renderer = cubeObject.GetComponent<Renderer>();
        if (renderer)
        {
            renderer.sharedMaterial = cubeMaterial ? cubeMaterial : GetFallbackMaterial();
        }

        return cubeObject.transform;
    }

    private Material GetFallbackMaterial()
    {
        if (runtimeFallbackMaterial)
        {
            return runtimeFallbackMaterial;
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

        runtimeFallbackMaterial = new Material(shader)
        {
            color = new Color(0f, 1f, 0.2f, 0.85f)
        };

        return runtimeFallbackMaterial;
    }
}
