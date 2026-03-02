using UnityEngine;

public class RigSwitcher : MonoBehaviour
{
    [SerializeField] private GameObject openXRRig;
    [SerializeField] private GameObject metaRig;
    [SerializeField] private GameObject passthroughObject;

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

        // Sync X and Z position from OpenXR rig to Meta rig before activating
        if (openXRRig && metaRig)
        {
            var openXRPos = openXRRig.transform.position;
            var metaPos = metaRig.transform.position;
            metaRig.transform.position = new Vector3(openXRPos.x, metaPos.y, openXRPos.z);
        }

        if (openXRRig) openXRRig.SetActive(false);
        if (metaRig) metaRig.SetActive(true);
        if (passthroughObject) passthroughObject.SetActive(true);

        Debug.Log("Switched to MR mode");
    }

    public void SwitchToVR()
    {
        if (!isInMR) return;

        isInMR = false;

        // Sync X and Z position from Meta rig to OpenXR rig before activating
        if (openXRRig && metaRig)
        {
            var metaPos = metaRig.transform.position;
            var openXRPos = openXRRig.transform.position;
            openXRRig.transform.position = new Vector3(metaPos.x, openXRPos.y, metaPos.z);
        }

        if (metaRig) metaRig.SetActive(false);
        if (openXRRig) openXRRig.SetActive(true);
        if (passthroughObject) passthroughObject.SetActive(false);

        Debug.Log("Switched to VR mode");
    }
}
