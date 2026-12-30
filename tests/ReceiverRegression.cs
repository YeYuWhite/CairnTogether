using System;
using System.Numerics;
class ReceiverRegression {
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static Vector3 Run(ReceiverDrive d,Vector3 lead,Vector3 pos,float y,float x,int frames,bool ground=false){
  for(int i=0;i<frames;i++){var m=d.Plan(lead,pos,Vector3.UnitX,y,x,.05f);if(m.Length()>ReceiverDrive.MaxStep+.00001f)throw new Exception("drive exceeded frame bound");pos+=m;d.Observe(m,.05f,ground,lead.Y-pos.Y,Vector3.Distance(lead,pos));}return pos;
 }
 static void Main(){
  Check(ReceiverReleasePolicy.Select(true,true,true,true,true,false)==ReceiverReleaseAction.NativeFall,"slack unsupported rider uses native fall even if no rope tension");
  Check(ReceiverReleasePolicy.Select(true,true,true,true,true,true)==ReceiverReleaseAction.Ground,"only actual stable footing restores native walking");
  Check(ReceiverReleasePolicy.Select(true,true,true,true,false,false)==ReceiverReleaseAction.HoldUntilReady,"pause/disconnect defers unsupported release and retains ownership");
  Check(ReceiverReleasePolicy.Select(true,false,true,true,true,false)==ReceiverReleaseAction.Clear,"scene change never transfers old rescue body");
  Check(ReceiverReleasePolicy.OwnsWalk(true,false,false)&&!ReceiverReleasePolicy.OwnsWalk(false,false,false)&&!ReceiverReleasePolicy.OwnsWalk(true,true,true),"active episode blocks stock walking after peer disappears until actual native transfer");
  var slack=new ReceiverDrive();slack.Begin(false);slack.Plan(Vector3.UnitY*.25f,Vector3.Zero,Vector3.UnitX,0,0,.05f);slack.Observe(Vector3.Zero,.05f,false,.25f,.25f);
  Check(slack.Active&&!slack.Suspended&&!slack.Grounded&&ReceiverReleasePolicy.Select(slack.Active,true,true,true,true,false)==ReceiverReleaseAction.NativeFall,"reproduced 0.7.7 falling-leader slack state releases via original fall not stale remembered ground");

  var drive=new ReceiverDrive();
  drive.Begin(false);drive.UpdateGrip(true,.05f);
  Check(drive.Active&&drive.GripHeld&&drive.GripBlend>.1f&&drive.GripBlend<1&&ReceiverDrive.GripVertical(true,1)==1,"Shift grip smoothly enters active native-style hand motion");
  drive.UpdateGrip(false,.05f);Check(drive.Active&&!drive.GripHeld&&ReceiverDrive.GripVertical(false,1)==0,"letting Shift go keeps harness link but fixes deliberate reel motion");drive.Reset();
  Check(ReceiverDrive.Input(0)==ReceiverIntent.Fixed&&ReceiverDrive.Input(.3f)==ReceiverIntent.Ascend&&ReceiverDrive.Input(-.3f)==ReceiverIntent.Descend&&ReceiverDrive.Input(float.NaN)==ReceiverIntent.Fixed,"receiver has three deterministic input states with dead zone");
  var leader=new Vector3(0,2.2f,0);var rider=Vector3.Zero;drive.Begin(false);
  rider=Run(drive,leader,rider,0,0,50);
  Check(Math.Abs(Vector3.Distance(leader,rider)-ReceiverDrive.DefaultLength)<.03f&&drive.Suspended&&drive.Intent==ReceiverIntent.Fixed,"default attached receiver rises to physically taut fixed length under real gravity model");
  float pre=rider.Y;
  rider=Run(drive,leader,rider,1,0,20);
  Check(drive.Intent==ReceiverIntent.Ascend&&drive.Length<1.0f&&rider.Y>pre+.25f&&drive.Suspended,"independent upward receiver intent shortens rope and really moves upward");
  Check(drive.Length>=ReceiverDrive.MinLength,"rope cannot reel through partner harness");
  pre=rider.Y;float length=drive.Length;
  rider=Run(drive,leader,rider,-1,0,20);
  Check(drive.Intent==ReceiverIntent.Descend&&drive.Length>length+.5f&&rider.Y<pre-.25f,"independent lower intent pays rope out and descends under gravity");
  length=drive.Length;pre=rider.Y;rider=Run(drive,leader,rider,0,0,50);
  Check(drive.Intent==ReceiverIntent.Fixed&&Math.Abs(drive.Length-length)<.00001f&&Math.Abs(Vector3.Distance(leader,rider)-length)<.04f,"releasing controls maintains controlled length without freezing arbitrary world position");
  var before=rider;leader+=Vector3.UnitY*.6f;rider=Run(drive,leader,rider,0,0,45);
  Check(rider.Y>before.Y+.45f&&drive.Suspended,"leader active upward movement continues to lift passive fixed receiver");
  before=rider;rider=Run(drive,leader,rider,0,1,20);
  Check(Math.Abs(rider.X-before.X)>.15f&&Vector3.Distance(leader,rider)<drive.Length+.15f,"lateral input uses bounded tangent motion under rope constraint");
  Check(drive.Plan(new Vector3(float.NaN,0,0),rider,Vector3.UnitX,0,0,.05f)==Vector3.Zero&&drive.Plan(leader,rider,Vector3.UnitX,0,0,float.NaN)==Vector3.Zero,"invalid inputs cannot move receiver");
  drive.Reset();Check(!drive.Active&&!drive.Suspended&&drive.Plan(leader,rider,Vector3.UnitX,1,1,.05f)==Vector3.Zero,"release resets movement ownership and physical drive");
  var top=ReceiverDrive.TopStep(Vector3.Zero,new Vector3(.5f,.5f,0),.05f);
  Check(top.Y>0&&top.X==0&&top.Length()<=ReceiverDrive.MaxStep,"top mantle raises before horizontal movement at bounded speed");
  top=ReceiverDrive.TopStep(new Vector3(0,.62f,0),new Vector3(.5f,.5f,0),.05f);
  Check(top.X>0&&top.Y==0&&top.Length()<=ReceiverDrive.MaxStep,"top mantle traverses only after physical ledge height clearance");
  top=ReceiverDrive.TopStep(new Vector3(.49f,.65f,0),new Vector3(.5f,.5f,0),.05f);
  Check(top.Y<0&&top.Length()<=ReceiverDrive.MaxStep,"top mantle settles near actual floor; does not teleport");
  Check(ReceiverDrive.TopStep(Vector3.Zero,new Vector3(float.NaN,0,0),.05f)==Vector3.Zero,"invalid top candidate not followed");
  top=ReceiverDrive.TopStep(new Vector3(0,.62f,0),new Vector3(.5f,.5f,0),.05f,.28f);
  Check(top.Y>0&&top.Length()<=ReceiverDrive.MaxStep,"collision-obstructed mantle uses bounded additional clearance");
  drive.Begin(false);drive.MaintainLandingSlack(2);Check(Math.Abs(drive.Length-ReceiverDrive.DefaultLength)<.001f,"no landing slack when physically unsupported");
  drive.Observe(Vector3.Zero,.05f,true,0,1.3f);drive.MaintainLandingSlack(2);
  Check(drive.Length>2.05f,"real stable landing can keep enough slack not to pull the recipient back off the ledge");drive.Reset();
  drive.Begin(false);length=drive.Length;drive.Plan(leader,rider,Vector3.UnitX,0,0,.05f,true);
  Check(drive.Intent==ReceiverIntent.Fixed&&drive.Length<length,"active leader reels a default passive recipient independently");
  length=drive.Length;drive.Plan(leader,rider,Vector3.UnitX,-1,0,.05f,true);
  Check(drive.Intent==ReceiverIntent.Descend&&drive.Length>length,"explicit recipient lower request takes priority over leader reeling");drive.Reset();
  drive.Begin(false);length=drive.Length;drive.Plan(leader,rider,Vector3.UnitX,1,1,.05f,true);drive.HoldObstructed(length,false,2,1.8f);
  Check(drive.Active&&drive.Length==length&&drive.Velocity==Vector3.Zero&&drive.Pose==ReceiverIntent.Fixed&&drive.Suspended,"rejected native penetration retains confirmed harness and previous length, stops motion");
  drive.HoldObstructed(length,true,0,.8f);Check(drive.Active&&drive.Grounded&&!drive.Suspended,"safe footing correctly remains attached after blocked step");
  drive.HoldObstructed(float.NaN,false,0,1.5f);Check(drive.Active&&drive.Length==length,"malformed collision recovery cannot alter confirmed rope length");drive.Reset();
  var latch=new LandingHold();
  Check(!latch.Update(1,1,RescueRopePhase.TopTransfer,true,true,false,true,false),"unobserved handoff cannot authorize a hold");
  Check(!latch.Update(1,2,RescueRopePhase.Ascending,true,true,false,false,false),"actual native ascent arms same request but not top hold yet");
  Check(!latch.Update(1,2.5f,RescueRopePhase.TopTransfer,true,true,false,false,false),"midwall transfer without actual nearby top reference is rejected");
  Check(latch.Update(1,2.8f,RescueRopePhase.TopTransfer,true,true,false,true,false)&&latch.Active,"actual original top transfer preserves same confirmed tow");
  Check(latch.Update(1,4,RescueRopePhase.None,true,true,false,false,false),"native top animation changing modules does not instantly drop receiver");
  Check(latch.Update(1,6,RescueRopePhase.None,false,false,false,false,true),"same verified top transfer remains connected on actual stable leader ground");
  Check(!latch.Update(2,7,RescueRopePhase.None,true,true,false,true,true),"new request cannot inherit top hold");
  latch.Update(2,8,RescueRopePhase.Hanging,true,true,false,true,false);latch.Update(2,9,RescueRopePhase.TopTransfer,true,true,false,true,false);
  Check(!latch.Update(2,9.1f,RescueRopePhase.None,false,false,true,false,false),"falling or connection loss resets top hold");
  var lead=new TowState();lead.Receive(1,0,2,true,true,false,false);
  Check(!lead.Leading&&lead.Rejected==1,"new request not accepted when only top hold is active");
  lead.Reset();lead.Receive(1,0,2,true,true,false,true);lead.Receive(1,0,2,true,true,false,false);
  Check(lead.Leading&&lead.LeadId==1,"exact existing request continues when new attachments disabled");
  var b=new byte[948];Check(ReceiverWire.Write(b,ReceiverIntent.Descend,ReceiverIntent.Ascend,1.9f,false,true,false,true,RescueRopePhase.TopTransfer,true),"state wire writes authenticated payload fields");
  Check(ReceiverWire.Read(b,out var i,out var p,out var l,out var g,out var sus,out var start,out var landing,out var native,out var reel)&&reel&&i==ReceiverIntent.Descend&&p==ReceiverIntent.Ascend&&Math.Abs(l-1.9f)<.001f&&!g&&sus&&!start&&landing&&native==RescueRopePhase.TopTransfer,"receiver wire round-trip mode length landing and native animation phase");
  b[ReceiverWire.Offset+1]=255;Check(!ReceiverWire.Read(b,out _,out _,out _,out _,out _,out _,out _,out _),"invalid receiver state packet rejected");
  Check(!ReceiverWire.Write(b,ReceiverIntent.Fixed,ReceiverIntent.Fixed,float.NaN,true,false,true,false,RescueRopePhase.Hanging),"invalid rope length rejected");
  Vector3 a=Vector3.Zero,e=new Vector3(0,2,0);
  Check(TetherGeometry.Point(a,e,.5f,4).Y<TetherGeometry.Point(a,e,.5f,1.3f).Y,"same rope length controls rendered slack geometry");
 }
}
