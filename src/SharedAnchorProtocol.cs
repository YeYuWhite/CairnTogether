using System;
using System.Numerics;

// Cryptographic session/scene validation is performed by LinkWire/WorldWire.
// The two processes never share a Unity instance; this describes one actual
// origin piton and an explicitly authorised local native attachment.
enum SharedAnchorStage : byte { None=0,Offer=1,Request=2,Approved=3,Commit=4,Accepted=5,Rejected=6,Lost=7 }
readonly struct SharedAnchorRecord {
 public readonly SharedAnchorStage Stage; public readonly int Request,Item,Hp;public readonly uint Token,Scene;public readonly byte Quality;public readonly Vector3 Position; public readonly Quaternion Rotation;
 public SharedAnchorRecord(SharedAnchorStage stage,int request,uint token,uint scene,int item,int hp,byte quality,Vector3 position,Quaternion rotation){Stage=stage;Request=request;Token=token;Scene=scene;Item=item;Hp=hp;Quality=quality;Position=position;Rotation=rotation;}
 public SharedAnchorRecord With(SharedAnchorStage next)=>new SharedAnchorRecord(next,Request,Token,Scene,Item,Hp,Quality,Position,Rotation);
 public bool Valid=>Stage>=SharedAnchorStage.Offer&&Stage<=SharedAnchorStage.Lost&&Request>0&&Token!=0&&Scene!=0&&Item>=0&&Item<4096&&Hp>0&&Hp<=100&&Quality<=2&&Finite(Position)&&Math.Abs(Position.X)<100000&&Math.Abs(Position.Y)<100000&&Math.Abs(Position.Z)<100000&&float.IsFinite(Rotation.LengthSquared())&&Math.Abs(Rotation.LengthSquared()-1)<.025f;
 static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
 public bool Same(SharedAnchorRecord other)=>Valid&&other.Valid&&Request==other.Request&&Token==other.Token&&Scene==other.Scene&&Item==other.Item&&Hp==other.Hp&&Quality==other.Quality&&Vector3.DistanceSquared(Position,other.Position)<.000001f&&Math.Abs(Quaternion.Dot(Rotation,other.Rotation))>.99999f;
}
static class SharedAnchorWire {
 // A dedicated authenticated field in previously unused pose-packet space.
 public const int Offset=818, End=870, HistoryOffset=870, HistoryEnd=922, RecordSize=52;
 public static bool Write(byte[] b,SharedAnchorRecord a)=>WriteAt(b,a,Offset);
 public static bool WriteHistory(byte[] b,SharedAnchorRecord a)=>WriteAt(b,a,HistoryOffset);
 static bool WriteAt(byte[] b,SharedAnchorRecord a,int x){
  if(b==null||b.Length<x+RecordSize)return false;b.AsSpan(x,RecordSize).Clear();if(!a.Valid)return false;b[x]=0xA8;b[x+1]=(byte)a.Stage;b[x+2]=a.Quality;
  BitConverter.TryWriteBytes(b.AsSpan(x+4),a.Request);BitConverter.TryWriteBytes(b.AsSpan(x+8),a.Token);BitConverter.TryWriteBytes(b.AsSpan(x+12),a.Scene);BitConverter.TryWriteBytes(b.AsSpan(x+16),a.Item);BitConverter.TryWriteBytes(b.AsSpan(x+20),a.Hp);
  BitConverter.TryWriteBytes(b.AsSpan(x+24),a.Position.X);BitConverter.TryWriteBytes(b.AsSpan(x+28),a.Position.Y);BitConverter.TryWriteBytes(b.AsSpan(x+32),a.Position.Z);
  BitConverter.TryWriteBytes(b.AsSpan(x+36),a.Rotation.X);BitConverter.TryWriteBytes(b.AsSpan(x+40),a.Rotation.Y);BitConverter.TryWriteBytes(b.AsSpan(x+44),a.Rotation.Z);BitConverter.TryWriteBytes(b.AsSpan(x+48),a.Rotation.W);return true;
 }
 public static bool Read(byte[] b,out SharedAnchorRecord a)=>ReadAt(b,out a,Offset);
 public static bool ReadHistory(byte[] b,out SharedAnchorRecord a)=>ReadAt(b,out a,HistoryOffset);
 static bool ReadAt(byte[] b,out SharedAnchorRecord a,int x){
  a=default;if(b==null||b.Length<x+RecordSize||b[x]!=0xA8||b[x+3]!=0)return false;
  var q=new SharedAnchorRecord((SharedAnchorStage)b[x+1],BitConverter.ToInt32(b,x+4),BitConverter.ToUInt32(b,x+8),BitConverter.ToUInt32(b,x+12),BitConverter.ToInt32(b,x+16),BitConverter.ToInt32(b,x+20),b[x+2],new Vector3(BitConverter.ToSingle(b,x+24),BitConverter.ToSingle(b,x+28),BitConverter.ToSingle(b,x+32)),new Quaternion(BitConverter.ToSingle(b,x+36),BitConverter.ToSingle(b,x+40),BitConverter.ToSingle(b,x+44),BitConverter.ToSingle(b,x+48)));
  if(!q.Valid)return false;a=q;return true;
 }
}
static class SharedAnchorPolicy {
 public static bool CanRequest(SharedAnchorRecord offer,int confirmedTow,uint scene,float distance,bool grip,bool rock)=>offer.Valid&&offer.Stage==SharedAnchorStage.Offer&&offer.Request==confirmedTow&&scene==offer.Scene&&TowState.InRange(distance,2.1f)&&grip&&rock;
 public static bool MayApprove(SharedAnchorRecord offered,SharedAnchorRecord request,int leadId,uint scene,bool pinValid,bool falling)=>offered.Stage==SharedAnchorStage.Offer&&request.Stage==SharedAnchorStage.Request&&offered.Same(request)&&offered.Request==leadId&&offered.Scene==scene&&pinValid&&!falling;
 public static bool MayPrepare(SharedAnchorRecord request,SharedAnchorRecord approval,int towId,uint scene,bool rock)=>request.Stage==SharedAnchorStage.Request&&approval.Stage==SharedAnchorStage.Approved&&request.Same(approval)&&request.Request==towId&&request.Scene==scene&&rock;
 public static bool MayCommit(SharedAnchorRecord approval,SharedAnchorRecord commitment,bool nativeAttached,bool nativeSupported)=>approval.Stage==SharedAnchorStage.Approved&&commitment.Stage==SharedAnchorStage.Commit&&approval.Same(commitment)&&nativeAttached&&nativeSupported;
 public static bool MayAccept(SharedAnchorRecord requested,SharedAnchorRecord commit,bool sourcePinValid)=>requested.Stage==SharedAnchorStage.Approved&&commit.Stage==SharedAnchorStage.Commit&&requested.Same(commit)&&sourcePinValid;
 public static bool MaySwitch(SharedAnchorRecord commit,SharedAnchorRecord accepted,bool actualNativeSupport)=>commit.Stage==SharedAnchorStage.Commit&&accepted.Stage==SharedAnchorStage.Accepted&&commit.Same(accepted)&&actualNativeSupport;
}
