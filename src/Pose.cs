using System;
using UnityEngine;
public partial class Panel {
 static readonly string[] labels={"Root","Hips","Head","LeftUpperArm","LeftLowerArm","LeftHand","RightUpperArm","RightLowerArm","RightHand","LeftUpperLeg","LeftLowerLeg","LeftFoot","RightUpperLeg","RightLowerLeg","RightFoot","Spine"};
 static readonly int[] parent={0,0,15,15,3,4,15,6,7,1,9,10,1,12,13,1};
 Transform[] rig=new Transform[24];float[] tx=new float[168],rx=new float[168];
 bool ready,linked;int owner;float retry;
 void BindRig(float t){
  int id=actor?actor.GetInstanceID():0;
  if(owner!=id){ClearVisual();owner=id;ready=false;retry=0;}
  if(!actor||t<retry)return;
  if(ready){for(int i=1;i<24;i++)if(!rig[i])ready=false;if(ready)return;}
  retry=t+10;
  try{
   var list=actor.GetComponentsInChildren<Transform>(true);
   string[] bones={"","bn_Sacrum","bn_Head","bn_l_Shoulder","bn_l_Elbow","bn_l_Wrist","bn_r_Shoulder","bn_r_Elbow","bn_r_Wrist","bn_l_Hip","bn_l_Knee","bn_l_Ankle","bn_r_Hip","bn_r_Knee","bn_r_Ankle","bn_SpineMiddle","bn_Root","bn_SpineBottom","bn_Neck","bn_l_Clavicle","bn_r_Clavicle","bn_l_Ball","bn_r_Ball","bn_Head_End_ToDelete"};
   int hits=0;Array.Clear(rig,0,24);
   foreach(var tr in list){int i=Array.IndexOf(bones,tr.name);if(i>0&&!rig[i]){rig[i]=tr;hits++;}}
   ready=hits==23;Debug.Log("CT Aava bones "+hits+"/23");  }catch(Exception e){Debug.LogWarning("CT rig: "+e.Message);}
 }
 [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp] void Capture(){
  Array.Clear(tx,0,72);
  if(actor)for(int i=0;i<(ready?24:1);i++){
   var bone=i==0?actor:rig[i];if(!bone){ready=false;break;}
   var v=bone.position;tx[i*3]=v.x;tx[i*3+1]=v.y;tx[i*3+2]=v.z;int j=72+i*4;var q=bone.rotation;tx[j]=q.x;tx[j+1]=q.y;tx[j+2]=q.z;tx[j+3]=q.w;
  }
  PoseWire.Write(outgoing,tx,++frameNo,!actor?0:ready?2:1);
 }
 Vector3 Point(int i)=>new Vector3(rx[i*3],rx[i*3+1],rx[i*3+2]);
 void Preview(){
  if(!actor||!status.StartsWith("Linked"))return;
  var cam=Camera.main;if(!cam)return;
  bool loop=Self();if(!overlay)return;var shift=Vector3.zero;
  var root=cam.WorldToScreenPoint(remote+shift);if(root.z<=0.1f)return;
  GUI.Box(new Rect(root.x-40,Screen.height-root.y-15,80,30),loop?"SELF":"PEER");
  if(!linked||Event.current.type!=EventType.Repaint)return;
  var old=GUI.color;try{GUI.color=Color.cyan;
   for(int i=2;i<16;i++){
    var a=cam.WorldToScreenPoint(Point(i)+shift);var b=cam.WorldToScreenPoint(Point(parent[i])+shift);
    if(a.z<0.1f||b.z<0.1f)continue;
    for(int k=0;k<9;k++){var q=Vector3.Lerp(a,b,k/9f);GUI.DrawTexture(new Rect(q.x-2,Screen.height-q.y-2,4,4),Texture2D.whiteTexture);}
   }
  }finally{GUI.color=old;}
 }
 bool IPAddressLoop()=>peer!=null&&System.Net.IPAddress.IsLoopback(peer.Address);
}
