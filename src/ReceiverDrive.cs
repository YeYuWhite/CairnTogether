using System;
using System.Numerics;

// A receiver owns exactly one rope length and one physical drive. Fixed holds
// that length, not an arbitrary world coordinate; gravity is integrated even
// in the fixed state, and a taut rope opposes it.
enum ReceiverIntent : byte { Fixed=0, Ascend=1, Descend=2 }
// Release ownership is based on actual footing, NEVER rope tension. Even a
// loose rope can leave the actor many metres above their old walking checkpoint.
enum ReceiverReleaseAction { Clear, HoldUntilReady, Ground, NativeFall }
static class ReceiverReleasePolicy {
 public static ReceiverReleaseAction Select(bool active,bool sameScene,bool walking,bool allowLocalRelease,bool gameplayReady,bool stableActualFooting){
  if(!active||!sameScene||!walking||!allowLocalRelease)return ReceiverReleaseAction.Clear;
  if(!gameplayReady)return ReceiverReleaseAction.HoldUntilReady;
  return stableActualFooting?ReceiverReleaseAction.Ground:ReceiverReleaseAction.NativeFall;
 }
 public static bool OwnsWalk(bool localEpisode,bool currentConfirmed,bool nativeCall)=>!nativeCall&&(localEpisode||currentConfirmed);
}

