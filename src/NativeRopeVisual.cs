using System;
using UnityEngine;
using System.Collections.Generic;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
using U=UnityEngine.Object;
public partial class Panel {
 readonly int[] ropeSendCounts=new int[RopeVisualWire.Slots],ropeRecvCounts=new int[RopeVisualWire.Slots],ropePrevCounts=new int[RopeVisualWire.Slots],ropeStagingCounts=new int[RopeVisualWire.Slots];
 readonly float[][] ropeSendPoints=RopeVisualWire.Allocate(),ropeRecvPoints=RopeVisualWire.Allocate(),ropePrevPoints=RopeVisualWire.Allocate(),ropeStagingPoints=RopeVisualWire.Allocate();
 readonly LineRenderer[] remoteRopeLines=new LineRenderer[RopeVisualWire.Slots];
 readonly byte[] ropePacket=new byte[RopeVisualWire.Size+AuthWire.Tag];
 readonly HashSet<int> nativeRopeIds=new();
 int ropeSendSeq,ropeSeen;bool ropeSeenValid;float nextRopeSend,ropeReceivedAt,ropeLastWarn=-100;uint ropeScene;
 Material nativeRopeMaterial;
 [Hide]int SampleNativeRope(LogicalRope rope,float[] xyz){
  if(!rope||!rope.IsInitialized||!rope.Visible||!nativeRopeIds.Add(rope.GetInstanceID()))return 0;
  // Prefer the actual native line renderer; its coordinates can be local or world.
  var renderer=rope.LogicalRopeRenderer;
  if(renderer&&renderer.lineRenderer&&renderer.lineRenderer.enabled&&renderer.lineRenderer.gameObject.activeInHierarchy&&renderer.lineRenderer.positionCount>=2){
   var line=renderer.lineRenderer;int total=line.positionCount,n=Math.Min(total,RopeVisualWire.MaxPoints);
   for(int i=0;i<n;i++){int j=(int)Math.Round(i*(total-1d)/(n-1));var p=line.GetPosition(j);if(!line.useWorldSpace)p=line.transform.TransformPoint(p);xyz[i*3]=p.x;xyz[i*3+1]=p.y;xyz[i*3+2]=p.z;}
   return n;
  }
  // Some native ropes expose physics points rather than one combined renderer.
  float length=rope.GetLength(false,true);
  if(!float.IsFinite(length)||length<.05f||length>200)return 0;
  var points=new Il2CppSystem.Collections.Generic.List<Vector3>();
  rope.GetPositionsAlongRope(Math.Max(.05f,length/(RopeVisualWire.MaxPoints-1)),points,false);
  int count=points.Count;if(count<2)return 0;int samples=Math.Min(count,RopeVisualWire.MaxPoints);
  for(int i=0;i<samples;i++){var p=points[(int)Math.Round(i*(count-1d)/(samples-1))];xyz[i*3]=p.x;xyz[i*3+1]=p.y;xyz[i*3+2]=p.z;}
  return samples;
 }
  [Hide]int SafeSampleNativeRope(LogicalRope rope,float[] xyz){
  try{return SampleNativeRope(rope,xyz);}
  catch(Exception e){if(Time.realtimeSinceStartup-ropeLastWarn>10){ropeLastWarn=Time.realtimeSinceStartup;Events.Log("CT native rope sample: "+e.Message);}return 0;}
 }
 void CaptureNativeRopes(){
  Array.Clear(ropeSendCounts,0,ropeSendCounts.Length);nativeRopeIds.Clear();
  if(!actor||!pawn||!pawn.harness||!pawn.harness.Lifeline||movie||camp)return;
  var line=pawn.harness.Lifeline;
  try{
   ropeSendCounts[0]=SafeSampleNativeRope(line.securingRope,ropeSendPoints[0]);
   var abseil=line.abseilRig;
   if(abseil){ropeSendCounts[1]=SafeSampleNativeRope(abseil.abseilRopeA,ropeSendPoints[1]);ropeSendCounts[2]=SafeSampleNativeRope(abseil.abseilRopeATail,ropeSendPoints[2]);}
   var ascent=line.ascentRig;if(ascent)ropeSendCounts[3]=SafeSampleNativeRope(ascent.mainRope,ropeSendPoints[3]);
  }catch(Exception e){if(Time.realtimeSinceStartup-ropeLastWarn>10){ropeLastWarn=Time.realtimeSinceStartup;Events.Log("CT native rope sample: "+e.Message);}}
 }
 void TransmitNativeRopes(float t){
  if(!connected||udp==null||peer==null||t<nextRopeSend)return;nextRopeSend=t+.05f;
  CaptureNativeRopes();var b=ropePacket;b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=RopeVisualWire.Kind;
  BitConverter.TryWriteBytes(b.AsSpan(4),nonce);BitConverter.TryWriteBytes(b.AsSpan(12),ticket);
  RopeVisualWire.Write(b,unchecked(++ropeSendSeq),SceneKey(),ropeSendCounts,ropeSendPoints);
  if(AuthWire.Sign(b,RopeVisualWire.Size,roomKey))udp.Send(b,b.Length,peer);
 }
 [Hide]void ReceiveNativeRopes(byte[] b,float t){
  if(!connected||!linked)return;
  uint scene=BitConverter.ToUInt32(b,24);
  if(scene!=SceneKey())return;
  if(!RopeVisualWire.Read(b,ref ropeSeen,ropeSeenValid,out scene,ropeStagingCounts,ropeStagingPoints))return;
  bool smooth=ropeSeenValid&&ropeScene==scene&&t-ropeReceivedAt<.6f;
  for(int s=0;s<RopeVisualWire.Slots;s++){
   ropePrevCounts[s]=smooth?ropeRecvCounts[s]:0;
   Array.Copy(ropeRecvPoints[s],ropePrevPoints[s],ropeRecvPoints[s].Length);
   ropeRecvCounts[s]=ropeStagingCounts[s];Array.Copy(ropeStagingPoints[s],ropeRecvPoints[s],ropeRecvPoints[s].Length);
  }
  ropeReceivedAt=t;ropeSeenValid=true;ropeScene=scene;
 }
 void RenderNativeRopes(){
  bool show=ropeSeenValid&&actor&&ready&&linked&&connected&&!movie&&!theirMovie&&!camp&&!theirCamp&&ropeScene==SceneKey()&&Time.realtimeSinceStartup-ropeReceivedAt<.6f;
  float blend=Mathf.Clamp01((Time.realtimeSinceStartup-ropeReceivedAt)/.05f);
  for(int s=0;s<RopeVisualWire.Slots;s++){
   var line=remoteRopeLines[s];int n=ropeRecvCounts[s];
   if(!show||n<2){if(line)line.gameObject.SetActive(false);continue;}
   if(!line){
    if(!nativeRopeMaterial){var shader=Shader.Find("Sprites/Default")??Shader.Find("Universal Render Pipeline/Unlit");if(!shader)return;nativeRopeMaterial=new Material(shader);}
    var obj=new GameObject("CT remote native rope "+s);line=remoteRopeLines[s]=obj.AddComponent<LineRenderer>();
    line.sharedMaterial=nativeRopeMaterial;line.useWorldSpace=true;line.widthMultiplier=.027f;line.numCapVertices=3;line.numCornerVertices=2;
    line.startColor=line.endColor=Color.Lerp(RoleColor(!host),new Color(.95f,.91f,.8f),.65f);
   }
   line.positionCount=n;for(int i=0;i<n;i++){
    int j=i*3;var q=new Vector3(ropeRecvPoints[s][j],ropeRecvPoints[s][j+1],ropeRecvPoints[s][j+2]);
    if(ropePrevCounts[s]==n){var p=new Vector3(ropePrevPoints[s][j],ropePrevPoints[s][j+1],ropePrevPoints[s][j+2]);q=Vector3.Lerp(p,q,blend);}
    line.SetPosition(i,q);
   }
   if(!line.gameObject.activeSelf)line.gameObject.SetActive(true);
  }
 }
 void ClearNativeRopes(){
  for(int i=0;i<remoteRopeLines.Length;i++){if(remoteRopeLines[i])U.Destroy(remoteRopeLines[i].gameObject);remoteRopeLines[i]=null;}
  if(nativeRopeMaterial)U.Destroy(nativeRopeMaterial);nativeRopeMaterial=null;
  Array.Clear(ropeRecvCounts,0,ropeRecvCounts.Length);Array.Clear(ropePrevCounts,0,ropePrevCounts.Length);
  ropeSeenValid=false;ropeSeen=ropeSendSeq=0;ropeReceivedAt=nextRopeSend=0;ropeScene=0;
 }
}
