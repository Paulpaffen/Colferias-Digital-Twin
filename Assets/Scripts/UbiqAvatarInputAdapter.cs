using UnityEngine;

public class UbiqAvatarInputAdapter : MonoBehaviour
{
    [SerializeField] private RigSwitcher rigSwitcher;
    [SerializeField] private Transform ubiqAvatarInput;

    private void LateUpdate()
    {
        if (!rigSwitcher || !ubiqAvatarInput)
        {
            return;
        }

        var activeCamera = rigSwitcher.ActiveCameraTransform;
        if (activeCamera)
        {
            ubiqAvatarInput.SetPositionAndRotation(activeCamera.position, activeCamera.rotation);
        }
    }
}