sealed class ReceiverDrive {
 public const float DefaultLength=1.30f, MinLength=.75f, MaxLength=5.0f;
 public const float MaxStep=.20f;
 public bool Active {get;private set;}
 public float Length {get;private set;}=DefaultLength;
 public ReceiverIntent Intent {get;private set;}=ReceiverIntent.Fixed;
 public ReceiverIntent Pose {get;private set;}=ReceiverIntent.Fixed;
 public bool Grounded {get;private set;}
 public bool Suspended {get;private set;}
 public bool Taut {get;private set;}
 public bool GripHeld {get;private set;}
 public float GripBlend {get;private set;}
 public float Gait {get;private set;}
 public float Elapsed {get;private set;}
 public Vector3 Velocity {get;private set;}
 public void Begin(bool grounded){Active=true;Length=DefaultLength;Intent=Pose=ReceiverIntent.Fixed;Grounded=grounded;Suspended=Taut=GripHeld=false;GripBlend=0;Gait=Elapsed=0;Velocity=default;}
 public void Reset(){Active=false;Length=DefaultLength;Intent=Pose=ReceiverIntent.Fixed;Grounded=Suspended=Taut=GripHeld=false;GripBlend=0;Gait=Elapsed=0;Velocity=default;}
 // A harness remains attached without both hands grabbing it. Shift/RT
 // controls the active native-style grip and reel input, not network safety.
 public void UpdateGrip(bool held,float dt){
  GripHeld=Active&&held;if(!float.IsFinite(dt)||dt<=0)return;
  GripBlend=Math.Clamp(GripBlend+(GripHeld?1:-1)*Math.Min(.05f,dt)*4f,0,1);
 }
 public static float GripVertical(bool held,float axis)=>held&&float.IsFinite(axis)?Math.Clamp(axis,-1,1):0;
 public static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
 public static ReceiverIntent Input(float axis)=>!float.IsFinite(axis)||Math.Abs(axis)<.22f?ReceiverIntent.Fixed:axis>0?ReceiverIntent.Ascend:ReceiverIntent.Descend;
 public static bool ValidLength(float length)=>float.IsFinite(length)&&length>=MinLength&&length<=MaxLength;
 public Vector3 Plan(Vector3 leader,Vector3 rider,Vector3 side,float vertical,float lateral,float dt,bool leaderReel=false){
  if(!Active||!Finite(leader)||!Finite(rider)||!Finite(side)||!float.IsFinite(dt)||dt<=0||!TowState.InRange(Vector3.Distance(leader,rider),TowState.Break))return default;
  dt=Math.Min(.05f,dt);Elapsed=Math.Min(.24f,Elapsed+dt);Intent=Input(vertical);
  if(Intent==ReceiverIntent.Ascend)Length=Math.Max(MinLength,Length-.95f*dt);
  else if(Intent==ReceiverIntent.Descend)Length=Math.Min(MaxLength,Length+.90f*dt);
  else if(leaderReel)Length=Math.Max(MinLength,Length-.75f*dt);
  var rope=leader-rider;float dist=rope.Length();
  // Project lateral input perpendicular to the horizontal rope. This is a
  // deliberate bounded wall traverse, not a second walking controller.
  var horiz=new Vector3(rope.X,0,rope.Z);
  var horizontalSide=new Vector3(side.X,0,side.Z);
  if(horiz.LengthSquared()>1e-5f){
   var normal=Vector3.Normalize(horiz);horizontalSide-=normal*Vector3.Dot(horizontalSide,normal);
  }
  if(horizontalSide.LengthSquared()<1e-5f)horizontalSide=horiz.LengthSquared()>1e-5f?Vector3.Normalize(new Vector3(-horiz.Z,0,horiz.X)):Vector3.UnitX;
  else horizontalSide=Vector3.Normalize(horizontalSide);
  float x=float.IsFinite(lateral)?Math.Clamp(lateral,-1,1):0;
  if(Math.Abs(x)<.20f)x=0;
  float fall=Grounded?-.12f:Math.Max(Intent==ReceiverIntent.Descend?-1.35f:-3.0f,Math.Min(0,Velocity.Y)-9.81f*dt);
  Vector3 freeMove=horizontalSide*(x*.85f*dt)+Vector3.UnitY*(fall*dt);
  var remaining=leader-(rider+freeMove);float predicted=remaining.Length();
  Taut=predicted>=Length-.015f;
  Vector3 correction=predicted>Length&&predicted>.001f?remaining/predicted*Math.Min(predicted-Length,4f*dt):Vector3.Zero;
  Vector3 move=freeMove+correction;float n=move.Length();
  return Finite(move)&&n>MaxStep?move*(MaxStep/n):Finite(move)?move:Vector3.Zero;
 }
 // Intentional top mantle: raise the feet clear of the measured real ledge,
 // then advance horizontally and settle. The game capsule resolves all steps.
 // Reject only the proposed physical increment; the stable confirmed
 // harness and existing rope length remain unchanged while obstructed.
 public void HoldObstructed(float previousLength,bool physicalFooting,float leaderAbove,float distance){
  if(!Active||!ValidLength(previousLength)||!TowState.InRange(distance,TowState.Break)||!float.IsFinite(leaderAbove))return;
  Length=previousLength;Velocity=default;Grounded=physicalFooting;Taut=distance>=Length-.015f;
  Suspended=!Grounded&&leaderAbove>.25f&&(Taut||distance>=Length-.055f);Pose=ReceiverIntent.Fixed;
 }
 public void MaintainLandingSlack(float distance){if(Active&&Grounded&&TowState.InRange(distance,TowState.Break))Length=Math.Min(MaxLength,Math.Max(Length,distance+.09f));}
 public static Vector3 TopStep(Vector3 from,Vector3 target,float dt,float clearance=.10f){
  if(!Finite(from)||!Finite(target)||!float.IsFinite(dt)||dt<=0||!float.IsFinite(clearance))return default;
  dt=Math.Min(.05f,dt);clearance=Math.Clamp(clearance,.10f,.40f);var planar=new Vector3(target.X-from.X,0,target.Z-from.Z);float dist=planar.Length();float rise=target.Y+clearance-from.Y;
  if(dist>.12f&&rise>.025f)return Vector3.UnitY*Math.Min(rise,1.65f*dt);
  if(dist>.075f)return planar/dist*Math.Min(dist,1.1f*dt);
  return Vector3.UnitY*Math.Clamp(target.Y-from.Y,-.65f*dt,1.0f*dt);
 }
 public void Observe(Vector3 movement,float dt,bool groundContact,float leaderAbove,float distance){
  if(!Active||!Finite(movement)||!float.IsFinite(dt)||dt<=0||!float.IsFinite(leaderAbove)||!TowState.InRange(distance,TowState.Break))return;
  dt=Math.Min(dt,.05f);Velocity=movement/dt;Grounded=groundContact&&movement.Y<.008f;
  Suspended=!Grounded&&leaderAbove>.25f&&(Taut||distance>=Length-.055f);
  // Phase is driven by observed collision-respecting displacement, not just
  // a keyboard bit. Static or blocked riders do not pantomime progress.
  float y=movement.Y;float threshold=Math.Max(.004f,.18f*dt);Pose=y>threshold?ReceiverIntent.Ascend:y<-threshold?ReceiverIntent.Descend:ReceiverIntent.Fixed;
  if((Intent==ReceiverIntent.Ascend&&Pose==ReceiverIntent.Descend||Intent==ReceiverIntent.Descend&&Pose==ReceiverIntent.Ascend)&&Math.Abs(y)<.025f)Pose=ReceiverIntent.Fixed;
  if(!Grounded&&(Suspended||Taut||Pose!=ReceiverIntent.Fixed))Gait=(Gait+Math.Abs(y)*6f+new Vector2(movement.X,movement.Z).Length()*2.2f)%(MathF.PI*2);
  if(Grounded)Velocity=new Vector3(Velocity.X,0,Velocity.Z);
 }
}

