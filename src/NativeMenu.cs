using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events; using UnityEngine.EventSystems; using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using U=UnityEngine.Object;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
public partial class Panel {
 Cairn.UI.PauseMenu pauseMenu;
 Button nativeEntry;GameObject nativePanel;TMP_Text nativeStatus,nativeBadge,nativeDetails;
 TMP_FontAsset nativeFont;Material nativeFontMaterial;Sprite glassSprite;Texture2D glassTexture;
 TMP_InputField ipInput,portInput,nameInput;string inputError="";
 bool confirmLeave;int setupMode;float nextNativeUpdate;RoomPhase shownPhase;
 RectTransform quitGroup;bool quitShifted; readonly List<Button> focusButtons=new(); readonly List<GameObject> focusMarkers=new();
 Color Ink=>new Color(.97f,.96f,.93f,1);
 Color Secondary=>new Color(.76f,.80f,.78f,1);
 Color Glass=>new Color(.10f,.15f,.15f,.78f);
 Color Separator=>new Color(.78f,.85f,.85f,.15f);
 [Hide]RoomPhase Phase()=>RoomFlow.Phase(udp!=null,host,connected,reconnecting,confirmLeave,setupMode,status!="Offline"&&udp==null);
 public void PauseOpened(Cairn.UI.PauseMenu p){
  try{
   pauseMenu=p;if(!p)return;
   if(nativeEntry){var old=nativeEntry.GetComponentInChildren<TMP_Text>(true);if(old)old.text="联机";return;}
   quitShifted=false;Button settings=null;foreach(var b in p.GetComponentsInChildren<Button>(true)){if(b&&b.name=="Settings"){settings=b;break;}}
   if(!settings)return;
   var label=settings.GetComponentInChildren<TMP_Text>(true);if(!label)return;nativeFont=label.font;nativeFontMaterial=label.fontSharedMaterial;
   var clone=U.Instantiate(settings.gameObject,settings.transform.parent,false);clone.name="CT_Multiplayer";clone.transform.SetSiblingIndex(settings.transform.GetSiblingIndex()+1);
   nativeEntry=clone.GetComponent<Button>();nativeEntry.onClick=new Button.ButtonClickedEvent();nativeEntry.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(new Action(OpenNativePanel)));
   var text=clone.GetComponentInChildren<TMP_Text>(true);if(text)text.text="联机";
   var rt=clone.transform.TryCast<RectTransform>();var source=settings.transform.TryCast<RectTransform>();if(rt&&source)rt.anchoredPosition=source.anchoredPosition+Vector2.down*60;
   foreach(var b in p.GetComponentsInChildren<Button>(true))if(b&&b.name=="QuitGame"){quitGroup=b.transform.parent.TryCast<RectTransform>();break;}
   if(quitGroup&&!quitShifted){quitGroup.anchoredPosition+=Vector2.down*52;quitShifted=true;}
   clone.SetActive(true);Events.Log("CT native ESC entry created");
  }catch(Exception e){Events.Log("CT native menu setup "+e);if(nativeEntry){U.Destroy(nativeEntry.gameObject);nativeEntry=null;}}
 }
 public void PauseClosed(){CloseNativePanel();pauseMenu=null;setupMode=0;confirmLeave=false;}
 public bool NativeBack(){
  if(!nativePanel)return false;
  if(confirmLeave){confirmLeave=false;BuildNativePanel();return true;}
  if(udp==null&&status!="Offline"){status="Offline";setupMode=host?1:2;BuildNativePanel();return true;}
  if(udp==null&&setupMode!=0){setupMode=0;inputError="";BuildNativePanel();return true;}
  CloseNativePanel();if(nativeEntry)nativeEntry.Select();return true;
 }
 void OpenNativePanel(){try{if(nativePanel){CloseNativePanel();return;}setupMode=0;confirmLeave=false;inputError="";BuildNativePanel();}catch(Exception e){Events.Log("CT native panel "+e);CloseNativePanel();}}
 void CloseNativePanel(){if(nativePanel){nativePanel.SetActive(false);U.Destroy(nativePanel);}nativePanel=null;ipInput=portInput=nameInput=null;nativeStatus=nativeBadge=nativeDetails=null;focusButtons.Clear();focusMarkers.Clear();if(nativeEntry){var label=nativeEntry.GetComponentInChildren<TMP_Text>(true);if(label)label.color=Ink;}}
 void ReleaseMenuArt(){if(glassSprite)U.Destroy(glassSprite);if(glassTexture)U.Destroy(glassTexture);glassSprite=null;glassTexture=null;}
 Sprite GlassSprite(){
  if(glassSprite)return glassSprite;
  const int n=24;glassTexture=new Texture2D(n,n,TextureFormat.RGBA32,false);glassTexture.filterMode=FilterMode.Bilinear;
  var pixels=new Il2CppStructArray<Color>(n*n);
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){float edge=n-1-2*Math.Abs(y-(n-1)*.5f);float alpha=Math.Clamp(edge-x+.5f,0f,1f);pixels[y*n+x]=new Color(1,1,1,alpha);}
  glassTexture.SetPixels(pixels);glassTexture.Apply(false,true);
  glassSprite=Sprite.Create(glassTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,Vector4.zero,false);return glassSprite;
 }
 [Hide]GameObject UiNode(string name,Transform parent,Vector2 min,Vector2 max){var o=new GameObject(name,Il2CppType.Of<RectTransform>());o.transform.SetParent(parent,false);var rt=o.transform.TryCast<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;return o;}
 [Hide]Image Surface(GameObject o,Color color,bool rounded=false,bool hit=false){var img=o.AddComponent<Image>();img.color=color;img.raycastTarget=hit;return img;}
 [Hide]TMP_Text NativeText(Transform parent,string name,string content,float size,Vector2 min,Vector2 max,bool center=false,Color? color=null){
  var t=UiNode(name,parent,min,max).AddComponent<TextMeshProUGUI>();t.font=nativeFont;if(nativeFontMaterial)t.fontSharedMaterial=nativeFontMaterial;
  t.text=content;t.fontSize=size;t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.Left;t.color=color??Ink;t.raycastTarget=false;return t;
 }
 [Hide]Transform Card(Transform parent,string name,float bottom,float top){
  // Native pause menu already blurs the world. The form group is only layout, never a card.
  return UiNode(name,parent,new Vector2(.035f,bottom),new Vector2(.965f,top)).transform;
 }
 [Hide]void Divider(Transform p,float y){Surface(UiNode("Line",p,new Vector2(.03f,y),new Vector2(.97f,y+.005f)),Separator,false);}
 [Hide]Button NativeButton(Transform parent,string name,string label,Vector2 min,Vector2 max,Action onClick,Color color,bool primary=false){
  var o=UiNode(name,parent,min,max);Surface(o,new Color(1,1,1,.005f),false,true);
  var title=NativeText(o.transform,"Label",label,primary?34:29,new Vector2(.075f,0),new Vector2(.98f,1),false,Ink);
  if(primary)title.fontStyle=FontStyles.Bold;
  var marker=UiNode("Focus",o.transform,new Vector2(.005f,.32f),new Vector2(.049f,.68f));var mi=marker.AddComponent<Image>();mi.sprite=GlassSprite();mi.color=Ink;mi.raycastTarget=false;marker.SetActive(false);
  var button=o.AddComponent<Button>();button.targetGraphic=title;
  var c=button.colors;c.normalColor=primary?Color.white:new Color(.83f,.85f,.84f,1);c.highlightedColor=Color.white;c.selectedColor=Color.white;c.pressedColor=new Color(.65f,.73f,.70f,1);button.colors=c;
  focusButtons.Add(button);focusMarkers.Add(marker);
  button.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));return button;
 }
 [Hide]Button ChoiceCard(Transform parent,string name,string label,string desc,bool asHost,float y,Action onClick){
  var o=UiNode(name,parent,new Vector2(.035f,y),new Vector2(.965f,y+.19f));Surface(o,new Color(1,1,1,.005f),false,true);
  var title=NativeText(o.transform,"Title",label,38,new Vector2(.075f,.52f),new Vector2(.98f,.95f));title.fontStyle=FontStyles.Bold;
  NativeText(o.transform,"Desc",desc,24,new Vector2(.075f,.12f),new Vector2(.98f,.51f),false,Secondary);
  var marker=UiNode("Focus",o.transform,new Vector2(.005f,.59f),new Vector2(.05f,.82f));var mi=marker.AddComponent<Image>();mi.sprite=GlassSprite();mi.color=Ink;mi.raycastTarget=false;marker.SetActive(false);
  var b=o.AddComponent<Button>();b.targetGraphic=title;var c=b.colors;c.normalColor=new Color(.86f,.88f,.87f,1);c.highlightedColor=c.selectedColor=Color.white;c.pressedColor=new Color(.65f,.75f,.75f,1);b.colors=c;
  focusButtons.Add(b);focusMarkers.Add(marker);
  b.onClick.AddListener(DelegateSupport.ConvertDelegate<UnityAction>(onClick));return b;
 }

 [Hide]TMP_InputField NativeInput(Transform parent,string name,string value,float y){
  var go=UiNode(name,parent,new Vector2(.30f,y),new Vector2(.94f,y+.22f));go.SetActive(false);
  var img=Surface(go,new Color(.05f,.09f,.09f,.38f),false,true);var field=go.AddComponent<TMP_InputField>();field.targetGraphic=img;
  var viewport=UiNode("Text Area",go.transform,new Vector2(.04f,0),new Vector2(.96f,1));viewport.AddComponent<RectMask2D>();
  var t=NativeText(viewport.transform,"Value",value,28,Vector2.zero,Vector2.one);t.raycastTarget=true;field.textViewport=viewport.transform.TryCast<RectTransform>();field.textComponent=t;field.contentType=TMP_InputField.ContentType.Standard;field.richText=false;t.richText=false;field.text=value;go.SetActive(true);return field;
 }
 void ChooseMode(int mode){setupMode=mode;inputError="";status="Offline";BuildNativePanel();}
 void PreserveInputs(){if(portInput&&int.TryParse(portInput.text,out var p)&&p>=1&&p<=65535)Port=p;if(ipInput)Ip=ipInput.text.Trim();if(nameInput)SaveNickname();}
 void SaveNickname(){if(!nameInput)return;ChatName=CleanName(nameInput.text);if(NameEntry!=null)NameEntry.Value=ChatName;nameInput.text=LocalName();inputError="联机名字已保存";}
 void NativeConnect(bool asHost){
  if(portInput&&(!int.TryParse(portInput.text,out var p)||p<1||p>65535)){inputError="端口范围：1–65535";return;}
  PreserveInputs();
  if(!asHost&&(string.IsNullOrWhiteSpace(Ip)||Ip.Length>253||Ip.Contains("://")||Ip.Contains(":")||Ip.Contains("/"))){inputError="请输入域名或 IPv4，不带端口";return;}
  inputError="";action=asHost?1:2;
 }
 void AskLeave(){confirmLeave=true;BuildNativePanel();}
 void DoLeave(){confirmLeave=false;setupMode=0;action=3;}
 string ErrorText()=>status switch {"Port in use"=>"端口已被使用，请更换端口。","Address resolution failed"=>"无法解析域名，请检查输入。","Invalid IPv4 address"=>"未找到有效 IPv4。","Connection timeout"=>"连接超时，请核对 IP、端口与双方模组版本。","Host closed room"=>"房间已关闭。","Version mismatch"=>"双方联机模组版本不一致，请安装相同版本。",_=>"连接未建立，请检查网络和房间资料。"};
 [Hide]string Head(RoomPhase f)=>f switch {RoomPhase.Home=>"联机",RoomPhase.Create=>"创建房间",RoomPhase.Join=>"加入房间",RoomPhase.HostWaiting=>"联机房间",RoomPhase.HostOnline=>"联机房间",RoomPhase.GuestConnecting=>"连接房间",RoomPhase.GuestOnline=>"联机房间",RoomPhase.Reconnecting=>"正在重连",RoomPhase.Error=>"无法连接",RoomPhase.ConfirmLeave=>host?"关闭房间？":"断开连接？",_=>"联机"};
 [Hide]string Caption(RoomPhase f)=>f switch {RoomPhase.Home=>"一起攀登，各自探索。",RoomPhase.Create=>"本机开房，邀请一位队友。",RoomPhase.Join=>"输入房间的 IP 或域名。",RoomPhase.HostWaiting=>"房间已启动，等待一位队友。",RoomPhase.HostOnline=>"你负责世界时间与天气。",RoomPhase.GuestConnecting=>"正在连接队友",RoomPhase.GuestOnline=>"世界状态自动同步。",RoomPhase.Reconnecting=>"连接中断，正在尝试恢复。",RoomPhase.Error=>ErrorText(),RoomPhase.ConfirmLeave=>host?"队友也将离开联机房间。":"你的本地游戏会继续运行。",_=>""};
 void BuildNativePanel(){
  if(!pauseMenu||!nativeFont)return;string nicknameDraft=nameInput?nameInput.text:null;CloseNativePanel();shownPhase=Phase();
  // Right-side content sits directly on the native blurred pause scene, not a second opaque window.
  nativePanel=UiNode("CT_Multiplayer_Submenu",pauseMenu.transform,new Vector2(.40f,.13f),new Vector2(.94f,.90f));nativePanel.transform.SetAsLastSibling();
  var root=nativePanel.transform;var f=shownPhase;
  var accent=f==RoomPhase.Create||f==RoomPhase.HostWaiting||f==RoomPhase.HostOnline?RoleColor(true):f==RoomPhase.Join||f==RoomPhase.GuestOnline||f==RoomPhase.GuestConnecting?RoleColor(false):Ink;
  var head=NativeText(root,"Title",Head(f),46,new Vector2(.04f,.86f),new Vector2(.95f,1),false,Ink);head.fontStyle=FontStyles.Bold;Surface(UiNode("Header line",root,new Vector2(.04f,.855f),new Vector2(.85f,.858f)),new Color(.88f,.89f,.86f,.48f),false);
  nativeStatus=NativeText(root,"Subtitle",Caption(f),27,new Vector2(.04f,.76f),new Vector2(.96f,.86f),false,Secondary);
  Button primary=null;var plain=new Color(.15f,.23f,.23f,.82f);var backMin=new Vector2(.035f,.005f);var backMax=new Vector2(.33f,.09f);
  if(f==RoomPhase.Home){
   primary=ChoiceCard(root,"HostChoice","创建房间","邀请队友一起攀登",true,.45f,()=>ChooseMode(1));
   ChoiceCard(root,"GuestChoice","加入房间","使用 IP 和端口加入",false,.22f,()=>ChooseMode(2));
  }else if(f==RoomPhase.Create||f==RoomPhase.Join){
   bool asHost=f==RoomPhase.Create;var group=Card(root,"Fields",.29f,.72f);
   NativeText(group,"AddressLabel",asHost?"连接方式":"房间 IP",26,new Vector2(.05f,.71f),new Vector2(.29f,.98f));
   if(asHost)NativeButton(group,"BindMode",BindLan?"局域网":"本机 / FRP",new Vector2(.30f,.73f),new Vector2(.94f,.95f),()=>{PreserveInputs();BindLan=!BindLan;BuildNativePanel();},plain);
   else ipInput=NativeInput(group,"AddressInput",Ip,.73f);
   Divider(group,.66f);
   NativeText(group,"PortLabel",asHost?"本机端口":"远程端口",26,new Vector2(.05f,.38f),new Vector2(.29f,.64f));
   portInput=NativeInput(group,"PortInput",Port.ToString(),.40f);Divider(group,.33f);
   NativeText(group,"NicknameLabel","联机名字",26,new Vector2(.05f,.05f),new Vector2(.29f,.31f));nameInput=NativeInput(group,"Nickname",nicknameDraft??LocalName(),.07f);nameInput.characterLimit=16;
   if(asHost)NativeText(root,"Hint","请仅在可信网络中联机。",24,new Vector2(.04f,.19f),new Vector2(.95f,.28f),false,Secondary);
   primary=NativeButton(root,asHost?"HostStart":"GuestStart",asHost?"启动房间":"连接房间",new Vector2(.40f,.005f),new Vector2(.965f,.09f),()=>NativeConnect(asHost),RoleColor(asHost),true);
  }else if(f==RoomPhase.HostWaiting||f==RoomPhase.HostOnline||f==RoomPhase.GuestOnline){
   var group=Card(root,"Summary",.31f,.71f);
   NativeText(group,"Connection",host?"本机端口":"房间 IP",26,new Vector2(.05f,.71f),new Vector2(.34f,.95f),false,Secondary);
   NativeText(group,"Endpoint",(host?"":Ip+":")+Port,30,new Vector2(.36f,.71f),new Vector2(.96f,.95f));Divider(group,.66f);
   NativeText(group,"People", "队友",26,new Vector2(.05f,.38f),new Vector2(.34f,.63f),false,Secondary);
   nativeBadge=NativeText(group,"PartyCount",connected?"2 / 2 · 已连接":"1 / 2 · 等待队友",30,new Vector2(.36f,.38f),new Vector2(.96f,.63f),false,connected?new Color(.66f,.94f,.75f):RoleColor(host));
   Divider(group,.33f);NativeText(group,"TimeLabel","世界时间",26,new Vector2(.05f,.05f),new Vector2(.34f,.30f),false,Secondary);
   nativeDetails=NativeText(group,"World",WorldLabel(),26,new Vector2(.36f,.05f),new Vector2(.96f,.30f));
   var names=Card(root,"NameSettings",.188f,.31f);
   NativeText(names,"NicknameLabel","联机名字",24,new Vector2(.05f,.28f),new Vector2(.29f,.92f));
   nameInput=NativeInput(names,"Nickname",nicknameDraft??LocalName(),.37f);nameInput.characterLimit=16;
   var nr=nameInput.transform.TryCast<RectTransform>();if(nr){nr.anchorMin=new Vector2(.30f,.24f);nr.anchorMax=new Vector2(.72f,.90f);}
   NativeButton(names,"SaveNickname","保存",new Vector2(.73f,.24f),new Vector2(.98f,.90f),SaveNickname,plain);
   if(f==RoomPhase.HostOnline||f==RoomPhase.GuestOnline)
    NativeButton(root,"Teleport","传送到队友处",new Vector2(.035f,.095f),new Vector2(host?.965f:.51f,.185f),TeleportHere,accent);
   if(f==RoomPhase.GuestOnline)NativeButton(root,"Sync","同步世界状态",new Vector2(.52f,.095f),new Vector2(.965f,.185f),()=>RequestWorld(),plain);
   primary=NativeButton(root,"Leave",host?"关闭房间":"断开连接",new Vector2(.40f,.005f),new Vector2(.965f,.09f),AskLeave,new Color(.48f,.27f,.25f,.9f));
  }else if(f==RoomPhase.GuestConnecting||f==RoomPhase.Reconnecting){
   var group=Card(root,"Progress",.38f,.70f);
   nativeBadge=NativeText(group,"ProgressState",f==RoomPhase.Reconnecting?"正在等待连接恢复":"连接中…",34,new Vector2(.06f,.52f),new Vector2(.95f,.91f),false,RoleColor(host));
   NativeText(group,"Endpoint",(host?"本机端口 ":"房间 IP ")+(host?"":Ip+":")+Port,26,new Vector2(.06f,.12f),new Vector2(.95f,.49f),false,Secondary);
   primary=NativeButton(root,"CancelConnect",host?"关闭房间":"取消连接",new Vector2(.40f,.005f),new Vector2(.965f,.09f),DoLeave,plain);
  }else if(f==RoomPhase.Error){
   var group=Card(root,"Error",.37f,.70f);NativeText(group,"Hint","检查 IP 和端口。",30,new Vector2(.05f,.2f),new Vector2(.95f,.85f));
   primary=NativeButton(root,"Retry","重新连接",new Vector2(.40f,.005f),new Vector2(.965f,.09f),()=>{status="Offline";action=host?1:2;},RoleColor(host),true);
  }else if(f==RoomPhase.ConfirmLeave){
   var group=Card(root,"Confirm",.37f,.70f);NativeText(group,"Prompt",host?"结束本次联机？":"离开房间？",36,new Vector2(.05f,.28f),new Vector2(.95f,.83f));
   NativeText(group,"Save","本地游戏与存档不受影响。",25,new Vector2(.05f,.05f),new Vector2(.95f,.28f),false,Secondary);
   primary=NativeButton(root,"ConfirmLeave",host?"关闭房间":"断开连接",new Vector2(.40f,.005f),new Vector2(.965f,.09f),DoLeave,new Color(.68f,.36f,.32f));
  }
  var back=NativeButton(root,"Back",f==RoomPhase.ConfirmLeave?"取消":"返回",backMin,backMax,()=>NativeBack(),plain);
  if(primary)primary.Select();else back.Select();
  Events.Log("CT room UI "+f);
 }
 void NativeMenuTick(float t){
  if(pauseMenu&&nativeEntry){var l=nativeEntry.GetComponentInChildren<TMP_Text>(true);if(l&&l.text!="联机")l.text="联机";}
  if(!nativePanel)return;var selected=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;for(int i=0;i<focusButtons.Count;i++)if(focusMarkers[i]&&focusButtons[i])focusMarkers[i].SetActive(selected==focusButtons[i].gameObject); if(nativeEntry){var label=nativeEntry.GetComponentInChildren<TMP_Text>(true);if(label)label.color=Ink;} if(shownPhase!=Phase()){BuildNativePanel();return;}
  if(t<nextNativeUpdate)return;nextNativeUpdate=t+.3f;
  if(nativeStatus)nativeStatus.text=!string.IsNullOrEmpty(inputError)?inputError:(shownPhase==RoomPhase.GuestOnline&&worldError?"世界同步已暂停":Caption(shownPhase));
  if(nativeDetails)nativeDetails.text=WorldLabel();
  if(nativeBadge&&shownPhase!=RoomPhase.GuestConnecting&&shownPhase!=RoomPhase.Reconnecting)nativeBadge.text=connected?(linked?(peerName.Length>0?peerName:"队友")+" · 已连接":"2 / 2 · 加载中"):"1 / 2 · 等待队友";
 }
}
