using System.Collections.Generic;
using UbiqAvatar = Ubiq.Avatars.Avatar;
using UnityEngine;

public class OffsetCubeVisualizer : MonoBehaviour
{
    [SerializeField] private LocalTeleportOffsetTracker offsetTracker;
    [SerializeField] private Transform localUserTransform;
    [SerializeField] private List<Transform> manualTargets = new();
    [SerializeField] private bool trackUbiqRemoteAvatars = true;
    [SerializeField] private bool searchTargetsByTag = false;
    [SerializeField] private string targetTag = "Player";
    [SerializeField] private float refreshInterval = 0.75f;
    [SerializeField] private float verticalOffset = 1.6f;
    [SerializeField] private Vector3 cubeScale = new Vector3(0.25f, 0.25f, 0.25f);
    [SerializeField] private Material cubeMaterial;
    [SerializeField] private bool compensateRemoteTeleports = true;
    [SerializeField] private float remoteMinTeleportDistance = 2f;
    [SerializeField] private float remoteExpectedStepDistance = 6f;
    [SerializeField] private float remoteStepDistanceTolerance = 1f;
    [SerializeField] private bool snapRemoteTeleportsToWorldCardinals = true;

    private readonly Dictionary<int, Transform> targetsById = new();
    private readonly Dictionary<int, Transform> cubesById = new();
    private readonly HashSet<int> activeIds = new();
    private readonly Dictionary<int, string> remotePeerIdByTargetId = new();
    private readonly HashSet<string> activeRemotePeerIds = new();
    private readonly Dictionary<string, Vector3> remoteCompensationOffsetByPeerId = new();
    private readonly Dictionary<string, Vector3> remoteLastPositionByPeerId = new();

    private float nextRefreshTime;
    private Material runtimeFallbackMaterial;

    private void Awake()
    {
        if (!offsetTracker)
        {
            offsetTracker = FindAnyObjectByType<LocalTeleportOffsetTracker>();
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

        foreach (var target in manualTargets)
        {
            AddTarget(target);
        }

        if (trackUbiqRemoteAvatars)
        {
            foreach (var avatar in FindObjectsByType<UbiqAvatar>(FindObjectsSortMode.None))
            {
                if (!avatar || avatar.IsLocal || !avatar.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (avatar.Peer == null || string.IsNullOrEmpty(avatar.Peer.uuid))
                {
                    continue;
                }

                AddTarget(ResolveAvatarTrackingTransform(avatar), avatar.Peer.uuid);
            }
        }

        if (searchTargetsByTag && !string.IsNullOrWhiteSpace(targetTag))
        {
            try
            {
                foreach (var go in GameObject.FindGameObjectsWithTag(targetTag))
                {
                    AddTarget(go.transform);
                }
            }
            catch (UnityException)
            {
                searchTargetsByTag = false;
                Debug.LogWarning($"[OffsetCubeVisualizer] Tag '{targetTag}' does not exist. Disabled tag search.");
            }
        }

        RemoveStaleCubes();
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
            var n = child.name.ToLowerInvariant();
            if (n.Contains("head") || n.Contains("eye") || n.Contains("camera"))
            {
                return child;
            }
        }

        return avatar.transform;
    }

    private void AddTarget(Transform target, string remotePeerId = null)
    {
        if (!target || target == localUserTransform)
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
            cubesById[id] = CreateCube(target.name + "_OffsetCube");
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
            if (cubeMaterial)
            {
                renderer.sharedMaterial = cubeMaterial;
            }
            else
            {
                renderer.sharedMaterial = GetFallbackMaterial();
            }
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
        var localOffset = offsetTracker ? offsetTracker.CurrentOffset : Vector3.zero;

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
        private static readonly Stack<List<T>> Pool = new();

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
