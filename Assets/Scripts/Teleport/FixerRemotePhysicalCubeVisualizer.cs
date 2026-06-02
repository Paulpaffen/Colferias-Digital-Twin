using System.Collections.Generic;
using TMPro;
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

    [Header("Capsule")]
    [SerializeField] private float verticalOffset = 0.75f;
    [SerializeField] private Vector3 cubeScale = new(0.4f, 0.75f, 0.4f);
    [SerializeField] private Material cubeMaterial;

    [Header("Fade")]
    [SerializeField] private float fadeDuration = 0.4f;
    [Tooltip("Si el offset acumulado cae por debajo de este valor (metros), la cápsula se oculta.")]
    [SerializeField] private float hideThreshold = 0.3f;

    [Header("Label")]
    [SerializeField] private bool showLabel = true;
    [Tooltip("Distancia en metros sobre el tope de la cápsula donde aparece el texto.")]
    [SerializeField] private float labelHeight = 0.25f;
    [SerializeField] private float labelFontSize = 0.5f;

    [Header("Avatar Marker")]
    [SerializeField] private float avatarMarkerSize = 0.15f;
    [Tooltip("Altura en metros sobre la posición del avatar virtual donde aparece el marcador de color.")]
    [SerializeField] private float avatarMarkerHeight = 2.0f;

    [Header("Teleport Detection")]
    [SerializeField] private bool compensateRemoteTeleports = true;
    [Tooltip("Segundos de gracia al registrar un avatar nuevo antes de activar la detección de teletransporte. Evita falsos positivos por el salto de sincronización inicial de Ubiq.")]
    [SerializeField] private float newAvatarGracePeriodSeconds = 1.5f;
    [SerializeField] private float remoteMinTeleportDistance = 2f;
    [Tooltip("Si es <= 0, no fuerza magnitud esperada y acepta TPs remotos de cualquier distancia.")]
    [SerializeField] private float remoteExpectedStepDistance = 0f;
    [SerializeField] private float remoteStepDistanceTolerance = 1f;
    [Tooltip("Si está activo, fuerza compensación remota a ejes X/Z cardinales. Para TP libre (incluye diagonales), dejar en false.")]
    [SerializeField] private bool snapRemoteTeleportsToWorldCardinals = false;
    [SerializeField] private bool applyLocalFrameOffset = true;

    private readonly Dictionary<string, RemoteTargetState> statesByKey = new();
    private readonly HashSet<string> activeKeys = new();
    private int nextPeerIndex;
    private float nextRefreshAt;

    private sealed class RemoteTargetState
    {
        public Transform target;
        public Transform cube;
        public bool hasLastVirtualPosition;
        public Vector3 lastVirtualPosition;
        public Vector3 cumulativeTeleportOffset;
        public float initGraceEndTime;
        public bool hasEverTeleported;
        public float scaleProgress;
        public Material instanceMaterial;
        public TextMeshPro label;
        public Transform avatarCubeMarker;
    }

    private void Awake()
    {
        if (!localFrameOffset)
            localFrameOffset = FindAnyObjectByType<FixerLocalTeleportFrameOffset>();

        if (!localUserTransform && Camera.main)
            localUserTransform = Camera.main.transform;
    }

    private void OnDestroy()
    {
        foreach (var state in statesByKey.Values)
            DestroyState(state);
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
                if (!avatar || avatar.IsLocal || !avatar.gameObject.activeInHierarchy
                    || avatar.Peer == null || string.IsNullOrEmpty(avatar.Peer.uuid))
                    continue;

                var trackingTransform = ResolveAvatarTrackingTransform(avatar);
                var displayName = avatar.Peer["ubiq.displayname"];
                RegisterOrUpdateTarget("peer:" + avatar.Peer.uuid, trackingTransform,
                    trackingTransform.name + "_Physical", displayName);
            }
        }

        foreach (var target in manualTargets)
        {
            if (!target) continue;
            RegisterOrUpdateTarget("manual:" + target.GetInstanceID(), target,
                target.name + "_Physical", target.name);
        }

        if (includeTargetsByTag && !string.IsNullOrWhiteSpace(targetTag))
        {
            try
            {
                foreach (var go in GameObject.FindGameObjectsWithTag(targetTag))
                {
                    if (!go) continue;
                    RegisterOrUpdateTarget("tag:" + go.GetInstanceID(), go.transform,
                        go.name + "_Physical", go.name);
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

    private void RegisterOrUpdateTarget(string key, Transform target, string objectName, string displayName)
    {
        if (!target || target == localUserTransform) return;

        activeKeys.Add(key);

        if (!statesByKey.TryGetValue(key, out var state))
        {
            var color = ColorFromKey(key);
            var mat = CreateInstanceMaterial(color);
            var labelText = string.IsNullOrWhiteSpace(displayName) ? $"Peer {nextPeerIndex + 1}" : displayName;
            nextPeerIndex++;

            state = new RemoteTargetState
            {
                target = target,
                cube = CreateCapsule(objectName, mat),
                instanceMaterial = mat,
                label = showLabel ? CreateLabel(labelText, color) : null,
                avatarCubeMarker = CreateAvatarMarker(objectName + "_Marker", mat),
                initGraceEndTime = Time.time + newAvatarGracePeriodSeconds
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
            if (activeKeys.Contains(pair.Key) && pair.Value.target) continue;

            keysToRemove ??= new List<string>();
            keysToRemove.Add(pair.Key);
            DestroyState(pair.Value);
        }

        if (keysToRemove == null) return;

        foreach (var key in keysToRemove)
            statesByKey.Remove(key);
    }

    private void UpdateCubes()
    {
        var localOffset = applyLocalFrameOffset && localFrameOffset
            ? localFrameOffset.CurrentOffset
            : Vector3.zero;

        foreach (var pair in statesByKey)
        {
            var state = pair.Value;
            if (!state.target || !state.cube) continue;

            var virtualPosition = state.target.position;

            if (state.hasLastVirtualPosition && compensateRemoteTeleports && Time.time >= state.initGraceEndTime)
            {
                var delta = virtualPosition - state.lastVirtualPosition;
                if (FixerTeleportMath.TrySnapHorizontalTeleportDelta(
                        delta, remoteMinTeleportDistance, remoteExpectedStepDistance,
                        remoteStepDistanceTolerance, snapRemoteTeleportsToWorldCardinals,
                        out var snappedDelta))
                {
                    state.cumulativeTeleportOffset += snappedDelta;
                    state.hasEverTeleported = true;
                }
            }

            state.lastVirtualPosition = virtualPosition;
            state.hasLastVirtualPosition = true;

            // Visibilidad: solo si ha teletransportado y el offset acumulado es significativo
            var shouldBeVisible = state.hasEverTeleported
                && state.cumulativeTeleportOffset.magnitude >= hideThreshold;

            state.scaleProgress = Mathf.MoveTowards(
                state.scaleProgress,
                shouldBeVisible ? 1f : 0f,
                Time.deltaTime / Mathf.Max(0.01f, fadeDuration));

            var isActive = state.scaleProgress > 0f;
            if (state.cube.gameObject.activeSelf != isActive)
                state.cube.gameObject.SetActive(isActive);

            if (!isActive) continue;

            // Posición y escala de la cápsula
            var estimatedPhysicalPosition = virtualPosition - state.cumulativeTeleportOffset + localOffset;
            state.cube.position = estimatedPhysicalPosition + Vector3.up * verticalOffset;
            state.cube.localScale = cubeScale * state.scaleProgress;

            // Label
            if (state.label)
            {
                state.label.alpha = state.scaleProgress;
                state.label.transform.position = state.cube.position + Vector3.up * (cubeScale.y + labelHeight);
                if (Camera.main)
                    state.label.transform.rotation = Camera.main.transform.rotation;
            }

            // Marcador de color sobre el avatar virtual
            if (state.avatarCubeMarker)
            {
                if (state.avatarCubeMarker.gameObject.activeSelf != isActive)
                    state.avatarCubeMarker.gameObject.SetActive(isActive);
                if (isActive)
                {
                    state.avatarCubeMarker.position = virtualPosition + Vector3.up * avatarMarkerHeight;
                    state.avatarCubeMarker.localScale = Vector3.one * avatarMarkerSize * state.scaleProgress;
                }
            }
        }
    }

    private Transform ResolveAvatarTrackingTransform(UbiqAvatar avatar)
    {
        var animator = avatar.GetComponentInChildren<Animator>();
        if (animator && animator.isHuman)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head) return head;
        }

        foreach (var child in avatar.GetComponentsInChildren<Transform>(true))
        {
            var nameLower = child.name.ToLowerInvariant();
            if (nameLower.Contains("head") || nameLower.Contains("eye") || nameLower.Contains("camera"))
                return child;
        }

        return avatar.transform;
    }

    private Transform CreateCapsule(string objectName, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = objectName;
        go.SetActive(false);
        go.transform.SetParent(transform, true);
        go.transform.localScale = cubeScale;

        Destroy(go.GetComponent<Collider>());

        var r = go.GetComponent<Renderer>();
        if (r) r.material = mat;

        return go.transform;
    }

    private Transform CreateAvatarMarker(string objectName, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objectName;
        go.SetActive(false);
        go.transform.SetParent(transform, true);
        go.transform.localScale = Vector3.one * avatarMarkerSize;
        Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<Renderer>();
        if (r) r.material = mat;
        return go.transform;
    }

    private TextMeshPro CreateLabel(string text, Color color)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(transform, false);

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = labelFontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.alpha = 0f;
        tmp.rectTransform.sizeDelta = new Vector2(1f, 0.35f);

        return tmp;
    }

    private Material CreateInstanceMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit")
                     ?? Shader.Find("Unlit/Color")
                     ?? Shader.Find("Standard");
        var mat = cubeMaterial ? new Material(cubeMaterial) : new Material(shader);
        mat.color = color;
        return mat;
    }

    private static Color ColorFromKey(string key)
    {
        var hash = 0;
        foreach (var c in key) hash = hash * 31 + c;
        // Distribuir colores en el círculo HSV evitando tonos muy similares
        return Color.HSVToRGB((Mathf.Abs(hash) % 360) / 360f, 0.8f, 0.95f);
    }

    private void DestroyState(RemoteTargetState state)
    {
        if (state.cube) Destroy(state.cube.gameObject);
        if (state.label) Destroy(state.label.gameObject);
        if (state.avatarCubeMarker) Destroy(state.avatarCubeMarker.gameObject);
        if (state.instanceMaterial) Destroy(state.instanceMaterial);
    }
}
