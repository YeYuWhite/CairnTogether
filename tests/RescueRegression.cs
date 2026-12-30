using System;
using System.Numerics;
class RescueRegression {
 static void Check(bool success,string label){if(!success)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(){
  Check(!RescueEligibility.CanLead(true,false,true,false,true,RescueRopePhase.Hanging,false),"grounded leader rejected");
  Check(!RescueEligibility.CanLead(true,true,true,false,true,RescueRopePhase.None,false),"ordinary climbing / off-belay rejected");
  Check(!RescueEligibility.CanLead(true,true,false,false,true,RescueRopePhase.Hanging,false),"planted anchor without hand grip or native tension rejected");
  Check(!RescueEligibility.CanLead(false,true,true,false,true,RescueRopePhase.Descending,false),"no anchor even in rope mode rejected");
  Check(!RescueEligibility.CanLead(true,true,true,false,false,RescueRopePhase.Descending,false),"invisible or uninitialized native rope rejected");
  Check(!RescueEligibility.CanLead(true,true,true,false,true,RescueRopePhase.Descending,true),"falling leader rejected");
  Check(RescueEligibility.CanLead(true,true,true,false,true,RescueRopePhase.Hanging,false),"native anchored hanging permits tie");
  Check(RescueEligibility.CanLead(true,true,true,false,true,RescueRopePhase.Descending,false),"native anchored descent permits tie");
  Check(RescueEligibility.CanLead(true,true,true,false,true,RescueRopePhase.Ascending,false),"native anchored ascent permits tie");
  // Exact real game snapshot at 13:58:40: original anchor, Climbing,
  // Descending module, native grip false, native tension true, visible, stable.
  Check(RescueEligibility.CanLead(true,true,false,true,true,RescueRopePhase.Descending,false),"real stable rope descent idle permits tie");
  Check(RescueEligibility.CanLead(true,true,false,true,true,RescueRopePhase.Hanging,false),"native tension supports genuine hanging idle");
  Check(!RescueEligibility.CanLead(true,true,false,true,true,RescueRopePhase.None,false),"native tension during ordinary climbing never permits tie");
  Check(!RescueEligibility.CanLead(true,true,false,true,true,RescueRopePhase.Descending,true),"real rope but falling is refused");
  Check(!RescueEligibility.CanLead(false,true,false,true,true,RescueRopePhase.Descending,false),"tension without an attached valid anchor refused");
  Check(!RescueEligibility.CanLead(true,true,false,true,false,RescueRopePhase.Descending,false),"tension without visible native rope refused");
  // Live native 14:30:44–45 PreparePush/Push:
  // same acknowledged tow, anchored, rope visible, AscendRope, below ref pin,
  // both original hand and tension bits false during actual upward motion.
  Check(!RescueEligibility.CanLead(true,true,false,false,true,RescueRopePhase.Ascending,false),"new tie during unsupported ascent animation refused");
  Check(RescueEligibility.CanContinueLead(true,true,false,false,true,RescueRopePhase.Ascending,false,true,true),"confirmed tow survives genuine original upward push");
  Check(!RescueEligibility.CanContinueLead(true,true,false,false,true,RescueRopePhase.Ascending,false,false,true),"new or mismatched request cannot exploit ascent continuation");
  Check(!RescueEligibility.CanContinueLead(true,true,false,false,true,RescueRopePhase.Ascending,false,true,false),"reference pin below body cannot continue unsupported ascent");
  Check(!RescueEligibility.CanContinueLead(true,true,false,true,true,RescueRopePhase.None,false,true,true),"OffBelay / BackToClimb releases even with tension");
  Check(!RescueEligibility.CanContinueLead(false,true,false,false,true,RescueRopePhase.Ascending,false,true,true),"anchor loss during original ascent releases");
  Check(!RescueEligibility.CanContinueLead(true,true,false,false,false,RescueRopePhase.Ascending,false,true,true),"native rope loss during original ascent releases");
  Check(!RescueEligibility.CanContinueLead(true,true,false,false,true,RescueRopePhase.Ascending,true,true,true),"fall during upward push releases");
  var f=new TowState();var l=new TowState();
  Check(!f.Start(float.NaN,true)&&!f.Start(2.51f,true)&&!f.Start(1,false),"attachment rejects invalid distance / missing anchor");
  Check(f.Start(2.0f,true)&&!f.Confirmed(0),"new attachment cannot move before ACK");
  l.Receive(f.Id,0,2.0f,true,true,false);
  Check(l.Leading&&l.LeadId==f.Id&&f.Confirmed(l.LeadId),"leader ACKs exact request");
  int old=f.Id;f.Stop(0);Check(f.Start(1,true)&&!f.Confirmed(old),"stale ACK cannot authorize new attachment");
  l.Receive(f.Id,0,3.8f,true,true,false);
  Check(!l.Leading&&l.Rejected==f.Id,"new request cannot take over an old rope beyond reach");
  f.Receive(0,l.Rejected,2,true,false,true);Check(!f.Following,"rejection ends request");
  f.Reset();l.Reset();f.Start(1,true);l.Receive(f.Id,0,1,true,true,false);
  l.Receive(f.Id,0,1,true,false,false);f.Receive(0,l.Rejected,1,false,false,false);
  Check(!f.Following&&!l.Leading,"leader loses anchor: both release");
  f.Reset();l.Reset();f.Start(1,true);l.Receive(f.Id,0,1,true,true,false);
  l.Stop(f.Id);f.Receive(0,l.Rejected,1,false,false,true);Check(!f.Following&&!l.Leading,"leader release acknowledged");
  f.Reset();f.Start(1,true);Check(!f.Confirmed(2),"wrong request ID");
  f.Receive(0,0,6.01f,false,false,true);Check(!f.Following,"distance break");
  f.Reset();l.Reset();Check(f.Start(1,true)&&l.Start(1,true),"simultaneous attachment setup");
  f.Receive(l.Id,0,1,true,true,true);l.Receive(f.Id,0,1,false,true,true);
  Check(f.Following&&!l.Following&&l.Leading,"simultaneous requests leave exactly one leader");
  Check(TowState.Pull(3,float.PositiveInfinity)==0&&TowState.Pull(3,float.NaN)==0&&TowState.Pull(3,.3f)==.2f,"pull is finite and frame-step bounded");
  Check(!TetherGeometry.LiftSupport(false,1.2f,2,0)&&TetherGeometry.LiftSupport(false,1.2f,2,.04f),"collision blocked vs accepted lift");
  Check(!TetherGeometry.LiftSupport(true,.4f,1.3f,.04f)&&!TetherGeometry.LiftSupport(true,1.1f,1.1f,0),"support releases on slack / low angle");
  Check(TetherGeometry.LiftSupport(true,.9f,1.3f,0)&&!TetherGeometry.LiftSupport(true,.9f,3,0),"taut hanging support vs blocked wall");
  // Same-frame recovery uses only residual pull energy, verified against
  // side collision, ceiling, invalid values and fully consumed step.
  Check(Math.Abs(TetherGeometry.VerticalSlideBudget(.12f,.09f,new Vector3(.01f,.02f,0),1.2f,true,false)-.07f)<.00001f,"side collision leaves only missing upward component");
  Check(TetherGeometry.VerticalSlideBudget(.12f,.09f,Vector3.Zero,1.2f,true,true)==0,"overhanging ceiling blocks vertical retry");
  Check(TetherGeometry.VerticalSlideBudget(.12f,.09f,Vector3.Zero,1.2f,false,false)==0,"no side contact never adds retry");
  Check(TetherGeometry.VerticalSlideBudget(.12f,.09f,new Vector3(.12f,0,0),1.2f,true,false)<.00001f,"exhausted pull budget is never reused");
  Check(TetherGeometry.VerticalSlideBudget(.12f,.09f,new Vector3(0,.1f,0),1.2f,true,false)==0,"fulfilled vertical pull has no retry");
  Check(TetherGeometry.VerticalSlideBudget(.12f,.09f,Vector3.Zero,.5f,true,false)==0,"side recovery requires actual higher leader");
  Check(TetherGeometry.VerticalSlideBudget(.12f,-.09f,Vector3.Zero,1.2f,true,false)==0,"downward/nonlifting contact is never pushed up");
  Check(TetherGeometry.VerticalSlideBudget(float.NaN,.09f,Vector3.Zero,1.2f,true,false)==0&&TetherGeometry.VerticalSlideBudget(.12f,.09f,new Vector3(float.NaN,0,0),1.2f,true,false)==0,"invalid motion cannot add upward step");
  var belt=Vector3.Zero;var peer=new Vector3(.3f,2f,.3f);
  var a=new Vector3(-.25f,.45f,0);var b=new Vector3(.25f,.45f,0);
  Check(TetherGeometry.Contact(belt,peer,a,.32f,.3f,.35f,out var left),"left hand has reachable point");
  Check(TetherGeometry.Contact(belt,peer,b,.32f,.3f,.25f,out var right,left),"right hand finds separate reachable point");
  Check(Vector3.Distance(left,right)>=.085f-.0001f,"two wrist targets separated");
  bool OnRope(Vector3 pos){
   for(int i=0;i<TetherGeometry.Segments;i++){
    var s=TetherGeometry.Point(belt,peer,i/(float)TetherGeometry.Segments);var e=TetherGeometry.Point(belt,peer,(i+1)/(float)TetherGeometry.Segments);
    var d=e-s;float t=Math.Clamp(Vector3.Dot(pos-s,d)/d.LengthSquared(),0,1);
    if(Vector3.Distance(s+d*t,pos)<.00001f)return true;
   }return false;
  }
  Check(OnRope(left)&&OnRope(right),"both target positions on exact rendered polyline");
  Check(TetherGeometry.Bend(a,left,.32f,.30f,left-a,out var elbow,out var end),"parallel pole fallback solves IK");
  Check(Math.Abs(Vector3.Distance(a,elbow)-.32f)<.0001f&&Math.Abs(Vector3.Distance(elbow,end)-.30f)<.0001f&&Vector3.Distance(end,left)<.0001f,"IK preserves both segment lengths and hand contact");
  Check(!TetherGeometry.Contact(belt,peer,new Vector3(3,0,0),.32f,.30f,.5f,out _),"unreachable hand does not stretch");
  Check(TetherGeometry.Point(belt,peer,0)==belt&&TetherGeometry.Point(belt,peer,1)==peer,"rope endpoints are harnesses");
  // Randomized geometry in reachable configurations, including degenerate elbow poles.
  var rand=new Random(72);int tested=0;
  for(int i=0;i<2000;i++){
   float dx=(float)rand.NextDouble()*.6f-.3f,dy=(float)rand.NextDouble()*2f;
   var shoulder=new Vector3(dx,dy,0);
   if(!TetherGeometry.Contact(belt,peer,shoulder,.32f,.3f,.5f,out var target))continue;
   if(!TetherGeometry.Bend(shoulder,target,.32f,.3f,target-shoulder,out var joint,out var tip))throw new Exception("valid contact IK");
   if(Math.Abs(Vector3.Distance(shoulder,joint)-.32f)>.0005f||Math.Abs(Vector3.Distance(joint,tip)-.30f)>.0005f||Vector3.Distance(tip,target)>.0005f)throw new Exception("IK residual");
   tested++;
  }
  Check(tested>1000,"randomized contact and fixed limb lengths ("+tested+" solved)");
 }
}
