using System;
var m=new Motion(); var p=new float[168]; double old=-1; int mixed=0;
for(int i=0;i<900;i++){
 double t=i/60.0;
 if(i%2==0 && !(i>=200&&i<213) && i%38!=0){p[0]=(float)t; m.Push(p,t,t+.004*(i%3),2+(float)t,1,0,i%4==0,1.3f+.08f*(float)t,(byte)(i%4),(byte)(i%3));}
 if(i<3)continue;
 float k=m.Sample(t,out var a,out var b); double x=a[0]+(b[0]-a[0])*k;
 if(x<old-.00001||x>t+.001)throw new Exception("nonmonotonic or overshoot: "+i+" "+x+" / "+old);
 var belt=a[Motion.BeltOffset]+(b[Motion.BeltOffset]-a[Motion.BeltOffset])*k;
 if(Math.Abs(belt-x-2)>.00001)throw new Exception("peer harness is not on same sample timeline");
 if((a[Motion.GripOffset]!=0&&a[Motion.GripOffset]!=1)||(b[Motion.GripOffset]!=0&&b[Motion.GripOffset]!=1))throw new Exception("invalid buffered grip flag");
 var length=a[Motion.RopeLengthOffset]+(b[Motion.RopeLengthOffset]-a[Motion.RopeLengthOffset])*k;
 if(Math.Abs(length-(1.3f+.08f*(float)x))>.00001)throw new Exception("rope length not on same buffered timeline");
 if(a[Motion.NativePhaseOffset]<0||a[Motion.NativePhaseOffset]>4||b[Motion.ReceiverPoseOffset]>2)throw new Exception("bad buffered rope state");
 old=x; if(k>0&&k<1)mixed++;
}
if(mixed<400)throw new Exception("too little interpolation: "+mixed);
m.Reset(); if(m.HasData)throw new Exception("reset");
p[0]=100; m.Push(p,100,100);m.Sample(100,out var x1,out var x2);if(x1[0]!=100||x2[0]!=100)throw new Exception("first sample");
p[0]=99;m.Push(p,99,101);m.Sample(101,out x1,out x2);if(x1[0]!=100||x2[0]!=100)throw new Exception("reordered");
Console.WriteLine("PASS 900 render samples; "+mixed+" interpolated; same-frame harness, rope length, native phase and grip flags, reset and ordering");
