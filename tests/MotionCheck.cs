using System;
var m=new Motion(); var p=new float[168]; double old=-1; int mixed=0;
for(int i=0;i<900;i++){
 double t=i/60.0;
 if(i%2==0 && !(i>=200&&i<213) && i%38!=0){p[0]=(float)t; m.Push(p,t,t+.004*(i%3));}
 if(i<3)continue;
 float k=m.Sample(t,out var a,out var b); double x=a[0]+(b[0]-a[0])*k;
 if(x<old-.00001||x>t+.001)throw new Exception("nonmonotonic or overshoot: "+i+" "+x+" / "+old);
 old=x; if(k>0&&k<1)mixed++;
}
if(mixed<400)throw new Exception("too little interpolation: "+mixed);
m.Reset(); if(m.HasData)throw new Exception("reset");
p[0]=100; m.Push(p,100,100);m.Sample(100,out var x1,out var x2);if(x1[0]!=100||x2[0]!=100)throw new Exception("first sample");
p[0]=99;m.Push(p,99,101);m.Sample(101,out x1,out x2);if(x1[0]!=100||x2[0]!=100)throw new Exception("reordered");
Console.WriteLine("PASS 900 render samples; "+mixed+" interpolated; reset and ordering");
