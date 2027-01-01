using System;

static class LinkWire {
 public const byte Hello=10, Offer=11, Confirm=12, Leave=13, VersionMismatch=15;
 public const int HeaderSize=20,KeySize=32;
 public static bool Header(byte[] b)=>b!=null&&b.Length>=HeaderSize&&b[0]==67&&b[1]==84;
 public static long Nonce(byte[] b)=>BitConverter.ToInt64(b,4);
 public static long Ticket(byte[] b)=>BitConverter.ToInt64(b,12);
 public static byte[] Frame(byte kind,long nonce,long ticket,byte[] key){
  int size=kind==Hello||kind==VersionMismatch?HeaderSize:kind==Offer?HeaderSize+KeySize:HeaderSize+AuthWire.Tag;
  var b=new byte[size];b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=kind;
  BitConverter.TryWriteBytes(b.AsSpan(4),nonce);BitConverter.TryWriteBytes(b.AsSpan(12),ticket);
  if(kind==Offer){if(key==null||key.Length!=KeySize)return null;key.CopyTo(b,HeaderSize);}
  else if(kind!=Hello&&kind!=VersionMismatch&&!AuthWire.Sign(b,HeaderSize,key))return null;
  return b;
 }
 // UDP departure is advisory, but a small authenticated redundant burst
 // avoids misclassifying a deliberate exit on one lost datagram. The first
 // accepted Leave replaces/disposes the old session; duplicate nonce/ticket
 // packets cannot re-enter or extend presence grace.
 public const int DepartureCopies=3;
 public static void SendDeparture(long nonce,long ticket,byte[] key,Action<byte[]> send){
  var frame=Frame(Leave,nonce,ticket,key);if(frame==null||send==null)return;
  for(int i=0;i<DepartureCopies;i++)try{send(frame);}catch(System.Net.Sockets.SocketException){}
 }
 public static bool IsMismatch(byte[] b,long nonce)=>Header(b)&&b.Length==HeaderSize&&b[3]==VersionMismatch&&Nonce(b)==nonce;
 public static bool ValidOffer(byte[] b,long nonce)=>Header(b)&&b[2]==WorldWire.Version&&b[3]==Offer&&b.Length==HeaderSize+KeySize&&Nonce(b)==nonce&&Ticket(b)!=0;
 public static bool Authenticated(byte[] b,int size,long nonce,long ticket,byte[] key)=>Header(b)&&b[2]==WorldWire.Version&&Nonce(b)==nonce&&ticket!=0&&Ticket(b)==ticket&&AuthWire.Verify(b,size,key);
}
enum LinkRecovery { None, Reopen, Retry, Stop }
static class LinkFreshness {
 public const float Motion=.7f,Dead=4f,JoinDeadline=15f;
 public static bool Recent(float now,float last)=>float.IsFinite(now)&&float.IsFinite(last)&&now-last>=0&&now-last<Motion;
 public static LinkRecovery Check(bool host,bool hasPeer,bool connected,float now,float last,float attempt){
  if(!hasPeer||!float.IsFinite(now)||!float.IsFinite(last)||now-last<0)return LinkRecovery.None;
  if(host&&now-last>Dead)return LinkRecovery.Reopen;
  if(!host&&connected&&now-last>Dead)return LinkRecovery.Retry;
  if(!host&&!connected&&float.IsFinite(attempt)&&now-attempt>JoinDeadline)return LinkRecovery.Stop;
  return LinkRecovery.None;
 }
}
