using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using UnityEngine;
using HarmonyLib;
using TheGameBakers.Cairn.IO;
static class Lab {
 public static string dir;public static string role;
 public static void Init(){
  role=Environment.GetEnvironmentVariable("CT_LAB");if(role!="Host"&&role!="Guest"){role=null;return;}
  dir=Path.GetFullPath(Environment.GetEnvironmentVariable("CT_SAVE"));
  if(!File.Exists(Path.Combine(dir,"TheGameBakers/Cairn_RETAIL/SAVEGAMES/RETAIL/STORY/SLOT_A.CPK")))throw new IOException("No lab save");
  var h=new Harmony("local.cairn.lab");h.Patch(typeof(WindowsDiskModule).GetMethod("GetSavedGamesFolderPath"),prefix:new HarmonyMethod(typeof(Lab),nameof(Folder)));
  Application.runInBackground=true;
 }
 public static bool Folder(ref string __result){__result=Path.Combine(dir,"TheGameBakers/Cairn_RETAIL");return false;}
}
public partial class Panel {
 bool host,connected,local,reconnecting,hadPeer;float attemptStarted;long ticket,nonce;float hello;int packets;bool started;
 static long RandomId()=>BitConverter.ToInt64(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8));
 string RoomSecret=""; bool BindLan; byte[] roomKey;
 void StartLink(bool server,bool retry=false){
  bool previous=hadPeer||connected;float attempt=attemptStarted;if(retry)connected=false;StopLink();host=server;hadPeer=retry&&previous;reconnecting=hadPeer;attemptStarted=retry?attempt:Time.realtimeSinceStartup;
#if CT_TEST
  if(Lab.role!=null&&string.IsNullOrEmpty(RoomSecret))RoomSecret="CT-isolated-lab-only";
#endif
  if(!AuthWire.ValidSecret(RoomSecret)){status="Room code required";return;}
  if(Port<1||Port>65535){status="Invalid port";return;}
  IPAddress ip=null;
  if(!server){
   if(!IPAddress.TryParse(Ip,out ip)){
    try{foreach(var addr in Dns.GetHostAddresses(Ip))if(addr.AddressFamily==AddressFamily.InterNetwork){ip=addr;break;}}
    catch{status="Address resolution failed";return;}
   }
   if(ip==null||ip.AddressFamily!=AddressFamily.InterNetwork){status="Invalid IPv4 address";return;}
  }
  roomKey=AuthWire.Key(RoomSecret);
  local=server?!BindLan:IPAddress.IsLoopback(ip);
  peer=server?null:new IPEndPoint(ip,Port);
  try{udp=new UdpClient(new IPEndPoint(local?IPAddress.Loopback:IPAddress.Any,server?Port:0));udp.Client.Blocking=false;}catch(SocketException ex){udp?.Dispose();udp=null;peer=null;status=ex.SocketErrorCode==SocketError.AddressAlreadyInUse?"Port in use":"Network error";return;}
  nonce=RandomId();ticket=0;hello=0;overlay=false;last=Time.realtimeSinceStartup;status=server?"Hosting":"Joining";
  next=metrics=0;sent=received=0;Debug.Log("CT "+status+" "+udp.Client.LocalEndPoint);
 }
 void SendControl(byte kind){var b=new byte[20+AuthWire.Tag];b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=kind;BitConverter.TryWriteBytes(b.AsSpan(4),nonce);BitConverter.TryWriteBytes(b.AsSpan(12),ticket);if(AuthWire.Sign(b,20,roomKey))udp.Send(b,b.Length,peer);}
 void Network(float t){
  if(!connected&&!host&&t>=hello){SendControl(10);hello=t+0.65f;}
  for(int i=0;i<48&&udp.Available>0;i++){
   IPEndPoint from=null;var b=udp.Receive(ref from);
   int payload=b.Length-AuthWire.Tag;if((payload!=20&&payload!=WorldWire.Size&&payload!=RopeVisualWire.Size&&payload!=TravelSize&&payload!=ChatChannel.Size)||b[0]!=67||b[1]!=84||b[2]!=WorldWire.Version||!AuthWire.Verify(b,payload,roomKey))continue;
   if(peer!=null&&!from.Equals(peer))continue;
   if(host&&payload==20&&b[3]==10){
    if(peer==null){peer=from;nonce=BitConverter.ToInt64(b,4);ticket=RandomId();last=t;}
    if(nonce==BitConverter.ToInt64(b,4))SendControl(11);continue;}
   if(peer==null||BitConverter.ToInt64(b,4)!=nonce)continue;
   if(!host&&!connected&&payload==20&&b[3]==11){ticket=BitConverter.ToInt64(b,12);connected=true;hadPeer=true;reconnecting=false;last=t;SendControl(12);continue;}
   if(ticket==0||BitConverter.ToInt64(b,12)!=ticket)continue;
   if(payload==TravelSize){if(connected&&b[3]==18)ReadTravel(b,t);continue;}
   if(payload==ChatChannel.Size){if(connected)ReceiveChat(b,t);continue;}
   if(host&&b[3]==12){connected=true;hadPeer=true;reconnecting=false;last=t;continue;}
   if(b[3]==13){if(host){connected=false;StartLink(true);}else{connected=false;StopLink();status="Host closed room";}return;}
   if(b[3]==RopeVisualWire.Kind&&payload==RopeVisualWire.Size){ReceiveNativeRopes(b,t);continue;}
   if(b[3]!=14||payload!=WorldWire.Size)continue;
   double stamp=BitConverter.ToDouble(b,926);if(!double.IsFinite(stamp)||stamp<0||stamp>1e9||!PoseWire.Read(b.AsSpan(20,680),rx,ref seen,fresh))continue;
   connected=true;hadPeer=true;reconnecting=false;fresh=true;ReadCoop(b);ReadWorld(b,t);remote=Point(0);linked=b[23]==2;last=t;status=linked?"Linked pose":"Peer loading";
   if(linked)motion.Push(rx,stamp,Time.realtimeSinceStartupAsDouble);else motion.Reset();packets++;received++;
  }
 }
 void NetworkTimeout(float t){
if(peer!=null&&t-last>4){if(host){Debug.Log("CT host peer timeout");StartLink(true,hadPeer);return;}if(connected){attemptStarted=t;Debug.Log("CT reconnecting");StartLink(false,true);return;}if(t-attemptStarted>15){StopLink();status="Connection timeout";return;}}
 }
 Motion motion=new Motion();byte[] outgoing=new byte[WorldWire.Size+AuthWire.Tag];int sent,received;float metrics;string rate="";
 void Transmit(){if(!connected||udp==null)return;double stamp=Time.realtimeSinceStartupAsDouble;float t=(float)stamp;
  if(t>=metrics){if(metrics>0){float dt=t-metrics+3;rate=$"{sent/dt:F0}/{received/dt:F0} Hz   {motion.Delay*1000:F0}ms buf";if(Lab.role!=null)Events.Log("CT rates "+rate);}metrics=t+3;sent=received=0;}
  if(t<next)return;next+=1f/60f;if(next<t-.0167f)next=t;
  var b=outgoing;b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=14;
  BitConverter.TryWriteBytes(b.AsSpan(4),nonce);BitConverter.TryWriteBytes(b.AsSpan(12),ticket);Capture();WriteCoop(b);WriteWorld(b);BitConverter.TryWriteBytes(b.AsSpan(926),stamp);
  try{if(AuthWire.Sign(b,WorldWire.Size,roomKey)){udp.Send(b,b.Length,peer);sent++;}TransmitNativeRopes(t);SendTravel(t);}catch(SocketException e)when(e.ErrorCode==10054||e.ErrorCode==10035){}
 }
}
