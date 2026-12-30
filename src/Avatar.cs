using UnityEngine;
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using U=UnityEngine.Object;
// Only renderers and empty transforms; no copied game logic.
sealed class Avatar {
 public GameObject root=new GameObject("CT_Visual");
 public Transform[] targets=new Transform[24];
 Dictionary<int,Transform> copies=new();
 public void Build(Transform actor,Transform[] rig){
  root.SetActive(false);
  for(int i=0;i<24;i++){
   var src=i==0?actor:rig[i];var dst=new GameObject("CT_"+src.name).transform;
   dst.SetParent(root.transform,false);dst.position=src.position;dst.rotation=src.rotation;dst.localScale=src.lossyScale;
   targets[i]=copies[src.GetInstanceID()]=dst;
  }
  int count=0;
  foreach(var src in actor.GetComponentsInChildren<SkinnedMeshRenderer>(false)){
   if(!src.enabled||!src.sharedMesh||src.forceRenderingOff)continue;
   var bones=src.bones;if(bones.Length==0)continue;
   var list=new Il2CppReferenceArray<Transform>(bones.Length);
   for(int i=0;i<bones.Length;i++)list[i]=bones[i]?Copy(bones[i]):targets[0];
   var obj=new GameObject("CT_mesh");obj.layer=src.gameObject.layer;obj.transform.SetParent(Copy(src.transform),false);
   var dst=obj.AddComponent<SkinnedMeshRenderer>();dst.sharedMesh=src.sharedMesh;dst.sharedMaterials=src.sharedMaterials;dst.bones=list;
   dst.rootBone=src.rootBone?Copy(src.rootBone):targets[0];dst.updateWhenOffscreen=true;dst.localBounds=src.localBounds;
   count++;Debug.Log("CT skin "+src.name+" "+bones.Length);
  }
  Debug.Log("CT built skins="+count+" nodes="+copies.Count);
  if(count==0)throw new Exception("No skins");
 }
 Transform Copy(Transform src){
  int id=src.GetInstanceID();if(copies.TryGetValue(id,out var dst))return dst;
  var p=src.parent?Copy(src.parent):root.transform;
  dst=new GameObject("CT_node").transform;dst.SetParent(p,false);dst.localPosition=src.localPosition;dst.localRotation=src.localRotation;dst.localScale=src.localScale;
  return copies[id]=dst;
 }
 public void Remove(){if(root){root.SetActive(false);U.Destroy(root);}}
}
public partial class Panel {
 Avatar model;bool overlay=true;float rebuild;int frameNo,seen;bool fresh;
 void ClearVisual(){motion.Reset();model?.Remove();model=null;linked=false;fresh=false;rebuild=0;}
 bool Self()=>false;
 void LateUpdate(){
  RenderBot();
  // Sample once: both the visible peer harness endpoint and the visible peer's
  // skeleton must use the same timeline; physics deliberately uses latest peerBelt.
  bool showPeer=connected&&linked&&actor&&ready&&motion.HasData&&LinkFreshness.Recent(Time.realtimeSinceStartup,last)&&peerCoopScene==SceneKey()&&!movie&&!theirMovie&&!camp&&!theirCamp&&status=="Linked pose"&&!(Self()&&overlay);
  float[] a=null,b=null;float k=0;bool displayedGrip=false;visualBeltReady=false;
  if(showPeer){
   k=motion.Sample(Time.realtimeSinceStartupAsDouble,out a,out b);
   int j=Motion.BeltOffset;
   visualPeerBelt=Vector3.Lerp(new Vector3(a[j],a[j+1],a[j+2]),new Vector3(b[j],b[j+1],b[j+2]),k);
   displayedGrip=(k<.5f?a:b)[Motion.GripOffset]>.5f;visualReceiverLength=Mathf.Lerp(a[Motion.RopeLengthOffset],b[Motion.RopeLengthOffset],k);visualBeltReady=true;
  }
  try{GripPose(a,b,k);RenderNativeRopes();RenderTether();}catch(Exception e){UndoGrip();if(Time.realtimeSinceStartup-ropeLastWarn>10){ropeLastWarn=Time.realtimeSinceStartup;Events.Log("CT remote rope render: "+e.Message);}}
  try{
   Transmit();
   if(!showPeer){if(model!=null&&model.root)model.root.SetActive(false);
return;}
   if(model==null||!model.root){if(Time.realtimeSinceStartup<rebuild)return;model=new Avatar();model.Build(actor,rig);}
   var m=model;
   for(int i=0;i<24;i++){
    int j=72+4*i,o=i*3;
    var qa=new Quaternion(a[j],a[j+1],a[j+2],a[j+3]);var qb=new Quaternion(b[j],b[j+1],b[j+2],b[j+3]);
    var v=Vector3.Lerp(new Vector3(a[o],a[o+1],a[o+2]),new Vector3(b[o],b[o+1],b[o+2]),k);
    m.targets[i].SetPositionAndRotation(v,Quaternion.Slerp(qa,qb,k));
   }
   if(displayedGrip)AlignRemoteHands(m.targets);
   if(!m.root.activeSelf)m.root.SetActive(true);
  }catch(Exception e){model?.Remove();model=null;rebuild=Time.realtimeSinceStartup+10;Debug.LogError("CT model "+e);}
 }
}
