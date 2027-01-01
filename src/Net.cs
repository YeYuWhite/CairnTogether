using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
public partial class Panel {
 bool host,connected,local,reconnecting,hadPeer;float attemptStarted;long ticket,nonce;float hello;int packets;
 static long RandomId(){long v;do{v=BitConverter.ToInt64(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8));}while(v==0);return v;}
  bool BindLan; byte[] roomKey;
 void StartLink(bool server,bool retry=false,bool keepPresence=false){
  string scope=PresenceRoomKey(server);bool resume=keepPresence||retry||presence.HasPending&&string.Equals(presenceRoom,scope,StringComparison.Ordinal);
  bool previous=hadPeer||connected;float attempt=attemptStarted;if(retry)connected=false;StopLink(true,retry,resume);presenceRoom=scope;host=server;hadPeer=retry&&previous;reconnecting=hadPeer;attemptStarted=retry?attempt:Time.realtimeSinceStartup;
  if(Port<1||Port>65535){status="Invalid port";return;}
  IPAddress ip=null;
  if(!server){
   if(!IPAddress.TryParse(Ip,out ip)){
    try{foreach(var addr in Dns.GetHostAddresses(Ip))if(addr.AddressFamily==AddressFamily.InterNetwork){ip=addr;break;}}
    catch{status="Address resolution failed";return;}
   }
   if(ip==null||ip.AddressFamily!=AddressFamily.InterNetwork){status="Invalid IPv4 address";return;}
  }
  roomKey=server?System.Security.Cryptography.RandomNumberGenerator.GetBytes(32):null;
  local=server?!BindLan:IPAddress.IsLoopback(ip);
  peer=server?null:new IPEndPoint(ip,Port);
  try{udp=new UdpClient(new IPEndPoint(local?IPAddress.Loopback:IPAddress.Any,server?Port:0));udp.Client.Blocking=false;}catch(SocketException ex){udp?.Dispose();udp=null;peer=null;status=ex.SocketErrorCode==SocketError.AddressAlreadyInUse?"Port in use":"Network error";return;}
  nonce=RandomId();ticket=0;hello=0;overlay=false;last=Time.realtimeSinceStartup;status=server?"Hosting":"Joining";
  next=metrics=0;sent=received=0;Debug.Log("CT "+status+" "+udp.Client.LocalEndPoint);
 }
 void SendControl(byte kind){var b=LinkWire.Frame(kind,nonce,ticket,roomKey);if(b!=null&&peer!=null)udp.Send(b,b.Length,peer);}
 void Network(float t){
  if(!connected&&!host&&t>=hello){SendControl(10);hello=t+0.65f;}
  for(int i=0;i<48&&udp.Available>0;i++){
   IPEndPoint from=null;var b=udp.Receive(ref from);
   if(!LinkWire.Header(b)||peer!=null&&!from.Equals(peer))continue;
   if(b[2]!=WorldWire.Version){
    if(host&&!connected&&b.Length==LinkWire.HeaderSize&&b[3]==LinkWire.Hello&&LinkWire.Nonce(b)!=0){var notice=LinkWire.Frame(LinkWire.VersionMismatch,LinkWire.Nonce(b),0,null);udp.Send(notice,notice.Length,from);}
    else if(!host&&!connected&&LinkWire.IsMismatch(b,nonce)){StopLink(true,false,presence.HasPending);status="Version mismatch";return;}
    continue;
   }
   if(!host&&!connected&&LinkWire.IsMismatch(b,nonce)){StopLink(true,false,presence.HasPending);status="Version mismatch";return;}
   // Passwordless join. The random session key protects later packets from unrelated traffic, not an on-path observer.
   if(host&&b.Length==LinkWire.HeaderSize&&b[3]==LinkWire.Hello&&!connected&&LinkWire.Nonce(b)!=0){
    if(peer==null){peer=from;nonce=BitConverter.ToInt64(b,4);ticket=RandomId();last=t;}
    if(nonce==BitConverter.ToInt64(b,4))SendControl(11);continue;}
   if(peer==null||BitConverter.ToInt64(b,4)!=nonce)continue;
   if(!host&&!connected&&LinkWire.ValidOffer(b,nonce)){ticket=LinkWire.Ticket(b);roomKey=b.AsSpan(20,32).ToArray();connected=true;hadPeer=true;reconnecting=false;last=t;SendControl(12);continue;}
   int payload=b.Length-AuthWire.Tag;
   if((payload!=20&&payload!=WorldWire.Size&&payload!=RopeVisualWire.Size&&payload!=BotSize&&payload!=TravelSize&&payload!=ChatChannel.Size)||!LinkWire.Authenticated(b,payload,nonce,ticket,roomKey))continue;
   if(payload==BotSize){if(connected&&b[3]==19)ReceiveBot(b,t);continue;}
   if(payload==TravelSize){if(connected&&b[3]==18)ReadTravel(b,t);continue;}
   if(payload==ChatChannel.Size){if(connected)ReceiveChat(b,t);continue;}
   if(host&&payload==20&&b[3]==12){if(!connected){connected=true;hadPeer=true;reconnecting=false;last=t;}continue;}
   if(payload==20&&b[3]==13&&connected){MarkPeerAbsent(t,PresenceLeaveKind.AuthenticatedLeave);if(host){connected=false;StartLink(true,false,true);}else{connected=false;StopLink(true,false,true);status="Host closed room";}return;}
   if(b[3]==RopeVisualWire.Kind&&payload==RopeVisualWire.Size){ReceiveNativeRopes(b,t);continue;}
   if(b[3]!=14||payload!=WorldWire.Size)continue;
   double stamp=BitConverter.ToDouble(b,926);if(!double.IsFinite(stamp)||stamp<0||stamp>1e9||!PoseWire.Read(b.AsSpan(20,680),rx,ref seen,fresh))continue;
   connected=true;hadPeer=true;reconnecting=false;fresh=true;ReadCoop(b);ReadWorld(b,t);remote=Point(0);linked=b[23]==2;last=t;status=linked?"Linked pose":"Peer loading";
   if(linked)motion.Push(rx,stamp,Time.realtimeSinceStartupAsDouble,peerBelt.x,peerBelt.y,peerBelt.z,peerGrip,peerReceiverLength,(byte)peerNativePhase,(byte)peerReceiverPose);else motion.Reset();packets++;received++;
  }
 }
 void NetworkTimeout(float t){
 if(host&&peer==null&&reconnecting&&t-attemptStarted>LinkFreshness.JoinDeadline){reconnecting=hadPeer=false;status="Hosting";}
 switch(LinkFreshness.Check(host,peer!=null,connected,t,last,attemptStarted)){
 case LinkRecovery.Reopen:MarkPeerAbsent(last,PresenceLeaveKind.Timeout);if(connected)attemptStarted=t;Debug.Log("CT host peer timeout");StartLink(true,hadPeer,true);break;
 case LinkRecovery.Retry:MarkPeerAbsent(last,PresenceLeaveKind.Timeout);attemptStarted=t;Debug.Log("CT reconnecting");StartLink(false,true,true);break;
 case LinkRecovery.Stop:StopLink(true,false,presence.HasPending);status="Connection timeout";break;
 }
 }
 Motion motion=new Motion();byte[] outgoing=new byte[WorldWire.Size+AuthWire.Tag];int sent,received;float metrics;string rate="";
 void Transmit(){if(!connected||udp==null)return;double stamp=Time.realtimeSinceStartupAsDouble;float t=(float)stamp;
  if(t>=metrics){if(metrics>0){float dt=t-metrics+3;rate=$"{sent/dt:F0}/{received/dt:F0} Hz   {motion.Delay*1000:F0}ms buf";}metrics=t+3;sent=received=0;}
  if(t<next)return;next+=1f/60f;if(next<t-.0167f)next=t;
  var b=outgoing;b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=14;
  BitConverter.TryWriteBytes(b.AsSpan(4),nonce);BitConverter.TryWriteBytes(b.AsSpan(12),ticket);Capture();WriteCoop(b);WriteWorld(b);BitConverter.TryWriteBytes(b.AsSpan(926),stamp);
  try{if(AuthWire.Sign(b,WorldWire.Size,roomKey)){udp.Send(b,b.Length,peer);sent++;}TransmitNativeRopes(t);SendTravel(t);SendBot(t);}catch(SocketException e)when(e.ErrorCode==10054||e.ErrorCode==10035){}
 }
}
