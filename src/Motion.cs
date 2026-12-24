using System;
// Buffered sender-clock playback; never extrapolate hand/foot contacts past the latest packet.
sealed class Motion {
 const int N=48;
 readonly float[][] frames=new float[N][];
 readonly double[] times=new double[N];
 int head,count; double offset,cursor,previousSample,previousArrival,interval=.017,jitter;
 public bool HasData=>count>0;
 public double Delay=>Math.Clamp(interval*2+jitter*3,.035,.15);
 public Motion(){for(int i=0;i<N;i++)frames[i]=new float[168];}
 public void Reset(){count=0;head=0;interval=.017;jitter=0;previousArrival=previousSample=0;}
 public void Push(float[] src,double stamp,double now){
  if(src==null||src.Length!=168||!double.IsFinite(stamp)||!double.IsFinite(now)||stamp<0||stamp>1e9)return;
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
  previousArrival=now;head=(head+1)%N;count=Math.Min(count+1,N);times[head]=stamp;Array.Copy(src,frames[head],168);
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
