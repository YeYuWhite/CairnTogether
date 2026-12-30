using System;
using UnityEngine;
using U=UnityEngine.Object;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
public partial class Panel {
 // A visual skeleton only: never instantiate a second robot controller.
 const int BotBones=18,BotSize=32+(BotBones+1)*28;
 readonly byte[] botPacket=new byte[BotSize+AuthWire.Tag];
 readonly Transform[] botJoints=new Transform[BotBones+1];
 readonly Vector3[] botPos=new Vector3[BotBones+1];readonly Quaternion[] botRot=new Quaternion[BotBones+1];
 int botSent,botSeen,botOwner;float botTime=-10,botNext,botWarn;GameObject botView;
 SkinnedMeshRenderer BotSkin(){var robot=pawn?pawn.associatedRobotPawn:null;return robot?robot.skinnedMeshRenderer:null;}
 void SendBot(float t){
  if(t<botNext||!ready||!actor||movie||camp)return;botNext=t+.05f;
  try{
   var skin=BotSkin();if(!skin||!skin.enabled||!skin.gameObject.activeInHierarchy||!pawn.associatedRobotPawn.RobotDisplayed)return;
   var bones=skin.bones;if(bones.Length!=BotBones)return;
   var b=botPacket;Array.Copy(outgoing,b,20);b[3]=19;
   BitConverter.TryWriteBytes(b.AsSpan(20),++botSent);BitConverter.TryWriteBytes(b.AsSpan(24),SceneKey());
   for(int i=0;i<=BotBones;i++){
    var tr=i==0?skin.transform:bones[i-1];if(!tr)return;var p=tr.position;var r=tr.rotation;
    int j=32+i*28;BitConverter.TryWriteBytes(b.AsSpan(j),p.x);BitConverter.TryWriteBytes(b.AsSpan(j+4),p.y);BitConverter.TryWriteBytes(b.AsSpan(j+8),p.z);
    BitConverter.TryWriteBytes(b.AsSpan(j+12),r.x);BitConverter.TryWriteBytes(b.AsSpan(j+16),r.y);BitConverter.TryWriteBytes(b.AsSpan(j+20),r.z);BitConverter.TryWriteBytes(b.AsSpan(j+24),r.w);
   }
   if(AuthWire.Sign(b,BotSize,roomKey))udp.Send(b,b.Length,peer);
  }catch(Exception e){botNext=t+2;Events.Log("CT robot send "+e.Message);}
 }
 [Hide]void ReceiveBot(byte[] b,float t){
  int seq=BitConverter.ToInt32(b,20);if(!linked||!actor||seq<=botSeen||BitConverter.ToUInt32(b,24)!=SceneKey())return;
  for(int i=0;i<=BotBones;i++){
   int j=32+i*28;float F(int k)=>BitConverter.ToSingle(b,j+4*k);
   var p=new Vector3(F(0),F(1),F(2));var r=new Quaternion(F(3),F(4),F(5),F(6));
   if(!(Math.Abs(Quaternion.Dot(r,r)-1)<.01f)||!((p-(i==0?remote:botPos[0])).sqrMagnitude<(i==0?40000:16))){botTime=-10;return;}
   botPos[i]=p;botRot[i]=r;
  }
  botSeen=seq;botTime=t;
 }
 [Hide]void BuildBot(SkinnedMeshRenderer skin){
  if(botView)U.Destroy(botView);botView=new GameObject("CT Climbot");botView.SetActive(false);
  var bones=skin.bones;var dst=new Il2CppReferenceArray<Transform>(BotBones);
  var mesh=botView.AddComponent<SkinnedMeshRenderer>();botView.layer=skin.gameObject.layer;botJoints[0]=botView.transform;
  for(int i=0;i<BotBones;i++){
   var bone=new GameObject("CT joint").transform;bone.SetParent(botView.transform,false);dst[i]=botJoints[i+1]=bone;
   bone.localScale=bones[i].lossyScale;if(bones[i]==skin.rootBone)mesh.rootBone=bone;
  }
  mesh.sharedMesh=skin.sharedMesh;mesh.sharedMaterials=skin.sharedMaterials;mesh.bones=dst;mesh.localBounds=skin.localBounds;mesh.updateWhenOffscreen=true;
  botOwner=skin.GetInstanceID();Events.Log("CT Climbot visual "+mesh.sharedMaterial.name+" bones="+dst.Length);
 }
 void RenderBot(){
  float t=Time.realtimeSinceStartup;
  if(!connected||!linked||!actor||!ready||movie||camp||theirMovie||theirCamp||peerCoopScene!=SceneKey()||t-botTime>.45f||t<botWarn){if(botView)botView.SetActive(false);return;}
  try{
   var skin=BotSkin();if(!skin||skin.bones.Length!=BotBones){if(botView)botView.SetActive(false);return;}
   if(!botView||botOwner!=skin.GetInstanceID())BuildBot(skin);
   float blend=botView.activeSelf?1-Mathf.Exp(-Time.unscaledDeltaTime*32):1;
   for(int i=0;i<=BotBones;i++){var tr=botJoints[i];tr.SetPositionAndRotation(Vector3.Lerp(tr.position,botPos[i],blend),Quaternion.Slerp(tr.rotation,botRot[i],blend));}
   if(!botView.activeSelf)botView.SetActive(true);
  }catch(Exception e){botWarn=t+3;if(botView)U.Destroy(botView);botView=null;Events.Log("CT robot visual "+e.Message);}
 }
 void ClearBot(){if(botView)U.Destroy(botView);botView=null;botSent=botSeen=0;botNext=botWarn=0;botTime=-10;}
}
