using System;
// Buffered sender-clock playback; never extrapolate hand/foot contacts past the latest packet.
sealed class Motion {
 const int N=48;
 public const int PoseFloats=168,BeltOffset=168,GripOffset=171,RopeLengthOffset=172,NativePhaseOffset=173,ReceiverPoseOffset=174,FrameFloats=175;
 readonly float[][] frames=new float[N][];
 readonly double[] times=new double[N];
 int head,count; double offset,cursor,previousSample,previousArrival,interval=.017,jitter;
 public bool HasData=>count>0;
 public double Delay=>Math.Clamp(interval*2+jitter*3,.035,.15);
 public Motion(){for(int i=0;i<N;i++)frames[i]=new float[FrameFloats];}
 public void Reset(){count=0;head=0;interval=.017;jitter=0;previousArrival=previousSample=0;}
 public void Push(float[] src,double stamp,double now,float bx=0,float by=0,float bz=0,bool grip=false,float ropeLength=1.3f,byte nativePhase=0,byte receiverPose=0){
  if(src==null||src.Length!=PoseFloats||!float.IsFinite(bx)||!float.IsFinite(by)||!float.IsFinite(bz)||!float.IsFinite(ropeLength)||ropeLength<.75f||ropeLength>5f||nativePhase>4||receiverPose>2||!double.IsFinite(stamp)||!double.IsFinite(now)||stamp<0||stamp>1e9)return;
  double step=stamp-times[head];
  if(count>0&&step<=0)return;
  if(count>0&&(step>1||now-previousArrival>1||Math.Abs(src[0]-frames[head][0])+Math.Abs(src[1]-frames[head][1])+Math.Abs(src[2]-frames[head][2])>4))Reset();
  if(count==0){offset=now-stamp;cursor=stamp-Delay;previousSample=now;}
  else {
   double arrived=Math.Max(0,now-previousArrival);
   interval+=.08*(Math.Clamp(step,.008,.1)-interval);
   jitter+=.12*(Math.Min(.15,Math.Abs(arrived-step))-jitter);
   offset=Math.Min(now-stamp,offset+step*.002);
  }
  previousArrival=now;head=(head+1)%N;count=Math.Min(count+1,N);times[head]=stamp;var frame=frames[head];Array.Copy(src,frame,PoseFloats);frame[BeltOffset]=bx;frame[BeltOffset+1]=by;frame[BeltOffset+2]=bz;frame[GripOffset]=grip?1:0;frame[RopeLengthOffset]=ropeLength;frame[NativePhaseOffset]=nativePhase;frame[ReceiverPoseOffset]=receiverPose;
 }
 public float Sample(double now,out float[] a,out float[] b){
  if(count==0){a=b=frames[0];return 0;}
  double dt=Math.Clamp(now-previousSample,0,.2);previousSample=now;
  double desired=Math.Min(times[head],now-offset-Delay);
  cursor=Math.Min(times[head],Math.Max(cursor,cursor+dt*Math.Clamp(1+(desired-cursor-dt)*6,.50,1.35)));
  int hi=head;
  for(int n=1;n<count;n++){int lo=(hi+N-1)%N;
   if(times[lo]<=cursor){a=frames[lo];b=frames[hi];return (float)Math.Clamp((cursor-times[lo])/(times[hi]-times[lo]),0,1);}hi=lo;}
  a=b=frames[hi];return 0;
 }
}
