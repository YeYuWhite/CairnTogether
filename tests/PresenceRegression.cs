using System;
class PresenceRegression{
 static void Check(bool condition,string label){if(!condition)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(){
  var b=new byte[WorldWire.Size+AuthWire.Tag];
  NicknameWire.Write(b,"<攀登者>🌄");Check(NicknameWire.TryRead(b,out var name)&&name=="攀登者🌄","Chinese emoji nickname roundtrip");
  NicknameWire.Write(b,new string('中',15)+"🌄");Check(NicknameWire.TryRead(b,out name)&&name==new string('中',15),"surrogate not truncated");
  NicknameWire.Write(b,"   ");Check(NicknameWire.TryRead(b,out name)&&name=="攀登者","blank default");
  b[740]=65;Check(!NicknameWire.TryRead(b,out _),"oversize nickname rejected");b[740]=1;b[741]=255;Check(!NicknameWire.TryRead(b,out _),"malformed UTF8 rejected");
  Check(!NicknameWire.TryRead(new byte[5],out _),"truncated nickname packet rejected");
  var roster=new PeerPresence();
  Check(roster.Observe("山羊")=="山羊 加入了游戏"&&roster.Observe("山羊")==null,"one join across repeated packets");
  Check(roster.Observe("向导")==null&&roster.Name=="向导","online rename reflected without false join");
  Check(roster.Leave()=="向导 退出了游戏"&&roster.Leave()==null,"one departure only");
  Check(roster.Observe("山羊")=="山羊 加入了游戏","reconnect announces a new join once");
  var q=new PresenceNotices();q.Push("加入",0);q.Push("退出",.1f);
  Check(q.Current(.1f,out var alpha)=="加入"&&alpha==1,"first notice not overwritten");
  Check(q.Current(.2f,out _)=="加入"&&q.Current(4.2f,out _)=="退出","queued exit follows join");
  Check(q.Current(9,out alpha)==""&&alpha==0,"not permanent");
  q.Push("过期",10);Check(q.Current(26,out alpha)==""&&alpha==0,"stale notification hidden after extended menu");
 }
}
