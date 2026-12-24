using UnityEngine;
using System;
using System.Runtime.InteropServices;
using U=UnityEngine.Object;
public partial class Panel {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool SetWindowTextW(IntPtr h,string title);
 bool titled;bool titledHost;
 Color RoleColor(bool isHost)=>isHost?new Color(.47f,.83f,1f):new Color(1f,.70f,.36f);
 string RoleName(bool isHost)=>isHost?"房主":"客机";
 void IdentityWindow(){
  if(udp==null){if(titled){var h=System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;if(h!=IntPtr.Zero)SetWindowTextW(h,"Cairn");titled=false;}return;}
  if(titled&&titledHost==host)return;
  var hwnd=System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
  if(hwnd!=IntPtr.Zero&&SetWindowTextW(hwnd,"Cairn | "+RoleName(host))){titled=true;titledHost=host;}
 }
 void IdentityUI(){
  if(udp==null||pauseMenu)return;
  var skin=GUI.skin;var oldFont=skin.font;var tint=GUI.color;
  try{
   if(!cnFont)cnFont=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",16);if(cnFont)skin.font=cnFont;
   GUI.color=RoleColor(host);
   GUI.Box(new Rect(Screen.width-210,16,194,50),"本机："+RoleName(host)+"\n"+(connected?"已连接":"等待联机"));
   if(actor&&ready&&linked&&!movie&&!theirMovie&&!camp&&Camera.main){
    var pt=Camera.main.WorldToScreenPoint(Point(2)+Vector3.up*.25f);
    if(pt.z>.1f&&pt.z<100&&pt.x>=60&&pt.x<=Screen.width-60&&pt.y>=20&&pt.y<=Screen.height-20){
     GUI.color=RoleColor(!host);
     GUI.Box(new Rect(pt.x-72,Screen.height-pt.y-30,144,28),"队友："+RoleName(!host));
    }
   }
  }finally{skin.font=oldFont;GUI.color=tint;}
 }
}
