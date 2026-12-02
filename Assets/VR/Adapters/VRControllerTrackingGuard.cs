using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
[DefaultExecutionOrder(-100)]
public sealed class VRControllerTrackingGuard : MonoBehaviour
{
 XRNode node;TrackedPoseDriver driver;XRRayInteractor ray;XRInteractorLineVisual line;
 Renderer[] visuals;bool fallback;bool? previousTracked;
 public void Initialize(XRRayInteractor interactor)
 {
  ray=interactor;driver=GetComponent<TrackedPoseDriver>();line=ray.GetComponent<XRInteractorLineVisual>();
  node=name.StartsWith("Left")?XRNode.LeftHand:XRNode.RightHand;
  visuals=GetComponentsInChildren<Renderer>(true);
  ray.uiPressInput=ray.selectInput;
  ray.rayOriginTransform=ray.transform;
  if(line!=null)line.overrideInteractorLineOrigin=false;
  SetVisible(false);
 }
 void Update()
 {
  if(ray==null||driver==null)return;
  var device=InputDevices.GetDeviceAtXRNode(node);
  bool tracked=device.isValid&&device.TryGetFeatureValue(CommonUsages.isTracked,out bool yes)&&yes;
  bool pose=tracked&&device.TryGetFeatureValue(CommonUsages.trackingState,out InputTrackingState state)&&(state&(InputTrackingState.Position|InputTrackingState.Rotation))==(InputTrackingState.Position|InputTrackingState.Rotation);
  var action=driver.trackingStateInput.reference;
  bool actionTracked=action!=null&&action.action.enabled&&(action.action.ReadValue<int>()&3)==3;
  var positionAction=driver.positionInput.reference;
  bool actionPoseUsable=actionTracked && positionAction!=null && positionAction.action.enabled &&
   positionAction.action.ReadValue<Vector3>().sqrMagnitude>0.000001f;
  // Latch fallback for this session. Transient action states otherwise switch
  // the pose driver back on and overwrite a valid native pose with zero.
  bool useNative=fallback || (pose&&!actionPoseUsable);
  if(useNative!=fallback)
  {
   fallback=useNative;driver.enabled=!fallback;
   ray.selectInput.inputSourceMode=fallback?XRInputButtonReader.InputSourceMode.ManualValue:XRInputButtonReader.InputSourceMode.InputActionReference;
   Debug.Log("[XR M2] "+node+" pose source="+(fallback?"XR native fallback":"Input System"));
  }
  if(fallback)
  {
   if(pose && device.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 position)&&device.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rotation))transform.SetLocalPositionAndRotation(position,rotation);
   device.TryGetFeatureValue(CommonUsages.trigger,out float trigger);
   ray.selectInput.QueueManualState(pose&&trigger>=0.75f,pose?trigger:0);
  }
  SetVisible(fallback?pose:actionPoseUsable);
  UpdateAim();
 }
 void UpdateAim()
 {
  if(ray==null || !ray.enabled)return;
  // Read aim from the same native device as grip tracking. Input System can
  // retain stale devices after restarting OpenXR in Editor Play mode.
  var device=InputDevices.GetDeviceAtXRNode(node);
  if(device.TryGetFeatureValue(new InputFeatureUsage<Vector3>("PointerPosition"),out var position) &&
     device.TryGetFeatureValue(new InputFeatureUsage<Quaternion>("PointerRotation"),out var rotation) &&
     rotation.x*rotation.x+rotation.y*rotation.y+rotation.z*rotation.z+rotation.w*rotation.w > 0.5f)
  {
   var space=transform.parent;
   ray.transform.SetPositionAndRotation(space.TransformPoint(position),space.rotation*rotation);
  }
  else
  {
   // No guessed grip-to-aim offset when a runtime does not expose aim.
   ray.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
  }
 }
 void SetVisible(bool tracked)
 {
  if(previousTracked==tracked)return;previousTracked=tracked;
  ray.enabled=tracked;if(line!=null)line.enabled=tracked;
  foreach(var renderer in visuals)if(renderer!=null)renderer.enabled=tracked;
 }
 void OnDisable(){if(ray!=null)SetVisible(false);}
}
