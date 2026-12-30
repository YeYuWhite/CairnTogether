using System;using System.Numerics;
class AnchorRegression {
 static void Check(bool good,string label){if(!good)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(){
 var a=new SharedAnchorRecord(SharedAnchorStage.Offer,12,17,33,3,1,1,new Vector3(-505,-721,-367),Quaternion.Identity);var b=new byte[948];
 Check(SharedAnchorWire.Write(b,a)&&SharedAnchorWire.Read(b,out var v)&&a.Same(v)&&v.Stage==a.Stage,"authenticated original piton descriptor roundtrip without changing other pose fields");
 Check(SharedAnchorPolicy.CanRequest(a,12,33,1.8f,true,true)&&!SharedAnchorPolicy.CanRequest(a,12,33,2.2f,true,true)&&!SharedAnchorPolicy.CanRequest(a,12,33,1.8f,false,true)&&!SharedAnchorPolicy.CanRequest(a,12,33,1.8f,true,false),"explicit grip and real local rock within range required");
 var q=a.With(SharedAnchorStage.Request);var p=a.With(SharedAnchorStage.Approved);var c=a.With(SharedAnchorStage.Commit);var ack=a.With(SharedAnchorStage.Accepted);
 Check(SharedAnchorPolicy.MayApprove(a,q,12,33,true,false)&&!SharedAnchorPolicy.MayApprove(a,q,13,33,true,false)&&!SharedAnchorPolicy.MayApprove(a,q,12,33,false,false)&&!SharedAnchorPolicy.MayApprove(a,q,12,33,true,true),"leader checks exact current rescue and actual intact original anchor before approval");
 Check(SharedAnchorPolicy.MayPrepare(q,p,12,33,true)&&!SharedAnchorPolicy.MayPrepare(q,p,12,34,true)&&!SharedAnchorPolicy.MayPrepare(q,p,12,33,false),"recipient refuses wrong scene and nonphysical anchor before native placement");
 Check(!SharedAnchorPolicy.MayCommit(p,c,true,false)&&!SharedAnchorPolicy.MayCommit(p,c,false,true)&&SharedAnchorPolicy.MayCommit(p,c,true,true),"native attachment AND original supported state necessary before commit");
 Check(SharedAnchorPolicy.MayAccept(p,c,true)&&!SharedAnchorPolicy.MayAccept(p,c,false)&&SharedAnchorPolicy.MaySwitch(c,ack,true)&&!SharedAnchorPolicy.MaySwitch(c,ack,false),"only acknowledged support switches away from body tow");
 var wrong=new SharedAnchorRecord(SharedAnchorStage.Request,12,18,33,3,1,1,a.Position,a.Rotation);Check(!a.Same(wrong)&&!SharedAnchorPolicy.MayApprove(a,wrong,12,33,true,false),"stale or different shared anchor token rejected");
 var history=a.With(SharedAnchorStage.Accepted);
 Check(SharedAnchorWire.WriteHistory(b,history)&&SharedAnchorWire.ReadHistory(b,out var historyRead)&&history.Same(historyRead)&&SharedAnchorWire.Read(b,out var current)&&current.Stage==SharedAnchorStage.Offer,"active transfer and established shared anchors coexist in separate authenticated fields");
 b[SharedAnchorWire.Offset+1]=255;Check(!SharedAnchorWire.Read(b,out _),"invalid anchor network phase rejected");
 var bad=new SharedAnchorRecord(SharedAnchorStage.Offer,12,17,33,3,1,1,new Vector3(float.NaN,0,0),Quaternion.Identity);Check(!SharedAnchorWire.Write(b,bad)&&!SharedAnchorWire.Read(b,out _),"invalid geometry cannot enter original game");
 }
}
