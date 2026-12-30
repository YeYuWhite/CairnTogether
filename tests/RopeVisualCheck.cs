using System;
static class RopeVisualCheck {
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);}
 static void Main(){
  var src=RopeVisualWire.Allocate();var dst=RopeVisualWire.Allocate();int[] counts={20,2,0,2},recv=new int[4];
  for(int s=0;s<4;s++)for(int j=0;j<counts[s]*3;j++)src[s][j]=s*100+j*.25f;
  var b=new byte[RopeVisualWire.Size+AuthWire.Tag];b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=RopeVisualWire.Kind;
  RopeVisualWire.Write(b,1,123,counts,src);var key=System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);Check(AuthWire.Sign(b,RopeVisualWire.Size,key)&&AuthWire.Verify(b,RopeVisualWire.Size,key),"auth");
  int seen=0;Check(RopeVisualWire.Read(b,ref seen,false,out uint scene,recv,dst)&&scene==123&&seen==1,"read");
  for(int s=0;s<4;s++){Check(recv[s]==counts[s],"count");for(int j=0;j<counts[s]*3;j++)Check(src[s][j]==dst[s][j],"geometry");}
  Check(!RopeVisualWire.Read(b,ref seen,true,out _,recv,dst),"old sequence");
  RopeVisualWire.Write(b,2,123,counts,src);b[RopeVisualWire.Offset]=21;Check(!RopeVisualWire.Read(b,ref seen,true,out _,recv,dst)&&seen==1&&recv[0]==20,"bad count no mutation");
  RopeVisualWire.Write(b,2,123,counts,src);BitConverter.TryWriteBytes(b.AsSpan(RopeVisualWire.Offset+1),float.NaN);Check(!RopeVisualWire.Read(b,ref seen,true,out _,recv,dst),"invalid coordinates");
  Array.Clear(counts,0,counts.Length);RopeVisualWire.Write(b,2,123,counts,src);Check(RopeVisualWire.Read(b,ref seen,true,out _,recv,dst)&&recv[0]==0&&recv[1]==0&&recv[3]==0,"clear");
  Console.WriteLine("PASS native rope geometry / auth / invalid / ordering / clear");
 }
}
