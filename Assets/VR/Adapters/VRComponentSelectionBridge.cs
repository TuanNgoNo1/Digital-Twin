using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
public sealed class VRComponentSelectionBridge : MonoBehaviour
{
 bool initialized;
 readonly System.Collections.Generic.List<GameObject> owned=new System.Collections.Generic.List<GameObject>();
 public VRComponentAdapter Selected {get;private set;}
 public event Action<int,string,string> ComponentSelected;
 void Start()
 {
  if(initialized)return;
  initialized=true;
  var model=GameObject.Find("3D_Thay_Tien_1"); if(model==null)return;
  var manager=GetComponent<XRInteractionManager>();
  foreach(var ray in GetComponentsInChildren<XRRayInteractor>(true))
  {
   ray.interactionManager=manager;ray.lineType=XRRayInteractor.LineType.StraightLine;ray.maxRaycastDistance=10;
   ray.interactionLayers=1;ray.enableUIInteraction=true;ray.blockUIOnInteractableSelection=false;
   ray.transform.parent.gameObject.AddComponent<VRControllerTrackingGuard>().Initialize(ray);
  }
  gameObject.AddComponent<VRPracticeInput>().Initialize(manager);
  foreach(int index in new[]{0,1,2,3,4})
  {
   var names=PageTwoPartsController.ComponentTransformNames(index);
   if(index==0)names=new[]{"PLC","PC3"};
   var roots=model.GetComponentsInChildren<Transform>(true).Where(t=>names.Contains(t.name,StringComparer.OrdinalIgnoreCase)).ToArray();
   var renderers=roots.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray();
   if(renderers.Length==0){Debug.LogWarning("[XR M2] Missing "+PageTwoPartsController.ComponentId(index));continue;}
   var target=new GameObject("VRComponent_"+PageTwoPartsController.ComponentId(index));owned.Add(target);target.SetActive(false);target.transform.SetParent(model.transform,false);
   var interactable=target.AddComponent<XRSimpleInteractable>();interactable.interactionManager=manager;interactable.interactionLayers=1;
   foreach(var r in renderers)
   {
    var existing=r.GetComponents<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
    if(existing.Length>0)interactable.colliders.AddRange(existing);
    else
    {
     // Proxies live only for VR, follow each renderer, and do not alter sockets.
     var proxy=new GameObject("VRSelectionCollider");owned.Add(proxy);proxy.transform.SetParent(r.transform,false);
     var box=proxy.AddComponent<BoxCollider>();box.center=r.localBounds.center;box.size=r.localBounds.size;box.isTrigger=true;
     interactable.colliders.Add(box);
    }
   }
   target.AddComponent<VRComponentAdapter>().Initialize(this,index,renderers);
   target.SetActive(true);
  }
  foreach(var ray in GetComponentsInChildren<XRRayInteractor>(true))ray.raycastTriggerInteraction=QueryTriggerInteraction.Collide;
  Debug.Log("[XR M2] Component selection ready; hardware acceptance pending.");
 }
 void OnDestroy(){foreach(var item in owned)if(item!=null)Destroy(item);}
 public void Select(VRComponentAdapter component)
 {
  if(Selected==component)return;
  if(Selected!=null)Selected.SetSelected(false);
  Selected=component;component.SetSelected(true);
  int index=component.Index;
  ComponentSelected?.Invoke(index,PageTwoPartsController.ComponentLabel(index),PageTwoPartsController.ComponentDescription(index));
  // Sy_scene has no compatible information panel yet. M3 can subscribe to this event.
  Debug.Log("[XR M2] Selected "+PageTwoPartsController.ComponentId(index));
 }
}
