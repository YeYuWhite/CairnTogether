using System;
using System.Numerics;

// Shared geometry for the visible harness line and the hands which hold it.
static class TetherGeometry {
 public const int Segments=24;
 public static float Sag(float distance,float length=TowState.Slack)=>Math.Clamp((length-distance)*.45f,.015f,.45f);
 public static Vector3 Point(Vector3 a,Vector3 b,float t,float length=TowState.Slack){
  t=Math.Clamp(t,0,1);
  return Vector3.Lerp(a,b,t)-Vector3.UnitY*(4*t*(1-t)*Sag(Vector3.Distance(a,b),length));
 }
 // Select an attainable point on the very same polyline used for rendering.
 public static bool Contact(Vector3 a,Vector3 b,Vector3 shoulder,float upper,float lower,float preferred,out Vector3 target,Vector3? avoid=null,float separation=.085f,float length=TowState.Slack){
  target=default;float min=Math.Abs(upper-lower)+.005f,max=upper+lower-.005f;
  if(!(min<max)||!float.IsFinite(min)||!float.IsFinite(max))return false;
  float best=float.PositiveInfinity;
  for(int s=0;s<Segments;s++){
   var l=Point(a,b,s/(float)Segments,length);var r=Point(a,b,(s+1)/(float)Segments,length);
   for(int sub=0;sub<=12;sub++){
    float q=sub/12f,t=(s+q)/Segments;
    if(t<.10f||t>.90f)continue;
    var candidate=Vector3.Lerp(l,r,q);float d=Vector3.Distance(candidate,shoulder);
    if(!(d>=min&&d<=max)||(avoid.HasValue&&Vector3.Distance(candidate,avoid.Value)<separation))continue;
    float score=Math.Abs(t-preferred);
    if(score<best){best=score;target=candidate;}
   }
  }
  return float.IsFinite(best);
 }
 public static bool Bend(Vector3 root,Vector3 target,float upper,float lower,Vector3 pole,out Vector3 elbow,out Vector3 end){
  elbow=end=root;
  var delta=target-root;float raw=delta.Length(),min=Math.Abs(upper-lower)+.005f,max=upper+lower-.003f;
  if(!(raw>.001f&&min<max)||!float.IsFinite(raw)||!float.IsFinite(min)||!float.IsFinite(max))return false;
  float d=Math.Clamp(raw,min,max);var axis=delta/raw;
  var bend=pole-axis*Vector3.Dot(pole,axis);
  if(bend.LengthSquared()<1e-6f){var fallback=Math.Abs(axis.Y)<.85f?Vector3.UnitY:Vector3.UnitX;bend=fallback-axis*Vector3.Dot(fallback,axis);}
  bend=Vector3.Normalize(bend);float along=(d*d+upper*upper-lower*lower)/(2*d);
  elbow=root+axis*along+bend*MathF.Sqrt(Math.Max(0,upper*upper-along*along));end=root+axis*d;
  return float.IsFinite(elbow.X)&&float.IsFinite(elbow.Y)&&float.IsFinite(elbow.Z);
 }
 // Reuse only the unspent part of the same collision-constrained pull:
 // when the original capsule hit a SIDE, a nearly vertical rope may slide
 // along that wall. Never add force through ceilings or beyond the pull budget.
 public static float VerticalSlideBudget(float budget,float intendedY,Vector3 moved,float leaderAbove,bool hitSide,bool hitCeiling){
  float length=moved.Length();
  if(!hitSide||hitCeiling||!float.IsFinite(budget)||!float.IsFinite(intendedY)||!float.IsFinite(length)||!float.IsFinite(leaderAbove)||budget<=0||budget>.2f||intendedY<=0||intendedY>budget||leaderAbove<=.55f||moved.Y>=intendedY)return 0;
  return Math.Max(0,Math.Min(budget-length,intendedY-Math.Max(0,moved.Y)));
 }
 public static bool LiftSupport(bool already,float deltaY,float distance,float movedY){
  if(!float.IsFinite(deltaY)||!float.IsFinite(movedY)||!TowState.InRange(distance,TowState.Break)||distance<TowState.Slack-.02f)return false;
  // Don't pin the character in midair when a wall blocks the lift.
  return deltaY>(already?.55f:.85f)&&(movedY>.0005f||(already&&distance<=TowState.Slack+.035f));
 }
}
