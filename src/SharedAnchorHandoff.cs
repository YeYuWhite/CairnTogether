using System;
using UnityEngine;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
using Mode=PawnControllerSwitcher.Mode;
using NQ=System.Numerics.Quaternion;

public partial class Panel {
 SharedAnchorRecord sharedAnchor,peerSharedAnchor,peerSharedHistory;
 sealed class EstablishedAnchor {public SharedAnchorRecord Record;public Piton Pin;public bool Source,Created,WasAttached;}
 readonly System.Collections.Generic.List<EstablishedAnchor> establishedAnchors=new();int sharedHistoryIndex;float sharedHistoryAt;

 Piton sourceSharedPin,recipientSharedPin;
 bool sharedSource,anchorTransferPending,sharedPinCreated,sharedPinWasAttached,anchorUsingNative,anchorSecureRequested,sharedProbeNeedsApproach;
 float sharedAnchorAt,sharedNativeAt,sharedNextAttempt,sharedValidSince=-1,sharedClimbEntryAt=-1,sharedClimbEntryY;
 Vector3 sharedRockForward;
 bool SharedSourceLive(){
  try{if(!sourceSharedPin||sourceSharedPin.Snapped||!sourceSharedPin.gameObject.activeInHierarchy||!actor||!pawn||!pawn.harness||!pawn.harness.Lifeline||sharedAnchor.Scene!=SceneKey())return false;
   var line=pawn.harness.Lifeline;var ab=line.abseilRig;
   return (line.PlacedPitonsContains(sourceSharedPin)||ab&&ab.piton==sourceSharedPin)&&Vector3.Distance(sourceSharedPin.transform.position,Vec(sharedAnchor.Position))<.12f;
  }catch{return false;}
 }
 [Hide]bool LocalRockAtAnchor(SharedAnchorRecord record,out Vector3 inward){
  inward=Vector3.zero;if(!record.Valid||record.Scene!=SceneKey())return false;
  Vector3 p=Vec(record.Position);var q=record.Rotation;var rot=new Quaternion(q.X,q.Y,q.Z,q.W);
  var forward=rot*Vector3.forward;float best=.27f;
  // Match a REAL collision surface at the claimed native pin position.
  // A coordinate or rendered remote rope alone never licenses a new rock pin.
  foreach(var axis in new[]{forward,-forward,Vector3.right,-Vector3.right,Vector3.forward,-Vector3.forward,Vector3.up,-Vector3.up}){
   var hits=Physics.RaycastAll(p-axis*.30f,axis,.60f,-1,QueryTriggerInteraction.Ignore);
   for(int i=0;i<hits.Length;i++){var h=hits[i];if(!PhysicalCollider(h.collider))continue;string n=h.collider.name;if(n.IndexOf("piton",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("rope",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("quickdraw",StringComparison.OrdinalIgnoreCase)>=0)continue;
    float d=Vector3.Distance(h.point,p);if(d>=best)continue;best=d;inward=-h.normal;
   }
  }
  return best<.27f&&inward.sqrMagnitude>.5f;
 }
 bool NativePitonItem(SharedAnchorRecord record){
  // Only game-native recognised piton item identifiers, never arbitrary
  // network item numbers fed to the original inventory/piton constructor.
  if(record.Item<0||record.Item>=InventoryItemStringId.MaxValue)return false;
  var id=new InventoryItemStringId(record.Item);string name=id.ToString();
  return record.Item==3||(!string.IsNullOrEmpty(name)&&name.IndexOf("piton",StringComparison.OrdinalIgnoreCase)>=0);
 }
 void ObserveSourceAnchor(float t){
  if(!tow.Leading||!secured||!pawn||!pawn.harness||!pawn.harness.Lifeline)return;
  if(sharedAnchor.Valid&&sharedSource&&sharedAnchor.Stage!=SharedAnchorStage.Rejected&&sharedAnchor.Stage!=SharedAnchorStage.Lost)return;
  var line=pawn.harness.Lifeline;var module=pawn.RappelAscendRopeHangIdle;
  Piton pin=module!=null&&module.currentRefPiton?module.currentRefPiton:line.GetLastSecuringPiton();
  if(!pin||pin.Snapped||!pin.gameObject.activeInHierarchy||pawn.IsFalling||pawn.IsSecureFalling||!NativeRopeVisible())return;
  if(!landingHold.Active&&NativeRescuePhase()!=RescueRopePhase.TopTransfer)return;
  if(Vector3.Distance(Belt(),pin.transform.position)>2.0f||Vector3.Distance(peerBelt,pin.transform.position)>2.45f)return;
  if(!line.PlacedPitonsContains(pin)&&!(line.abseilRig&&line.abseilRig.piton==pin))return;
  var rot=pin.transform.rotation;uint token=(uint)RandomId();if(token==0)token=1;
  var record=new SharedAnchorRecord(SharedAnchorStage.Offer,tow.LeadId,token,SceneKey(),pin.ItemId.Value,pin.pitonHp,(byte)pin.executionQuality,Num(pin.transform.position),new NQ(rot.x,rot.y,rot.z,rot.w));
  if(!record.Valid||!NativePitonItem(record)||!LocalRockAtAnchor(record,out _))return;
  sourceSharedPin=pin;sharedAnchor=record;sharedSource=true;sharedAnchorAt=t;
  TowNote("已到岩钉附近，队友按住Shift并按F3转接");Events.Log("CT shared true original pin offered id="+record.Token+" pos="+pin.transform.position+" item="+record.Item+" hp="+record.Hp);
 }
 bool AskSharedAnchor(){
  if(!tow.Confirmed(peerAck)||!receiver.Active||sharedSource||anchorTransferPending||!actor)return false;
  if(!LocalGripInput()){if(peerSharedAnchor.Stage==SharedAnchorStage.Offer)TowNote("按住Shift握绳后再按F3转接岩钉");return false;}
  var offer=peerSharedAnchor;bool rock=LocalRockAtAnchor(offer,out var into);
  float distance=Vector3.Distance(Belt(),Vec(offer.Position));
  if(!SharedAnchorPolicy.CanRequest(offer,tow.Id,SceneKey(),distance,true,rock)||!NativePitonItem(offer)){TowNote("先把手握住绳，靠近真实岩钉再按F3");return false;}
  sharedAnchor=offer.With(SharedAnchorStage.Request);sharedAnchorAt=Time.realtimeSinceStartup;sharedRockForward=into;sharedSource=false;
  Events.Log("CT shared native piton requested id="+offer.Token+" distance="+distance.ToString("F2"));TowNote("正在确认队友的岩钉，请保持握绳");return true;
 }
 bool RecipientPinAttached(){
  try{if(!recipientSharedPin||recipientSharedPin.Snapped||!recipientSharedPin.gameObject.activeInHierarchy||!pawn||!pawn.harness||!pawn.harness.Lifeline)return false;
   var line=pawn.harness.Lifeline;return line.PlacedPitonsContains(recipientSharedPin)&&line.AttachedPitonsContains(recipientSharedPin)&&(recipientSharedPin.RopeAttached||recipientSharedPin.Quickdraw&&recipientSharedPin.Quickdraw.RopeAttached);
  }catch{return false;}
 }
 bool RecipientExactNativePin(){
  if(!RecipientPinAttached()||!NativeRopeVisible())return false;
  var original=pawn.RappelAscendRopeHangIdle;var line=pawn.harness.Lifeline;
  return original!=null&&original.currentRefPiton==recipientSharedPin||line.GetLastSecuringPiton()==recipientSharedPin||line.abseilRig&&line.abseilRig.piton==recipientSharedPin;
 }
 bool RecipientNativeRopeSupported(){
  if(!RecipientExactNativePin()||pawn.PawnControllerSwitcher.mode!=Mode.Climbing||pawn.IsFalling||pawn.IsSecureFalling)return false;
  var phase=NativeRescuePhase();bool ropeMode=phase==RescueRopePhase.Hanging||phase==RescueRopePhase.Ascending||phase==RescueRopePhase.Descending;
  return ropeMode&&(pawn.AtLeastOneHandHoldARope||pawn.RopeShouldBeTenseForRendering);
 }
 bool RecipientNativeSupported(){
  if(RecipientNativeRopeSupported())return true;
  // The actual original rock grip plus the SAME genuine native clipped
  // anchor is another safe independent state. Do not force a second Hang
  // transition just because the user already has a stable anchored climb.
  return RecipientExactNativePin()&&pawn.PawnControllerSwitcher.mode==Mode.Climbing&&!pawn.IsFalling&&!pawn.IsSecureFalling&&pawn.HasAnyHandHolding()&&(pawn.HasBothHandsHolding()||pawn.HasAnyFootHolding());
 }
 void BeginRecipientTransfer(float t){
  if(!tow.Confirmed(peerAck)||!receiver.Active||!LocalRockAtAnchor(sharedAnchor,out sharedRockForward)||!NativePitonItem(sharedAnchor)||Vector3.Distance(Belt(),Vec(sharedAnchor.Position))>2.25f)return;
  // Another local native anchor may exist. Reuse an exact genuine pin, or
  // create a real local copy only after receiving this stable approved offer.
  anchorTransferPending=true;sharedNativeAt=t;sharedNextAttempt=t;sharedValidSince=-1;sharedClimbEntryAt=-1;anchorSecureRequested=false;anchorUsingNative=false;sharedProbeNeedsApproach=false;
  TowNote("岩钉已确认，正在转接到原版安全绳");
 }
 bool TryStockSharedClimb(float t){
  var sw=pawn.PawnControllerSwitcher;var walk=pawn.WalkingPawnController;
  if(sw.mode!=Mode.Walking||!walk||t<sharedNextAttempt)return false;
  sharedNextAttempt=t+.40f;
  var toward=Vector3.ProjectOnPlane(sharedRockForward,Vector3.up).normalized;
  if(toward.sqrMagnitude>.4f&&Vector3.Dot(actor.forward,toward)<.65f)return false;
  bool near=PhysicalWallAhead();bool accepted=false;
  nativeHandoffCall=true;
  try{if(walk.CanPrepareAscendRopeFromWalkingSTD){walk.InstantAutoAscendRope(null);accepted=sw.mode==Mode.Climbing;}
   if(!accepted&&(near||walk.goToClimbDisplayed||walk.CurrentInteraction==WalkingPawnController.Interaction.ClimbCliff)){
    if(walk.CurrentInteraction==WalkingPawnController.Interaction.ClimbCliff){walk.OnExecuteInteraction();accepted=sw.mode==Mode.Climbing;}
    else accepted=walk.TryClimbForward(ClimbingV2PawnController.ClimbingStartMode.Default);
   }
  }finally{nativeHandoffCall=false;}
  sharedProbeNeedsApproach=!accepted&&!near;
  if(accepted){sharedClimbEntryAt=t;sharedClimbEntryY=actor.position.y;}
  Events.Log("CT shared stock climb before native line near="+near+" preview="+walk.goToClimbDisplayed+" accepted="+accepted+" mode="+sw.mode);
  return accepted;
 }
 void TryAttachNativePin(float t){
  if(!anchorTransferPending||!pawn||!actor||!pawn.harness||!pawn.harness.Lifeline)return;
  var line=pawn.harness.Lifeline;var sw=pawn.PawnControllerSwitcher;
  if(sw.mode==Mode.Climbing&&sharedClimbEntryAt>=0&&!RecipientNativeSupported()&&!pawn.IsFalling&&!pawn.IsSecureFalling){
   bool realRockGrip=pawn.HasAnyHandHolding()&&(pawn.HasBothHandsHolding()||pawn.HasAnyFootHolding());
   if(!realRockGrip&&(t-sharedClimbEntryAt>.90f||actor.position.y<sharedClimbEntryY-.16f)){
    // Native grip declined before support; retain the existing confirmed
    // body tether at the current measured body instead of losing it.
    FailRecipientTransfer("native rock grip not stable before new rope");return;
   }
  }
  // Verified live game: original SetSecureClimber in supported Walking
  // never creates the actual line. First let the *original* rock/rope
  // interaction enter Climbing at this same body, then attach the pin.
  if(!line.securingRope||!line.securingRope.IsInitialized){
   if(sw.mode==Mode.Walking){TryStockSharedClimb(t);return;}
   if(sw.mode!=Mode.Climbing||pawn.IsFalling||pawn.IsSecureFalling)return;
   if(!anchorSecureRequested&&pawn.associatedRobotPawn){anchorSecureRequested=true;pawn.associatedRobotPawn.SetSecureClimber(true,TheGameBakers.Cairn.RobotPawnController.SecureClimbingReason.PlantPiton,true,false,true);Events.Log("CT shared original Climbing requested real securing line, nativeHand="+pawn.HasAnyHandHolding()+" nativeFoot="+pawn.HasAnyFootHolding());}return;
  }
  if(!recipientSharedPin){
   var pos=Vec(sharedAnchor.Position);var nr=sharedAnchor.Rotation;var rot=new Quaternion(nr.X,nr.Y,nr.Z,nr.W);
   var pins=line.PlacedPitons;for(int i=0;i<pins.Count;i++){var pin=pins[i].Piton;if(pin&&!pin.Snapped&&pin.ItemId.Value==sharedAnchor.Item&&Vector3.Distance(pin.transform.position,pos)<.10f){recipientSharedPin=pin;break;}}
   if(recipientSharedPin){sharedPinWasAttached=line.AttachedPitonsContains(recipientSharedPin);Events.Log("CT shared transfer using matching local original pin");}
   else {var data=line.AddPiton(pos,rot,(PitonExecutionQuality)sharedAnchor.Quality,sharedAnchor.Hp,new InventoryItemStringId(sharedAnchor.Item),pawn);recipientSharedPin=data.Piton;sharedPinCreated=recipientSharedPin;Events.Log("CT real native local copy of approved piton added="+(bool)recipientSharedPin);}
  }
  if(!recipientSharedPin)return;
  if(!line.AttachedPitonsContains(recipientSharedPin))line.AttachToPiton(recipientSharedPin,pawn,true);
  if(!RecipientPinAttached())return;
  if(RecipientNativeSupported()){if(sharedValidSince<0)sharedValidSince=t;return;}
  sharedValidSince=-1;
  if(sw.mode==Mode.Walking){TryStockSharedClimb(t);return;}
  if(t<sharedNextAttempt)return;sharedNextAttempt=t+.40f;
  if(sw.mode==Mode.Climbing&&!pawn.IsFalling&&!pawn.IsSecureFalling){
   if((pawn.CanWallHangIdle()||pawn.CanVoidHangIdle())&&pawn.InputRequestHangIdle())Events.Log("CT approved native rope original hang requested");
   else if(pawn.CanAscendRope())Events.Log("CT approved native rope original ascend requested="+pawn.InputRequestAscendRope());
   else if(pawn.CanAbseil()){pawn.ToAbseil();Events.Log("CT approved native rope original rappel requested");}
  }
 }
 void RemoveProvisionedNativePin(){
  try{if(recipientSharedPin&&pawn&&pawn.harness&&pawn.harness.Lifeline){var line=pawn.harness.Lifeline;
   if(!sharedPinWasAttached&&line.AttachedPitonsContains(recipientSharedPin))line.DetachPiton(recipientSharedPin);
   if(sharedPinCreated&&line.PlacedPitonsContains(recipientSharedPin))line.RemovePiton(recipientSharedPin);
  }}catch(Exception e){Events.Log("CT shared native pin removal "+e.GetType().Name);}
  recipientSharedPin=null;sharedPinCreated=sharedPinWasAttached=false;
 }
 void FailRecipientTransfer(string reason,bool preserveConfirmedNative=false){
  bool safe=preserveConfirmedNative&&RecipientNativeSupported();
  if(!safe){RemoveProvisionedNativePin();
   // If a checked stock climb was started but did not obtain real support,
   // keep the confirmed body-rope control; no unrelated world relocation.
   if(tow.Confirmed(peerAck)&&peerSecured&&pawn&&actor&&!pawn.IsFalling&&!pawn.IsSecureFalling&&pawn.PawnControllerSwitcher.mode==Mode.Climbing){
    nativeHandoffCall=true;try{pawn.PawnControllerSwitcher.TransitionToMode(Mode.Walking,new Il2CppSystem.Nullable<Vector3>(actor.position),new Il2CppSystem.Nullable<Quaternion>(actor.rotation),true,PawnControllerSwitcher.Context.TransitionFromClimb,false);}finally{nativeHandoffCall=false;}
   }
  }
  anchorTransferPending=anchorSecureRequested=anchorUsingNative=sharedProbeNeedsApproach=false;sharedValidSince=-1;
  if(sharedAnchor.Valid)sharedAnchor=sharedAnchor.With(SharedAnchorStage.Rejected);
  if(safe){tow.Stop(peerRequest);ReleaseSupport();TowNote("队友已断开，原版岩钉绳仍支撑你");}
  else TowNote("未能安全转接岩钉，保留原协作绳");Events.Log("CT shared native transfer rejected "+reason);
 }
 SharedAnchorRecord SharedHistoryPacket(){
  if(establishedAnchors.Count==0)return default;
  sharedHistoryIndex=(sharedHistoryIndex+1)%establishedAnchors.Count;return establishedAnchors[sharedHistoryIndex].Record;
 }
 bool ArchivedPinLive(EstablishedAnchor item){
  if(item.Record.Scene!=SceneKey()||!item.Pin||item.Pin.Snapped||!item.Pin.gameObject.activeInHierarchy||!pawn||!pawn.harness||!pawn.harness.Lifeline)return false;
  var line=pawn.harness.Lifeline;return (line.PlacedPitonsContains(item.Pin)||line.abseilRig&&line.abseilRig.piton==item.Pin)&&Vector3.Distance(item.Pin.transform.position,Vec(item.Record.Position))<.12f;
 }
 void ArchiveEstablishedAnchor(){
  if(!sharedAnchor.Valid||sharedAnchor.Stage!=SharedAnchorStage.Accepted)return;
  if(establishedAnchors.Count>=64)establishedAnchors.RemoveAt(0);
  establishedAnchors.Add(new EstablishedAnchor{Record=sharedAnchor,Pin=sharedSource?sourceSharedPin:recipientSharedPin,Source=sharedSource,Created=sharedPinCreated,WasAttached=sharedPinWasAttached});
  Events.Log("CT shared native anchor persistent session record id="+sharedAnchor.Token+" source="+sharedSource);
  // Releasing this protocol slot must not remove or re-parent a real game
  // piton. It remains in the player's native Lifeline for future climbing.
  sharedAnchor=default;sourceSharedPin=recipientSharedPin=null;sharedSource=anchorTransferPending=sharedPinCreated=sharedPinWasAttached=anchorUsingNative=anchorSecureRequested=sharedProbeNeedsApproach=false;sharedValidSince=-1;
 }
 void SharedHistoryTick(float t){
  if(t<sharedHistoryAt)return;sharedHistoryAt=t+.20f;
  foreach(var entry in establishedAnchors){
   if(entry.Record.Scene!=SceneKey()||entry.Record.Stage==SharedAnchorStage.Lost)continue;
   if(!ArchivedPinLive(entry)){entry.Record=entry.Record.With(SharedAnchorStage.Lost);Events.Log("CT local original established piton unavailable id="+entry.Record.Token);continue;}
   if(!entry.Source&&peerSharedHistory.Stage==SharedAnchorStage.Lost&&entry.Record.Same(peerSharedHistory)){
    // Source's real pin has failed; remove our own exact replicated pin
    // only. Never destroy a pre-existing, independent original pin.
    var line=pawn.harness.Lifeline;
    try{if(!entry.WasAttached&&line.AttachedPitonsContains(entry.Pin))line.DetachPiton(entry.Pin);if(entry.Created&&line.PlacedPitonsContains(entry.Pin))line.RemovePiton(entry.Pin);}
    catch(Exception e){Events.Log("CT archived shared pin detach "+e.GetType().Name);}
    entry.Record=entry.Record.With(SharedAnchorStage.Lost);TowNote("先前共享的岩钉已失效");Events.Log("CT exact shared native anchor lost id="+entry.Record.Token);
   }
  }
 }
 void ClearSharedAnchor(bool allowLocalRelease=true,bool preserveHistory=false){
  if(preserveHistory&&sharedAnchor.Stage==SharedAnchorStage.Accepted)ArchiveEstablishedAnchor();
  if(allowLocalRelease&&anchorTransferPending){try{FailRecipientTransfer("room ended",true);}catch(Exception e){Events.Log("CT shared close "+e.GetType().Name);}}
  // A completed local native anchor is now ordinary game material; losing
  // the relay must never erase the recipient's actually supported rope.
  sharedAnchor=peerSharedAnchor=peerSharedHistory=default;if(!preserveHistory)establishedAnchors.Clear();sharedHistoryIndex=0;sharedHistoryAt=0;sourceSharedPin=recipientSharedPin=null;sharedSource=anchorTransferPending=sharedPinCreated=sharedPinWasAttached=anchorUsingNative=anchorSecureRequested=sharedProbeNeedsApproach=false;sharedValidSince=-1;
 }
 float sharedNativeGripAt,sharedVoidRequestAt,leftNativeGrabAt,rightNativeGrabAt;Piton sharedVoidPin;bool sharedVoidCreated;int sharedVoidAttempts;bool sharedRefPrepared,sharedHangHintShown;
 Piton ActiveSharedNativePiton(){
  if(!actor||!pawn||!pawn.harness||!pawn.harness.Lifeline)return null;
  var line=pawn.harness.Lifeline;var last=line.GetLastSecuringPiton();
  if(!last||last.Snapped||!line.AttachedPitonsContains(last))return null;
  if(!sharedSource&&sharedAnchor.Stage==SharedAnchorStage.Accepted&&recipientSharedPin==last)return last;
  foreach(var entry in establishedAnchors)if(!entry.Source&&entry.Record.Stage==SharedAnchorStage.Accepted&&entry.Pin==last&&ArchivedPinLive(entry))return last;
  return null;
 }
 [Hide]static Vector3 SegmentPoint(Vector3 p,Vector3 a,Vector3 b){var v=b-a;return a+v*(v.sqrMagnitude>.000001f?Mathf.Clamp01(Vector3.Dot(p-a,v)/v.sqrMagnitude):0);}
 [Hide]float OriginalRopeDistance(LogicalRope line,Vector3 hand,out Vector3 closest){
  closest=default;if(!line||!line.IsInitialized||!line.Visible)return 999;float d=999;
  var renderer=line.LogicalRopeRenderer;
  if(renderer&&renderer.lineRenderer&&renderer.lineRenderer.positionCount>=2){var rope=renderer.lineRenderer;int n=Math.Min(rope.positionCount,2048);Vector3 a=rope.GetPosition(0);if(!rope.useWorldSpace)a=rope.transform.TransformPoint(a);
   for(int i=1;i<n;i++){var b=rope.GetPosition(i);if(!rope.useWorldSpace)b=rope.transform.TransformPoint(b);var q=SegmentPoint(hand,a,b);float dist=Vector3.Distance(hand,q);if(dist<d){d=dist;closest=q;}a=b;}return d;}
  float len=line.GetLength(false,true);if(!float.IsFinite(len)||len<.05f||len>120)return d;
  var points=new Il2CppSystem.Collections.Generic.List<Vector3>();line.GetPositionsAlongRope(.075f,points,false);
  for(int i=1;i<Math.Min(points.Count,1601);i++){var q=SegmentPoint(hand,points[i-1],points[i]);float dist=Vector3.Distance(hand,q);if(dist<d){d=dist;closest=q;}}return d;
 }
 [Hide]float ReachableNativeRopeDistance(LogicalRope line,int shoulder,int elbow,int wrist){
  if(!rig[shoulder]||!rig[elbow]||!rig[wrist])return 999;float reach=Math.Min(.62f,Vector3.Distance(rig[shoulder].position,rig[elbow].position)+Vector3.Distance(rig[elbow].position,rig[wrist].position)-.02f);
  float d=OriginalRopeDistance(line,rig[wrist].position,out var target);return d<=reach&&Vector3.Distance(rig[shoulder].position,target)<=reach?d:999;
 }
 void NativeSharedGripTick(float t){
  // The committed recipient runs on the stock controller. Shift may need
  // the original securing-rope hand attachment and the ORIGINAL rope-to-
  // void setup before native Hang/Rappel can start. Do not write module or
  // hand state flags. Every contact is measured on local native rope.
  if(!actor||!pawn||!ready||pawn.PawnControllerSwitcher.mode!=Mode.Climbing||pawn.IsFalling||pawn.IsSecureFalling||anchorTransferPending)return;
  var pin=ActiveSharedNativePiton();if(!pin)return;
  if(!LocalGripInput()){
   if(Application.isFocused&&!pauseMenu&&!nativePanel&&!chatHud.Input.Active){
    sharedVoidAttempts=0;sharedRefPrepared=false;sharedHangHintShown=false;
    try{if(sharedVoidCreated&&sharedVoidPin==pin&&NativeRescuePhase()==RescueRopePhase.None&&!pawn.LeftHandHoldRopeToVoid&&!pawn.RightHandHoldRopeToVoid&&pawn.RopeToVoidIsActivated){pawn.PawnControllerSwitcher.RequestDeactiveRopeToVoid();sharedVoidCreated=false;}}catch(Exception e){Events.Log("CT original optional rope cleanup "+e.GetType().Name);}
   }
   return;
  }
  if(NativeRescuePhase()!=RescueRopePhase.None||t<sharedNativeGripAt)return;sharedNativeGripAt=t+.35f;
  try{
   // The game uses a genuine geometric envelope around the actual native
   // pin. Outside it, keep plain stock climbing, rather than force an
   // OffBelay/rappel entry that can pull the actor unexpectedly upward.
   bool eligibleGeometry=pawn.IdleModule.CheckClimberIsInHangSectionEnabler(pin.transform.position);
   if(!eligibleGeometry){if(!sharedHangHintShown){sharedHangHintShown=true;TowNote("已挂安全绳；先攀至原版允许的握绳范围再按Shift");}return;}
   if(pawn.AtLeastOneHandHoldARope){
    if(sharedVoidPin!=pin){sharedVoidPin=pin;sharedVoidRequestAt=0;sharedVoidCreated=false;sharedVoidAttempts=0;sharedRefPrepared=false;}
    var original=pawn.RappelAscendRopeHangIdle;
    if(!sharedRefPrepared&&original!=null&&pin.transform.position.y>Belt().y+.12f){
     // Refresh the stock reference solver after adding an actual local pin.
     // This is the game's own genuine pin, not a coerced rope state.
     sharedRefPrepared=true;original.ComputeCurrentAndHightestPiton();
     if(original.GetCurrentRefPiton()!=pin&&pawn.harness.Lifeline.GetLastSecuringPiton()==pin)original.SetCurrentRefPiton(pin);
     Events.Log("CT shared original pin reference initialized="+(original.GetCurrentRefPiton()==pin)+" below="+original.BodyIsBelowCurrentRefPiton()+" orientedDown="+original.RefPitonIsOrientedToDown());
    }
    if(!pawn.RopeToVoidIsActivated&&t>=sharedVoidRequestAt&&sharedVoidAttempts<2&&original!=null&&original.GetCurrentRefPiton()==pin&&original.BodyIsBelowCurrentRefPiton()){
     sharedVoidRequestAt=t+1.25f;sharedVoidAttempts++;sharedVoidCreated=true;
     if(sharedVoidAttempts==1)pawn.PawnControllerSwitcher.RequestActiveRopeToVoid(false,0);
     else pawn.ActiveRopeTovoid(false,0); // native initialization, never setting the native activation flag
     Events.Log("CT shared Shift original rope-to-void attempt="+sharedVoidAttempts+" actualActive="+pawn.RopeToVoidIsActivated);
    }
    if((pawn.CanWallHangIdle()||pawn.CanVoidHangIdle())&&pawn.InputRequestHangIdle()){Events.Log("CT shared Shift actual original hang requested after own rope grip");return;}
    // Once original Hang owns the body, standard W/S and original gamepad
    // transitions take over. Do not send a competing native OffBelay/rappel
    // request during an ordinary rock reaching animation.
   }
   var line=pawn.harness.Lifeline.securingRope;if(!RopeReady(line)||!rig[5]||!rig[8])return;
   if(!pawn.HasAnyHandHolding()&&!pawn.AtLeastOneHandHoldARope)return;
   float ld=pawn.LeftHandHoldARope||t<leftNativeGrabAt?999:ReachableNativeRopeDistance(line,3,4,5);float rd=pawn.RightHandHoldARope||t<rightNativeGrabAt?999:ReachableNativeRopeDistance(line,6,7,8);
   LogicalRope tail=pawn.RopeToVoidIsActivated&&pawn.ropeToVoid?pawn.ropeToVoid.GetLogicalRope():null;
   float lt=999,rt=999;if(RopeReady(tail)&&pawn.AtLeastOneHandHoldARope){if(!pawn.LeftHandHoldARope&&t>=leftNativeGrabAt)lt=ReachableNativeRopeDistance(tail,3,4,5);if(!pawn.RightHandHoldARope&&t>=rightNativeGrabAt)rt=ReachableNativeRopeDistance(tail,6,7,8);}
   float best=Math.Min(Math.Min(ld,rd),Math.Min(lt,rt));
   if(best>=999){
    return;
   }
   if(best==lt){leftNativeGrabAt=t+.65f;pawn.LeftHandGrabRopeToVoid(tail);Events.Log("CT shared Shift original left hand tail grab distance="+lt.ToString("F3")+" result="+pawn.LeftHandHoldRopeToVoid);}
   else if(best==rt){rightNativeGrabAt=t+.65f;pawn.RightHandGrabRopeToVoid(false,tail);Events.Log("CT shared Shift original right hand tail grab distance="+rt.ToString("F3")+" result="+pawn.RightHandHoldRopeToVoid);}
   else if(best==ld){leftNativeGrabAt=t+.65f;pawn.LeftHandGrabSecuringRope(false,line);Events.Log("CT shared Shift original left hand securing grab distance="+ld.ToString("F3")+" result="+pawn.LeftHandHoldARope);}
   else {rightNativeGrabAt=t+.65f;pawn.RightHandGrabSecuringRope(line);Events.Log("CT shared Shift original right hand securing grab distance="+rd.ToString("F3")+" result="+pawn.RightHandHoldARope);}
  }catch(Exception e){Events.Log("CT shared native Shift grip request "+e.GetType().Name+" "+e.Message);}
 }
 void SharedAnchorTick(float t){
  try{if(!actor||!pawn||!ready||!connected||!linked||movie||camp||pauseMenu||Time.timeScale<=0)return;
   if(sharedAnchor.Valid&&sharedAnchor.Scene!=SceneKey()){ClearSharedAnchor();return;}
   SharedHistoryTick(t);
   if(sharedAnchor.Stage==SharedAnchorStage.Accepted&&t-sharedAnchorAt>.65f&&(peerSharedAnchor.Stage==SharedAnchorStage.Accepted&&sharedAnchor.Same(peerSharedAnchor)||peerSharedHistory.Stage==SharedAnchorStage.Accepted&&sharedAnchor.Same(peerSharedHistory))){ArchiveEstablishedAnchor();return;}
   if(sharedSource&&sharedAnchor.Valid){
    if(sharedAnchor.Stage==SharedAnchorStage.Rejected&&tow.Leading&&secured&&t-sharedAnchorAt>1){sharedAnchor=default;sourceSharedPin=null;sharedSource=false;ObserveSourceAnchor(t);return;}
    if(!SharedSourceLive()&&sharedAnchor.Stage!=SharedAnchorStage.Lost&&sharedAnchor.Stage!=SharedAnchorStage.Rejected){sharedAnchor=sharedAnchor.With(sharedAnchor.Stage==SharedAnchorStage.Accepted?SharedAnchorStage.Lost:SharedAnchorStage.Rejected);Events.Log("CT original shared source pin no longer valid");return;}
    if(SharedAnchorPolicy.MayApprove(sharedAnchor,peerSharedAnchor,tow.LeadId,SceneKey(),SharedSourceLive(),pawn.IsFalling||pawn.IsSecureFalling)){sharedAnchor=sharedAnchor.With(SharedAnchorStage.Approved);sharedAnchorAt=t;Events.Log("CT actual source approved exact original rock pin id="+sharedAnchor.Token);}
    if(SharedAnchorPolicy.MayAccept(sharedAnchor,peerSharedAnchor,SharedSourceLive())){sharedAnchor=sharedAnchor.With(SharedAnchorStage.Accepted);sharedAnchorAt=t;tow.Stop(peerRequest);landingHold.Reset();offeringUntil=0;TowNote("队友已转接原版岩钉，可分别攀爬");Events.Log("CT shared original pin committed and body rope independent id="+sharedAnchor.Token);}
    if((sharedAnchor.Stage==SharedAnchorStage.Offer||sharedAnchor.Stage==SharedAnchorStage.Approved)&&(!tow.Leading||peerSharedAnchor.Same(sharedAnchor)&&peerSharedAnchor.Stage==SharedAnchorStage.Rejected||sharedAnchor.Stage==SharedAnchorStage.Approved&&t-sharedAnchorAt>12)){sharedAnchor=sharedAnchor.With(SharedAnchorStage.Rejected);}
    return;
   }
   if(sharedAnchor.Valid&&!sharedSource){
    if(peerSharedAnchor.Same(sharedAnchor)&&(peerSharedAnchor.Stage==SharedAnchorStage.Rejected||peerSharedAnchor.Stage==SharedAnchorStage.Lost)||sharedAnchor.Stage==SharedAnchorStage.Accepted&&peerSharedHistory.Stage==SharedAnchorStage.Lost&&sharedAnchor.Same(peerSharedHistory)){
     if(sharedAnchor.Stage==SharedAnchorStage.Accepted){if((peerSharedAnchor.Stage==SharedAnchorStage.Lost||peerSharedHistory.Stage==SharedAnchorStage.Lost)&&sharedPinCreated){RemoveProvisionedNativePin();TowNote("共享岩钉已失效，原版安全绳已解除");}sharedAnchor=sharedAnchor.With(SharedAnchorStage.Lost);return;}
     if(anchorTransferPending||sharedAnchor.Stage==SharedAnchorStage.Request)FailRecipientTransfer("source refused or lost actual rock pin");return;
    }
    if(!anchorTransferPending&&SharedAnchorPolicy.MayPrepare(sharedAnchor,peerSharedAnchor,tow.Id,SceneKey(),LocalRockAtAnchor(sharedAnchor,out _)))BeginRecipientTransfer(t);
    if(anchorTransferPending){
     if(!tow.Confirmed(peerAck)&&sharedAnchor.Stage!=SharedAnchorStage.Commit){FailRecipientTransfer("body tow no longer confirmed",true);return;}
     if(sharedAnchor.Stage==SharedAnchorStage.Request){
      if(t-sharedNativeAt>8.0f||pawn.IsFalling||pawn.IsSecureFalling){FailRecipientTransfer("stock controller could not hold actual shared rope",RecipientNativeSupported());return;}
      TryAttachNativePin(t);
      if(sharedValidSince>=0&&t-sharedValidSince>=.35f&&SharedAnchorPolicy.MayCommit(peerSharedAnchor,sharedAnchor.With(SharedAnchorStage.Commit),RecipientPinAttached(),RecipientNativeSupported())){sharedAnchor=sharedAnchor.With(SharedAnchorStage.Commit);anchorUsingNative=true;sharedAnchorAt=t;Events.Log("CT original native grip/rope support confirmed, shared pin commit sent id="+sharedAnchor.Token+" actualRopePhase="+RecipientNativeRopeSupported());}
     }
     if(SharedAnchorPolicy.MaySwitch(sharedAnchor,peerSharedAnchor,RecipientNativeSupported())){sharedAnchor=sharedAnchor.With(SharedAnchorStage.Accepted);sharedAnchorAt=t;anchorTransferPending=false;anchorUsingNative=false;tow.Stop(peerRequest);ReleaseSupport();TowNote("已转接岩钉，使用原版握绳继续攀爬");Events.Log("CT original local shared anchor accepted, body rope released without movement id="+sharedAnchor.Token);}
     else if(sharedAnchor.Stage==SharedAnchorStage.Commit&&t-sharedAnchorAt>4){FailRecipientTransfer("source commit acknowledgement timeout",true);}
     return;
    }
    if(sharedAnchor.Stage==SharedAnchorStage.Request&&t-sharedAnchorAt>8){sharedAnchor=sharedAnchor.With(SharedAnchorStage.Rejected);TowNote("共享岩钉确认超时，协作绳仍保留");}
    if(sharedAnchor.Stage==SharedAnchorStage.Accepted&&(!recipientSharedPin||recipientSharedPin.Snapped))sharedAnchor=sharedAnchor.With(SharedAnchorStage.Lost);
    return;
   }
   ObserveSourceAnchor(t);
  }catch(Exception e){Events.Log("CT shared anchor failure "+e.GetType().Name+" "+e.Message);if(anchorTransferPending)FailRecipientTransfer("native anchor exception");}
 }
}
