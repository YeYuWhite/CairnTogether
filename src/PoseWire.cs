using System;
static class PoseWire {
 public const int Count=16,Size=4+Count*12;
 public static byte[] Encode(float[] xyz,int state){
  var b=new byte[Size];b[0]=67;b[1]=84;b[2]=2;b[3]=(byte)state;
  Buffer.BlockCopy(xyz,0,b,4,Size-4);return b;
 }
 public static bool Decode(byte[] b,float[] dst){
  if(b.Length!=Size||b[0]!=67||b[1]!=84||b[2]!=2||b[3]>2)return false;
  for(int i=0;i<Count*3;i++){
   float v=BitConverter.ToSingle(b,4+i*4);
   if(!(Math.Abs(v)<1000000))return false;
   if(i>=3&&b[3]==2&&Math.Abs(v-BitConverter.ToSingle(b,4+i%3*4))>8)return false;
  }
  Buffer.BlockCopy(b,4,dst,0,Size-4);return true;
 }
 public static void Write(byte[] packet,float[] data,int seq,int state){
  var b=packet.AsSpan(20,680);b[0]=67;b[1]=84;b[2]=3;b[3]=(byte)state;
  BitConverter.TryWriteBytes(b.Slice(4),seq);Buffer.BlockCopy(data,0,packet,28,672);
 }
 public static bool Read(ReadOnlySpan<byte> b,float[] data,ref int seen,bool ordered){
  if(b.Length!=680||b[0]!=67||b[1]!=84||b[2]!=3||b[3]>2)return false;
  int seq=BitConverter.ToInt32(b.Slice(4));if(ordered&&unchecked(seq-seen)<=0)return false;
  for(int i=0;i<72;i++){
   float v=BitConverter.ToSingle(b.Slice(8+i*4));if(!(Math.Abs(v)<1000000))return false;
   if(i>=3&&b[3]==2&&Math.Abs(v-BitConverter.ToSingle(b.Slice(8+i%3*4)))>8)return false;
  }
  if(b[3]==2)for(int j=296;j<680;j+=16){float n=0;for(int k=0;k<16;k+=4){float v=BitConverter.ToSingle(b.Slice(j+k));n+=v*v;}if(!(Math.Abs(n-1)<0.01f))return false;}
  seen=seq;b.Slice(8).CopyTo(System.Runtime.InteropServices.MemoryMarshal.AsBytes(data.AsSpan()));return true;
 }
}
