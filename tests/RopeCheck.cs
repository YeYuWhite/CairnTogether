using System;
static class RopeCheck{
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static void Main(){
  Check(RopePolicy.AutoCandidate(1.5f,64),"edge candidate");
  Check(!RopePolicy.AutoCandidate(0,0)&&!RopePolicy.AutoCandidate(-4,0)&&!RopePolicy.AutoCandidate(12,65)&&!RopePolicy.AutoCandidate(31,0),"outside candidate");
  Check(!RopePolicy.AutoCandidate(float.NaN,0)&&!RopePolicy.AutoCandidate(2,float.PositiveInfinity),"nonfinite");
  Check(RopePolicy.Length(2,30)==12&&RopePolicy.Length(18,30)==20&&RopePolicy.Length(29,40)==30,"drop adaptive");
  Check(RopePolicy.Length(20,8.9f)==8&&RopePolicy.Length(20,1.9f)==0&&RopePolicy.Length(20,float.NaN)==0,"native range");
  int stable=0;
  for(int i=0;i<3;i++)stable=RopePolicy.Stability(stable,.0001f);
  Check(stable==3&&RopePolicy.Stability(stable,0)==3,"fixed pin with stale falling flag");
  Check(RopePolicy.Stability(stable,.01f)==0&&RopePolicy.Stability(stable,float.NaN)==0,"moving or invalid anchor resets stability");
  var c=new RopeButtons();
  Check(c.Poll(false,true,false,true,true)==0&&c.Poll(true,true,false,true,true)==0,"no held trigger after pause");
  Check(c.Poll(true,false,false,true,true)==0&&c.Poll(true,true,false,true,true)==5&&c.Poll(true,true,false,true,true)==0,"clip once");
  Check(c.Poll(true,false,false,true,true)==0&&c.Poll(true,false,true,true,true)==4&&c.Poll(true,false,true,true,true)==0,"lower once");
  Check(c.Poll(true,false,false,true,true)==0&&c.Poll(true,true,true,true,true)==0&&c.Poll(true,true,false,true,true)==0,"ambiguous press");
  Check(c.Poll(true,false,false,false,false)==0&&c.Poll(true,true,false,false,false)==0&&c.Poll(true,true,false,true,false)==0,"outside range and entering range while held");
  Check(c.Poll(true,false,false,true,false)==0&&c.Poll(true,true,false,true,false)==5,"rearm near target");
  Check(c.Poll(true,false,false,true,false)==0&&c.Poll(true,false,true,true,false)==0,"no own pin");
  Console.WriteLine("PASS automatic rope limits and contextual single-button input");
 }
}