// A previously confirmed rope can survive the ORIGINAL OffBelay top handoff.
// The latch is bound to the exact request, never used to authorize a new tie.
sealed class LandingHold {
 int id;float lastSupported=-100;bool engaged;
 public bool Active=>engaged;
 public void Reset(){id=0;lastSupported=-100;engaged=false;}
 public bool Update(int confirmedId,float now,RescueRopePhase phase,bool validAnchor,bool visible,bool falling,bool nearTopReference,bool stableGround){
  if(confirmedId<=0||!float.IsFinite(now)||falling){Reset();return false;}
  if(confirmedId!=id){Reset();id=confirmedId;}
  if((phase==RescueRopePhase.Ascending||phase==RescueRopePhase.Hanging||phase==RescueRopePhase.Descending)&&validAnchor&&visible)lastSupported=now;
  if(phase==RescueRopePhase.TopTransfer&&nearTopReference&&validAnchor&&visible&&now-lastSupported<=3.0f&&now>=lastSupported)engaged=true;
  // Once actually entering an original top transfer, maintain the belay if
  // the leader remains grounded, or original anchored rope remains visible.
  // Never preserve a midwall anchor failure or a different request.
  if(engaged&&!(stableGround||(validAnchor&&visible&&(phase==RescueRopePhase.TopTransfer||phase==RescueRopePhase.None||phase==RescueRopePhase.Hanging||phase==RescueRopePhase.Ascending))))engaged=false;
  return engaged;
 }
}

static class ReceiverWire {
 // 740..804 nickname, 926..933 sender clock. This is strictly in unused
 // authenticated state-packet space; earlier wire versions are incompatible.
 public const int Offset=805, Size=818;
 public static bool Write(byte[] b,ReceiverIntent intent,ReceiverIntent pose,float length,bool grounded,bool suspended,bool canStart,bool landing,RescueRopePhase nativePhase,bool leaderReel=false,bool gripHeld=false){
  if(b==null||b.Length<Size||!ReceiverDrive.ValidLength(length)||(byte)intent>2||(byte)pose>2||(byte)nativePhase>4)return false;
  b[Offset]=0xA7;b[Offset+1]=(byte)intent;b[Offset+2]=(byte)pose;
  b[Offset+3]=(byte)((grounded?1:0)|(suspended?2:0)|(canStart?4:0)|(landing?8:0)|(leaderReel?16:0)|(gripHeld?32:0));
  b[Offset+4]=(byte)nativePhase;BitConverter.TryWriteBytes(b.AsSpan(Offset+5),length);return true;
 }
 public static bool Read(byte[] b,out ReceiverIntent intent,out ReceiverIntent pose,out float length,out bool grounded,out bool suspended,out bool canStart,out bool landing,out RescueRopePhase nativePhase)=>Read(b,out intent,out pose,out length,out grounded,out suspended,out canStart,out landing,out nativePhase,out _);
 public static bool Read(byte[] b,out ReceiverIntent intent,out ReceiverIntent pose,out float length,out bool grounded,out bool suspended,out bool canStart,out bool landing,out RescueRopePhase nativePhase,out bool leaderReel)=>Read(b,out intent,out pose,out length,out grounded,out suspended,out canStart,out landing,out nativePhase,out leaderReel,out _);
 public static bool Read(byte[] b,out ReceiverIntent intent,out ReceiverIntent pose,out float length,out bool grounded,out bool suspended,out bool canStart,out bool landing,out RescueRopePhase nativePhase,out bool leaderReel,out bool gripHeld){
  intent=pose=ReceiverIntent.Fixed;length=ReceiverDrive.DefaultLength;grounded=suspended=canStart=landing=leaderReel=gripHeld=false;nativePhase=RescueRopePhase.None;
  if(b==null||b.Length<Size||b[Offset]!=0xA7||b[Offset+1]>2||b[Offset+2]>2||(b[Offset+3]&~63)!=0||b[Offset+4]>4)return false;
  float l=BitConverter.ToSingle(b,Offset+5);if(!ReceiverDrive.ValidLength(l))return false;
  intent=(ReceiverIntent)b[Offset+1];pose=(ReceiverIntent)b[Offset+2];byte f=b[Offset+3];
  grounded=(f&1)!=0;suspended=(f&2)!=0;canStart=(f&4)!=0;landing=(f&8)!=0;leaderReel=(f&16)!=0;gripHeld=(f&32)!=0;nativePhase=(RescueRopePhase)b[Offset+4];length=l;return true;
 }
}
