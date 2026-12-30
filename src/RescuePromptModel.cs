using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

// Optional authenticated extension. A protocol-16 peer without this extension
// is UNKNOWN, never guessed to be using a keyboard. Only gameplay device family
// and the seven rescue-specific actions are sent, not device IDs/raw keystrokes.
enum RescueInputFamily : byte { Unknown=0, Keyboard=1, Xbox=2, PlayStation=3, Nintendo=4, Gamepad=5 }
[Flags] enum RescueInputBits : byte { None=0, Grip=1, Up=2, Down=4, Left=8, Right=16, Reel=32, Release=64 }
enum RescueHudKey : byte { None, Grip, Up, Down, Left, Right, Reel, Release }
static class RescueInputWire {
 public const int Offset=922, End=926;
 const byte Magic=0xC8;
 public static bool Valid(RescueInputFamily f,RescueInputBits b)=>(byte)f<=5&&((byte)b&0x80)==0&&(f!=RescueInputFamily.Unknown||b==0);
 public static bool Write(byte[] data,RescueInputFamily family,RescueInputBits bits){
  if(data==null||data.Length<End)return false;data.AsSpan(Offset,4).Clear();if(!Valid(family,bits))return false;
  data[Offset]=Magic;data[Offset+1]=(byte)family;data[Offset+2]=(byte)bits;return true;
 }
 public static bool Read(byte[] data,out RescueInputFamily f,out RescueInputBits b){
  f=RescueInputFamily.Unknown;b=0;if(data==null||data.Length<End||data[Offset]!=Magic||data[Offset+3]!=0)return false;
  var family=(RescueInputFamily)data[Offset+1];var bits=(RescueInputBits)data[Offset+2];if(!Valid(family,bits))return false;f=family;b=bits;return true;
 }
}
readonly struct RescueHudToken {
 public readonly string Text;public readonly RescueHudKey Key;public readonly RescueInputFamily Family;public readonly bool Pressed,DeviceIcon;
 public RescueHudToken(string text){Text=text;Key=RescueHudKey.None;Family=RescueInputFamily.Unknown;Pressed=false;DeviceIcon=false;}
 public RescueHudToken(RescueHudKey key,RescueInputFamily family,RescueInputBits active){Text="";Key=key;Family=family;Pressed=(active&RescuePromptModel.Bit(key))!=0;DeviceIcon=false;}
 public RescueHudToken(RescueInputFamily f){Text="";Key=RescueHudKey.None;Family=f;Pressed=false;DeviceIcon=true;}
 public bool IsKey=>Key!=RescueHudKey.None;
}
static class RescuePromptModel {
 public static RescueInputFamily GamepadFamily(string category){
  var q=(category??"").ToLowerInvariant();if(q.Contains("dualshock")||q.Contains("dualsense")||q.Contains("playstation")||q.Contains("ps5")||q.Contains("ps4")||q.Contains("ps3"))return RescueInputFamily.PlayStation;
  if(q.Contains("nintendo")||q.Contains("switch")||q.Contains("joycon")||q.Contains("joy-con"))return RescueInputFamily.Nintendo;
  if(q.Contains("xbox")||q.Contains("xinput")||q.Contains("x-input")||q.Contains("x360")||q.Contains("xboxone"))return RescueInputFamily.Xbox;
  return RescueInputFamily.Gamepad;
 }
 public static string Device(RescueInputFamily f)=>f==RescueInputFamily.Keyboard?"键鼠":f==RescueInputFamily.Xbox?"Xbox 手柄":f==RescueInputFamily.PlayStation?"PS 手柄":f==RescueInputFamily.Nintendo?"Switch 手柄":f==RescueInputFamily.Gamepad?"手柄":"未知";
 public static bool IsPad(RescueInputFamily f)=>f>=RescueInputFamily.Xbox&&f<=RescueInputFamily.Gamepad;
 public static RescueInputBits Bit(RescueHudKey k)=>k switch{RescueHudKey.Grip=>RescueInputBits.Grip,RescueHudKey.Up=>RescueInputBits.Up,RescueHudKey.Down=>RescueInputBits.Down,RescueHudKey.Left=>RescueInputBits.Left,RescueHudKey.Right=>RescueInputBits.Right,RescueHudKey.Reel=>RescueInputBits.Reel,RescueHudKey.Release=>RescueInputBits.Release,_=>0};
 public static string KeyLabel(RescueHudKey k,RescueInputFamily f){
  if(!IsPad(f))return k switch{RescueHudKey.Grip=>"Shift",RescueHudKey.Up=>"W",RescueHudKey.Down=>"S",RescueHudKey.Left=>"A",RescueHudKey.Right=>"D",RescueHudKey.Reel=>"F3",RescueHudKey.Release=>"F4",_=>""};
  return k switch{RescueHudKey.Grip=>f==RescueInputFamily.PlayStation?"R2":f==RescueInputFamily.Nintendo?"ZR":"RT",RescueHudKey.Up=>"L↑",RescueHudKey.Down=>"L↓",RescueHudKey.Left=>"L←",RescueHudKey.Right=>"L→",RescueHudKey.Reel=>"十字键↑",RescueHudKey.Release=>"十字键↓",_=>""};
 }
 public static string NativePath(RescueHudKey key,RescueInputFamily f)=>!IsPad(f)?(key switch{RescueHudKey.Grip=>"leftshift",RescueHudKey.Up=>"w",RescueHudKey.Down=>"s",RescueHudKey.Left=>"a",RescueHudKey.Right=>"d",RescueHudKey.Reel=>"f3",RescueHudKey.Release=>"f4",_=>""}):(key switch{RescueHudKey.Grip=>"righttrigger",RescueHudKey.Up=>"leftstick/up",RescueHudKey.Down=>"leftstick/down",RescueHudKey.Left=>"leftstick/left",RescueHudKey.Right=>"leftstick/right",RescueHudKey.Reel=>"dpad/up",RescueHudKey.Release=>"dpad/down",_=>""});
 public static RescueHudToken T(string s)=>new(s);
 public static RescueHudToken K(RescueHudKey k,RescueInputFamily f,RescueInputBits b=0)=>new(k,f,b);
 public static RescueHudToken[] Control(RescueHudKey k,string description,RescueInputFamily f,RescueInputBits bits=0)=>new[]{K(k,f,bits),T(description)};
 public static RescueHudToken[] Pair(RescueHudKey a,RescueHudKey b,string connector,string description,RescueInputFamily f,RescueInputBits bits=0)=>new[]{K(a,f,bits),T(connector),K(b,f,bits),T(description)};
 static readonly Regex KeyPattern=new Regex(@"(?<![A-Za-z0-9])(?:Shift|F3|F4|W|S|A|D)(?![A-Za-z0-9])",RegexOptions.Compiled);
 public static RescueHudToken[] NoteTokens(string note,RescueInputFamily f,RescueInputBits bits=0){
  var result=new List<RescueHudToken>();int i=0;
  foreach(Match m in KeyPattern.Matches(note??"")){
   if(m.Index>i)result.Add(T(note.Substring(i,m.Index-i)));
   var k=m.Value switch{"Shift"=>RescueHudKey.Grip,"F3"=>RescueHudKey.Reel,"F4"=>RescueHudKey.Release,"W"=>RescueHudKey.Up,"S"=>RescueHudKey.Down,"A"=>RescueHudKey.Left,_=>RescueHudKey.Right};
   result.Add(K(k,f,bits));i=m.Index+m.Length;
  }
  if(note!=null&&i<note.Length)result.Add(T(note.Substring(i)));return result.ToArray();
 }
 public static bool RemoteNote(string note,bool leading)=>leading&&(note??"").Contains("队友")&&(note??"").Contains("转接");
 public static RescueHudToken[] PeerStatus(RescueInputFamily local,RescueInputFamily peer,RescueInputBits bits){
  var r=new List<RescueHudToken>{T("你："),new RescueHudToken(local),T(Device(local)+"  ·  队友："),new RescueHudToken(peer),T(Device(peer))};
  if(peer!=RescueInputFamily.Unknown){int n=0;foreach(RescueHudKey k in new[]{RescueHudKey.Grip,RescueHudKey.Up,RescueHudKey.Down,RescueHudKey.Left,RescueHudKey.Right,RescueHudKey.Reel,RescueHudKey.Release})if((bits&Bit(k))!=0&&n++<3)r.Add(K(k,peer,bits));}
  return r.ToArray();
 }
 // original prompts occupy the bottom row; reserve actual detected top (from
 // the bottom edge), plus margin. A fallback leaves enough room when no native
 // prompt is visible. UI tests exercise this independent geometry invariant.
 public static float BottomReserve(float height,float nativeTop,float scale)=>Math.Clamp(Math.Max(height*.09f,nativeTop+8*scale),height*.09f,height*.34f);
}
