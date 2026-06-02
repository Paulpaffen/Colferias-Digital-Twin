using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;

public class XROriginPersist : MonoBehaviour
{
    private static XROriginPersist instance;
    private static Pose? lastPose;

    [SerializeField] private XRInteractionManager interactionManager;
    [SerializeField] private EventSystem eventSystem;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        if (!interactionManager)
        {
            interactionManager = FindAnyObjectByType<XRInteractionManager>();
        }

        if (interactionManager)
        {
            DontDestroyOnLoad(interactionManager.gameObject);
        }

        if (!eventSystem)
        {
            eventSystem = FindAnyObjectByType<EventSystem>();
        }

        if (eventSystem)
        {
            DontDestroyOnLoad(eventSystem.gameObject);
        }

        // Primera creación del rig: aplicar la calibración de yaw capturada en el menú MR
        if (!lastPose.HasValue && CalibrationData.YawDegrees != 0f)
        {
            transform.rotation = Quaternion.Euler(0f, -CalibrationData.YawDegrees, 0f);
        }

        if (lastPose.HasValue)
        {
            ApplyPose(lastPose.Value);
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void LateUpdate()
    {
        lastPose = new Pose(transform.position, transform.rotation);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (lastPose.HasValue)
        {
            ApplyPose(lastPose.Value);
        }

        if (interactionManager)
        {
            DestroyDuplicates(interactionManager);
        }

        if (eventSystem)
        {
            DestroyDuplicates(eventSystem);
        }
    }

    private void DestroyDuplicates<T>(T keep) where T : Component
    {
        foreach (var item in FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            if (item != keep)
            {
                Destroy(item.gameObject);
            }
        }
    }

    private void ApplyPose(Pose pose)
    {
        transform.SetPositionAndRotation(pose.position, pose.rotation);
    }
}
