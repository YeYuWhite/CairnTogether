using System;
static class RopeCheck{
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static void Main(){
  var left=new TowState();var right=new TowState();
  Check(!left.Start(3,true)&&!left.Start(float.NaN,true)&&left.Start(1,true),"tie range");
  right.Receive(left.Id,0,1,false,true,true);Check(right.Leading&&!right.Following,"only requester moves");
  right.Stop(left.Id);left.Receive(0,right.Rejected,1,true,true,true);Check(!left.Following,"release");
  Check(left.Start(1,true)&&right.Start(1,true),"retry");left.Receive(right.Id,0,1,true,true,true);right.Receive(left.Id,0,1,false,true,true);
  Check(left.Following&&right.Leading&&!right.Following,"simultaneous");
  left.Receive(0,0,7,true,true,true);Check(!left.Following,"distance break");
  Check(TowState.Pull(1,.1f)==0&&TowState.Pull(3,.1f)==.2f&&TowState.Pull(7,.1f)==0,"bounded pull");
  Check(!left.Start(1,false),"unsecured leader");
  left.Receive(7,0,1,false,false,true);Check(!left.Leading&&left.Rejected==7,"cannot accept without anchor");
  left.Start(1,true);left.Receive(0,0,1,false,false,false);Check(!left.Following,"anchor lost");
  var c=new RopeButtons();
  Check(c.Poll(false,true,false,true,true)==0&&c.Poll(true,true,false,true,true)==0,"no held trigger after pause");
  Check(c.Poll(true,false,false,true,true)==0&&c.Poll(true,true,false,true,true)==5&&c.Poll(true,true,false,true,true)==0,"clip once");
  Check(c.Poll(true,false,false,true,true)==0&&c.Poll(true,false,true,true,true)==4&&c.Poll(true,false,true,true,true)==0,"untie once");
  Check(c.Poll(true,false,false,true,true)==0&&c.Poll(true,true,true,true,true)==0&&c.Poll(true,true,false,true,true)==0,"ambiguous press");
  Check(c.Poll(true,false,false,false,false)==0&&c.Poll(true,true,false,false,false)==0&&c.Poll(true,true,false,true,false)==0,"outside range and entering range while held");
  Check(c.Poll(true,false,false,true,false)==0&&c.Poll(true,true,false,true,false)==5,"rearm near target");
  Check(c.Poll(true,false,false,true,false)==0&&c.Poll(true,false,true,true,false)==0,"not tied");
  Console.WriteLine("PASS partner tether and contextual single-button input");
 }
}
