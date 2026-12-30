using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
using U=UnityEngine.Object;

public partial class Panel {
 RescueInputFamily localInputFamily,peerInputFamily;
 RescueInputBits localRescueBits,peerRescueBits;
 float nextInputHint,peerInputHintAt=-100;
 global::InputManager hudInputManager;

 // Use the original game's last-used device, not Gamepad.current alone (an
 // inactive but plugged controller must not change the displayed bindings).
 void PollRescueInputHint(float t){
  if(!connected||!ready||!actor||!pawn){localInputFamily=RescueInputFamily.Unknown;localRescueBits=0;return;}
  if(!Application.isFocused||chatHud.Input.Active||pauseMenu||nativePanel||movie||camp){localRescueBits=0;return;}
  if(t<nextInputHint)return;nextInputHint=t+.05f;
  try{
   if(!hudInputManager)hudInputManager=U.FindObjectOfType<global::InputManager>();
   InputDevice lastDevice=hudInputManager?hudInputManager.LastDevice:null;
   var pad=lastDevice!=null?lastDevice.TryCast<Gamepad>():null;
   var kb=lastDevice!=null?lastDevice.TryCast<Keyboard>():null;
   var m=lastDevice!=null?lastDevice.TryCast<Mouse>():null;
   if(pad!=null)localInputFamily=RescuePromptModel.GamepadFamily(pad.layout+" "+pad.name+" "+(hudInputManager?hudInputManager.CurrentDeviceArchertype.ToString():""));
   else if(kb!=null||m!=null||hudInputManager&&hudInputManager.KbmMode)localInputFamily=RescueInputFamily.Keyboard;
   else if(lastDevice==null){
    // Fallback needs actual input, not mere presence. Keep prior mode during
    // neutral idle. Unknown remains unknown until there is a game input.
    var p=Gamepad.current;var k=Keyboard.current;
    if(p!=null&&(p.rightTrigger.ReadValue()>.40f||p.leftStick.ReadValue().sqrMagnitude>.12f||p.dpad.up.isPressed||p.dpad.down.isPressed))localInputFamily=RescuePromptModel.GamepadFamily(p.layout+" "+p.name);
    else if(k!=null&&(k.wKey.isPressed||k.sKey.isPressed||k.aKey.isPressed||k.dKey.isPressed||k.leftShiftKey.isPressed||k.rightShiftKey.isPressed||k.f3Key.isPressed||k.f4Key.isPressed))localInputFamily=RescueInputFamily.Keyboard;
   }
   // F3/F4 and the custom rescue D-pad commands are mod actions, so the
   // native game may not switch scheme on them immediately. Actual relevant
   // movement of one device (and not the other) confirms its family now.
   var activePad=Gamepad.current;var activeKeyboard=Keyboard.current;
   bool padUsed=activePad!=null&&(activePad.leftStick.ReadValue().sqrMagnitude>.12f||activePad.rightTrigger.ReadValue()>.40f||activePad.dpad.up.isPressed||activePad.dpad.down.isPressed);
   bool keyUsed=activeKeyboard!=null&&(activeKeyboard.wKey.isPressed||activeKeyboard.sKey.isPressed||activeKeyboard.aKey.isPressed||activeKeyboard.dKey.isPressed||activeKeyboard.f3Key.isPressed||activeKeyboard.f4Key.isPressed||activeKeyboard.leftShiftKey.isPressed||activeKeyboard.rightShiftKey.isPressed);
   if(padUsed&&!keyUsed){pad=activePad;localInputFamily=RescuePromptModel.GamepadFamily(pad.layout+" "+pad.name);}
   else if(keyUsed&&!padUsed){kb=activeKeyboard;localInputFamily=RescueInputFamily.Keyboard;}
   localRescueBits=0;
   if(!CanCoop()||!(tow.Following||tow.Leading||invited||leaderCanStart&&NearPartner()||CanTie()))return;
   // Only rescue-related activity while the game is foreground and its own
   // gameplay is enabled. Never publish arbitrary keys, serials or names.
   if(RescuePromptModel.IsPad(localInputFamily)){
    pad=pad??Gamepad.current;if(pad==null)return;var stick=pad.leftStick.ReadValue();
    if(pad.rightTrigger.ReadValue()>.40f)localRescueBits|=RescueInputBits.Grip;
    if(stick.y>.25f)localRescueBits|=RescueInputBits.Up;if(stick.y<-.25f)localRescueBits|=RescueInputBits.Down;
    if(stick.x>.25f)localRescueBits|=RescueInputBits.Right;if(stick.x<-.25f)localRescueBits|=RescueInputBits.Left;
    if(pad.dpad.up.isPressed)localRescueBits|=RescueInputBits.Reel;if(pad.dpad.down.isPressed)localRescueBits|=RescueInputBits.Release;
   }else if(localInputFamily==RescueInputFamily.Keyboard){
    kb=kb??Keyboard.current;if(kb==null)return;
    if(kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed)localRescueBits|=RescueInputBits.Grip;
    if(kb.wKey.isPressed)localRescueBits|=RescueInputBits.Up;if(kb.sKey.isPressed)localRescueBits|=RescueInputBits.Down;
    if(kb.aKey.isPressed)localRescueBits|=RescueInputBits.Left;if(kb.dKey.isPressed)localRescueBits|=RescueInputBits.Right;
    if(kb.f3Key.isPressed)localRescueBits|=RescueInputBits.Reel;if(kb.f4Key.isPressed)localRescueBits|=RescueInputBits.Release;
   }
  }catch{localRescueBits=0;}
 }
 void ClearRescueInputHint(){localInputFamily=peerInputFamily=RescueInputFamily.Unknown;localRescueBits=peerRescueBits=0;peerInputHintAt=-100;}

