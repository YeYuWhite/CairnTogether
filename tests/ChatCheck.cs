using System;
using System.Collections.Generic;
using TeamChat;
class Tests {
    static void Check(bool success,string test) {
        if(!success) throw new Exception(test);
        Console.WriteLine("PASS "+test);
    }
    static void Main() {
        var log=new ChatLog();
        log.Add(1,"山羊","第一条",0);log.Add(2,"向导","收到",1);log.Add(1,"山羊","第二条",2);
        log.Add(1,"山羊","  \n\t ",3);
        Check(log.Lines.Count==3 && !log.Lines[0].Bubble && log.Lines[1].Bubble && log.Lines[2].Bubble,"one bubble per sender, empty ignored");
        Check(ChatLog.Alpha(4.6f,5)>0 && ChatLog.Alpha(4.6f,5)<1 && ChatLog.Alpha(5,5)==0 && ChatLog.Alpha(5,7)==1 && ChatLog.Alpha(7,7)==0,"fade timing");
        Check(ChatText.Clean(new string('山',159)+"🌄").Length==159 && ChatText.Backspace("山🌄")=="山","Unicode boundary");
        var a=new ChatChannel();var b=new ChatChannel();
        byte[] key=System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        string name=new string('山',28),text=new string('峰',160);
        Check(a.Enqueue(name,text,11,12,key),"max length Chinese");
        byte[] packet=null,ack=null; int deliveries=0,failures=0;
        a.Tick(0,p=>packet=p,()=>failures++);
        Check(AuthWire.Verify(packet,ChatChannel.Size,key) && BitConverter.ToInt64(packet,4)==11 && BitConverter.ToInt64(packet,12)==12,"authenticated frame and session IDs");
        void Receive(byte[] p,float now) => b.Receive(p,now,key,x=>ack=x,(n,t)=>{ if(n!=name || t!=text)throw new Exception("text mismatch"); deliveries++; });
        Receive(packet,0);ack=null;
        a.Tick(.6f,p=>Receive(p,.6f),()=>failures++);
        Check(deliveries==1 && ack!=null && AuthWire.Verify(ack,ChatChannel.Size,key),"lost ACK retransmit, deduplicated");
        a.Receive(ack,.7f,key,p=>throw new Exception(),(n,t)=>throw new Exception());
        a.Tick(2,p=>throw new Exception(),()=>failures++);
        Check(failures==0,"acknowledgement stops retries");
        packet[28]^=1;
        Check(!AuthWire.Verify(packet,ChatChannel.Size,key),"modified packet rejected");
        a.Enqueue("名字","再次发送",11,12,key);
        int attempts=0;
        for(int i=1;i<12;i++)a.Tick(i,p=>attempts++,()=>failures++);
        Check(attempts==6 && failures==1,"bounded retries and timeout notice");
        a.Clear();b.Clear();a.Enqueue(name,text,33,44,key);a.Tick(0,p=>Receive(p,0),()=>failures++);
        Check(deliveries==2,"reset and reconnect");
    }
}
