using System;

// One session, one explicit requester, one acknowledged leader request.
sealed class TowState {
 public bool Following {get;private set;}
 public bool Leading => LeadId!=0;
 public int Id {get;private set;}
 public int LeadId {get;private set;}
 public int Rejected {get;private set;}
 public const float Reach=2.5f,Break=6f,Slack=1.3f;
 public bool Start(float distance,bool peerSecured){
  if(!peerSecured||Following||Leading||!InRange(distance,Reach))return false;
  Id=Id==int.MaxValue?1:Id+1;Following=true;return true;
 }
 public bool Confirmed(int acknowledgement)=>Following&&Id>0&&acknowledgement==Id;
 public void Stop(int request){
  if(LeadId>0)Rejected=LeadId;
  if(request>0)Rejected=request;
  LeadId=0;Following=false;
 }
 public void Reset(){Following=false;Id=LeadId=Rejected=0;}
 public void Receive(int request,int reject,float distance,bool host,bool secured,bool peerSecured,bool allowNew=true){
  if(Following&&(!peerSecured||reject==Id))Following=false;
  if(!InRange(distance,Break)){Stop(request);return;}
  if(!secured){if(request>0)Rejected=request;LeadId=0;return;}
  if(request<=0||request==Rejected){LeadId=0;return;}
  // A new ID is a new attachment, even if a cancellation datagram was lost.
  bool existing=request==LeadId;
  if(!existing&&(!allowNew||!InRange(distance,Reach+.5f))){Rejected=request;LeadId=0;return;}
  // Stable resolution if both players issue a follow request on the same frame.
  if(Following&&host){Rejected=request;LeadId=0;return;}
  Following=false;LeadId=request;
 }
 public static bool InRange(float distance,float max) => float.IsFinite(distance)&&distance>=0&&distance<=max;
 public static float Pull(float distance,float dt)=>InRange(distance,Break)&&distance>Slack&&float.IsFinite(dt)&&dt>0?Math.Min(distance-Slack,Math.Min(dt,.05f)*4f):0;
}
// A deliberate single press; does not repeat on hold, or trigger merely by entering range.
sealed class RopeButtons {
 bool armed;
 public int Poll(bool enabled,bool up,bool down,bool canTie,bool canUntie){
  if(!enabled){armed=false;return 0;}
  if(!up&&!down){armed=true;return 0;}
  if(!armed)return 0;armed=false;
  if(up&&down)return 0;
  return up&&canTie?5:down&&canUntie?4:0;
 }
}
