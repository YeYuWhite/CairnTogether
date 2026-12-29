using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using U=UnityEngine.Object;
[BepInPlugin("local.cairn.together","Cairn Together + Team Chat","0.6.8")]
public class Plugin:BasePlugin {
 public override void Load(){
 Lab.Init();Events.Install();Panel.Port=Config.Bind("LAN","PeerPort",27888,"Remote UDP port").Value; Panel.Ip=Config.Bind("LAN","PeerIP","127.0.0.1","Host LAN IPv4 on both devices; loopback for local test").Value;
 Panel.ChatName=Config.Bind("Chat","Nickname","","Chat display name, leave blank for default nickname").Value;
 AddComponent<Panel>(); Log.LogInfo("CT installed ESC multiplayer menu, automatic rope deployment, contextual gamepad, native rope visual sync");}
}
public partial class Panel:MonoBehaviour {
 public Panel(IntPtr p):base(p){}
 public static string Ip; public static int Port;
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int k);
 bool resized,shown=true,reported; int keys; float scan,next,last;
 Transform actor; UdpClient udp; IPEndPoint peer; Vector3 remote; string status="Offline";
 void StopLink(){ClearTravel();ResetChat();ClearWorld();ClearCoop();if(connected&&udp!=null&&peer!=null)try{SendControl(13);}catch{}connected=false;reconnecting=hadPeer=false;attemptStarted=0;peer=null;packets=0;ClearVisual();udp?.Dispose();udp=null;status="Offline";last=-100;}
 void OnDestroy(){Events.current=null;StopLink();ReleaseMenuArt();}
 void Update(){try{
 Events.current=this;TickChat();int now=0;
 if(Lab.role!=null&&!resized&&Time.realtimeSinceStartup>12){resized=true;Screen.SetResolution(960,540,false);Application.targetFrameRate=60;} if(Application.isFocused&&!chatHud.Input.Active)for(int i=0;i<10;i++)if(GetAsyncKeyState(i==9?112:i==8?113:i<5?117+i:109+i)<0)now|=1<<i;
 int edge=now & ~keys;keys=now;
 if((edge&512)!=0)action=8;if((edge&256)!=0)action=7;if((edge&32)!=0)action=5;if((edge&64)!=0)action=4; if((edge&1)!=0)shown=!shown;
 if((edge&8)!=0){overlay=!overlay;if(Camera.main)side=Camera.main.transform.right*1.35f;Debug.Log("CT overlay "+overlay);}
  if(!started&&Lab.role!=null){started=true;if(Environment.GetEnvironmentVariable("CT_MANUAL_ROOM")!="1")StartLink(Lab.role=="Host");} float t=Time.realtimeSinceStartup;
 if(t>=scan){scan=t+1; var c=U.FindObjectOfType<ClimbingV2PawnController>(); pawn=c;actor=c?((Component)c).transform:null;
 if(actor&&!reported){reported=true; Debug.Log("CT actor: "+actor.name);}}
 BindRig(t);CoopTick(t);NativeMenuTick(t); if(udp==null)return;
 try{Network(t);}catch(SocketException ex) when(ex.ErrorCode==10054||ex.ErrorCode==10035){} if(udp!=null){NetworkTimeout(t);WorldTick(t);} }catch(Exception e){StopLink();status=e.GetType().Name;{Events.Log("CT: "+e);}}}
 void OnGUI(){DrawChat();if(!shown)return;
 RoomUI();if(!movie&&!theirMovie)Preview();}}
