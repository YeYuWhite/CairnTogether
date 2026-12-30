using System;
using UnityEngine;
using Mode=PawnControllerSwitcher.Mode;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
public partial class Panel {
 readonly TowState tow=new();readonly ReceiverDrive receiver=new();readonly LandingHold landingHold=new();
 int peerRequest,peerReject,peerAck;bool compatible,leaderCanStart,peerCanStart,peerLanding,peerReceiverGrounded,offerConsumed,leaderReel,peerLeaderReel;
 ReceiverIntent peerReceiverIntent,peerReceiverPose;RescueRopePhase peerNativePhase;
 float peerReceiverLength=ReceiverDrive.DefaultLength,visualReceiverLength=ReceiverDrive.DefaultLength;
 float receiverVertical,receiverLateral;bool receiverGripInput,peerGripInput;int lastReceiverFrame=-1;bool receiverRecoveryPending;float receiverWallBackoff,receiverCollisionNoteAt;Vector3 receiverRecoveryBody,receiverRecoveryCapsule;uint receiverScene;bool localReleasePending;float releaseRetryAt;
 float requestedAt,releaseWarningAt=-100,realFootingSince=-1,topSearchAt,topClearance=.10f,secureUpdateAt;bool topTargetValid, nativeHandoffCall, nativeHandoffPending;float nativeHandoffAt,nativeGrabSince=-1,nativeHandoffY;Vector3 topTarget;Vector3 peerBelt,visualPeerBelt;bool visualBeltReady;Vector3 VisiblePeerBelt()=>visualBeltReady?visualPeerBelt:peerBelt;LineRenderer tether;
 Vector3 Belt(){var p=pawn.harness?pawn.harness.GetAttachPosition():actor.position+Vector3.up;return (p-actor.position).sqrMagnitude<9?p:actor.position+Vector3.up;}
 bool NearPartner()=>compatible&&CanCoop()&&(peerBelt-remote).sqrMagnitude<9;
 bool ValidTow(float t)=>connected&&linked&&actor&&pawn&&ready&&compatible&&peerCoopScene==SceneKey()&&!movie&&!camp&&!theirMovie&&!theirCamp&&LinkFreshness.Recent(t,last)&&(peerBelt-remote).sqrMagnitude<9;
 bool ConfirmedTow()=>ValidTow(Time.realtimeSinceStartup)&&!pauseMenu&&(tow.Leading&&secured||tow.Confirmed(peerAck)&&peerSecured);
 bool secured,peerSecured,invited;float anchorPoll,offeringUntil;
 public static bool AutoAcceptRescue=true;
 bool HasAnchor(){
  try{
   if(!ready||!pawn||!pawn.harness||!pawn.harness.Lifeline)return false;
   var line=pawn.harness.Lifeline;var ab=line.abseilRig;
   if(ab&&ab.piton&&!ab.piton.Snapped&&ab.piton.gameObject.activeInHierarchy&&ab.abseilRopeA&&ab.abseilRopeA.IsInitialized&&ab.abseilRopeA.Visible)return true;
   if(!line.securingRope||!line.securingRope.IsInitialized)return false;
   var pins=line.PlacedPitons;
   for(int i=0;i<pins.Count;i++){
    var p=pins[i].Piton;
    if(p&&!p.Snapped&&p.gameObject.activeInHierarchy&&line.AttachedPitonsContains(p)&&(p.RopeAttached||p.Quickdraw&&p.Quickdraw.RopeAttached))return true;
   }
  }catch(Exception){return false;}
  return false;
 }
 // Native rope-supported motion requires a real anchor, original rope module, and hand grip or native tension. A pin / normal rock climbing alone is insufficient.
 [Hide]static bool SameModule(ClimbingV2PawnControllerModule a,ClimbingV2PawnControllerModule b)=>a!=null&&b!=null&&a.Pointer==b.Pointer;
 [Hide]RescueRopePhase NativeRescuePhase(){
  if(!pawn)return RescueRopePhase.None;
  var current=pawn.CurrentModule;var shared=pawn.RappelAscendRopeHangIdle;
  if(SameModule(current,shared)){
   // The submodule enum alone can report Hanging while the real game
   // is in BackToClimb/OffBelay. Use the original logical state instead.
   switch(shared.CurrentLinkedLogicalState){
    case ClimbingV2PawnControllerModuleRappelAscendRopeHangIdle.LinkedLogicalState.Hang:return RescueRopePhase.Hanging;
    case ClimbingV2PawnControllerModuleRappelAscendRopeHangIdle.LinkedLogicalState.Rappel:return RescueRopePhase.Descending;
    case ClimbingV2PawnControllerModuleRappelAscendRopeHangIdle.LinkedLogicalState.AscendRope:return RescueRopePhase.Ascending;
    case ClimbingV2PawnControllerModuleRappelAscendRopeHangIdle.LinkedLogicalState.OffBelay:return RescueRopePhase.TopTransfer;
    default:return RescueRopePhase.None;
   }
  }
  if(SameModule(current,pawn.AbseilModule)||SameModule(current,pawn.RappelModule))return RescueRopePhase.Descending;
  return RescueRopePhase.None;
 }
 [Hide]static bool RopeReady(LogicalRope line)=>line&&line.IsInitialized&&line.Visible;
 bool NativeRopeVisible(){
  if(!pawn||!pawn.harness||!pawn.harness.Lifeline)return false;
  var line=pawn.harness.Lifeline;var ab=line.abseilRig;var asc=line.ascentRig;
  return (ab&&RopeReady(ab.abseilRopeA))||(asc&&RopeReady(asc.mainRope))||RopeReady(line.securingRope);
 }
 bool CanLeadRescue(){
  leaderCanStart=false;
  try{
   if(!connected||!ready||!pawn||!pawn.PawnControllerSwitcher){landingHold.Reset();return false;}
   var phase=NativeRescuePhase();bool sameConfirmedRequest=tow.Leading&&peerRequest>0&&peerRequest==tow.LeadId;
   var shared=pawn.RappelAscendRopeHangIdle;
   bool nativeAscendBelowRef=phase==RescueRopePhase.Ascending&&SameModule(pawn.CurrentModule,shared)&&shared.currentRefPiton&&!shared.currentRefPiton.Snapped&&shared.BodyIsBelowCurrentRefPiton();
   bool anchor=HasAnchor(),visible=NativeRopeVisible(),falling=pawn.IsFalling||pawn.IsSecureFalling;
   bool climbing=pawn.PawnControllerSwitcher.mode==Mode.Climbing;
   bool grounded=!climbing&&pawn.PawnControllerSwitcher.mode==Mode.Walking&&pawn.WalkingPawnController&&!pawn.WalkingPawnController.IsFalling()&&pawn.WalkingPawnController.characterControllerCapsule&&pawn.WalkingPawnController.characterControllerCapsule.isGrounded;
   leaderCanStart=RescueEligibility.CanLead(anchor,climbing,pawn.AtLeastOneHandHoldARope,pawn.RopeShouldBeTenseForRendering,visible,phase,falling);
   bool native=RescueEligibility.CanContinueLead(anchor,climbing,pawn.AtLeastOneHandHoldARope,pawn.RopeShouldBeTenseForRendering,visible,phase,falling,sameConfirmedRequest,nativeAscendBelowRef);
   bool nearTop=phase==RescueRopePhase.TopTransfer&&shared!=null&&shared.currentRefPiton&&!shared.currentRefPiton.Snapped&&Vector3.Distance(actor.position,shared.currentRefPiton.transform.position)<2.10f;
   bool transfer=landingHold.Update(sameConfirmedRequest?peerRequest:0,Time.realtimeSinceStartup,phase,anchor,visible,falling,nearTop,grounded);
   return native||transfer;
  }catch(Exception){leaderCanStart=false;landingHold.Reset();return false;}
 }
 bool CanTie()=>!localReleasePending&&!receiver.Active&&peerCanStart&&peerSecured&&NearPartner()&&!tow.Following&&!tow.Leading&&Vector3.Distance(Belt(),peerBelt)<=TowState.Reach;
 void TowNote(string s){note=s;noteUntil=Time.realtimeSinceStartup+3;}
 void Tie(){
  if(tow.Confirmed(peerAck)&&receiver.Active){AskSharedAnchor();return;}
  if(localReleasePending||receiver.Active||!NearPartner()||tow.Leading||tow.Following)return;
  if(!peerCanStart&&leaderCanStart&&Vector3.Distance(Belt(),peerBelt)<=TowState.Reach){offeringUntil=Time.realtimeSinceStartup+10;TowNote("已邀请队友接绳");return;}
  if(!peerCanStart||!peerSecured){TowNote("施救者须先打钉并握住原版绳");return;}
  if(!CanTie()){TowNote("请靠近队友后系绳");return;}
  var sw=pawn.PawnControllerSwitcher;
  if(!sw||!(sw.mode==Mode.Walking||sw.mode==Mode.Climbing)||pawn.IsFalling||pawn.IsSecureFalling||sw.mode==Mode.Walking&&pawn.WalkingPawnController.IsFalling()){TowNote("请站稳或抓稳后系绳");return;}
  if(tow.Start(Vector3.Distance(Belt(),peerBelt),peerSecured)){requestedAt=Time.realtimeSinceStartup;offerConsumed=true;TowNote("已请求系绳");}
 }
 bool suspended;
 // A confirmed rider has a single owner of native walking displacement.
 // No original root motion, invisible-ground recovery teleport, or second
 // walking movement may compete with the same capsule.
 bool ConfirmedReceiverMotion(float t)=>tow.Confirmed(peerAck)&&peerSecured&&ValidTow(t);
 bool OwnsCurrentEpisode()=>receiver.Active&&actor&&receiverScene==SceneKey();
 public bool ReceiverOwnsWalk(WalkingPawnController walk)=>pawn&&walk&&walk==pawn.WalkingPawnController&&pawn.PawnControllerSwitcher.mode==Mode.Walking&&ReceiverReleasePolicy.OwnsWalk(OwnsCurrentEpisode(),ConfirmedReceiverMotion(Time.realtimeSinceStartup),nativeHandoffCall);
 public bool ReceiverWalkStep(WalkingPawnController walk){
  if(!ReceiverOwnsWalk(walk))return true;
  // Peer state can change before Panel.Update. Stop stock movement this frame
  // until the original controller has taken ownership from the actual body.
  var t=Time.realtimeSinceStartup;
  try{if(localReleasePending||receiver.Active&&!ConfirmedReceiverMotion(t)){if(tow.Following)Untie();else ReleaseSupport();}
   else if(!pauseMenu&&Time.timeScale>0)DriveReceiver(walk,t);
  }catch(Exception e){Untie();Events.Log("CT receiver drive "+e);}
  return false;
 }
 bool RealGroundForRelease(){
  try{if(!GroundedForRelease()||!actor||!pawn||!pawn.WalkingPawnController)return false;
  return PhysicalFooting(actor.position,out var y)&&y<=actor.position.y+.035f&&actor.position.y-y<.12f&&StockWalkingFooting(pawn.WalkingPawnController,actor.position);
  }catch(Exception e){Events.Log("CT real footing inquiry "+e.GetType().Name);return false;}
 }
 void ReleaseSupport(bool allowNativeFall=true){
  ResetTowPose();
  bool scene=actor&&pawn&&receiverScene==SceneKey();bool walking=scene&&pawn.PawnControllerSwitcher.mode==Mode.Walking;
  bool gameplay=ready&&!movie&&!camp&&!pauseMenu&&Time.timeScale>0;
  var kind=ReceiverReleasePolicy.Select(receiver.Active,scene,walking,allowNativeFall,gameplay,gameplay&&walking&&RealGroundForRelease());
  if(kind==ReceiverReleaseAction.HoldUntilReady){localReleasePending=true;return;}
  if(kind==ReceiverReleaseAction.Ground){try{CommitGroundHandoff(pawn.WalkingPawnController);}catch(Exception e){Events.Log("CT restore ground "+e.GetType().Name);localReleasePending=true;return;}}
  else if(kind==ReceiverReleaseAction.NativeFall){
   float now=Time.realtimeSinceStartup;if(localReleasePending&&now<releaseRetryAt)return;
   localReleasePending=true;releaseRetryAt=now+.25f;
   // This includes live slack after a leader fall/anchor loss. Do not let
   // stock walking snap to the previous recorded ground from before rescue.
   try{nativeHandoffCall=true;pawn.PawnControllerSwitcher.TriggerFall(FallReason.Voluntary,false,new Il2CppSystem.Nullable<Vector3>(actor.position),null);Events.Log("CT release unsupported rope into original falling state");}
   catch(Exception e){Events.Log("CT native unsupported release "+e.GetType().Name);return;}
   finally{nativeHandoffCall=false;}
   // Some native transitions finish on the next engine frame; keep the
   // walking guard until the native non-walking/falling path is actually live.
   if(pawn.PawnControllerSwitcher.mode==Mode.Walking&&!pawn.IsFalling&&!pawn.IsSecureFalling)return;
  }
  suspended=false;receiver.Reset();receiverScene=0;lastReceiverFrame=-1;receiverVertical=receiverLateral=0;receiverGripInput=false;realFootingSince=-1;topTargetValid=false;topSearchAt=secureUpdateAt=0;topClearance=.10f;releaseWarningAt=-100;nativeHandoffPending=false;nativeHandoffCall=false;nativeGrabSince=-1;localReleasePending=false;releaseRetryAt=0;
 }
 void CommitGroundHandoff(WalkingPawnController walk){
  if(!walk||!actor)return;walk.SetSecureTeleportInfo(actor.position,actor.forward);walk.previousPos=actor.position;walk.previousForward=actor.forward;walk.velocity=Vector3.zero;
 }
 bool GroundedForRelease()=>receiver.Grounded&&realFootingSince>=0&&Time.realtimeSinceStartup-realFootingSince>=.30f;
 // At an original rope top transfer, the rock may still be a wall rather
 // than a platform. Let the original validated climb interaction catch it.
 // Do not release until stock hand/foot holds survive several real frames.
 bool TryNativeHandoff(){
  if(!tow.Confirmed(peerAck)||!receiver.Active||nativeHandoffPending||!pawn||pawn.PawnControllerSwitcher.mode!=Mode.Walking||(peerLanding&&Vector3.Distance(Belt(),peerBelt)>1.35f))return false;
  var walk=pawn.WalkingPawnController;
  if(!walk)return false;
  bool preview=walk.CanStartClimbing&&(walk.goToClimbDisplayed||walk.CurrentInteraction==WalkingPawnController.Interaction.ClimbCliff);
  // While on the rope the walking input is deliberately owned by this mod,
  // which may hide the stock prompt. A real nearby rock still permits asking
  // the *original* TryClimbForward solver, which may decline. No grip or mode
  // flags are set here; release waits for actual native limb holds.
  if(!preview&&!PhysicalWallAhead())return false;
  bool accepted=false;nativeHandoffCall=true;
  try{if(walk.CurrentInteraction==WalkingPawnController.Interaction.ClimbCliff){walk.OnExecuteInteraction();accepted=pawn.PawnControllerSwitcher.mode==Mode.Climbing;}
   else accepted=walk.TryClimbForward(ClimbingV2PawnController.ClimbingStartMode.Default);
  }finally{nativeHandoffCall=false;}
  if(!accepted&&pawn.PawnControllerSwitcher.mode!=Mode.Climbing)return false;
  nativeHandoffPending=true;nativeGrabSince=-1;nativeHandoffAt=Time.realtimeSinceStartup;nativeHandoffY=actor.position.y;TowNote("正在抓住岩壁，站稳后自动松绳");return true;
 }
 bool FinishNativeHandoff(float t){
  if(!nativeHandoffPending)return false;
  var sw=pawn.PawnControllerSwitcher;
  if(sw.mode==Mode.Climbing){
   bool supported=!pawn.IsFalling&&!pawn.IsSecureFalling&&pawn.HasAnyHandHolding()&&(pawn.HasBothHandsHolding()||pawn.HasAnyFootHolding());
   if(supported){if(nativeGrabSince<0)nativeGrabSince=t;if(t-nativeGrabSince>=.35f){nativeHandoffPending=false;Untie();TowNote("已抓稳岩壁，恢复原版攀爬");return true;}}
   else nativeGrabSince=-1;
   if((!supported&&(t-nativeHandoffAt>.9f||actor.position.y<nativeHandoffY-.16f))||pawn.IsFalling||pawn.IsSecureFalling||actor.position.y<nativeHandoffY-.40f){
    nativeHandoffPending=false;nativeGrabSince=-1;
    sw.TransitionToMode(Mode.Walking,new Il2CppSystem.Nullable<Vector3>(actor.position),new Il2CppSystem.Nullable<Quaternion>(actor.rotation),true,PawnControllerSwitcher.Context.TransitionFromClimb,false);
    TowNote("岩点尚未抓稳，继续保留救援绳");return true;
   }
   return true;
  }
  if(t-nativeHandoffAt>1.3f){nativeHandoffPending=false;nativeGrabSince=-1;return false;}
  return true;
 }
 void RequestUntie(){
  bool unsafeRelease=tow.Confirmed(peerAck)&&receiver.Active&&!GroundedForRelease()||tow.Leading&&secured&&!peerReceiverGrounded;
  if(nativeHandoffPending)return;
  bool force=unsafeRelease&&Time.realtimeSinceStartup-releaseWarningAt<=2.0f;
  if(unsafeRelease&&!force){
   try{if(tow.Following&&TryNativeHandoff())return;}catch(Exception e){nativeHandoffPending=false;nativeHandoffCall=false;Events.Log("CT native exit attempt "+e.GetType().Name);}
   releaseWarningAt=Time.realtimeSinceStartup;TowNote("尚未站稳：保持救援绳，Shift+W上拉或Shift+S降至支点；确需悬空松绳请再按F4");return;
  }
  Untie();
 }
 void Untie(){offeringUntil=0;offerConsumed=true;landingHold.Reset();tow.Stop(peerRequest);ReleaseSupport();if(tether)tether.gameObject.SetActive(false);TowNote("牵引绳已解开");}
 void ClearTow(bool allowLocalRelease=true){secured=peerSecured=invited=leaderCanStart=peerCanStart=peerLanding=peerReceiverGrounded=offerConsumed=leaderReel=peerLeaderReel=false;offeringUntil=0;landingHold.Reset();tow.Reset();ReleaseSupport(allowLocalRelease);peerRequest=peerReject=peerAck=0;compatible=false;peerReceiverLength=visualReceiverLength=ReceiverDrive.DefaultLength;peerReceiverIntent=peerReceiverPose=ReceiverIntent.Fixed;peerNativePhase=RescueRopePhase.None;if(tether)UnityEngine.Object.Destroy(tether.gameObject);tether=null;}
 void PollLeaderReel(){
  leaderReel=false;if(!tow.Leading||!secured||!CanCoop()||chatHud.Input.Active||nativePanel||pauseMenu)return;
  bool focused=Application.isFocused;
  if(!focused)return;
  var kb=UnityEngine.InputSystem.Keyboard.current;
  if(kb!=null&&kb.f3Key.isPressed)leaderReel=true;
  try{var pad=UnityEngine.InputSystem.Gamepad.current;if(pad!=null&&pad.dpad.up.isPressed)leaderReel=true;}catch{}
 }
 bool LocalGripInput(){
  if(!Application.isFocused||chatHud.Input.Active||pauseMenu||nativePanel||movie||camp)return false;
  var kb=UnityEngine.InputSystem.Keyboard.current;
  if(kb!=null&&(kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed))return true;
  // Original EnabledHangMode is keyboard Shift / gamepad RT, verified from
  // the game's own action bindings. Do not steal grip input from other apps.
  try{var pad=UnityEngine.InputSystem.Gamepad.current;if(pad!=null&&pad.rightTrigger.ReadValue()>.40f)return true;}catch{}
  return false;
 }
 void PollReceiverIntent(){
  receiverVertical=receiverLateral=0;receiverGripInput=LocalGripInput();
  if(!Application.isFocused||chatHud.Input.Active||pauseMenu||nativePanel||movie||camp)return;
  var kb=UnityEngine.InputSystem.Keyboard.current;
  if(kb!=null){receiverVertical=(kb.wKey.isPressed?1f:0f)-(kb.sKey.isPressed?1f:0f);receiverLateral=(kb.dKey.isPressed?1f:0f)-(kb.aKey.isPressed?1f:0f);}
  try{var pad=UnityEngine.InputSystem.Gamepad.current;if(pad!=null){var stick=pad.leftStick.ReadValue();if(Math.Abs(stick.y)>.25f&&receiverVertical==0)receiverVertical=stick.y;if(Math.Abs(stick.x)>.25f&&receiverLateral==0)receiverLateral=stick.x;}}catch{}
  receiverVertical=ReceiverDrive.GripVertical(receiverGripInput,receiverVertical);
 }
 void TowTick(float t){
  if(localReleasePending){ReleaseSupport();return;}
  if(!ValidTow(t)){if(tow.Following||tow.Leading)Untie();else if(receiver.Active)ReleaseSupport();return;}
  Vector3 delta=peerBelt-Belt();float d=delta.magnitude;
  bool was=tow.Following||tow.Leading;tow.Receive(peerRequest,peerReject,d,host,secured,peerSecured,leaderCanStart);
  if(!invited)offerConsumed=false;
  if(AutoAcceptRescue&&invited&&!offerConsumed&&!tow.Following&&!tow.Leading&&CanTie()){Tie();}
  if(tow.Leading)offeringUntil=0;
  if(!tow.Following&&receiver.Active)ReleaseSupport();
  if(!tow.Following&&!tow.Leading){if(was)Untie();return;}
  if(!tow.Following)return;
  if(!tow.Confirmed(peerAck)){if(t-requestedAt>1.5f)Untie();return;}
  if(pauseMenu||Time.timeScale<=0)return;
  PollReceiverIntent();
  if(FinishNativeHandoff(t))return;
  if(anchorTransferPending&&pawn.PawnControllerSwitcher.mode==Mode.Climbing)return;
  var sw=pawn.PawnControllerSwitcher;
  if(sw.mode==Mode.Climbing){
   // The stock controller transitions its real climbing body into the native
   // walking collision capsule for a supported rope passenger. No remote pose
   // restore or teleport. The receiver drive takes over from the first step.
   if(pawn.IsFalling||pawn.IsSecureFalling){Untie();return;}
   // Every confirmed receiver uses the same three-state drive; no parallel native movement.
   if(!receiver.Active&&delta.y<.10f&&d<.50f){Untie();return;}
   sw.TransitionToMode(Mode.Walking,new Il2CppSystem.Nullable<Vector3>(actor.position),new Il2CppSystem.Nullable<Quaternion>(actor.rotation),true,PawnControllerSwitcher.Context.TransitionFromClimb,false);
   return;
  }
  var walk=pawn.WalkingPawnController;
  if(sw.mode!=Mode.Walking||!walk||!walk.characterControllerCapsule||!walk.characterControllerCapsule.enabled){Untie();return;}
  // Fallback if the stock MoveCapsule did not run this frame; both entries
  // share the once-per-frame guard. Native root motion is suppressed only while
  // a receiver owns the walk, so no duplicate body step can happen.
  DriveReceiver(walk,t);
 }
 void DriveReceiver(WalkingPawnController walk,float t){
  if(!ReceiverOwnsWalk(walk)||!ConfirmedReceiverMotion(t)||localReleasePending||pauseMenu||Time.timeScale<=0||lastReceiverFrame==Time.frameCount)return;
  lastReceiverFrame=Time.frameCount;
  var cc=walk.characterControllerCapsule;if(!cc||!cc.enabled){Untie();return;}
  if(!receiver.Active){receiver.Begin(cc.isGrounded);receiverScene=SceneKey();walk.ClearInvisibleGround();receiverRecoveryPending=false;receiverWallBackoff=0;}
  float dt=Math.Min(.05f,Time.deltaTime);if(dt<=0||!float.IsFinite(dt))return;
  if(receiverRecoveryPending){
   // A previous rejected native depenetration has not yet been restored.
   // Do not advance the body or let stock Walking take over while the
   // confirmed safety line remains valid. Retry the last actual capsule.
   if(t>=receiverWallBackoff){receiverRecoveryPending=!RestoreReceiverCapsule(walk,cc,receiverRecoveryBody,receiverRecoveryCapsule);receiverWallBackoff=t+.18f;}
   receiver.HoldObstructed(receiver.Length,false,peerBelt.y-Belt().y,Vector3.Distance(peerBelt,Belt()));
   suspended=receiver.Suspended;walk.velocity=Vector3.zero;walk.motionDir=Vector3.zero;walk.motionDirLength=0;return;
  }
  receiver.UpdateGrip(receiverGripInput,dt);
  var local=Belt();var delta=peerBelt-local;float d=delta.magnitude;
  if(!TowState.InRange(d,TowState.Break)){Untie();return;}
  if(peerLanding&&GroundedForRelease())receiver.MaintainLandingSlack(d);
  float priorLength=receiver.Length;
  var intended=Vec(receiver.Plan(Num(peerBelt),Num(local),Num(actor.right),receiverVertical,receiverLateral,dt,peerLeaderReel&&t-last<.30f));
  if(!ReceiverDrive.Finite(Num(intended)))return;
  if(t<receiverWallBackoff){intended.x=0;intended.z=0;}
  if(anchorTransferPending&&sharedProbeNeedsApproach&&receiver.GripHeld){
   var approach=Vector3.ProjectOnPlane(sharedRockForward,Vector3.up).normalized;
   if(approach.sqrMagnitude>.5f){intended+=approach*(.58f*dt);if(intended.magnitude>ReceiverDrive.MaxStep)intended=intended.normalized*ReceiverDrive.MaxStep;}
  }
  if(peerLanding&&receiver.Intent==ReceiverIntent.Ascend&&d<2.1f&&Math.Abs(receiverLateral)<.25f){
   if(t>=topSearchAt){
    topSearchAt=t+.45f;
    if(!topTargetValid||!ValidateTopFooting(topTarget)){topTargetValid=FindTopFooting(out topTarget);topClearance=.10f;}
   }
   if(topTargetValid){var toward=ReceiverDrive.TopStep(Num(actor.position),Num(topTarget),dt,topClearance);if(toward.LengthSquared()>1e-8f)intended=Vec(toward);}
  }else {topTargetValid=false;topSearchAt=0;topClearance=.10f;}
  // The original capsule sits 1.3025m ABOVE the body root; it is not a
  // feet collider. Use the actual walkable terrain and ORIGINAL walking
  // solver to keep the feet from entering real ground while on the rope.
  if(intended.y<0&&PhysicalFooting(actor.position,out var beforeFloor)&&beforeFloor<=actor.position.y+.035f&&actor.position.y-beforeFloor<.22f&&StockWalkingFooting(walk,actor.position))
   intended.y=Math.Max(intended.y,Math.Min(0,beforeFloor+.020f-actor.position.y));
  var start=cc.transform.position;var bodyStart=actor.position;
  var mapStart=walk.GetTransformPosFromCapsulePos(start);
  var flags=cc.Move(intended);var moved=cc.transform.position-start;
  float budget=Math.Min(ReceiverDrive.MaxStep,intended.magnitude);
  var vertical=TetherGeometry.VerticalSlideBudget(budget,intended.y,Num(moved),delta.y,(flags&CollisionFlags.Sides)!=0,(flags&CollisionFlags.Above)!=0);
  if(vertical>.0001f){flags|=cc.Move(Vector3.up*vertical);moved=cc.transform.position-start;}
  // If the original elevated capsule snagged a rock shelf while lowering
  // but there is no actual floor at the feet, take a small OUTWARD step.
  // Keep the entire sequence within one normal collision movement budget.
  var provisional=bodyStart+(walk.GetTransformPosFromCapsulePos(cc.transform.position)-mapStart);
  bool loweredAroundShelf=false;
  if(receiver.Intent==ReceiverIntent.Descend&&Math.Abs(receiverLateral)<.25f&&intended.y<-.003f&&moved.y>intended.y*.3f&&((flags&(CollisionFlags.Below|CollisionFlags.Sides))!=0)&&d<receiver.Length-.04f&&!PhysicalFooting(provisional,out _)){
   Vector3 away=Vector3.ProjectOnPlane(local-peerBelt,Vector3.up);if(away.sqrMagnitude<.01f)away=-actor.forward;
   away=WallOutward(cc.transform.position,away);
   float room=Math.Max(0,ReceiverDrive.MaxStep-moved.magnitude);float slideAway=Math.Min(room,.85f*dt);
   if(slideAway>.001f){flags|=cc.Move(away*slideAway);moved=cc.transform.position-start;loweredAroundShelf=true;}
  }
  var mapEnd=walk.GetTransformPosFromCapsulePos(cc.transform.position);
  var actual=mapEnd-mapStart;
  if(!ReceiverDrive.Finite(Num(actual))||actual.magnitude>ReceiverDrive.MaxStep+.10f){
   // A large native wall depenetration is neither cable breakage nor
   // consent to unclip. Restore the last measured capsule, stop this reel
   // increment, and keep the verified rescue episode rather than drop Aava.
   receiverRecoveryBody=bodyStart;receiverRecoveryCapsule=start;
   receiverRecoveryPending=!RestoreReceiverCapsule(walk,cc,bodyStart,start);receiverWallBackoff=t+.18f;
   bool footing=PhysicalFooting(bodyStart,out var safeFloor)&&safeFloor<=bodyStart.y+.035f&&bodyStart.y-safeFloor<.12f&&StockWalkingFooting(walk,bodyStart);
   receiver.HoldObstructed(priorLength,footing,peerBelt.y-Belt().y,Vector3.Distance(peerBelt,Belt()));
   suspended=receiver.Suspended;walk.previousPos=actor.position;walk.previousForward=actor.forward;walk.velocity=Vector3.zero;walk.motionDir=Vector3.zero;walk.motionDirLength=0;
   if(t>=receiverCollisionNoteAt){receiverCollisionNoteAt=t+1.25f;TowNote("岩面阻挡，暂时停止收绳，安全绳仍连接");Events.Log("CT receiver obstructed native step rejected delta="+actual+" restored="+!receiverRecoveryPending+" body="+actor.position+" confirmed="+tow.Confirmed(peerAck));}return;
  }
  actor.position=bodyStart+actual;
  if(topTargetValid&&receiver.Intent==ReceiverIntent.Ascend&&(flags&CollisionFlags.Sides)!=0&&(flags&CollisionFlags.Above)==0){
   var wish=Vector3.ProjectOnPlane(intended,Vector3.up);if(wish.sqrMagnitude>.00015f&&Vector3.Dot(actual,wish.normalized)<wish.magnitude*.35f)topClearance=Math.Min(.40f,topClearance+.035f);
  }
  // Match actual native capsule translation only. The original controller
  // receives the measured speed on release; gravity was integrated above.
  bool actualFloor=PhysicalFooting(actor.position,out var groundY)&&groundY<=actor.position.y+.035f&&actor.position.y-groundY<.12f&&StockWalkingFooting(walk,actor.position);
  receiver.Observe(Num(actual),dt,actualFloor,peerBelt.y-Belt().y,Vector3.Distance(peerBelt,Belt()));
  if(receiver.Grounded){if(realFootingSince<0)realFootingSince=t;if(GroundedForRelease()&&t>=secureUpdateAt){secureUpdateAt=t+.25f;walk.SetSecureTeleportInfo(actor.position,actor.forward);}}
  else realFootingSince=-1;
  walk.previousPos=actor.position;walk.previousForward=actor.forward;walk.velocity=Vec(receiver.Velocity);
  walk.motionDir=Vector3.zero;walk.motionDirLength=0;
  Vector3 facing=anchorTransferPending?Vector3.ProjectOnPlane(sharedRockForward,Vector3.up):Vector3.ProjectOnPlane(peerBelt-Belt(),Vector3.up);
  if(facing.sqrMagnitude>.075f)actor.rotation=Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(facing,Vector3.up),90f*dt);
  suspended=receiver.Suspended;
 }
 // Rollback is solely to the previous locally measured, valid capsule of
 // this same episode; never to stock checkpoints or a remote player's pose.
 [Hide]bool RestoreReceiverCapsule(WalkingPawnController walk,CharacterController cc,Vector3 body,Vector3 capsule){
  if(!actor||!cc||!walk||!ReceiverDrive.Finite(Num(body))||!ReceiverDrive.Finite(Num(capsule))||Vector3.Distance(actor.position,body)>.10f)return false;
  try{
   var back=capsule-cc.transform.position;if(ReceiverDrive.Finite(Num(back))&&back.magnitude<=1.5f&&back.sqrMagnitude>.000001f)cc.Move(back);
   if(ReceiverDrive.Finite(Num(cc.transform.position))&&Vector3.Distance(cc.transform.position,capsule)<=.035f)return true;
   // Native capsule alignment to the LAST accepted body, not a gameplay
   // teleport. Validate its inverse mapping before resuming the drive.
   walk.TeleportCharacterControllerCapsule(body);
   return ReceiverDrive.Finite(Num(cc.transform.position))&&Vector3.Distance(walk.GetTransformPosFromCapsulePos(cc.transform.position),body)<=.035f&&Vector3.Distance(actor.position,body)<=.035f;
  }catch(Exception e){Events.Log("CT receiver capsule restore failed "+e.GetType().Name);return false;}
 }
 // Only actual world collision counts as footing. The stock walking solver
 // may temporarily manufacture an invisible safety plane at the old ground.
 // Do not mistake it, camera proxies or the player for a load-bearing ledge.
 bool PhysicalCollider(Collider c){
  if(!c||c is CharacterController)return false;string n=c.name;
  return n.IndexOf("CameraCollider",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("Aava",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("Climbot",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("Invisible",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("CT ",StringComparison.OrdinalIgnoreCase)<0;
 }
 [Hide]bool StockWalkingFooting(WalkingPawnController walk,Vector3 pos){
  // The original walking terrain solver is an independent check; never set
  // either output or snap to its result. Require its usable ground near us.
  // This stock inquiry is also used for a body above the ground. Query at
  // the real native capsule center, then fall back to the feet position.
  // Its output must resolve near the independently collision-verified feet.
  if(walk.CouldWalkAroundPosition(walk.GetCapsulePosFromTransformPos(pos),out var actual,out var rot)&&(actual-pos).sqrMagnitude<.14f)return true;
  return walk.CouldWalkAroundPosition(pos,out actual,out rot)&&(actual-pos).sqrMagnitude<.14f;
 }
 bool PhysicalWallAhead(){
  var forward=Vector3.ProjectOnPlane(actor.forward,Vector3.up).normalized;if(forward.sqrMagnitude<.5f)return false;
  foreach(float h in new[]{.72f,1.02f,1.25f}){
   var hits=Physics.RaycastAll(actor.position+Vector3.up*h,forward,.85f,-1,QueryTriggerInteraction.Ignore);
   for(int i=0;i<hits.Length;i++){var r=hits[i];if(PhysicalCollider(r.collider)&&r.distance>.08f&&Math.Abs(r.normal.y)<.65f&&Vector3.Dot(r.normal,forward)<-.15f)return true;}
  }
  return false;
 }
 [Hide]Vector3 WallOutward(Vector3 origin,Vector3 fallback){
  fallback=Vector3.ProjectOnPlane(fallback,Vector3.up).normalized;
  var hits=Physics.RaycastAll(origin,-fallback,.85f,-1,QueryTriggerInteraction.Ignore);float best=.9f;Vector3 normal=fallback;
  for(int i=0;i<hits.Length;i++){var h=hits[i];if(!PhysicalCollider(h.collider)||h.distance>=best||Math.Abs(h.normal.y)>.65f)continue;var n=Vector3.ProjectOnPlane(h.normal,Vector3.up).normalized;if(Vector3.Dot(n,fallback)<.15f)continue;best=h.distance;normal=n;}
  return normal;
 }
 [Hide]bool FloorRay(Vector3 origin,float max,out RaycastHit chosen){
  chosen=default;float near=float.MaxValue;var hits=Physics.RaycastAll(origin,Vector3.down,max,-1,QueryTriggerInteraction.Ignore);
  for(int i=0;i<hits.Length;i++){var h=hits[i];if(!PhysicalCollider(h.collider)||h.distance>=near)continue;chosen=h;near=h.distance;}
  return near<float.MaxValue&&chosen.normal.y>=.66f;
 }
 [Hide]bool PhysicalFooting(Vector3 point,out float y){
  y=0;if(!FloorRay(point+Vector3.up*.27f,.53f,out var floor)||Math.Abs(floor.point.y-point.y)>.24f)return false;
  int valid=0;foreach(var o in new[]{Vector3.right*.13f,-Vector3.right*.13f,Vector3.forward*.13f,-Vector3.forward*.13f}){
    if(FloorRay(point+o+Vector3.up*.27f,.53f,out var f)&&Math.Abs(f.point.y-floor.point.y)<.22f)valid++;
  }
  y=floor.point.y;return valid>=3;
 }
 [Hide]bool ValidateTopFooting(Vector3 pos){
  var d=pos-actor.position;if(d.y<-.50f||d.y>1.8f||Vector3.ProjectOnPlane(d,Vector3.up).magnitude>1.45f||Vector3.Distance(pos,remote)>1.65f||!PhysicalFooting(pos,out var y))return false;
  return Math.Abs(y-pos.y)<.13f;
 }
 [Hide]bool FindTopFooting(out Vector3 target){
  target=default;float best=float.MaxValue;var start=actor.position;
  // Previously confirmed native top-hand-off only. Search a small physical
  // shelf around the leader, not the peer's coordinates as a teleport target.
  for(int x=-3;x<=3;x++)for(int z=-3;z<=3;z++){
   var origin=remote+new Vector3(x*.31f,1.05f,z*.31f);
   if(!FloorRay(origin,2.1f,out var floor))continue;
   var pos=floor.point+Vector3.up*.045f;var offset=pos-start;
   if(offset.y<-.34f||offset.y>1.8f||pos.y>Math.Min(peerBelt.y+.10f,remote.y+.55f)||Vector3.ProjectOnPlane(offset,Vector3.up).magnitude>1.25f||!PhysicalFooting(pos,out _))continue;
   bool clear=true;var above=Physics.RaycastAll(pos+Vector3.up*.12f,Vector3.up,1.3f,-1,QueryTriggerInteraction.Ignore);
   for(int k=0;k<above.Length;k++)if(PhysicalCollider(above[k].collider)){clear=false;break;}
   if(!clear)continue;
   float score=offset.magnitude+.6f*Math.Abs(pos.y-remote.y);if(score<best){best=score;target=pos;}
  }
  return best<float.MaxValue;
 }
 float VisibleTowLength()=>tow.Following&&receiver.Active?receiver.Length:tow.Leading&&visualBeltReady?visualReceiverLength:peerReceiverLength;
 void RenderTether(){
  if(anchorUsingNative||!ConfirmedTow()){if(tether)tether.gameObject.SetActive(false);return;}
  if(!tether)tether=MakeLine("CT harness link");if(!tether)return;
  var a=Num(Belt());var b=Num(VisiblePeerBelt());
  tether.positionCount=TetherGeometry.Segments+1;for(int i=0;i<=TetherGeometry.Segments;i++)tether.SetPosition(i,Vec(TetherGeometry.Point(a,b,i/(float)TetherGeometry.Segments,VisibleTowLength())));
  tether.gameObject.SetActive(true);
 }
 void RoomUI()=>RenderRescueHud();
}
