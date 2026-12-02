using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;
public static class XRM1Builder
{
 const string Sample="Assets/Samples/XR Interaction Toolkit/3.3.1/Starter Assets/";
 [MenuItem("Tools/Digital Twin/VR Milestone 1/Enable VR for next Play")]
 public static void EnableVR(){PlayerPrefs.SetInt("DigitalTwin.M1.EnableVR",1);PlayerPrefs.Save();Debug.Log("[XR M1] VR enabled for Sy_scene. Start Quest Link before Play.");}
 [MenuItem("Tools/Digital Twin/VR Milestone 1/Desktop mode")]
 public static void Desktop(){PlayerPrefs.DeleteKey("DigitalTwin.M1.EnableVR");PlayerPrefs.Save();Debug.Log("[XR M1] Desktop mode enabled.");}
 public static string Build()
 {
  const string output="Assets/VR/Prefabs/XR_PlayerRig.prefab";
  if(AssetDatabase.LoadAssetAtPath<GameObject>(output)!=null) return "Prefab already exists; not overwritten.";
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Sample+"Prefabs/XR Origin (XR Rig).prefab");
  var stage=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
  var root=(GameObject)PrefabUtility.InstantiatePrefab(source,stage);
  PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
  try {
   root.SetActive(false); root.name="XR_PlayerRig";
   var origin=root.GetComponent<XROrigin>();
   foreach(var c in root.GetComponents<Component>()) if(!(c is Transform)&&!(c is XROrigin)&&!(c is InputActionManager)) Object.DestroyImmediate(c);
   foreach(Transform child in root.transform.Cast<Transform>().ToArray()) if(child.name!="Camera Offset") Object.DestroyImmediate(child.gameObject);
   var offset=root.transform.Find("Camera Offset");
   foreach(Transform child in offset.Cast<Transform>().ToArray()) if(child.name!="Main Camera"&&child.name!="Left Controller"&&child.name!="Right Controller") Object.DestroyImmediate(child.gameObject);
   var manager=root.AddComponent<XRInteractionManager>();
   var actions=AssetDatabase.LoadAssetAtPath<InputActionAsset>(Sample+"XRI Default Input Actions.inputactions");
   var refs=AssetDatabase.LoadAllAssetsAtPath(Sample+"XRI Default Input Actions.inputactions").OfType<InputActionReference>().ToArray();
   foreach(string side in new[]{"Left","Right"}) {
    var hand=offset.Find(side+" Controller");
    foreach(var c in hand.GetComponents<Component>()) if(!(c is Transform)&&!(c is TrackedPoseDriver)) Object.DestroyImmediate(c);
    foreach(Transform child in hand.Cast<Transform>().ToArray()) if(child.name!=side+" Controller Visual") Object.DestroyImmediate(child.gameObject);
    foreach(var c in hand.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(c);
    // Restore the original tracked pose driver; visuals need no animation scripts in M1.
    UnityEditorInternal.ComponentUtility.CopyComponent(source.transform.Find("Camera Offset/"+side+" Controller").GetComponent<TrackedPoseDriver>());
    UnityEditorInternal.ComponentUtility.PasteComponentAsNew(hand.gameObject);
    foreach(Transform t in hand.GetComponentsInChildren<Transform>(true)) { GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); t.gameObject.SetActive(true); }
    var rayObject=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Sample+"Prefabs/Interactors/Ray Interactor.prefab"),hand,false);
    rayObject.name="XR Ray Interactor";
    var ray=rayObject.GetComponent<XRRayInteractor>();
    ray.interactionManager=manager; ray.lineType=XRRayInteractor.LineType.StraightLine; ray.maxRaycastDistance=10f; ray.enableUIInteraction=false;
    ray.selectInput.inputActionReferencePerformed=refs.First(r=>r.action.actionMap.name=="XRI "+side+" Interaction"&&r.action.name=="UI Press");
    ray.selectInput.inputActionReferenceValue=refs.First(r=>r.action.actionMap.name=="XRI "+side+" Interaction"&&r.action.name=="UI Press Value");
    rayObject.SetActive(true);
   }
   origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Floor; origin.CameraYOffset=0f;
   origin.Camera.nearClipPlane=0.01f; origin.Camera.farClipPlane=200f;
   origin.Camera.cullingMask &= ~((1<<29)|(1<<30));
   root.SetActive(true);
   var prefab=PrefabUtility.SaveAsPrefabAsset(root,output);
   var config=ScriptableObject.CreateInstance<XRM1Config>(); config.rigPrefab=prefab;
   AssetDatabase.CreateAsset(config,"Assets/VR/Resources/XRM1Config.asset");
   var general=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
   general.InitManagerOnStart=false; EditorUtility.SetDirty(general); AssetDatabase.SaveAssetIfDirty(general);
   return "Created standing rig and config; manual XR startup enabled. No scenes saved.";
  } finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage); }
 }
}
