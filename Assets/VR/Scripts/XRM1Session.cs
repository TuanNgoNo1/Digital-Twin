using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
public sealed class XRM1Session : MonoBehaviour
{
 GameObject rig;
 Camera desktop;
 AudioListener desktopListener;
 string desktopTag;
 bool ownsLoader;
 static bool sessionOwnsLoader;
 int desktopMask;
 CameraClearFlags desktopClearFlags;
 Color desktopBackground;
 bool desktopPrepared;
 public bool InitializationFinished { get; private set; }
 UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager inputActions;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Register()
 {
  SceneManager.sceneLoaded -= Loaded;
  SceneManager.sceneLoaded += Loaded;
 }
 static void Loaded(Scene scene, LoadSceneMode mode)
 {
  if(scene.name!="Sy_scene" && scene.name!="StartScene") return;
  // Opt in on PC so ordinary desktop Play never starts the headset runtime.
  if(Application.platform!=RuntimePlatform.Android && !Array.Exists(Environment.GetCommandLineArgs(),a=>a=="-vr") && PlayerPrefs.GetInt("DigitalTwin.M1.EnableVR",0)!=1) return;
  if(FindFirstObjectByType<XRM1Session>()!=null) return;
  var host=new GameObject("XR M1 Session"); SceneManager.MoveGameObjectToScene(host,scene);
  host.AddComponent<XRM1Session>().PrepareDesktop();
 }
 void PrepareDesktop()
 {
  foreach(var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
   if(camera.gameObject.scene==gameObject.scene && camera.enabled && camera.targetTexture==null) { desktop=camera;break; }
  if(desktop==null)return;
  desktopMask=desktop.cullingMask;desktopClearFlags=desktop.clearFlags;desktopBackground=desktop.backgroundColor;
  desktop.cullingMask=0;desktop.clearFlags=CameraClearFlags.SolidColor;desktop.backgroundColor=Color.black;
  desktopPrepared=true;
 }
 void RestoreDesktopPresentation()
 {
  if(!desktopPrepared || desktop==null)return;
  desktop.cullingMask=desktopMask;desktop.clearFlags=desktopClearFlags;desktop.backgroundColor=desktopBackground;
 }
 IEnumerator Start()
 {
  yield return InitializeSession();
  if(rig==null) RestoreDesktopPresentation();
  InitializationFinished=true;
 }
 IEnumerator InitializeSession()
 {
  yield return null; yield return null;
  var config=Resources.Load<XRM1Config>("XRM1Config");
  var manager=XRGeneralSettings.Instance!=null?XRGeneralSettings.Instance.Manager:null;
  if(config==null || config.rigPrefab==null || manager==null) { Debug.LogWarning("[XR M1] Missing configuration; desktop retained."); yield break; }
  if(FindFirstObjectByType<XROrigin>()!=null) { Debug.LogWarning("[XR M1] Existing origin; refusing duplicate."); yield break; }
  if(desktop==null) desktop=Camera.main;
  if(desktop==null)
   foreach(var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
    if(camera.gameObject.scene==gameObject.scene && camera.enabled && camera.targetTexture==null) { desktop=camera;break; }
  if(desktop==null) { Debug.LogError("[XR M1] No scene camera available for XR initialization."); yield break; }
  inputActions=config.rigPrefab.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.InputActionManager>();
  if(inputActions!=null) inputActions.EnableInput();
  if(manager.activeLoader==null) { ownsLoader=true;sessionOwnsLoader=true; yield return manager.InitializeLoader(); }
  if(manager.activeLoader==null) { Debug.LogWarning("[XR M1] XR unavailable; desktop retained."); yield break; }
  manager.StartSubsystems();
  // Give the display subsystem time to start before replacing the desktop view.
  float deadline=Time.realtimeSinceStartup+5f;
  var displays=new System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem>();
  bool running=false;
  while(Time.realtimeSinceStartup<deadline) {
   SubsystemManager.GetSubsystems(displays); running=displays.Exists(d=>d.running);
   if(running) break; yield return null;
  }
  if(!running) { Debug.LogWarning("[XR M1] No running XR display; desktop retained."); if(ownsLoader){manager.StopSubsystems();manager.DeinitializeLoader();ownsLoader=false;} yield break; }
  desktopTag=desktop.tag; desktop.tag="Untagged"; desktop.enabled=false;
  desktopListener=desktop.GetComponent<AudioListener>(); if(desktopListener!=null) desktopListener.enabled=false;
  rig=Instantiate(config.rigPrefab);
  SceneManager.MoveGameObjectToScene(rig,gameObject.scene);
  if(gameObject.scene.name=="Sy_scene") rig.AddComponent<VRComponentSelectionBridge>();
  else
  {
   var interactionManager=rig.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRInteractionManager>();
   foreach(var ray in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>(true))
   {
    ray.interactionManager=interactionManager;
    ray.enableUIInteraction=true;
    ray.blockUIOnInteractableSelection=false;
    ray.lineType=UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor.LineType.StraightLine;
    ray.interactionLayers=1;
    ray.raycastTriggerInteraction=QueryTriggerInteraction.Collide;
    ray.transform.parent.gameObject.AddComponent<VRControllerTrackingGuard>().Initialize(ray);
   }
   rig.AddComponent<VRPracticeInput>().Initialize(interactionManager);
  }
  rig.transform.position=desktop.transform.position;
  rig.transform.rotation=Quaternion.Euler(0,desktop.transform.eulerAngles.y,0);
  var origin=rig.GetComponent<XROrigin>();
  float poseDeadline=Time.realtimeSinceStartup+15f;
  bool headTracked=false;
  while(Time.realtimeSinceStartup<poseDeadline)
  {
   var head=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
   headTracked=head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool tracked)&&tracked;
   if(headTracked) break;
   yield return null;
  }
  if(headTracked)
  {
   // Wait for the pose driver to consume the first tracked pose, then place the
   // eyes at the existing viewing point. Floor tracking and camera offset stay intact.
   yield return null;
   Vector3 viewingPoint=desktop.transform.position - rig.transform.forward * config.viewingDistanceBack;
   var model=gameObject.scene.name=="Sy_scene" ? GameObject.Find("3D_Thay_Tien_1") : null;
   if(model!=null)
   {
    var renderers=model.GetComponentsInChildren<Renderer>();
    if(renderers.Length>0)
    {
     Bounds bounds=renderers[0].bounds;
     foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
     viewingPoint.x=bounds.center.x;
     viewingPoint.y=bounds.center.y;
    }
   }
   origin.MoveCameraToWorldLocation(viewingPoint);
   var spatial=FindFirstObjectByType<PracticalWorldSpace>();
   if(spatial!=null) spatial.VrLayoutActive=true;
   rig.AddComponent<VRPracticeLayout>().Initialize(origin.Camera,viewingPoint,rig.transform.rotation);
   Debug.Log("[XR M1] Standing position calibrated from tracked head pose; root="+rig.transform.position);
  }
  else Debug.LogWarning("[XR M1] No tracked head pose within 15 seconds; standing calibration not completed.");
  foreach(var node in new[]{UnityEngine.XR.XRNode.LeftHand,UnityEngine.XR.XRNode.RightHand})
  {
   var device=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
   bool tracked=device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked,out bool value)&&value;
   Debug.Log("[XR M1] "+node+" device="+device.name+" valid="+device.isValid+" tracked="+tracked);
  }
  Debug.Log("[XR M1] "+gameObject.scene.name+" standing rig active: Floor tracking, two rays, no locomotion. Hardware validation still required.");
 }
 void OnDestroy()
 {
  if(rig!=null) Destroy(rig);
  if(inputActions!=null) inputActions.DisableInput();
  if(desktop!=null){desktop.tag=desktopTag??desktop.tag;desktop.enabled=true;}
  if(desktopListener!=null)desktopListener.enabled=true;
  RestoreDesktopPresentation();
 }
 void OnApplicationQuit()
 {
  if(sessionOwnsLoader && XRGeneralSettings.Instance!=null && XRGeneralSettings.Instance.Manager!=null)
  {
   var manager=XRGeneralSettings.Instance.Manager;manager.StopSubsystems();manager.DeinitializeLoader();sessionOwnsLoader=false;
  }
 }
}
