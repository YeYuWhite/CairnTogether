using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using U=UnityEngine.Object;
[BepInPlugin("local.cairn.together","Cairn Together + Team Chat","0.8.0")]
public class Plugin:BasePlugin {
 public override void Load(){
 Events.Install();Panel.Port=Config.Bind("LAN","PeerPort",27888,"Remote UDP port").Value; Panel.Ip=Config.Bind("LAN","PeerIP","127.0.0.1","Host LAN IPv4 on both devices; loopback for local test").Value;
 Panel.NameEntry=Config.Bind("Chat","Nickname","","Chat display name, leave blank for default nickname");Panel.ChatName=Panel.NameEntry.Value;
 Panel.AutoAcceptRescue=Config.Bind("Rescue","AutoAcceptRescue",true,"Automatically accept an explicit rescue offer from the connected partner while in range; F4 cancels.").Value;
 AddComponent<Panel>(); Log.LogInfo("CT installed ESC multiplayer menu, partner tether, contextual gamepad, native rope visual sync");}
}
public partial class Panel:MonoBehaviour {
 public Panel(IntPtr p):base(p){}
 public static string Ip; public static int Port;
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int k);
 bool reported; int keys; readonly RopeButtons keyboardRopeButtons=new RopeButtons(); float scan,next,last;
 Transform actor; UdpClient udp; IPEndPoint peer; Vector3 remote; string status="Offline";
 void StopLink(bool safeLocalRelease=true,bool preserveSharedHistory=false,bool preservePresence=false){UndoGrip();if(safeLocalRelease&&receiver.Active&&actor&&pawn&&ready&&receiverScene==SceneKey()&&!movie&&!camp){tow.Stop(peerRequest);ReleaseSupport();}ClearTravel();ResetChat();if(preservePresence){if(presence.Name.Length!=0)MarkPeerAbsent(Time.realtimeSinceStartup,PresenceLeaveKind.TransportFault);}else ResetPresence();ClearWorld();ClearCoop(safeLocalRelease,preserveSharedHistory);if(!preservePresence&&connected&&udp!=null&&peer!=null)try{LinkWire.SendDeparture(nonce,ticket,roomKey,frame=>udp.Send(frame,frame.Length,peer));}catch{}connected=false;reconnecting=hadPeer=false;attemptStarted=0;peer=null;packets=0;ClearVisual();udp?.Dispose();udp=null;status="Offline";last=-100;}
 void OnDestroy(){Events.current=null;StopLink(false);ReleaseMenuArt();ReleaseRescueCueArt();}
 void Update(){try{UndoGrip();
 Events.current=this;TickChat();int now=0;
 // Only the three documented co-op shortcuts; never poll unrelated keys.
 if(Application.isFocused&&!chatHud.Input.Active){if(GetAsyncKeyState(113)<0)now|=256; if(GetAsyncKeyState(114)<0)now|=32; if(GetAsyncKeyState(115)<0)now|=64;}
 int edge=now & ~keys;keys=now;
 if((edge&256)!=0)action=7;
 int ropeCommand=keyboardRopeButtons.Poll(Application.isFocused&&!chatHud.Input.Active&&CanCoop(),(now&32)!=0,(now&64)!=0,NearPartner(),tow.Following||tow.Leading||offeringUntil>Time.realtimeSinceStartup);
 if(ropeCommand!=0)action=ropeCommand;
  float t=Time.realtimeSinceStartup;
 if(t>=scan){scan=t+1; var c=U.FindObjectOfType<ClimbingV2PawnController>(); pawn=c;actor=c?((Component)c).transform:null;
 if(actor&&!reported){reported=true; Debug.Log("CT actor: "+actor.name);}}
 BindRig(t);CoopTick(t);NativeMenuTick(t); if(udp==null){TickPresence(t);return;}
 try{Network(t);}catch(SocketException ex) when(ex.ErrorCode==10054||ex.ErrorCode==10035){} if(udp!=null){NetworkTimeout(t);WorldTick(t);}TickPresence(t); }catch(Exception e){MarkPeerAbsent(Time.realtimeSinceStartup,PresenceLeaveKind.TransportFault);StopLink(true,false,true);status=e.GetType().Name;{Events.Log("CT: "+e);}}}
 void OnGUI(){DrawChat();
 RoomUI();if(!movie&&!theirMovie)Preview();}}
