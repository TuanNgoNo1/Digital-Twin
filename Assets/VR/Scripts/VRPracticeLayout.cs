using UnityEngine;

/// <summary>Scene-fixed VR panels, independent of head rotation and desktop framing.</summary>
[DefaultExecutionOrder(1000)]
public sealed class VRPracticeLayout : MonoBehaviour
{
 Camera eye;
 Vector3 anchor;
 Quaternion facing;
 readonly Vector3[] corners=new Vector3[4];
 public void Initialize(Camera camera,Vector3 viewingPoint,Quaternion rotation)
 { eye=camera;anchor=viewingPoint;facing=Quaternion.Euler(0,rotation.eulerAngles.y,0); }
 void LateUpdate()
 {
  if(eye==null)return;
  Canvas workspace=null,returnCanvas=null;
  foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
  {
   if(canvas.gameObject.scene!=gameObject.scene || !canvas.isRootCanvas)continue;
   switch(canvas.name)
   {
    case "PracticalWorkspace_Canvas": workspace=canvas;Place(canvas,null,0.68f,1.3f,-35f,-3f);break;
    case "StepNavigation_Canvas": Place(canvas,"StepNavigationBar",1.8f,1.7f,0f,23f);break;
    case "PDTwinPointRuntime_Canvas": Place(canvas,"PTITStatusBar",1.8f,1.7f,0f,29f);break;
    case "GuideReturn_Canvas": returnCanvas=canvas;Place(canvas,"GuideReturnButton",0.28f,1.3f,-35f,-24f);break;
    case "StepResultPopup_Canvas": Place(canvas,"Card",0.72f,0.8f,0f,0f);break;
    default:
     if(canvas.name.Contains("HMI"))Place(canvas,"HMI_Screen",0.7f,1.35f,35f,-3f);
     break;
   }
  }
  if(workspace!=null && returnCanvas!=null)PlaceReturnBelowWorkspace(workspace,returnCanvas);
 }
 void PlaceReturnBelowWorkspace(Canvas workspace,Canvas returnCanvas)
 {
  var button=returnCanvas.transform.Find("GuideReturnButton") as RectTransform;
  if(button==null)return;
  Transform frame=workspace.transform;
  bool found=false;Bounds content=default;
  foreach(Transform child in frame)
  {
   if(!child.gameObject.activeSelf || child.name=="PageBackground" || child.name.StartsWith("ModelPanel"))continue;
   if(!(child is RectTransform rect))continue;
   rect.GetWorldCorners(corners);
   foreach(var corner in corners)
   {
    Vector3 local=frame.InverseTransformPoint(corner);
    if(!found){content=new Bounds(local,Vector3.zero);found=true;}else content.Encapsulate(local);
   }
  }
  if(!found)return;
  returnCanvas.transform.rotation=frame.rotation;
  button.GetWorldCorners(corners);
  Bounds buttonBounds=new Bounds(frame.InverseTransformPoint(corners[0]),Vector3.zero);
  for(int i=1;i<4;i++)buttonBounds.Encapsulate(frame.InverseTransformPoint(corners[i]));
  // Place below the actual bottom edge, including Reset/Previous buttons and shadows.
  float gap=0.08f/Mathf.Max(Mathf.Abs(frame.lossyScale.y),0.00001f);
  Vector3 delta=new Vector3(content.min.x-buttonBounds.min.x,
   content.min.y-gap-buttonBounds.max.y,content.center.z-buttonBounds.center.z);
  returnCanvas.transform.position+=frame.TransformVector(delta);
 }
 void Place(Canvas canvas,string contentName,float width,float distance,float yaw,float pitch)
 {
  var root=canvas.transform as RectTransform;
  if(root==null)return;
  bool found=false;Bounds bounds=default;
  foreach(Transform child in root)
  {
   if(contentName!=null && child.name!=contentName)continue;
   if(contentName==null && (!child.gameObject.activeSelf || child.name=="PageBackground" || child.name.StartsWith("ModelPanel")))continue;
   if(!(child is RectTransform rect))continue;
   rect.GetWorldCorners(corners);
   foreach(var corner in corners)
   {
    Vector3 local=root.InverseTransformPoint(corner);
    if(!found){bounds=new Bounds(local,Vector3.zero);found=true;}else bounds.Encapsulate(local);
   }
  }
  if(!found || bounds.size.x<0.001f)return;
  canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=eye;
  Quaternion rotation=facing*Quaternion.Euler(-pitch,yaw,0);
  float scale=width/bounds.size.x;
  Vector3 center=anchor+rotation*Vector3.forward*distance;
  root.rotation=rotation;
  float parentScale=root.parent!=null?root.parent.lossyScale.x:1f;
  root.localScale=Vector3.one*(scale/Mathf.Max(Mathf.Abs(parentScale),0.00001f));
  root.position=center-rotation*(bounds.center*scale);
 }
}
