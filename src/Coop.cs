using UnityEngine;
using System;
using System.Collections.Generic;
using HarmonyLib;
using U=UnityEngine.Object;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
static class Events {
 public static void Log(string msg){UnityEngine.Debug.Log(msg);} public static Panel current;
 public static bool WalkStep(WalkingPawnController __instance)=>!current||current.ReceiverWalkStep(__instance);
 public static bool NoDuplicateWalk(WalkingPawnController __instance)=>!current||!current.ReceiverOwnsWalk(__instance);
 public static void RootMotionStep(WalkingPawnController __instance,ref Vector3 deltaPosition,ref Quaternion deltaRotation){
  if(current&&current.ReceiverOwnsWalk(__instance)){deltaPosition=Vector3.zero;deltaRotation=Quaternion.identity;}
 }
 public static bool ReceiverClimbInput(WalkingPawnController __instance,ref bool __result){
  if(!current||!current.ReceiverOwnsWalk(__instance))return true;__result=false;return false;
 }
 public static void Install(){var h=new Harmony("local.cairn.coop"); h.Patch(typeof(WalkingPawnController).GetMethod("MoveCapsule"),prefix:new HarmonyMethod(typeof(Events),nameof(WalkStep)));
  foreach(var name in new[]{"TryMoveCapsuleAtDrivenPosition","TryTeleportAndMoveCapsuleFromSecurePosition","MoveCapsuleAt","OnExecuteInteraction","CreateInvisibleWalkingGroundAt"})
   h.Patch(typeof(WalkingPawnController).GetMethod(name),prefix:new HarmonyMethod(typeof(Events),nameof(NoDuplicateWalk)));
  h.Patch(typeof(WalkingPawnController).GetMethod("OnRootMotionChanged"),prefix:new HarmonyMethod(typeof(Events),nameof(RootMotionStep)));
  foreach(var name in new[]{"TryClimbForward","TriggerTryClimbForward"})
   h.Patch(typeof(WalkingPawnController).GetMethod(name),prefix:new HarmonyMethod(typeof(Events),nameof(ReceiverClimbInput)));
  h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("OnOpened"),postfix:new HarmonyMethod(typeof(Events),nameof(PauseOpened))); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("OnClosed"),postfix:new HarmonyMethod(typeof(Events),nameof(PauseClosed))); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("Cancel_performed"),prefix:new HarmonyMethod(typeof(Events),nameof(PauseBack))); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("PauseAction_performed"),prefix:new HarmonyMethod(typeof(Events),nameof(PauseBack)));
 }
 public static void PauseOpened(Cairn.UI.PauseMenu __instance){if(current!=null)current.PauseOpened(__instance);} public static void PauseClosed(){if(current!=null)current.PauseClosed();} public static bool PauseBack()=>current==null||!current.NativeBack();
}
public partial class Panel {
 ClimbingV2PawnController pawn;bool movie,theirMovie,theirCamp,camp;
 bool peerGrip;int action;string note="";float noteUntil,poll;uint peerCoopScene;TheGameBakers.Cairn.BivouacManager biv;
 bool CanCoop()=>actor&&pawn&&ready&&connected&&linked&&!pauseMenu&&!movie&&!theirMovie&&!camp&&!theirCamp&&Time.realtimeSinceStartup-last<.7f&&peerCoopScene==SceneKey();
 void ClearCoop(bool safeLocalRelease=true,bool preserveSharedHistory=false){ClearNativeRopes();ClearBot();ClearSharedAnchor(safeLocalRelease,preserveSharedHistory);ClearTow(safeLocalRelease);theirMovie=theirCamp=peerGrip=false;peerCoopScene=0;note="";noteUntil=0;ClearRescueInputHint();}
 [Hide]void WriteCoop(byte[] b){
  b.AsSpan(700,226).Clear();SendName(b);b[700]=(byte)((movie?1:0)|(camp?2:0));
  if(!actor||!ready||!pawn)return;
  BitConverter.TryWriteBytes(b.AsSpan(701),SceneKey());
  // 705..708 are the optional process presence marker; leave byte 709 zero (no legacy pitons). Only the follower can request its own movement.
  b[736]=(byte)(secured?1:0);b[737]=(byte)(offeringUntil>Time.realtimeSinceStartup&&secured?1:0);b[738]=(byte)(gripping?1:0);
  b[710]=92;b[711]=(byte)(tow.Following?1:0);
  BitConverter.TryWriteBytes(b.AsSpan(712),tow.Id);BitConverter.TryWriteBytes(b.AsSpan(716),tow.Rejected);
  BitConverter.TryWriteBytes(b.AsSpan(720),tow.LeadId);
  var p=Belt();BitConverter.TryWriteBytes(b.AsSpan(724),p.x);BitConverter.TryWriteBytes(b.AsSpan(728),p.y);BitConverter.TryWriteBytes(b.AsSpan(732),p.z);
  ReceiverWire.Write(b,receiver.Intent,receiver.Pose,receiver.Length,GroundedForRelease(),receiver.Suspended,leaderCanStart,landingHold.Active,NativeRescuePhase(),leaderReel,receiver.GripHeld);SharedAnchorWire.Write(b,sharedAnchor);SharedAnchorWire.WriteHistory(b,SharedHistoryPacket());RescueInputWire.Write(b,localInputFamily,localRescueBits);
 }
 [Hide]void ReadCoop(byte[] b){
  ReadName(b);theirMovie=(b[700]&1)!=0;theirCamp=(b[700]&2)!=0;peerCoopScene=BitConverter.ToUInt32(b,701);
  peerSecured=b[736]==1;invited=peerSecured&&b[737]==1;peerGrip=b[738]==1;compatible=b[710]==92;peerRequest=compatible&&b[711]==1?BitConverter.ToInt32(b,712):0;
  peerReject=compatible?BitConverter.ToInt32(b,716):0;peerAck=compatible?BitConverter.ToInt32(b,720):0;
  peerBelt=new Vector3(BitConverter.ToSingle(b,724),BitConverter.ToSingle(b,728),BitConverter.ToSingle(b,732));
  if(!ReceiverWire.Read(b,out peerReceiverIntent,out peerReceiverPose,out peerReceiverLength,out peerReceiverGrounded,out _,out peerCanStart,out peerLanding,out peerNativePhase,out peerLeaderReel,out peerGripInput)){compatible=false;peerLeaderReel=peerGripInput=false;peerCanStart=peerLanding=false;}
  if(!SharedAnchorWire.Read(b,out peerSharedAnchor))peerSharedAnchor=default;
  if(!SharedAnchorWire.ReadHistory(b,out peerSharedHistory))peerSharedHistory=default;
  if(RescueInputWire.Read(b,out peerInputFamily,out peerRescueBits))peerInputHintAt=Time.realtimeSinceStartup;else{peerInputFamily=RescueInputFamily.Unknown;peerRescueBits=0;peerInputHintAt=-100;}
 }
 void CoopTick(float t){
  if(t>poll){poll=t+.25f;movie=Cutscene.CurrentCutsceneIsPlayingOutsideBivouac;
   if(!biv)biv=U.FindObjectOfType<TheGameBakers.Cairn.BivouacManager>();camp=biv&&biv.IsInBivouac;}
  if(t>=anchorPoll){anchorPoll=t+.1f;secured=CanLeadRescue();if(!secured)offeringUntil=0;}
  PollRescueInputHint(t);PollGamepad();var a=action;action=0;switch(a){case 1:StartLink(true);break;case 2:StartLink(false);break;case 3:StopLink();break;case 4:RequestUntie();break;case 5:Tie();break;case 6:case 7:RequestWorld();break;}
  try{SharedAnchorTick(t);NativeSharedGripTick(t);TowTick(t);PollLeaderReel();}catch(Exception e){Untie();Events.Log("CT tow "+e);}
 }
}
