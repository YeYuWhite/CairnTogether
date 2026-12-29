using UnityEngine;
using System;
using System.Collections.Generic;
using HarmonyLib;
using U=UnityEngine.Object;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
static class Events {
 public static void Log(string msg){if(Lab.role!=null)System.IO.File.AppendAllText(System.IO.Path.Combine(Lab.dir,"coop.log"),DateTime.Now.ToString("T")+" "+msg+Environment.NewLine);else UnityEngine.Debug.Log(msg);} public static Panel current;
 public static void Install(){var h=new Harmony("local.cairn.coop"); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("OnOpened"),postfix:new HarmonyMethod(typeof(Events),nameof(PauseOpened))); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("OnClosed"),postfix:new HarmonyMethod(typeof(Events),nameof(PauseClosed))); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("Cancel_performed"),prefix:new HarmonyMethod(typeof(Events),nameof(PauseBack))); h.Patch(typeof(Cairn.UI.PauseMenu).GetMethod("PauseAction_performed"),prefix:new HarmonyMethod(typeof(Events),nameof(PauseBack)));
  h.Patch(typeof(Lifeline).GetMethod("AddPiton",new Type[]{typeof(Vector3),typeof(Quaternion),typeof(PitonExecutionQuality),typeof(int),typeof(InventoryItemStringId),typeof(ClimbingV2PawnController)}),postfix:new HarmonyMethod(typeof(Events),nameof(Added)));
 }
 public static void PauseOpened(Cairn.UI.PauseMenu __instance){if(current!=null)current.PauseOpened(__instance);} public static void PauseClosed(){if(current!=null)current.PauseClosed();} public static bool PauseBack()=>current==null||!current.NativeBack(); public static void Added(LogicalQuickdraw __result){if(current!=null&&__result&&__result.Piton)current.Observe(__result.Piton);}
}
public partial class Panel {
 ClimbingV2PawnController pawn;bool movie,theirMovie,theirCamp,camp;
 int action;string note="";float noteUntil,poll;uint peerCoopScene;TheGameBakers.Cairn.BivouacManager biv;
 public bool InRoom()=>udp!=null;
 sealed class Pin {public Vector3 pos;public Quaternion rot;public int id,hp,quality;public int stable;public int drop=12;public byte uid;public bool lowered;public Piton src;public GameObject obj,anchor;}
 List<Pin> mine=new(),other=new();byte pinSerial; byte NextPinId(){while(true){pinSerial=unchecked((byte)(pinSerial+1));if(pinSerial==0)continue;bool used=false;foreach(var p in mine)if(p.uid==pinSerial){used=true;break;}if(!used)return pinSerial;}}HashSet<int> borrowed=new();
 void ClearCoop(){ClearNativeRopes();if(ropeMat)U.Destroy(ropeMat);ropeMat=null;if(pinMaterial)U.Destroy(pinMaterial);pinMaterial=null;
 foreach(var p in mine)if(p.obj)U.Destroy(p.obj);foreach(var p in other){if(p.obj)U.Destroy(p.obj);if(p.anchor)U.Destroy(p.anchor);}
 pendingDrop=0;mine.Clear();other.Clear();tracked.Clear();pinSerial=0;theirMovie=theirCamp=false;peerCoopScene=0;note="";noteUntil=0;}
 List<Piton> tracked=new();
 [Hide]public void Observe(Piton p){if(!connected||!p||tracked.Exists(x=>x==p))return;tracked.Add(p);Events.Log("CT observed "+p.name+" id="+p.ItemId.Value+" prefab="+p.IsPartOfPrefab+" snap="+p.Snapped+" fall="+p.IsFalling);}
 void ScanGear(){if(!pawn||!pawn.harness||!pawn.harness.Lifeline)return;
  var list=pawn.harness.Lifeline.PlacedPitons;var live=new HashSet<int>();
  for(int i=0;i<list.Count&&i<64;i++){var p=list[i].Piton;if(p&&!p.IsPartOfPrefab)Observe(p);}
  tracked.RemoveAll(x=>!x||!x.gameObject.activeInHierarchy||x.Snapped);foreach(var p in tracked){if(borrowed.Contains(p.GetInstanceID())||!pawn.harness.Lifeline.PlacedPitonsContains(p))continue;
   live.Add(p.GetInstanceID());var tr=((Component)p).transform;var existing=mine.Find(x=>x.src==p);
   if(existing!=null){existing.stable=RopePolicy.Stability(existing.stable,(existing.pos-tr.position).sqrMagnitude);existing.pos=tr.position;existing.rot=tr.rotation;existing.hp=p.pitonHp;existing.quality=(int)p.executionQuality;if(existing.lowered)DrawRope(existing);continue;}
   if(mine.Count>=6){
    int far=0;for(int j=1;j<mine.Count;j++)if((mine[j].pos-actor.position).sqrMagnitude>(mine[far].pos-actor.position).sqrMagnitude)far=j;
    if((tr.position-actor.position).sqrMagnitude>=(mine[far].pos-actor.position).sqrMagnitude)continue;
    if(mine[far].obj)U.Destroy(mine[far].obj);mine.RemoveAt(far);
   }
   mine.Add(new Pin{uid=NextPinId(),src=p,pos=tr.position,rot=tr.rotation,id=p.ItemId.Value,hp=p.pitonHp,quality=(int)p.executionQuality});Events.Log("CT pin "+p.ItemId+" "+tr.position);}
  for(int i=mine.Count-1;i>=0;i--)if(!mine[i].src||!live.Contains(mine[i].src.GetInstanceID())){if(mine[i].obj)U.Destroy(mine[i].obj);mine.RemoveAt(i);}
 }
 const int DefaultDrop=RopePolicy.DefaultDrop,MaxDrop=RopePolicy.MaxDrop;
 Material ropeMat;
 [Hide]Vector3 Reach(Pin p){var v=p.pos; if(p.lowered)v.y=Math.Clamp(actor.position.y+1f,v.y-p.drop,v.y);return v;}
 [Hide]void DrawRope(Pin p){
  if(!p.lowered)return;if(p.obj){var oldLine=p.obj.GetComponent<LineRenderer>();if(oldLine){oldLine.SetPosition(0,p.pos);oldLine.SetPosition(1,p.pos+Vector3.down*p.drop);}return;}
  if(!ropeMat){var sh=Shader.Find("Sprites/Default")??Shader.Find("Universal Render Pipeline/Unlit");if(!sh)return;ropeMat=new Material(sh);}
  var root=p.obj=new GameObject("CT belay line");var line=root.AddComponent<LineRenderer>();
  line.sharedMaterial=ropeMat;line.useWorldSpace=true;line.positionCount=2;line.widthMultiplier=.033f;
  line.startColor=line.endColor=RoleColor(mine.Contains(p)?host:!host);line.numCapVertices=3;
  line.SetPosition(0,p.pos);line.SetPosition(1,p.pos+Vector3.down*p.drop);Events.Log("CT lowered "+p.pos);
 }
 bool SameCoopScene()=>peerCoopScene==0||peerCoopScene==SceneKey();
 bool CanCoop()=>actor&&pawn&&ready&&connected&&linked&&!pauseMenu&&!movie&&!theirMovie&&!camp&&!theirCamp&&Time.realtimeSinceStartup-last<2&&SameCoopScene();
 float RopeLimit()=>pawn&&pawn.harness?pawn.harness.GetMaximumSecuringRopeDistance():0;
 void RopeNote(string value){note=value;noteUntil=Time.realtimeSinceStartup+4;}
 [Hide]void Lower(Pin pin,int length,bool manual){
  if(length<2)return;
  if(!pin.lowered||length>pin.drop){pin.drop=length;pin.lowered=true;DrawRope(pin);Events.Log("CT drop length="+pin.drop+" manual="+manual);}
  if(manual)RopeNote("已放绳 "+pin.drop+" 米");
 }
 [Hide]bool Settled(Pin x)=>!x.src.Snapped&&(!x.src.IsFalling||x.stable>=3);
 float pendingDrop;
 void AutoDeploy(){
  if(!CanCoop())return;
  if(pendingDrop>Time.realtimeSinceStartup)Deploy(false);
  float limit=RopeLimit();
  foreach(var pin in mine){
   if(pin.id!=3||!pin.src||!Settled(pin))continue;
   var delta=pin.pos-remote;
   if(!RopePolicy.AutoCandidate(delta.y,delta.x*delta.x+delta.z*delta.z))continue;
   Lower(pin,RopePolicy.Length(delta.y,limit),false);
  }
 }
 [Hide]Pin FindOwnPin(bool includeSettling=false){
  if(!actor)return null;Pin best=null;float dist=3;
  foreach(var x in mine){float d=Vector3.Distance(x.pos,actor.position);if(x.id==3&&x.src&&(includeSettling||Settled(x))&&d<dist){best=x;dist=d;}}
  return best;
 }
 void Deploy(bool request=true){
  if(!CanCoop())return;
  Pin best=FindOwnPin();
  if(best==null){if(request){pendingDrop=Time.realtimeSinceStartup+2;RopeNote("等待附近的普通岩钉固定");}return;}
  pendingDrop=0;
  int length=RopePolicy.Length(best.pos.y-remote.y,RopeLimit());
  if(length==0){RopeNote("当前安全绳不可用");return;}
  Lower(best,length,true);
 }
 [Hide]Pin FindClipTarget(){
  if(!actor)return null;Pin best=null;float dist=1.65f;var chest=actor.position+Vector3.up;
  foreach(var x in other){if(x.id!=3)continue;var d=Vector3.Distance(Reach(x),chest);
   if(d<dist&&(!x.lowered||chest.y>=x.pos.y-x.drop-.5f)){best=x;dist=d;}}
  return best;
 }
 bool CanClipNearby()=>other.Exists(x=>HasRope(x)&&x.lowered&&x.pos.y>actor.position.y)||FindClipTarget()!=null;
 void Clip(){if(!CanCoop())return;
  foreach(var attached in other)if(HasRope(attached)&&attached.lowered&&attached.pos.y>actor.position.y){Ascend();return;}
  var best=FindClipTarget();
  if(best==null){RopeNote("请靠近队友的绳索");return;}
  if(!pawn.harness||!pawn.harness.Lifeline||pawn.harness.Lifeline.securingRope==null){RopeNote("请先进入攀爬状态");return;}
  var line=pawn.harness.Lifeline;
  if(HasRope(best)){Ascend();return;}
  if(best.src){TryAttach(best);return;}
  if(mine.Exists(y=>(y.pos-best.pos).sqrMagnitude<.04f))return;
  var q=line.AddPiton(best.pos,best.rot,(PitonExecutionQuality)best.quality,best.hp,new InventoryItemStringId(best.id),pawn);
  if(!q||!q.Piton){RopeNote("岩钉暂不可用");return;}
  best.src=q.Piton;borrowed.Add(best.src.GetInstanceID());best.src.canBePickedUp=false;
  Events.Log("CT clip vertical="+(best.pos.y-actor.position.y-1f)+" reach="+Vector3.Distance(Reach(best),actor.position+Vector3.up));TryAttach(best);
 }
 void Ascend(){bool ok=pawn.CanAscendRope()&&pawn.InputRequestAscendRope();RopeNote(ok?"开始上升":"请先使用原版悬挂操作，再尝试上升");Events.Log("CT ascend="+ok);}
 void Rest(){if(!CanCoop()||!other.Exists(HasRope))return;
  bool ok=(pawn.CanWallHangIdle()||pawn.CanVoidHangIdle())&&pawn.InputRequestHangIdle();RopeNote(ok?"悬挂中":"请使用原版悬挂操作");Events.Log("CT hang="+ok);} [Hide]void TryAttach(Pin x){var line=pawn.harness.Lifeline;
  if(!line.AttachedPitonsContains(x.src)&&!x.src.RopeAttached&&x.src.Quickdraw&&!x.src.Quickdraw.RopeAttached)line.AttachToPiton(x.src,pawn,true);
  RopeNote(HasRope(x)?"已连接安全绳":"岩钉已创建，安全绳尚未连接");Events.Log("CT rope test "+note+" attached="+line.AttachedPitonsContains(x.src)+" quickdraw="+(x.src.Quickdraw&&x.src.Quickdraw.RopeAttached));}
 [Hide]bool HasRope(Pin x)=>x.src&&(x.src.RopeAttached||(x.src.Quickdraw&&x.src.Quickdraw.RopeAttached));
 [Hide]void WriteCoop(byte[] b){b[700]=(byte)((movie?1:0)|(camp?2:0));b.AsSpan(701,8).Clear();if(actor)BitConverter.TryWriteBytes(b.AsSpan(701,4),SceneKey());
  b[709]=(byte)mine.Count;int j=710;foreach(var p in mine){var v=p.pos;var r=p.rot;
   Buffer.BlockCopy(new float[]{v.x,v.y,v.z,r.x,r.y,r.z,r.w},0,b,j,28);BitConverter.TryWriteBytes(b.AsSpan(j+28),p.id);b[j+32]=(byte)Math.Clamp(p.hp,0,100);b[j+33]=(byte)p.quality;b[j+34]=(byte)(p.lowered?Math.Clamp(p.drop,2,MaxDrop):0);b[j+35]=p.uid;j+=36;}}
 [Hide]void ReadCoop(byte[] b){theirMovie=(b[700]&1)!=0;theirCamp=(b[700]&2)!=0;peerCoopScene=BitConverter.ToUInt32(b,701);
  if(b[709]>6)return;int n=0;
  for(int i=0;i<b[709];i++){int j=710+i*36;float F(int k)=>BitConverter.ToSingle(b,j+k*4);var v=new Vector3(F(0),F(1),F(2));var r=new Quaternion(F(3),F(4),F(5),F(6));
   if(!(v.sqrMagnitude<1e10f)||!(Math.Abs(Quaternion.Dot(r,r)-1)<.01f)||b[j+33]>2||b[j+34]>MaxDrop)continue;
   byte uid=b[j+35];if(uid==0)continue;var p=other.Find(x=>x.uid==uid);if(p==null){p=new Pin{uid=uid,pos=v,rot=r,id=BitConverter.ToInt32(b,j+28),hp=b[j+32],quality=b[j+33]};other.Add(p);Events.Log("CT received pin "+v);}
   int index=other.IndexOf(p);if(index<n)continue;other[index]=other[n];other[n++]=p;p.pos=v;p.rot=r;p.hp=b[j+32];p.quality=b[j+33];p.lowered=b[j+34]>=2;p.drop=p.lowered?b[j+34]:DefaultDrop;
   if(actor&&!movie&&!theirMovie&&!camp&&!theirCamp&&SameCoopScene()&&(v-actor.position).sqrMagnitude<2500){DrawAnchor(p);DrawRope(p);}
  }while(other.Count>n){var p=other[other.Count-1];if(p.obj)U.Destroy(p.obj);if(p.anchor)U.Destroy(p.anchor);other.RemoveAt(other.Count-1);}
 }
 void CoopTick(float t){
#if CT_TEST
  TestAnchor();
#endif
if(t>poll){poll=t+.25f;var cg=Cutscene.CurrentCutsceneIsPlayingOutsideBivouac;if(cg!=movie)Events.Log("CT CG "+cg);movie=cg;
  if(!biv)biv=U.FindObjectOfType<TheGameBakers.Cairn.BivouacManager>();camp=biv&&biv.IsInBivouac;
  if(connected&&actor&&!movie&&!camp){ScanGear();AutoDeploy();}
  foreach(var list in new[]{mine,other})foreach(var x in list)if(x.obj)x.obj.SetActive(actor&&linked&&!movie&&!theirMovie&&!camp&&!theirCamp&&x.lowered&&(!other.Contains(x)||(SameCoopScene()&&!HasRope(x))));}
   foreach(var x in other)if(x.anchor)x.anchor.SetActive(actor&&linked&&!movie&&!theirMovie&&!camp&&!theirCamp&&SameCoopScene()&&!x.src);PollGamepad();var a=action;action=0;switch(a){case 1:StartLink(true);break;case 2:StartLink(false);break;case 3:StopLink();break;case 4:Deploy();break;case 5:Clip();break;case 6:RequestWorld();break;case 7:RequestWorld();break;case 8:Rest();break;}
 }
 [Hide]void DrawAnchor(Pin p){
  if(p.anchor){p.anchor.transform.SetPositionAndRotation(p.pos,p.rot);return;}if(p.src||p.id!=3)return;
  var root=p.anchor=new GameObject("CT remote pin visual");root.transform.SetPositionAndRotation(p.pos,p.rot);
  // Renderer-only: do not create or consume any gameplay item until F3.
  try{
   Piton template=null;foreach(var x in mine)if(x.src&&x.id==p.id){template=x.src;break;}
   if(template){
    var tr=((Component)template).transform;int count=0;
    foreach(var mf in tr.GetComponentsInChildren<MeshFilter>(false)){
     if(!mf||!mf.sharedMesh)continue;var mr=mf.GetComponent<MeshRenderer>();if(!mr||!mr.enabled)continue;
     var obj=new GameObject("CT pin mesh");obj.transform.SetParent(root.transform,false);
     obj.transform.localPosition=tr.InverseTransformPoint(mf.transform.position);
     obj.transform.localRotation=Quaternion.Inverse(tr.rotation)*mf.transform.rotation;
     obj.transform.localScale=mf.transform.lossyScale;
     obj.AddComponent<MeshFilter>().sharedMesh=mf.sharedMesh;obj.AddComponent<MeshRenderer>().sharedMaterials=mr.sharedMaterials;count++;
    }
    if(count>0)return;
   }
   var marker=GameObject.CreatePrimitive(PrimitiveType.Capsule);
   marker.transform.SetParent(root.transform,false);marker.transform.localScale=new Vector3(.075f,.13f,.075f);
   var col=marker.GetComponent<Collider>();if(col){col.enabled=false;U.Destroy(col);}
   if(!pinMaterial){var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Sprites/Default");if(shader){pinMaterial=new Material(shader);pinMaterial.color=RoleColor(!host);}}
   if(pinMaterial)marker.GetComponent<Renderer>().sharedMaterial=pinMaterial;
  }catch(Exception e){Events.Log("CT anchor visual "+e.Message);}
 }
 Material pinMaterial;

 void RoomUI(){
  if(!actor||!linked||movie||theirMovie||camp||theirCamp||pauseMenu||!SameCoopScene()||!Camera.main)return;
  var skin=GUI.skin;var oldFont=skin.font;var tint=GUI.color;
  try{
   if(!cnFont)cnFont=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",16);if(cnFont)skin.font=cnFont;GUI.color=RoleColor(!host);
   foreach(var p in other){if(p.id!=3)continue;var pt=Camera.main.WorldToScreenPoint(Reach(p));float d=Vector3.Distance(Reach(p),actor.position+Vector3.up);
    if(pt.z>.1f&&pt.z<40){bool attached=HasRope(p);string hint=attached?"已挂绳":p.lowered?"队友垂绳":"队友岩钉";
     if(d<1.65f||attached)hint+="\n"+(attached?"上升":"挂绳")+"：方向键上 / F3"; else if(d<6)hint+="\n靠近后挂绳";
     GUI.Box(new Rect(pt.x-112,Screen.height-pt.y-25,224,d<6||attached?51:26),hint);
    }}
   if(CanCoop()&&mine.Exists(p=>p.id==3&&!p.lowered&&Vector3.Distance(p.pos,actor.position)<3)){GUI.color=RoleColor(host);GUI.Box(new Rect(Screen.width/2f-180,Screen.height-62,360,29),"补放绳：方向键下 / F4");}
   if(Time.realtimeSinceStartup<noteUntil&&!string.IsNullOrEmpty(note)){GUI.color=Color.white;GUI.Box(new Rect(Screen.width/2f-210,Screen.height-105,420,32),note);}
  }finally{skin.font=oldFont;GUI.color=tint;}
 }
 Font cnFont;
 static string Zh(string v)=>v switch {"Offline"=>"离线","Hosting"=>"等待队友","Joining"=>"正在加入","Linked pose"=>"已经联机","Peer loading"=>"队友加载中","Private IPv4 only"=>"仅支持内网 IPv4","Room code required"=>"需要房间口令","Invalid port"=>"端口无效","Address resolution failed"=>"域名解析失败","Invalid IPv4 address"=>"未找到 IPv4 地址","Need your standard piton within 3m"=>"靠近自己的普通岩钉","Rope lowered 12m"=>"已放绳 12 米","Move closer to the hanging rope"=>"靠近垂绳","Start climbing before clipping"=>"需要进入攀爬状态","Anchor unavailable"=>"岩钉不可用","Ascending"=>"开始上升","Hold Shift to hang; use native ascent controls"=>"按 Shift 抓绳后尝试 F3","Hanging"=>"悬挂中","Hold Shift to hang"=>"按 Shift 悬挂","Rope linked"=>"已连接安全绳","Anchor only - no rope"=>"岩钉已创建，绳索未连接",_=>v};
}
