using UnityEngine;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
using N=System.Numerics.Vector3;
using Mode=PawnControllerSwitcher.Mode;
public partial class Panel {
 // Pose the render skeleton for this frame only. Capture() sends the same pose to the partner.
 readonly Quaternion[] savedGrip=new Quaternion[24];
 readonly Transform[] posed=new Transform[24];
 bool gripping,poseApplied;
 readonly Quaternion[][] nativeTowProfiles=new Quaternion[5][];
 readonly int[] towPoseOrder={1,17,15,18,2,19,3,4,5,20,6,7,8,9,10,11,21,12,13,14,22};
 [Hide]static N Num(Vector3 v)=>new N(v.x,v.y,v.z);
 [Hide]static Vector3 Vec(N v)=>new Vector3(v.X,v.Y,v.Z);
 void UndoGrip(){
  if(!poseApplied&&!gripping)return;gripping=poseApplied=false;
  for(int i=1;i<posed.Length;i++)if(posed[i]){posed[i].localRotation=savedGrip[i];posed[i]=null;}
 }
 void ResetTowPose(){UndoGrip();for(int i=0;i<nativeTowProfiles.Length;i++)nativeTowProfiles[i]=null;}
 void SaveTowPose(){
  if(poseApplied)return;
  for(int i=1;i<posed.Length;i++)if(rig[i]){posed[i]=rig[i];savedGrip[i]=rig[i].localRotation;}
  poseApplied=true;
 }
 [Hide]Quaternion BufferedBone(float[] a,float[] b,float k,int bone){
  int j=72+bone*4;return Quaternion.Slerp(new Quaternion(a[j],a[j+1],a[j+2],a[j+3]),new Quaternion(b[j],b[j+1],b[j+2],b[j+3]),k);
 }
 bool AnimatedReceiver()=>receiver.Active&&!receiver.Grounded;
 [Hide]void ApplyNativeTowPose(float[] a,float[] b,float k){
  if(!AnimatedReceiver())return;
  // Retarget the *actual* original leader rope-animation rotations relative
  // to its body root. Never copy a foreign world position or stretch bones.
  // Cache only original native phases in this confirmed session, so passive
  // independent motion may use a matching posture if the leader is static.
  RescueRopePhase phase=RescueRopePhase.None;
  if(a!=null&&b!=null){
   phase=(RescueRopePhase)(int)(k<.5f?a:b)[Motion.NativePhaseOffset];
   if(phase==RescueRopePhase.Hanging||phase==RescueRopePhase.Descending||phase==RescueRopePhase.Ascending){
    var rel=nativeTowProfiles[(int)phase]??=new Quaternion[24];
    Quaternion inv=Quaternion.Inverse(BufferedBone(a,b,k,0));
    foreach(int i in towPoseOrder)rel[i]=inv*BufferedBone(a,b,k,i);
   }
  }
  var wanted=receiver.Pose==ReceiverIntent.Ascend?RescueRopePhase.Ascending:receiver.Pose==ReceiverIntent.Descend?RescueRopePhase.Descending:RescueRopePhase.Hanging;
  Quaternion[] profile=nativeTowProfiles[(int)wanted];
  if(profile==null&&(phase==RescueRopePhase.Hanging||phase==RescueRopePhase.Descending||phase==RescueRopePhase.Ascending))profile=nativeTowProfiles[(int)phase];
  if(profile==null)profile=nativeTowProfiles[(int)RescueRopePhase.Hanging]??nativeTowProfiles[(int)RescueRopePhase.Descending]??nativeTowProfiles[(int)RescueRopePhase.Ascending];
  if(profile==null)return;
  float grasp=Mathf.SmoothStep(0,1,receiver.GripBlend);
  float blend=Mathf.Lerp(.48f,phase==wanted?.90f:.72f,grasp)*Mathf.SmoothStep(.35f,1f,Mathf.Clamp01(receiver.Elapsed/.24f));
  foreach(int i in towPoseOrder)if(rig[i]){
   bool arms=(i>=3&&i<=8)||i==19||i==20;
   // Harness-only support leaves the arms relaxed; active grip uses the
   // original observed full-body phase, plus literal line contact.
   rig[i].rotation=Quaternion.Slerp(rig[i].rotation,actor.rotation*profile[i],arms?blend*grasp:blend);
  }
 }
 [Hide]bool Bend(int index,Vector3 target,Vector3 pole){
  var a=rig[index];var b=rig[index+1];var c=rig[index+2];
  Vector3 ab=b.position-a.position,bc=c.position-b.position;
  if(!TetherGeometry.Bend(Num(a.position),Num(target),ab.magnitude,bc.magnitude,Num(pole),out var elbow,out var end))return false;
  a.rotation=Quaternion.FromToRotation(ab,Vec(elbow)-a.position)*a.rotation;
  b.rotation=Quaternion.FromToRotation(c.position-b.position,Vec(end)-b.position)*b.rotation;
  return true;
 }
 [Hide]bool HandContact(int index,Vector3 belt,Vector3 partner,float preferred,Vector3 pole,out Vector3 contact,Vector3? avoid=null){
  var a=rig[index];var b=rig[index+1];var c=rig[index+2];
  contact=default;
  if(!TetherGeometry.Contact(Num(belt),Num(partner),Num(a.position),(b.position-a.position).magnitude,(c.position-b.position).magnitude,preferred,out var target,avoid.HasValue?Num(avoid.Value):null,length:VisibleTowLength()))return false;
  contact=Vec(target);return true;
 }
 // The original leader's native leg profile is the base. Where the
 // receiving character is near a real wall, use its OWN rock collision for
 // ankle contact instead of cycling both legs through thin air. The visual
 // solution is bounded by the actual two bones; physics remains the capsule.
 [Hide]void BraceLeg(int index,Vector3 desired,Vector3 pole,Vector3 forward,float lift){
  var upper=rig[index];var knee=rig[index+1];var ankle=rig[index+2];
  float max=(knee.position-upper.position).magnitude+(ankle.position-knee.position).magnitude-.015f;
  if(lift<.35f&&max>.10f){
   var hits=Physics.RaycastAll(desired-forward*.25f,forward,.75f,-1,QueryTriggerInteraction.Ignore);float best=.8f;Vector3 contact=desired;
   for(int i=0;i<hits.Length;i++){
    var hit=hits[i];if(!PhysicalCollider(hit.collider)||hit.distance>=best||Mathf.Abs(hit.normal.y)>.72f||Vector3.Dot(hit.normal,forward)>-.12f)continue;
    var goal=hit.point+hit.normal*.075f;float d=(goal-upper.position).magnitude;if(d>max||d<.10f)continue;
    best=hit.distance;contact=goal;
   }
   if(best<.8f)desired=Vector3.Lerp(desired,contact,.90f);
  }
  Bend(index,desired,pole);
 }
 [Hide]void GripPose(float[] frameA,float[] frameB,float k){
  if(!tow.Confirmed(peerAck)||!ConfirmedTow()||pawn.PawnControllerSwitcher.mode!=Mode.Walking||!receiver.Active)return;
  Vector3 belt=Belt(),partnerBelt=VisiblePeerBelt(),line=partnerBelt-belt;
  for(int i=3;i<15;i++)if(!rig[i])return;
  SaveTowPose();ApplyNativeTowPose(frameA,frameB,k);
  float grasp=Mathf.SmoothStep(0,1,receiver.GripBlend);
  if(grasp<.001f||line.sqrMagnitude<.16f)return;
  Vector3 up=Vector3.up,right=actor.right,forward=actor.forward;
  var lPole=-right-up*.45f-forward*.3f;var rPole=right-up*.45f-forward*.3f;
  // At least one hand changes its preferred grasp as physical rope movement
  // progresses. Both contacts still solve against the exact rendered line.
  float gait=receiver.Gait,cycle=Mathf.Sin(gait);
  float sign=receiver.Pose==ReceiverIntent.Ascend?1:receiver.Pose==ReceiverIntent.Descend?-1:0;
  float baseL=Mathf.Clamp(.65f/line.magnitude,.18f,.75f),baseR=Mathf.Clamp(.46f/line.magnitude,.10f,.65f);
  float leftPreferred=Mathf.Clamp(baseL+sign*cycle*.11f,.12f,.85f),rightPreferred=Mathf.Clamp(baseR-sign*cycle*.10f,.10f,.80f);
  // Torso and leg animation is applied even if the literal rope is slack or
  // temporarily beyond grasp. Never make a whole character freeze merely
  // because one wrist cannot reach; only the grip flag then stays false.
  if(AnimatedReceiver()&&grasp>.75f){
   // Preserve the actual original leg rotations; only correct an ankle
   // toward a reachable real rock surface, rather than invent a kick cycle.
   BraceLeg(9,rig[11].position,forward-right*.20f,forward,sign>0?Mathf.Max(0,cycle):0);
   BraceLeg(12,rig[14].position,forward+right*.20f,forward,sign>0?Mathf.Max(0,-cycle):0);
  }
  Vector3 left,rightHand;
  if(!(HandContact(3,belt,partnerBelt,leftPreferred,lPole,out left)&&HandContact(6,belt,partnerBelt,rightPreferred,rPole,out rightHand,left))){
   if(!(HandContact(6,belt,partnerBelt,baseR,rPole,out rightHand)&&HandContact(3,belt,partnerBelt,baseL,lPole,out left,rightHand))){
    // Keep the actual native whole-body profile, but retry original arm
    // rotations when a strong rope lean makes the chosen contacts unreachable.
    foreach(int i in new[]{3,4,5,6,7,8,19,20})if(rig[i])rig[i].localRotation=savedGrip[i];
    if(!(HandContact(3,belt,partnerBelt,baseL,lPole,out left)&&HandContact(6,belt,partnerBelt,baseR,rPole,out rightHand,left)))return;
   }
  }
  var a3=rig[3].localRotation;var a4=rig[4].localRotation;var a6=rig[6].localRotation;var a7=rig[7].localRotation;
  if(!Bend(3,left,lPole)||!Bend(6,rightHand,rPole))return;
  if(grasp<.999f){rig[3].localRotation=Quaternion.Slerp(a3,rig[3].localRotation,grasp);rig[4].localRotation=Quaternion.Slerp(a4,rig[4].localRotation,grasp);rig[6].localRotation=Quaternion.Slerp(a6,rig[6].localRotation,grasp);rig[7].localRotation=Quaternion.Slerp(a7,rig[7].localRotation,grasp);}
  gripping=grasp>=.999f&&receiver.GripHeld;

 }
 // The peer model is time-buffered. On the leader's screen, keep the already
 // grabbing peer's wrists on the same line it sees now, without changing physics.
 [Hide]bool VisualArm(Transform upper,Transform elbow,Transform wrist,Vector3 target,Vector3 pole){
  var ab=elbow.position-upper.position;var bc=wrist.position-elbow.position;
  if(!TetherGeometry.Bend(Num(upper.position),Num(target),ab.magnitude,bc.magnitude,Num(pole),out var joint,out var end))return false;
  var da=Quaternion.FromToRotation(ab,Vec(joint)-upper.position);
  var db=Quaternion.FromToRotation(bc,Vec(end)-Vec(joint));
  upper.rotation=da*upper.rotation;elbow.SetPositionAndRotation(Vec(joint),db*elbow.rotation);wrist.SetPositionAndRotation(Vec(end),db*wrist.rotation);return true;
 }
 [Hide]bool RemoteContact(Transform[] bones,int index,Vector3 a,Vector3 b,float fraction,out Vector3 target,Vector3? avoid=null){
  target=default;var upper=bones[index];var elbow=bones[index+1];var wrist=bones[index+2];
  if(!TetherGeometry.Contact(Num(a),Num(b),Num(upper.position),(elbow.position-upper.position).magnitude,(wrist.position-elbow.position).magnitude,fraction,out var found,avoid.HasValue?Num(avoid.Value):null,length:VisibleTowLength()))return false;
  target=Vec(found);return true;
 }
 [Hide]void AlignRemoteHands(Transform[] bones){
  if(!visualBeltReady||!tow.Leading||!ConfirmedTow())return;
  for(int i=0;i<9;i++)if(!bones[i])return;
  var a=visualPeerBelt;var b=Belt();float d=(a-b).magnitude;
  if(d<.4f)return;
  // Keep the receiver's actual animated grasp preference on the buffered frame.
  // Do not reset the hand-over-hand motion to a static pair of points.
  var axis=b-a;float norm=axis.sqrMagnitude;
  var leftPreferred=Mathf.Clamp(Vector3.Dot(bones[5].position-a,axis)/norm,.10f,.90f);
  var rightPreferred=Mathf.Clamp(Vector3.Dot(bones[8].position-a,axis)/norm,.10f,.90f);
  Vector3 left,rightHand;
  if(!(RemoteContact(bones,3,a,b,leftPreferred,out left)&&RemoteContact(bones,6,a,b,rightPreferred,out rightHand,left))){
   if(!(RemoteContact(bones,6,a,b,rightPreferred,out rightHand)&&RemoteContact(bones,3,a,b,leftPreferred,out left,rightHand)))return;
  }
  var up=Vector3.up;var side=bones[0].right;var forward=bones[0].forward;
  VisualArm(bones[3],bones[4],bones[5],left,-side-up*.45f-forward*.3f);
  VisualArm(bones[6],bones[7],bones[8],rightHand,side-up*.45f-forward*.3f);
 }
}
