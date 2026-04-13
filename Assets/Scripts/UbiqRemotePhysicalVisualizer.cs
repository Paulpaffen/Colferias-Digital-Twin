using System.Collections.Generic;
using UnityEngine;

public class UbiqRemotePhysicalVisualizer : MonoBehaviour
{
    [SerializeField] private FixedTeleportOffsetTracker localOffsetTracker;
    [SerializeField] private Transform localUserTransform;
    [SerializeField] private float refreshInterval = 0.75f;
    [SerializeField] private float verticalOffset = 1.6f;
    [SerializeField] private Vector3 cubeScale = new Vector3(0.25f, 0.25f, 0.25f);
    [SerializeField] private Material cubeMaterial;
    [SerializeField] private bool compensateRemoteTeleports = true;
    [SerializeField] private float remoteMinTeleportDistance = 2f;
    [SerializeField] private float remoteExpectedStepDistance = 0f;
    [SerializeField] private float remoteStepDistanceTolerance = 1f;
    [SerializeField] private bool snapRemoteTeleportsToWorldCardinals = true;

    private readonly Dictionary<int, Transform> targetsById = new Dictionary<int, Transform>();
    private readonly Dictionary<int, Transform> cubesById = new Dictionary<int, Transform>();
    private readonly HashSet<int> activeIds = new HashSet<int>();
    private readonly Dictionary<int, string> remotePeerIdByTargetId = new Dictionary<int, string>();
    private readonly HashSet<string> activeRemotePeerIds = new HashSet<string>();
    private readonly Dictionary<string, Vector3> remoteCompensationOffsetByPeerId = new Dictionary<string, Vector3>();
    private readonly Dictionary<string, Vector3> remoteLastPositionByPeerId = new Dictionary<string, Vector3>();

    private float nextRefreshTime;
    private Material runtimeFallbackMaterial;

    private void Awake()
    {
        if (!localOffsetTracker)
        {
            localOffsetTracker = FindAnyObjectByType<FixedTeleportOffsetTracker>();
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
        if (Time.time >= nextRefreshTime)
        {
            nextRefreshTime = Time.time + Mathf.Max(0.1f, refreshInterval);
            RefreshTargets();
        }

        UpdateCubePositions();
    }

    private void RefreshTargets()
    {
        activeIds.Clear();
        activeRemotePeerIds.Clear();

        foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (!behaviour || !behaviour.gameObject.activeInHierarchy)
            {
                continue;
            }

            var avatarType = behaviour.GetType();
            if (avatarType.FullName != "Ubiq.Avatars.Avatar")
            {
                continue;
            }

            if (!TryGetRemotePeerId(behaviour, out var peerId))
            {
                continue;
            }

            AddTarget(ResolveAvatarTrackingTransform(behaviour.transform), peerId);
        }

        RemoveStaleCubes();
    }

