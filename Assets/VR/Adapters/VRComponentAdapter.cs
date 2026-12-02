using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
public sealed class VRComponentAdapter : MonoBehaviour
{
 public int Index {get;private set;}
 VRComponentSelectionBridge bridge;
 XRSimpleInteractable target;
 bool selected;
 readonly HashSet<object> hovering=new HashSet<object>();
 readonly List<(Renderer renderer,int slot,MaterialPropertyBlock original,Color color)> originals=new List<(Renderer,int,MaterialPropertyBlock,Color)>();
 public void Initialize(VRComponentSelectionBridge owner,int index,Renderer[] renderers)
 {
  bridge=owner;Index=index;target=GetComponent<XRSimpleInteractable>();
  foreach(var r in renderers)for(int i=0;i<r.sharedMaterials.Length;i++)
  {
   var material=r.sharedMaterials[i];if(material==null||!material.HasProperty("_BaseColor"))continue;
   var block=new MaterialPropertyBlock();r.GetPropertyBlock(block,i);
   originals.Add((r,i,block,material.GetColor("_BaseColor")));
  }
 }
 void OnEnable(){if(target==null)return;target.hoverEntered.AddListener(Enter);target.hoverExited.AddListener(Exit);target.selectEntered.AddListener(Select);}
 void OnDisable(){if(target!=null){target.hoverEntered.RemoveListener(Enter);target.hoverExited.RemoveListener(Exit);target.selectEntered.RemoveListener(Select);}hovering.Clear();Restore();}
 void Enter(HoverEnterEventArgs args){hovering.Add(args.interactorObject);Paint();}
 void Exit(HoverExitEventArgs args){hovering.Remove(args.interactorObject);Paint();}
 void Select(SelectEnterEventArgs args){bridge.Select(this);}
 public void SetSelected(bool value){selected=value;Paint();}
 void Restore(){foreach(var entry in originals)if(entry.renderer!=null)entry.renderer.SetPropertyBlock(entry.original,entry.slot);}
 void Paint()
 {
  Restore();if(!selected&&hovering.Count==0)return;
  foreach(var entry in originals)
  {
   if(entry.renderer==null)continue;
   var block=new MaterialPropertyBlock();entry.renderer.GetPropertyBlock(block,entry.slot);
   block.SetColor("_BaseColor",Color.Lerp(entry.color,selected?new Color(0.1f,1f,0.4f):new Color(0.2f,0.7f,1f),0.7f));
   entry.renderer.SetPropertyBlock(block,entry.slot);
  }
 }
}
