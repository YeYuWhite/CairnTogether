using System;
// Native motion state is separate from the presence of a piton.
// Observed in the actual game:
// RappelIdle: hand flag false, native tension true.
// AscendRope PreparePush/Push: both flags false, actual upward motion,
// real reference piton still above the body, anchor and rope intact.
enum RescueRopePhase { None, Hanging, Descending, Ascending, TopTransfer }
static class RescueEligibility {
 static bool NativeCore(bool anchor,bool climbing,bool nativeRopeVisible,RescueRopePhase phase,bool falling){
  return anchor&&climbing&&nativeRopeVisible&&!falling&&
   (phase==RescueRopePhase.Hanging||phase==RescueRopePhase.Descending||phase==RescueRopePhase.Ascending);
 }
 public static bool CanLead(bool anchor,bool climbing,bool handOnRope,bool nativeTense,bool nativeRopeVisible,RescueRopePhase phase,bool falling){
  return NativeCore(anchor,climbing,nativeRopeVisible,phase,falling)&&(handOnRope||nativeTense);
 }
 // Only the already acknowledged, same request survives native upward push
 // animation. This is not permission for new ties without an actual grip.
 // Leaving the original rope state, falling, anchor/rope loss, or a new ID
 // immediately defeats continuation. No wall-climbing or time-based grace.
 public static bool CanContinueLead(bool anchor,bool climbing,bool handOnRope,bool nativeTense,bool nativeRopeVisible,RescueRopePhase phase,bool falling,bool sameConfirmedRequest,bool nativeAscendBelowRef){
  return CanLead(anchor,climbing,handOnRope,nativeTense,nativeRopeVisible,phase,falling)||
   (sameConfirmedRequest&&nativeAscendBelowRef&&phase==RescueRopePhase.Ascending&&NativeCore(anchor,climbing,nativeRopeVisible,phase,falling));
 }
}