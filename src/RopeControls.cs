using System;
static class RopePolicy {
 public static int Stability(int previous,float deltaSquared)=>deltaSquared>=0&&deltaSquared<.0004f?Math.Min(3,previous+1):0;
 public const int DefaultDrop=12,MaxDrop=30;
 public static bool AutoCandidate(float below,float horizontalSquared)=>float.IsFinite(below)&&float.IsFinite(horizontalSquared)&&below>=1.5f&&below<=MaxDrop&&horizontalSquared>=0&&horizontalSquared<=64;
 public static int Length(float below,float nativeLimit){
  if(!float.IsFinite(below)||!float.IsFinite(nativeLimit)||nativeLimit<2)return 0;
  int limit=(int)Math.Floor(Math.Clamp(nativeLimit,2,MaxDrop));
  int need=(int)Math.Ceiling(Math.Clamp(below+1.5f,2,MaxDrop));
  return Math.Min(limit,Math.Max(DefaultDrop,need));
 }
}
// A deliberate single press; does not repeat on hold, or trigger merely by entering range.
sealed class RopeButtons {
 bool armed;
 public int Poll(bool enabled,bool up,bool down,bool canClip,bool canLower){
  if(!enabled){armed=false;return 0;}
  if(!up&&!down){armed=true;return 0;}
  if(!armed)return 0;armed=false;
  if(up&&down)return 0;
  return up&&canClip?5:down&&canLower?4:0;
 }
}