    private Transform ResolveAvatarTrackingTransform(Transform avatarRoot)
    {
        var animator = avatarRoot.GetComponentInChildren<Animator>();
        if (animator && animator.isHuman)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head)
            {
                return head;
            }
        }

        foreach (var child in avatarRoot.GetComponentsInChildren<Transform>(true))
        {
            var n = child.name.ToLowerInvariant();
            if (n.Contains("head") || n.Contains("eye") || n.Contains("camera"))
            {
                return child;
            }
        }

        return avatarRoot;
    }

    private static bool TryGetRemotePeerId(MonoBehaviour avatarBehaviour, out string peerId)
    {
        peerId = null;
        if (!avatarBehaviour)
        {
            return false;
        }

        var avatarType = avatarBehaviour.GetType();
        if (TryGetBoolMember(avatarBehaviour, avatarType, "IsLocal", out var isLocal) && isLocal)
        {
            return false;
        }

        var peerProperty = avatarType.GetProperty("Peer");
        var peerObject = peerProperty != null ? peerProperty.GetValue(avatarBehaviour) : null;
        if (peerObject == null)
        {
            return false;
        }

        var peerType = peerObject.GetType();
        var uuidProperty = peerType.GetProperty("uuid");
        if (uuidProperty == null)
        {
            return false;
        }

        peerId = uuidProperty.GetValue(peerObject) as string;
        return !string.IsNullOrEmpty(peerId);
    }

    private static bool TryGetBoolMember(object instance, System.Type type, string memberName, out bool value)
    {
        value = false;

        var property = type.GetProperty(memberName);
        if (property != null)
        {
            var propertyValue = property.GetValue(instance);
            if (propertyValue is bool boolValue)
            {
                value = boolValue;
                return true;
            }
        }

        var field = type.GetField(memberName);
        if (field != null)
        {
            var fieldValue = field.GetValue(instance);
            if (fieldValue is bool boolValue)
            {
                value = boolValue;
                return true;
            }
        }

        return false;
    }

    private void AddTarget(Transform target, string remotePeerId)
    {
        if (!target || target == localUserTransform)
        {
            return;
        }

        if (localUserTransform && target.IsChildOf(localUserTransform.root))
        {
            return;
        }

        if (activeRemotePeerIds.Contains(remotePeerId))
        {
            return;
        }

        var id = target.GetInstanceID();
        activeIds.Add(id);
        targetsById[id] = target;

        if (!string.IsNullOrEmpty(remotePeerId))
        {
            remotePeerIdByTargetId[id] = remotePeerId;
            activeRemotePeerIds.Add(remotePeerId);
        }

        if (!cubesById.ContainsKey(id))
        {
            cubesById[id] = CreateCube(target.name + "_PhysicalCube");
        }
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

    private void RemoveStaleCubes()
    {
        var toRemove = ListPool<int>.Get();

        foreach (var pair in cubesById)
        {
            if (!activeIds.Contains(pair.Key) || !targetsById.TryGetValue(pair.Key, out var target) || !target)
            {
                if (pair.Value)
                {
                    Destroy(pair.Value.gameObject);
                }

                toRemove.Add(pair.Key);
            }
        }

        foreach (var id in toRemove)
        {
            cubesById.Remove(id);
            targetsById.Remove(id);
            remotePeerIdByTargetId.Remove(id);
        }

        var stalePeerIds = ListPool<string>.Get();
        foreach (var pair in remoteCompensationOffsetByPeerId)
        {
            if (!activeRemotePeerIds.Contains(pair.Key))
            {
                stalePeerIds.Add(pair.Key);
            }
        }

        foreach (var peerId in stalePeerIds)
        {
            remoteCompensationOffsetByPeerId.Remove(peerId);
            remoteLastPositionByPeerId.Remove(peerId);
        }

        ListPool<string>.Release(stalePeerIds);
        ListPool<int>.Release(toRemove);
    }

    private void UpdateCubePositions()
    {
        var localOffset = localOffsetTracker ? localOffsetTracker.CurrentOffset : Vector3.zero;

        foreach (var pair in cubesById)
        {
            if (!targetsById.TryGetValue(pair.Key, out var target) || !target || !pair.Value)
            {
                continue;
            }

            var targetPosition = target.position;
            if (compensateRemoteTeleports && remotePeerIdByTargetId.TryGetValue(pair.Key, out var remotePeerId) && !string.IsNullOrEmpty(remotePeerId))
            {
                if (remoteLastPositionByPeerId.TryGetValue(remotePeerId, out var previousPosition))
                {
                    var remoteDelta = targetPosition - previousPosition;
                    var horizontalDelta = Vector3.ProjectOnPlane(remoteDelta, Vector3.up);
                    var minDistance = Mathf.Max(0f, remoteMinTeleportDistance);
                    if (horizontalDelta.sqrMagnitude >= (minDistance * minDistance)
                        && TrySnapRemoteTeleportDelta(horizontalDelta, out var snappedDelta))
                    {
                        remoteCompensationOffsetByPeerId.TryGetValue(remotePeerId, out var currentCompensation);
                        remoteCompensationOffsetByPeerId[remotePeerId] = currentCompensation + snappedDelta;
                    }
                }

                remoteLastPositionByPeerId[remotePeerId] = targetPosition;

                if (remoteCompensationOffsetByPeerId.TryGetValue(remotePeerId, out var remoteCompensation))
                {
                    targetPosition -= remoteCompensation;
                }
            }

            pair.Value.position = targetPosition + localOffset + (Vector3.up * verticalOffset);
        }
    }

    private bool TrySnapRemoteTeleportDelta(Vector3 horizontalDelta, out Vector3 snappedDelta)
    {
        snappedDelta = horizontalDelta;

        if (remoteExpectedStepDistance <= 0.001f)
        {
            return true;
        }

        var magnitude = horizontalDelta.magnitude;
        var steps = Mathf.Max(1, Mathf.RoundToInt(magnitude / remoteExpectedStepDistance));
        var snappedMagnitude = steps * remoteExpectedStepDistance;

        if (Mathf.Abs(magnitude - snappedMagnitude) > Mathf.Max(0.01f, remoteStepDistanceTolerance))
        {
            return false;
        }

        var direction = horizontalDelta.normalized;
        if (snapRemoteTeleportsToWorldCardinals)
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

    private static class ListPool<T>
    {
        private static readonly Stack<List<T>> Pool = new Stack<List<T>>();

        public static List<T> Get()
        {
            return Pool.Count > 0 ? Pool.Pop() : new List<T>();
        }

        public static void Release(List<T> list)
        {
            list.Clear();
            Pool.Push(list);
        }
    }
}
