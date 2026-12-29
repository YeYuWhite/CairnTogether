using System;
using System.Runtime.InteropServices;
using UnityEngine;
using Mode=PawnControllerSwitcher.Mode;
using Snapshot=PawnControllerSwitcher.ReplayLogPawnStateData;
using Bone=PawnControllerSwitcher.ReplayLogPawnBoneStateData;
using Limb=PawnControllerSwitcher.ReplayLogPawnLimbStateData;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
public partial class Panel {
 // Fixed-size value types only. No inventories, stats, objects or remote commands.
 static readonly int TravelSize=28+System.Runtime.CompilerServices.Unsafe.SizeOf<Snapshot>();
 readonly byte[] travelBuffer=new byte[TravelSize+AuthWire.Tag];
 Snapshot destination;float nextTravel,travelAt=-10,travelCooldown;int travelSeq,travelSeen;uint travelScene;
 void ClearTravel(){travelSeen=travelSeq=0;travelAt=-10;nextTravel=travelCooldown=0;travelScene=0;}
 [Hide]static bool ValidBone(Bone b,Vector3 origin)=> (b.worldPos-origin).sqrMagnitude<64 && Math.Abs(Quaternion.Dot(b.worldRot,b.worldRot)-1)<.01f;
 [Hide]static bool ValidLimb(Limb l,Vector3 p)=> (uint)l.state<=(uint)ClimbingV2PawnLimb.LimbState.LowGravityStarsClimbing && ValidBone(l.endBone,p) && (l.state!=ClimbingV2PawnLimb.LimbState.Holding||ValidBone(l.grabAnchor,p)) && l.bendGoal.sqrMagnitude<1e10f && Quaternion.Dot(l.localSubBone,l.localSubBone)<2;
 [Hide]static bool ValidTravel(Snapshot s){
  var p=s.transform.worldPos;
  if(!(p.sqrMagnitude<1e10f)||!ValidBone(s.transform,p)||!ValidBone(s.root,p))return false;
  return s.mode==Mode.Walking||s.mode==Mode.Climbing&&ValidLimb(s.leftHand,p)&&ValidLimb(s.rightHand,p)&&ValidLimb(s.leftFoot,p)&&ValidLimb(s.rightFoot,p);
 }
 void SendTravel(float t){
  if(t<nextTravel||!ready||!actor||!pawn||movie||camp)return;
  nextTravel=t+.1f;
  try{
   var sw=pawn.PawnControllerSwitcher;if(!sw||pawn.IsFalling||pawn.IsSecureFalling)return;
   sw.FillReplayLogPawnStateData();var s=sw.ReplayLogPawnState;
   if(!ValidTravel(s))return;
   var b=travelBuffer;Array.Copy(outgoing,b,20);b[3]=18;
   BitConverter.TryWriteBytes(b.AsSpan(20),++travelSeq);BitConverter.TryWriteBytes(b.AsSpan(24),SceneKey());
   MemoryMarshal.Write(b.AsSpan(28),ref s);
   if(AuthWire.Sign(b,TravelSize,roomKey))udp.Send(b,b.Length,peer);
  }catch(Exception e){nextTravel=t+2;if(Lab.role!=null)Events.Log("CT pose unavailable "+e.Message);}
 }
 [Hide]void ReadTravel(byte[] b,float t){
  int seq=BitConverter.ToInt32(b,20);if(seq<=travelSeen)return;
  var s=MemoryMarshal.Read<Snapshot>(b.AsSpan(28));if(!ValidTravel(s))return;
  travelSeen=seq;travelScene=BitConverter.ToUInt32(b,24);destination=s;travelAt=t;
 }
 void TeleportHere(){
  float t=Time.realtimeSinceStartup;
  if(!connected||!linked||!ready||!actor||!pawn||movie||theirMovie||camp||theirCamp||travelScene!=SceneKey()||peerCoopScene!=travelScene||t-last>.7f||t-travelAt>.7f||!(Vector3.Distance(remote,destination.transform.worldPos)<2)){
   inputError="队友姿势未就绪，请在同一场景站稳后重试";return;
  }
  if(t<travelCooldown)return;
  try{
   var sw=pawn.PawnControllerSwitcher;
   if(!sw||pawn.IsFalling||pawn.IsSecureFalling){inputError="请先稳住身体";return;}
   var s=destination;travelCooldown=t+1;
   sw.RestoreStateFromReplayLog(ref s);
   inputError="已传送到队友处";Events.Log("CT local teleport "+s.mode+" distance="+Vector3.Distance(actor.position,s.transform.worldPos));
  }catch(Exception e){inputError="传送失败，请稍后重试";Events.Log("CT teleport: "+e.Message);}
 }
}
