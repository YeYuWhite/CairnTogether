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
sealed class PeerPresence {
 public string Name {get;private set;}="";
 public string Observe(string name){
  name=NicknameWire.Clean(name);if(name.Length==0)return null;
  bool first=Name.Length==0;Name=name;return first?name+" 加入了游戏":null;
 }
 public string Leave(){
  if(Name.Length==0)return null;
  var next=Name+" 退出了游戏";Name="";return next;
 }
}

sealed class PresenceNotices {
 readonly Queue<(string Text,float At)> queue=new Queue<(string,float)>();
 string active="";float since=-10;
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
