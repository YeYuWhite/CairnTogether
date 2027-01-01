using System;
using System.Text;
using System.Collections.Generic;
using TeamChat;

static class NicknameWire {
 public const int Limit=16, Offset=740, Capacity=64;
 static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
 public static string Clean(string name)=>ChatText.Clean(name,Limit).Replace("<","").Replace(">","").Trim();
 public static string Display(string name){string n=Clean(name);return n.Length==0?"攀登者":n;}
 public static void Write(byte[] packet,string name){
  var payload=packet.AsSpan(Offset+1,Capacity);payload.Clear();
  packet[Offset]=(byte)Utf8.GetBytes(Display(name),payload);
 }
 public static bool TryRead(byte[] packet,out string name){
  name="";if(packet==null||packet.Length<Offset+1+Capacity)return false;
  int length=packet[Offset];if(length<1||length>Capacity)return false;
  try{name=Clean(Utf8.GetString(packet,Offset+1,length));return name.Length!=0;}catch(DecoderFallbackException){return false;}
 }
}
// Four unused, authenticated co-op bytes. A random non-zero process session
// marker, NOT a hardware ID, persistent identifier or nickname. Zero is the
// protocol-16 legacy peer; name is the best-effort match during its grace.
static class PresenceWire {
 public const int Offset=705,End=709;
 public static uint NewSession(){uint value;do{value=BitConverter.ToUInt32(System.Security.Cryptography.RandomNumberGenerator.GetBytes(4));}while(value==0);return value;}
 public static bool Write(byte[] data,uint id){if(data==null||data.Length<End)return false;BitConverter.TryWriteBytes(data.AsSpan(Offset,4),id);return id!=0;}
 public static uint Read(byte[] data)=>data!=null&&data.Length>=End?BitConverter.ToUInt32(data,Offset):0;
}
enum PresenceLeaveKind { Timeout, AuthenticatedLeave, TransportFault }
sealed class PeerPresence {
 public const float Grace=20f;
 public string Name {get;private set;}="";
 public uint Identity {get;private set;}
 readonly List<(string Name,uint Id,float Since,PresenceLeaveKind Kind)> pending=new();
 public bool HasPending=>pending.Count!=0;
 static bool Same(string an,uint ai,string bn,uint bi)=>ai!=0&&bi!=0?ai==bi:string.Equals(an,bn,StringComparison.Ordinal);
 public string Observe(string name,uint id,float now){
  name=NicknameWire.Clean(name);if(name.Length==0||!float.IsFinite(now)||now<0)return null;
  if(Name.Length!=0){Name=name;if(Identity==0)Identity=id;return null;} // authenticated current session: rename is not re-entry
  for(int i=0;i<pending.Count;i++){
   var p=pending[i];if(now<p.Since||now-p.Since>=Grace||!Same(p.Name,p.Id,name,id))continue;
   pending.RemoveAt(i);Name=name;Identity=id;return null;
  }
  Name=name;Identity=id;return name+" 加入了游戏";
 }
 public void Absent(float since,PresenceLeaveKind kind){
  if(Name.Length==0||!float.IsFinite(since)||since<0)return;
  var name=Name;uint id=Identity;Name="";Identity=0;
  foreach(var p in pending)if(Same(p.Name,p.Id,name,id))return; // do not extend an existing deadline
  // Max eight distinct guests during one short grace window. Ignore excess
  // untrusted rapid churn rather than grow unbounded UI state.
  if(pending.Count<8)pending.Add((name,id,since,kind));
 }
 public string ExpireOne(float now){
  if(!float.IsFinite(now)||now<0)return null;
  for(int i=0;i<pending.Count;i++){
   var p=pending[i];if(now<p.Since||now-p.Since<Grace)continue;
   pending.RemoveAt(i);return p.Name+(p.Kind==PresenceLeaveKind.AuthenticatedLeave?" 退出了联机":" 断开了连接");
  }
  return null;
 }
 public void Reset(){Name="";Identity=0;pending.Clear();}
}

sealed class PresenceNotices {
 readonly Queue<(string Text,float At)> queue=new Queue<(string,float)>();
 string active="";float since=-10;
 public void Clear(){queue.Clear();active="";since=-10;}
 public void Push(string text,float now){
  if(string.IsNullOrEmpty(text)||!float.IsFinite(now))return;
  if(queue.Count>=4)queue.Dequeue();queue.Enqueue((text,now));
 }
 public string Current(float now,out float alpha){
  if(now-since>=4||now<since){
   active="";while(queue.Count>0){
    var next=queue.Dequeue();if(now-next.At>15||now<next.At)continue;
    active=next.Text;since=now;break;
   }
  }
  alpha=active.Length==0?0:TeamChat.ChatLog.Alpha(now-since,4);return active;
 }
}
