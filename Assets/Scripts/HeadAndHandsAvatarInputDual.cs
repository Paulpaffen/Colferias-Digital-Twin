using UnityEngine;
using Ubiq.Avatars;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Ubiq.XRI
{
    public class HeadAndHandsAvatarInputDual : MonoBehaviour
    {
        [Tooltip("The RigSwitcher that controls which rig is active")]
        [SerializeField] private RigSwitcher rigSwitcher;
        [Tooltip("The AvatarManager to provide input to. If null, will try to find an AvatarManager in the scene at start.")]
        [SerializeField] private AvatarManager avatarManager;
        [Tooltip("The GameObject containing the OpenXR XROrigin.")]
        [SerializeField] private GameObject openXROriginGameObject;
        [Tooltip("The GameObject containing the Meta OVRCameraRig.")]
        [SerializeField] private GameObject metaRigGameObject;
        [Tooltip("Higher priority inputs will override lower priority inputs of the same type if multiple exist.")]
        public int priority = 0;
        
        private class HeadAndHandsInput : IHeadAndHandsInput
        {
            public int priority => owner.priority;
            public bool active => owner.isActiveAndEnabled;
            
            public InputVar<Pose> head => owner.Head();
            public InputVar<Pose> leftHand => owner.LeftHand();
            public InputVar<Pose> rightHand => owner.RightHand();
            public InputVar<float> leftGrip => owner.LeftGrip();
            public InputVar<float> rightGrip => owner.RightGrip();
            
            private HeadAndHandsAvatarInputDual owner;
            
            public HeadAndHandsInput(HeadAndHandsAvatarInputDual owner)
            {
                this.owner = owner;
            }
        }
        
        private XROrigin openXROrigin;
        private XRInputModalityManager modalityManager;
        private NearFarInteractor leftInteractor;
        private NearFarInteractor rightInteractor;
        private OVRCameraRig ovrCameraRig;
            
        private HeadAndHandsInput input;
        
        private void Start()
        {
            Debug.Log("[HeadAndHandsAvatarInputDual] Starting...");

            if (!rigSwitcher)
            {
                Debug.LogError("[HeadAndHandsAvatarInputDual] RigSwitcher not assigned. This script will be disabled.");
                enabled = false;
                return;
            }

            if (!avatarManager)
            {
                avatarManager = FindAnyObjectByType<AvatarManager>();

                if (!avatarManager)
                {
                    Debug.LogWarning("[HeadAndHandsAvatarInputDual] No AvatarManager could be found in this Unity scene. This script will be disabled.");
                    enabled = false;
                    return;
                }
                else
                {
                    Debug.Log("[HeadAndHandsAvatarInputDual] Found AvatarManager: " + avatarManager.name);
                }
            }
            
            if (openXROriginGameObject)
            {
                openXROrigin = openXROriginGameObject.GetComponent<XROrigin>();
                
                if (openXROrigin)
                {
                    modalityManager = openXROrigin.GetComponentInChildren<XRInputModalityManager>();
                    Debug.Log("[HeadAndHandsAvatarInputDual] OpenXR Origin configured. Modality Manager: " + (modalityManager ? "Found" : "Not Found"));
                }
                else
                {
                    Debug.LogWarning("[HeadAndHandsAvatarInputDual] OpenXR Origin GameObject assigned but XROrigin component not found.");
                }
            }
            else
            {
                Debug.LogWarning("[HeadAndHandsAvatarInputDual] OpenXR Origin GameObject not assigned.");
            }
            
            if (metaRigGameObject)
            {
                ovrCameraRig = metaRigGameObject.GetComponentInChildren<OVRCameraRig>();
                Debug.Log("[HeadAndHandsAvatarInputDual] Meta Rig configured. OVRCameraRig: " + (ovrCameraRig ? "Found" : "Not Found"));
            }
            else
            {
                Debug.LogWarning("[HeadAndHandsAvatarInputDual] Meta Rig GameObject not assigned.");
            }
            
            input = new HeadAndHandsInput(this);
            avatarManager.input.Add((IHeadAndHandsInput)input);
            Debug.Log("[HeadAndHandsAvatarInputDual] Successfully registered with AvatarManager");
        }

        private void OnDestroy()
        {
            if (avatarManager)
            {
                avatarManager.input?.Remove((IHeadAndHandsInput)input);
            }
        }
        
        private InputVar<Pose> Head()
        {
            Transform cam = null;

            if (rigSwitcher.IsInMR && ovrCameraRig)
            {
                cam = ovrCameraRig.centerEyeAnchor;
            }
            else if (!rigSwitcher.IsInMR && openXROrigin)
            {
                cam = openXROrigin.Camera?.transform;
            }

            if (!cam)
            {
                return InputVar<Pose>.invalid;
            }
                    
            cam.GetPositionAndRotation(out var p, out var r);
            return new InputVar<Pose>(new Pose(p, r));
        }
        
        private InputVar<Pose> LeftHand()
        {
            if (rigSwitcher.IsInMR && ovrCameraRig)
            {
                var hand = ovrCameraRig.leftHandAnchor;
                if (hand)
                {
                    hand.GetPositionAndRotation(out var p, out var r);
                    return new InputVar<Pose>(new Pose(p, r));
                }
                return InputVar<Pose>.invalid;
            }
            else if (!rigSwitcher.IsInMR && modalityManager)
            {
                var controller = modalityManager.leftController;
                if (controller && controller.activeInHierarchy)
                {
                    var trans = controller.transform;
                    trans.GetPositionAndRotation(out var p, out var r);
                    return new InputVar<Pose>(new Pose(p, r));
                }
            }
            
            return InputVar<Pose>.invalid;
        }
        
        private InputVar<Pose> RightHand()
        {
            if (rigSwitcher.IsInMR && ovrCameraRig)
            {
                var hand = ovrCameraRig.rightHandAnchor;
                if (hand)
                {
                    hand.GetPositionAndRotation(out var p, out var r);
                    return new InputVar<Pose>(new Pose(p, r));
                }
                return InputVar<Pose>.invalid;
            }
            else if (!rigSwitcher.IsInMR && modalityManager)
            {
                var controller = modalityManager.rightController;
                if (controller && controller.activeInHierarchy)
                {
                    var trans = controller.transform;
                    trans.GetPositionAndRotation(out var p, out var r);
                    return new InputVar<Pose>(new Pose(p, r));
                }
            }
            
            return InputVar<Pose>.invalid;
        }
        
        private InputVar<float> LeftGrip()
        {
            if (rigSwitcher.IsInMR)
            {
                return InputVar<float>.invalid;
            }

            if (!leftInteractor && modalityManager && modalityManager.leftController)
            {
                leftInteractor = modalityManager.leftController.GetComponentInChildren<NearFarInteractor>();
            }
            
            return leftInteractor 
                   && leftInteractor.selectInput.TryReadValue(out var grip)
                ? new InputVar<float>(grip)
                : InputVar<float>.invalid;
        }
        
        private InputVar<float> RightGrip()
        {
            if (rigSwitcher.IsInMR)
            {
                return InputVar<float>.invalid;
            }

            if (!rightInteractor && modalityManager && modalityManager.rightController)
            {
                rightInteractor = modalityManager.rightController.GetComponentInChildren<NearFarInteractor>();
            }
            
            return rightInteractor 
                   && rightInteractor.selectInput.TryReadValue(out var grip) 
                ? new InputVar<float>(grip)
                : InputVar<float>.invalid;  
        }
    }
}
