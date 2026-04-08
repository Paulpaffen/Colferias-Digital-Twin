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

    private readonly Dictionary<int, Transform> targetsById = new();
    private readonly Dictionary<int, Transform> cubesById = new();
    private readonly HashSet<int> activeIds = new();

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

                AddTarget(ResolveAvatarTrackingTransform(avatar));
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

    private void AddTarget(Transform target)
    {
        if (!target || target == localUserTransform)
        {
            return;
        }

        var id = target.GetInstanceID();
        activeIds.Add(id);
        targetsById[id] = target;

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
        }

        ListPool<int>.Release(toRemove);
    }

    private void UpdateCubePositions()
    {
        var offset = offsetTracker ? offsetTracker.CurrentOffset : Vector3.zero;

        foreach (var pair in cubesById)
        {
            if (!targetsById.TryGetValue(pair.Key, out var target) || !target || !pair.Value)
            {
                continue;
            }

            pair.Value.position = target.position + offset + (Vector3.up * verticalOffset);
        }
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
