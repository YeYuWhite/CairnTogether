using System;
using System.Collections.Generic;
using System.Text;
using TeamChat;

// Net.Network checks the peer, authentication tag, nonce and ticket before delivery.
internal sealed class ChatChannel {
    const byte Message=16, Ack=17;
    const int TextStart=112;
    public const int Size=TextStart+3*ChatText.Limit;
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    sealed class Pending {
        public byte[] Packet;
        public float Next;
        public int Attempts;
    }
    readonly Queue<Pending> queue=new Queue<Pending>();
    int sequence, lastSeen;
    float nextAllowed;
    public void Clear() { queue.Clear(); sequence=lastSeen=0; nextAllowed=0; }
    static byte[] Frame(byte kind,int id,long nonce,long ticket) {
        var b=new byte[Size+AuthWire.Tag];
        b[0]=67;b[1]=84;b[2]=WorldWire.Version;b[3]=kind;
        BitConverter.TryWriteBytes(b.AsSpan(4),nonce);
        BitConverter.TryWriteBytes(b.AsSpan(12),ticket);
        BitConverter.TryWriteBytes(b.AsSpan(20),id);
        return b;
    }
    public bool Enqueue(string name,string text,long nonce,long ticket,byte[] key) {
        text=ChatText.Clean(text); name=ChatText.Clean(name,28);
        if(queue.Count>=6 || text.Length==0 || name.Length==0) return false;
        byte[] b=Frame(Message,++sequence,nonce,ticket);
        b[24]=(byte)Utf8.GetBytes(name,0,name.Length,b,28);
        int n=Utf8.GetBytes(text,0,text.Length,b,TextStart);
        BitConverter.TryWriteBytes(b.AsSpan(26),(ushort)n);
        if(!AuthWire.Sign(b,Size,key)) return false;
        queue.Enqueue(new Pending{Packet=b}); return true;
    }
    public void Tick(float now,Action<byte[]> transmit,Action failed) {
        if(queue.Count==0) return;
        var item=queue.Peek(); if(now<item.Next) return;
        if(item.Attempts>=6) { queue.Dequeue(); failed(); return; }
        item.Attempts++; item.Next=now+.45f; transmit(item.Packet);
    }
    public void Receive(byte[] b,float now,byte[] key,Action<byte[]> transmit,Action<string,string> display) {
        if(b.Length!=Size+AuthWire.Tag || !AuthWire.Verify(b,Size,key)) return;
        int id=BitConverter.ToInt32(b,20); if(id<=0) return;
        if(b[3]==Ack) {
            if(queue.Count>0 && id==BitConverter.ToInt32(queue.Peek().Packet,20)) queue.Dequeue();
            return;
        }
        if(b[3]!=Message) return;
        int n=b[24], m=BitConverter.ToUInt16(b,26);
        if(n==0 || n>TextStart-28 || m==0 || m>Size-TextStart) return;
        if(id>lastSeen) {
            if(now<nextAllowed) return;
            string name,text;
            try {
                name=ChatText.Clean(Utf8.GetString(b,28,n),28);
                text=ChatText.Clean(Utf8.GetString(b,TextStart,m));
            } catch(DecoderFallbackException) { return; }
            if(name.Length==0 || text.Length==0) return;
            nextAllowed=now+.16f; lastSeen=id;
            display(name,text);
        }
        var ack=Frame(Ack,id,BitConverter.ToInt64(b,4),BitConverter.ToInt64(b,12));
        if(AuthWire.Sign(ack,Size,key)) transmit(ack);
    }
}
