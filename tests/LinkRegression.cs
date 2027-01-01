using System;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Linq;
class LinkRegression {
 static void Check(bool c,string label){if(!c)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static byte[] Receive(UdpClient socket,out IPEndPoint source){source=null;return socket.Receive(ref source);}
 static void Main(){
  using var a=new UdpClient(new IPEndPoint(IPAddress.Loopback,0));
  using var b=new UdpClient(new IPEndPoint(IPAddress.Loopback,0));
  a.Client.ReceiveTimeout=b.Client.ReceiveTimeout=1000;
  var ea=(IPEndPoint)a.Client.LocalEndPoint;var eb=(IPEndPoint)b.Client.LocalEndPoint;
  byte[] key=System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
  long nonce=17,ticket=28;
  // Actual wire encodings over live localhost UDP, no game/third party network.
  byte[] hello=LinkWire.Frame(LinkWire.Hello,nonce,0,null);
  a.Send(hello,hello.Length,eb);var request=Receive(b,out var sender);
  Check(sender.Equals(ea)&&LinkWire.Nonce(request)==nonce&&request[3]==LinkWire.Hello,"UDP hello roundtrip");
  byte[] offer=LinkWire.Frame(LinkWire.Offer,nonce,ticket,key);
  b.Send(offer,offer.Length,sender);var reply=Receive(a,out sender);
  Check(sender.Equals(eb)&&LinkWire.ValidOffer(reply,nonce)&&!LinkWire.ValidOffer(reply,nonce+1),"UDP offer bound to requesting nonce");
  byte[] confirm=LinkWire.Frame(LinkWire.Confirm,nonce,ticket,reply.AsSpan(20,32).ToArray());
  a.Send(confirm,confirm.Length,eb);var ack=Receive(b,out sender);
  Check(LinkWire.Authenticated(ack,20,nonce,ticket,key),"UDP signed confirmation");
  var tampered=(byte[])ack.Clone();tampered[4]^=1;
  Check(!LinkWire.Authenticated(tampered,20,nonce,ticket,key)&&!LinkWire.Authenticated(ack,20,nonce,ticket+1,key),"stale / altered session control refused");
  byte[] mismatch=LinkWire.Frame(LinkWire.VersionMismatch,nonce,0,null);
  b.Send(mismatch,mismatch.Length,ea);Check(LinkWire.IsMismatch(Receive(a,out sender),nonce)&&!LinkWire.IsMismatch(mismatch,nonce+1),"version notice matched to nonce");
  var chatA=new ChatChannel();var chatB=new ChatChannel();int delivered=0;string message="";
  chatA.Enqueue("山羊","你好，抓住绳子",nonce,ticket,key);
  chatA.Tick(0,p=>a.Send(p,p.Length,eb),()=>throw new Exception("failed send"));
  var msg=Receive(b,out sender);
  Check(LinkWire.Authenticated(msg,ChatChannel.Size,nonce,ticket,key),"UDP chat session verified");
  chatB.Receive(msg,0,key,p=>{},(n,t)=>{delivered++;message=t;}); // intentionally lost ACK
  chatA.Tick(.5f,p=>a.Send(p,p.Length,eb),()=>throw new Exception());
  chatB.Receive(Receive(b,out sender),.5f,key,p=>b.Send(p,p.Length,ea),(n,t)=>delivered++);
  chatA.Receive(Receive(a,out sender),.6f,key,p=>{},(n,t)=>{});
  Check(delivered==1&&message=="你好，抓住绳子","real UDP missing ACK retry, no duplicate");
  chatA.Tick(1,p=>throw new Exception("sent after acknowledged"),()=>throw new Exception());
  var bye=LinkWire.Frame(LinkWire.Leave,nonce,ticket,key);b.Send(bye,bye.Length,ea);var receivedBye=Receive(a,out sender);
  Check(LinkWire.Authenticated(receivedBye,20,nonce,ticket,key)&&receivedBye[3]==LinkWire.Leave,"signed UDP departure");
  // Execute the same production departure helper; drop the first copy and
  // receive the two actual UDP packets. Verify both are scoped to the old
  // session, so re-opening only accepts the first.
  int attempts=0;LinkWire.SendDeparture(nonce,ticket,key,p=>{attempts++;if(attempts==1)return;b.Send(p,p.Length,ea);});
  var repeated=Receive(a,out sender);var lastBye=Receive(a,out sender);
  Check(attempts==3&&LinkWire.DepartureCopies==3&&LinkWire.Authenticated(repeated,20,nonce,ticket,key)&&LinkWire.Authenticated(lastBye,20,nonce,ticket,key)&&lastBye.SequenceEqual(repeated),"redundant signed UDP departure survives first-packet loss");
  Check(!LinkWire.Authenticated(lastBye,20,nonce+1,ticket+1,key),"repeated leave cannot affect re-opened session");
  attempts=0;LinkWire.SendDeparture(nonce,ticket,key,p=>{if(++attempts==1)throw new SocketException();});
  Check(attempts==3,"departure retry continues after socket send failure");
  byte[] newKey=System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
  Check(!LinkWire.Authenticated(msg,ChatChannel.Size,nonce+1,ticket+1,newKey),"previous session packet rejected after reconnect");
  Check(LinkFreshness.Recent(.69f,0)&&!LinkFreshness.Recent(.7f,0)&&!LinkFreshness.Recent(-1,0),"motion expires at 700ms");
  Check(LinkFreshness.Check(true,true,false,5,0,0)==LinkRecovery.Reopen&&LinkFreshness.Check(true,false,false,20,0,0)==LinkRecovery.None,"host candidate expires, idle room stays open");
  Check(LinkFreshness.Check(false,true,true,4.1f,0,0)==LinkRecovery.Retry&&LinkFreshness.Check(false,true,false,15.1f,14,0)==LinkRecovery.Stop,"guest retries then times out on original deadline");
 }
}
