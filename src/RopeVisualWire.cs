using System;
// Independent authenticated packet: old v8 clients safely ignore kind 15.
static class RopeVisualWire {
 public const byte Kind=15;
 public const int Slots=4,MaxPoints=20,SlotBytes=1+MaxPoints*12,Offset=28,Size=Offset+Slots*SlotBytes;
 public static void Write(byte[] data,int seq,uint scene,int[] counts,float[][] coords){
  BitConverter.TryWriteBytes(data.AsSpan(20,4),seq);
  BitConverter.TryWriteBytes(data.AsSpan(24,4),scene);
  for(int s=0;s<Slots;s++){
   int pos=Offset+s*SlotBytes;int n=counts[s];data.AsSpan(pos,SlotBytes).Clear();
   if(n<2||n>MaxPoints)continue;
   bool valid=true;for(int j=0;j<n*3;j++)if(!Valid(coords[s][j])){valid=false;break;}
   if(!valid)continue;data[pos]=(byte)n;Buffer.BlockCopy(coords[s],0,data,pos+1,n*12);
  }
 }
 public static bool Read(byte[] data,ref int seen,bool ordered,out uint scene,int[] counts,float[][] coords){
  scene=0;if(data.Length<Size)return false;int seq=BitConverter.ToInt32(data,20);
  if(ordered&&unchecked(seq-seen)<=0)return false;uint key=BitConverter.ToUInt32(data,24);if(key==0)return false;
  // Validate fully before touching the previous frame.
  for(int s=0;s<Slots;s++){
   int pos=Offset+s*SlotBytes,n=data[pos];if(n==1||n>MaxPoints)return false;
   for(int j=0;j<n*3;j++)if(!Valid(BitConverter.ToSingle(data,pos+1+j*4)))return false;
  }
  for(int s=0;s<Slots;s++){
   int pos=Offset+s*SlotBytes,n=data[pos];counts[s]=n;if(n>0)Buffer.BlockCopy(data,pos+1,coords[s],0,n*12);
  }
  scene=key;seen=seq;return true;
 }
 static bool Valid(float f)=>float.IsFinite(f)&&Math.Abs(f)<1000000f;
 public static float[][] Allocate(){var result=new float[Slots][];for(int i=0;i<Slots;i++)result[i]=new float[MaxPoints*3];return result;}
}
