using System;
static class WorldWire {
 public const int Offset=934, Size=948; public const byte Version=16;
 public static uint SceneId(string name){uint h=2166136261;foreach(char c in name??""){h=(h^(byte)c)*16777619;h=(h^(byte)(c>>8))*16777619;}return h;}
 public static void Clear(byte[] data)=>data.AsSpan(Offset,Size-Offset).Clear();
 public static bool Write(byte[] data,float time,int weather,uint scene,bool busy){
  Clear(data);if(!float.IsFinite(time)||time<0||time>100000000||scene==0)return false;
  data[Offset]=(byte)(1|(busy?2:0));BitConverter.TryWriteBytes(data.AsSpan(Offset+1),time);
  BitConverter.TryWriteBytes(data.AsSpan(Offset+5),weather);BitConverter.TryWriteBytes(data.AsSpan(Offset+9),scene);return true;
 }
 public static bool Read(byte[] data,out float time,out int weather,out uint scene,out bool busy){
  time=0;weather=-1;scene=0;busy=false;
  if(data.Length<Size||(data[Offset]&1)==0||(data[Offset]&~3)!=0)return false;
  time=BitConverter.ToSingle(data,Offset+1);weather=BitConverter.ToInt32(data,Offset+5);scene=BitConverter.ToUInt32(data,Offset+9);busy=(data[Offset]&2)!=0;
  return float.IsFinite(time)&&time>=0&&time<=100000000&&scene!=0;
 }
 public static bool ShouldSync(float local,float target,float age,bool ready,bool busy,bool manual)=>ready&&!busy&&age>=0&&age<2&&float.IsFinite(local)&&float.IsFinite(target)&&(manual||Math.Abs(local-target)>15);
}