 // Native gameplay prompts own the lowest row. Detect that occupied rectangle
 // in screen space, and keep our centered row above it. No original HUD object,
 // action, localization table, or input sprite is changed.
 readonly Dictionary<RescueHudKey,Sprite> nativeCueSprites=new();
 RescueInputFamily nativeCueFamily;
 float nextNativeCueScan,nativePromptTop,lastRescueHudTop,lastRescueHudBottom;
 Font rescueHudFont;bool rescueFontOwned;
 GUIStyle rescueTextStyle,rescueKeyStyle;
 int rescueFontPx;
 Texture2D rescueKeyCap;
 Texture2D[] rescueIcons;
 Il2CppStructArray<Vector3> rescueCorners;

 void RefreshNativeCueArt(float now){
  if(now<nextNativeCueScan&&nativeCueFamily==localInputFamily)return;
  nextNativeCueScan=now+.65f;nativeCueFamily=localInputFamily;nativeCueSprites.Clear();nativePromptTop=0;
  try{
   if(rescueCorners==null)rescueCorners=new Il2CppStructArray<Vector3>(4);
   foreach(var panel in U.FindObjectsOfType<GameplayPromptUI>(false)){
    if(!panel||!panel.Displayed||!panel.gameObject.activeInHierarchy)continue;
    if(!rescueHudFont||rescueFontOwned){var label=panel.GetComponentInChildren<TMP_Text>(true);if(label&&label.font&&label.font.sourceFontFile){if(rescueFontOwned&&rescueHudFont)U.Destroy(rescueHudFont);rescueHudFont=label.font.sourceFontFile;rescueFontOwned=false;rescueFontPx=0;}}
    RememberNativeCue(panel.InputImage0);RememberNativeCue(panel.InputImage1);
    var rt=panel.transform.TryCast<RectTransform>();if(!rt)continue;rt.GetWorldCorners(rescueCorners);
    var canvas=panel.GetComponentInParent<Canvas>();Camera cam=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
    float xmin=float.MaxValue,xmax=-float.MaxValue,ymin=float.MaxValue,ymax=-float.MaxValue;
    for(int i=0;i<4;i++){var pt=RectTransformUtility.WorldToScreenPoint(cam,rescueCorners[i]);xmin=Math.Min(xmin,pt.x);xmax=Math.Max(xmax,pt.x);ymin=Math.Min(ymin,pt.y);ymax=Math.Max(ymax,pt.y);}
    if(xmax>Screen.width*.12f&&xmin<Screen.width*.88f&&ymin>=-4&&ymax<Screen.height*.42f)nativePromptTop=Math.Max(nativePromptTop,ymax);
   }
  }catch{/* Old or incomplete HUD prefab: the fixed safe bottom margin remains. */}
 }
 [Hide]void RememberNativeCue(TGBTools.InputImage.InputImage image){
  if(!image||!image.Image||!image.Image.sprite||!image.Image.gameObject.activeInHierarchy)return;
  string path=(image.GetPath()??"").ToLowerInvariant().TrimEnd('/');
  foreach(RescueHudKey k in new[]{RescueHudKey.Grip,RescueHudKey.Up,RescueHudKey.Down,RescueHudKey.Left,RescueHudKey.Right,RescueHudKey.Reel,RescueHudKey.Release}){
   string rel=RescuePromptModel.NativePath(k,localInputFamily);if(path==rel||path.EndsWith("/"+rel,StringComparison.Ordinal)||k==RescueHudKey.Grip&&localInputFamily==RescueInputFamily.Keyboard&&path.EndsWith("/rightshift",StringComparison.Ordinal)){nativeCueSprites[k]=image.Image.sprite;break;}
  }
 }
 void InitRescueCueArt(float scale){
  if(!rescueHudFont){rescueHudFont=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",24);rescueFontOwned=true;}
  int fs=Mathf.Max(11,Mathf.RoundToInt(17*scale));if(rescueTextStyle==null||rescueFontPx!=fs){rescueFontPx=fs;
   rescueTextStyle=new GUIStyle(GUI.skin.label){font=rescueHudFont,fontSize=fs,alignment=TextAnchor.MiddleCenter,wordWrap=false};rescueTextStyle.normal.textColor=Color.white;rescueTextStyle.padding=new RectOffset(0,0,0,0);
   rescueKeyStyle=new GUIStyle(rescueTextStyle){fontSize=Mathf.Max(10,Mathf.RoundToInt(13.5f*scale)),fontStyle=FontStyle.Bold};rescueKeyStyle.normal.textColor=new Color(.13f,.15f,.14f,1);
  }
  if(rescueKeyCap)return;
  rescueKeyCap=RescueTexture(24,(x,y)=>{float dx=Math.Max(0,Math.Abs(x-.5f)-.43f),dy=Math.Max(0,Math.Abs(y-.5f)-.39f);float a=Mathf.Clamp01((.062f-Mathf.Sqrt(dx*dx+dy*dy))*40);return new Color(1,1,1,a);});
  rescueIcons=new Texture2D[8];
  // 0..3 left-stick directional glyphs; 4..5 D-pad glyphs; 6 controller;
  // 7 keyboard. Small white silhouettes, black direction details, no emoji.
  for(int n=0;n<6;n++){int kind=n;rescueIcons[n]=RescueTexture(48,(x,y)=>DrawDirectionalIcon(kind,x,y));}
  rescueIcons[6]=RescueTexture(48,(x,y)=>{float px=x-.5f,py=y-.51f;bool body=(px*px/.205f+py*py/.111f)<.78f||Math.Pow((x-.22f)/.17f,2)+Math.Pow((y-.36f)/.24f,2)<1||Math.Pow((x-.78f)/.17f,2)+Math.Pow((y-.36f)/.24f,2)<1;bool holes=Math.Abs(x-.27f)<.032f&&Math.Abs(y-.53f)<.115f||Math.Abs(x-.27f)<.115f&&Math.Abs(y-.53f)<.035f||(new Vector2(x-.73f,y-.53f)).sqrMagnitude<.008f;return body?(holes?new Color(.14f,.17f,.17f,1):Color.white):Color.clear;});
  rescueIcons[7]=RescueTexture(48,(x,y)=>{bool body=x>.06f&&x<.94f&&y>.20f&&y<.8f;bool holes=y>.31f&&y<.68f&&Mathf.Repeat(x*7,1)>.25f&&Mathf.Repeat(y*5,1)>.27f;return body?(holes?new Color(.14f,.17f,.17f,1):Color.white):Color.clear;});
 }
 [Hide]Texture2D RescueTexture(int n,Func<float,float,Color> sample){var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;for(int y=0;y<n;y++)for(int x=0;x<n;x++)tex.SetPixel(x,y,sample((x+.5f)/n,(y+.5f)/n));tex.Apply(false,true);return tex;}
 [Hide]static Color DrawDirectionalIcon(int kind,float x,float y){
  Vector2 p=new Vector2(x-.5f,y-.5f);bool cross=kind>=4;bool body=cross?(Math.Abs(p.x)<.17f&&Math.Abs(p.y)<.45f||Math.Abs(p.y)<.17f&&Math.Abs(p.x)<.45f):p.sqrMagnitude<.185f;
  if(!body)return Color.clear;
  Vector2 d=kind==0||kind==4?Vector2.up:kind==1||kind==5?Vector2.down:kind==2?Vector2.left:Vector2.right;
  float along=Vector2.Dot(p,d),side=Math.Abs(Vector2.Dot(p,new Vector2(-d.y,d.x)));
  bool arrow=along>.05f&&along<.34f&&side<(.34f-along)*.62f||along>-.10f&&along<=.08f&&side<.045f;
  bool detail=!cross&&p.sqrMagnitude<.018f||cross&&(Math.Abs(p.x)>.28f&&Math.Abs(p.y)<.038f||Math.Abs(p.y)>.28f&&Math.Abs(p.x)<.038f);
  return arrow||detail?new Color(.13f,.16f,.16f,1):Color.white;
 }
 int DirectionIndex(RescueHudKey k)=>k==RescueHudKey.Up?0:k==RescueHudKey.Down?1:k==RescueHudKey.Left?2:k==RescueHudKey.Right?3:k==RescueHudKey.Reel?4:k==RescueHudKey.Release?5:-1;
 [Hide]Sprite NativeCue(RescueHudToken token)=>token.Family==nativeCueFamily&&nativeCueSprites.TryGetValue(token.Key,out var icon)&&icon?icon:null;
 [Hide]Color KeyTint(bool press)=>press?new Color(1f,.88f,.58f,1):new Color(.98f,.97f,.92f,.98f);
 [Hide]float CueWidth(RescueHudToken q,float scale){
  if(q.DeviceIcon)return q.Family==RescueInputFamily.Unknown?0:19*scale;
  if(!q.IsKey)return rescueTextStyle.CalcSize(new GUIContent(q.Text??"")).x+1*scale;
  float kh=22*scale;var icon=NativeCue(q);if(icon){var r=icon.rect;return Math.Clamp(kh*r.width/Math.Max(1f,r.height),kh*.75f,kh*3.1f)+2*scale;}
  if(RescuePromptModel.IsPad(q.Family)&&DirectionIndex(q.Key)>=0)return kh+2*scale;
  return Math.Max(17*scale,rescueKeyStyle.CalcSize(new GUIContent(RescuePromptModel.KeyLabel(q.Key,q.Family))).x+9*scale)+2*scale;
 }
 [Hide]void RescueShadowLabel(Rect r,string value,GUIStyle style,Color tint){var c=GUI.color;GUI.color=new Color(0,0,0,.70f);GUI.Label(new Rect(r.x+1,r.y+1,r.width,r.height),value,style);GUI.color=tint;GUI.Label(r,value,style);GUI.color=c;}
 [Hide]void DrawRescueToken(RescueHudToken q,Rect r,float scale){
  var old=GUI.color;if(q.DeviceIcon){if(q.Family!=RescueInputFamily.Unknown&&rescueIcons!=null){float n=18*scale;var icon=RescuePromptModel.IsPad(q.Family)?rescueIcons[6]:rescueIcons[7];GUI.color=new Color(.97f,.96f,.93f,.95f);GUI.DrawTexture(new Rect(r.x,r.center.y-n*.5f,n,n),icon);GUI.color=old;}return;}if(!q.IsKey){RescueShadowLabel(r,q.Text??"",rescueTextStyle,Color.white);return;}
  float kh=22*scale;Rect key=new Rect(r.x+1*scale,r.center.y-kh*.5f+(q.Pressed?1*scale:0),r.width-2*scale,kh);var sprite=NativeCue(q);
  if(sprite){try{var tex=sprite.texture;var sr=sprite.textureRect;if(tex){GUI.color=KeyTint(q.Pressed);GUI.DrawTextureWithTexCoords(key,tex,new Rect(sr.x/tex.width,sr.y/tex.height,sr.width/tex.width,sr.height/tex.height),true);GUI.color=old;return;}}catch{}}
  int dir=DirectionIndex(q.Key);
  if(RescuePromptModel.IsPad(q.Family)&&dir>=0&&rescueIcons!=null){GUI.color=new Color(0,0,0,.6f);GUI.DrawTexture(new Rect(key.x+1,key.y+1,key.width,key.height),rescueIcons[dir]);GUI.color=KeyTint(q.Pressed);GUI.DrawTexture(key,rescueIcons[dir]);GUI.color=old;return;}
  GUI.color=new Color(0,0,0,.55f);GUI.DrawTexture(new Rect(key.x+1,key.y+1,key.width,key.height),rescueKeyCap);
  GUI.color=KeyTint(q.Pressed);GUI.DrawTexture(key,rescueKeyCap);GUI.color=Color.white;GUI.Label(key,RescuePromptModel.KeyLabel(q.Key,q.Family),rescueKeyStyle);GUI.color=old;
 }
 [Hide]float GroupWidth(RescueHudToken[] g,float scale){float w=0;foreach(var q in g)w+=CueWidth(q,scale);return w;}
 [Hide]void AddHudRow(List<RescueHudToken[]> rows,RescueHudToken[][] groups,float scale){
  var row=new List<RescueHudToken>();float w=0,limit=Screen.width*.9f;foreach(var g in groups){float x=GroupWidth(g,scale);if(x<=0)continue;float gap=row.Count==0?0:CueWidth(RescuePromptModel.T("   "),scale);if(w+x+gap>limit&&row.Count>0){rows.Add(row.ToArray());row.Clear();w=0;gap=0;}
   if(gap>0)row.Add(RescuePromptModel.T("   "));row.AddRange(g);w+=x+gap;
  }if(row.Count>0)rows.Add(row.ToArray());
 }
 [Hide]void DrawCenteredHudRow(RescueHudToken[] row,float y,float h,float scale){
  float total=GroupWidth(row,scale),x=(Screen.width-total)*.5f;foreach(var q in row){float w=CueWidth(q,scale);DrawRescueToken(q,new Rect(x,y,w,h),scale);x+=w;}
 }
 void RenderRescueHud(){
  if(!CanCoop()||chatHud.Input.Active||nativePanel||Event.current.type!=EventType.Repaint)return;
  float now=Time.realtimeSinceStartup,scale=Math.Clamp(Screen.height/720f,.65f,2f);RefreshNativeCueArt(now);InitRescueCueArt(scale);
  var local=localInputFamily==RescueInputFamily.Unknown?RescueInputFamily.Keyboard:localInputFamily;
  var peer=now-peerInputHintAt<.85f?peerInputFamily:RescueInputFamily.Unknown;var peerBits=peer==RescueInputFamily.Unknown?0:peerRescueBits;
  var rows=new List<RescueHudToken[]>();var lb=localRescueBits;
  const string separator=" + ";
  if(now<noteUntil&&!string.IsNullOrEmpty(note)){
   bool remote=RescuePromptModel.RemoteNote(note,tow.Leading);string content=remote&&peer==RescueInputFamily.Unknown?"原版岩钉可转接\n等待队友确认转接":note;
   foreach(var line in content.Split('\n')){
    // A long CJK notice may wrap at natural punctuation, never in the middle
    // of a keycap. The ordinary short captions keep their original wording.
    var parts=line.Length>36?line.Replace("；","；\n").Split('\n'):new[]{line};
    foreach(var part in parts)if(part.Length>0)AddHudRow(rows,new[]{RescuePromptModel.NoteTokens(part,remote?peer:local,remote?peerBits:lb)},scale);
   }
  }else if(tow.Confirmed(peerAck)){
   bool offer=peerSharedAnchor.Stage==SharedAnchorStage.Offer&&peerSharedAnchor.Request==tow.Id;
   string state=receiver.Intent==ReceiverIntent.Ascend?"上拉":receiver.Intent==ReceiverIntent.Descend?"下放":"固定";
   AddHudRow(rows,new[]{new[]{RescuePromptModel.T(offer?"原版岩钉可转接":receiver.GripHeld?"握绳中 · "+state:"安全带已连接")}},scale);
   if(offer)AddHudRow(rows,new[]{RescuePromptModel.Pair(RescueHudKey.Grip,RescueHudKey.Reel,separator," 转接岩钉",local,lb)},scale);
   AddHudRow(rows,new[]{RescuePromptModel.Control(RescueHudKey.Grip," 握绳（长按）",local,lb),RescuePromptModel.Pair(RescueHudKey.Up,RescueHudKey.Down," / "," 升降",local,lb),RescuePromptModel.Pair(RescueHudKey.Left,RescueHudKey.Right," / "," 侧移",local,lb),RescuePromptModel.Control(RescueHudKey.Release," 安全松绳",local,lb)},scale);
  }else if(tow.Leading){
   bool offer=sharedAnchor.Stage==SharedAnchorStage.Offer;
   AddHudRow(rows,new[]{new[]{RescuePromptModel.T(offer?"原版岩钉可转接":landingHold.Active?"顶缘保持牵引":"协作绳已连接")}},scale);
   if(offer){if(peer==RescueInputFamily.Unknown)AddHudRow(rows,new[]{new[]{RescuePromptModel.T("等待队友确认转接")}},scale);else AddHudRow(rows,new[]{new[]{RescuePromptModel.T("等待队友 "),RescuePromptModel.K(RescueHudKey.Grip,peer,peerBits),RescuePromptModel.T(separator),RescuePromptModel.K(RescueHudKey.Reel,peer,peerBits),RescuePromptModel.T(" 转接")}},scale);}
   AddHudRow(rows,new[]{RescuePromptModel.Control(RescueHudKey.Reel," 收绳（长按）",local,lb),RescuePromptModel.Control(RescueHudKey.Release," 安全松绳",local,lb)},scale);
  }else if(invited&&!tow.Following&&!tow.Leading){
   AddHudRow(rows,new[]{new[]{RescuePromptModel.T("队友邀请系绳")}},scale);AddHudRow(rows,new[]{RescuePromptModel.Control(RescueHudKey.Reel," 接绳",local,lb),RescuePromptModel.Control(RescueHudKey.Release," 取消",local,lb)},scale);
  }else if(leaderCanStart&&NearPartner()&&Vector3.Distance(Belt(),peerBelt)<=TowState.Reach){AddHudRow(rows,new[]{RescuePromptModel.Control(RescueHudKey.Reel," 邀请队友接绳",local,lb)},scale);}
  else if(CanTie()){AddHudRow(rows,new[]{RescuePromptModel.Control(RescueHudKey.Reel," 请求接绳",local,lb)},scale);}
  AddHudRow(rows,new[]{RescuePromptModel.PeerStatus(localInputFamily,peer,peerBits)},scale);
  float rh=25*scale;float bottom=Screen.height-RescuePromptModel.BottomReserve(Screen.height,nativePromptTop,scale),y=bottom-rh*rows.Count;
  // Spare vertical room even with a small test window. No opaque card or
  // side overlay: a centered original-style line above the game's own row.
  if(y<Screen.height*.48f){lastRescueHudTop=lastRescueHudBottom=0;return;}
  lastRescueHudTop=y;lastRescueHudBottom=bottom;
  foreach(var row in rows){DrawCenteredHudRow(row,y,rh,scale);y+=rh;}
 }
 void ReleaseRescueCueArt(){if(rescueKeyCap)U.Destroy(rescueKeyCap);rescueKeyCap=null;if(rescueIcons!=null)foreach(var x in rescueIcons)if(x)U.Destroy(x);rescueIcons=null;if(rescueFontOwned&&rescueHudFont)U.Destroy(rescueHudFont);rescueHudFont=null;nativeCueSprites.Clear();}
}
