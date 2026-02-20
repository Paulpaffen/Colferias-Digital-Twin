using UnityEngine;

public class RigSwitcher : MonoBehaviour
{
    [SerializeField] private GameObject openXRRig;
    [SerializeField] private GameObject metaRig;
    [SerializeField] private OVRPassthroughLayer passthroughLayer;

    private bool isInMR = false;

    public bool IsInMR => isInMR;
    public Transform ActiveRigTransform => isInMR && metaRig ? metaRig.transform : (openXRRig ? openXRRig.transform : null);
    public Transform ActiveCameraTransform
    {
        get
        {
            if (isInMR && metaRig)
            {
                var ovrCameraRig = metaRig.GetComponentInChildren<OVRCameraRig>();
                return ovrCameraRig ? ovrCameraRig.centerEyeAnchor : metaRig.transform;
            }
            else if (openXRRig)
            {
                var camera = openXRRig.GetComponentInChildren<Camera>();
                return camera ? camera.transform : openXRRig.transform;
            }
            return null;
        }
    }

    public void SwitchToMR()
    {
        if (isInMR) return;

        isInMR = true;

        if (openXRRig) openXRRig.SetActive(false);
        if (metaRig) metaRig.SetActive(true);
        if (passthroughLayer) passthroughLayer.enabled = true;

        Debug.Log("Switched to MR mode");
    }

    public void SwitchToVR()
    {
        if (!isInMR) return;

        isInMR = false;

        if (metaRig) metaRig.SetActive(false);
        if (openXRRig) openXRRig.SetActive(true);
        if (passthroughLayer) passthroughLayer.enabled = false;

        Debug.Log("Switched to VR mode");
    }
}
