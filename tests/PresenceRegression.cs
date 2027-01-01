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
  b[704]=91;b[709]=83;
  Check(PresenceWire.Offset==705&&PresenceWire.End==709&&PresenceWire.Read(b)==0,"legacy presence marker is zero and reserved region exact");
  uint pid=PresenceWire.NewSession();Check(pid!=0&&PresenceWire.Write(b,pid)&&PresenceWire.Read(b)==pid&&b[704]==91&&b[709]==83,"authenticated presence marker roundtrips without touching scene or legacy byte");
  Check(!PresenceWire.Write(new byte[708],pid)&&PresenceWire.Read(new byte[708])==0,"short presence packet is safe");
  var roster=new PeerPresence();
  Check(roster.Observe("山羊",1,0)=="山羊 加入了游戏"&&roster.Observe("山羊",1,1)==null,"one join across repeated packets");
  Check(roster.Observe("向导",1,2)==null&&roster.Name=="向导","online rename reflected without false join");
  roster.Absent(3,PresenceLeaveKind.Timeout);Check(roster.HasPending&&roster.Name==""&&roster.ExpireOne(22.99f)==null,"connection loss hidden under 20 seconds");
  Check(roster.Observe("向导改名",1,22.99f)==null&&!roster.HasPending&&roster.Name=="向导改名","same session reload and rename within grace makes no leave or rejoin");
  roster.Absent(23,PresenceLeaveKind.Timeout);roster.Absent(34,PresenceLeaveKind.Timeout);
  Check(roster.ExpireOne(42.99f)==null&&roster.ExpireOne(43)=="向导改名 断开了连接"&&roster.ExpireOne(44)==null,"actual timeout at twenty seconds, duplicate teardown cannot postpone or repeat notice");
  Check(roster.Observe("向导改名",1,45)=="向导改名 加入了游戏","confirmed departed player returning is a genuine join");
  roster.Absent(46,PresenceLeaveKind.AuthenticatedLeave);Check(roster.ExpireOne(65.99f)==null&&roster.ExpireOne(66)=="向导改名 退出了联机","authenticated remote leave is delayed and distinguished from network loss");
  roster.Observe("同名",10,70);roster.Absent(71,PresenceLeaveKind.Timeout);Check(roster.Observe("同名",11,72)=="同名 加入了游戏"&&roster.ExpireOne(90.9f)==null&&roster.ExpireOne(91)=="同名 断开了连接"&&roster.Name=="同名","different random identity is a genuinely new peer even with same nickname; old exit does not clear new peer");
  roster.Reset();roster.Observe("旧端",0,100);roster.Absent(101,PresenceLeaveKind.TransportFault);Check(roster.Observe("旧端",0,110)==null&&!roster.HasPending,"legacy protocol nickname compatibility suppresses brief reconnect");
  roster.Absent(111,PresenceLeaveKind.AuthenticatedLeave);Check(roster.Observe("新玩家",0,112)=="新玩家 加入了游戏"&&roster.ExpireOne(130)==null&&roster.ExpireOne(131)=="旧端 退出了联机","legacy different nickname is new; old explicit leave remains delayed");
  roster.Reset();roster.Observe("房主",22,140);Check(roster.Observe("房主",22,150)==null&&roster.Observe("房主",22,160)==null&&!roster.HasPending,"continuous authenticated packets while loading or switching scene create no fake presence change");
  roster.Absent(161,PresenceLeaveKind.Timeout);roster.Reset();Check(roster.ExpireOne(200)==null&&!roster.HasPending&&roster.Name=="","local manual close or different room silently resets old pending notices");
  Check(roster.Observe("",0,190)==null&&roster.Observe("无效",1,float.NaN)==null&&roster.ExpireOne(float.NaN)==null,"invalid nickname or clock does not create notice");
  var q=new PresenceNotices();q.Push("加入",0);q.Push("退出",.1f);
  Check(q.Current(.1f,out var alpha)=="加入"&&alpha==1,"first notice not overwritten");
  Check(q.Current(.2f,out _)=="加入"&&q.Current(4.2f,out _)=="退出","queued exit follows join");
  Check(q.Current(9,out alpha)==""&&alpha==0,"not permanent");
  q.Push("过期",10);Check(q.Current(26,out alpha)==""&&alpha==0,"stale notification hidden after extended menu");
  q.Push("旧房间",27);q.Clear();Check(q.Current(28,out alpha)==""&&alpha==0,"local room reset clears stale queued popups");
 }
}
