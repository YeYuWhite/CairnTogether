using System;
using UnityEngine;

namespace TeamChat {
    internal sealed class ChatHud {
        public readonly ChatInput Input = new ChatInput();
        readonly ChatLog history = new ChatLog();
        GUIStyle style;
        Font font;
        float scale;
        readonly Color dark=new Color(.035f,.055f,.085f,.86f), mint=new Color(.49f,.95f,.83f,1);
        public void Add(int actor,string name,string text) => history.Add(actor,name,text,Time.realtimeSinceStartup);
        public void Notice(string text) => Add(0,"提示",text);
        public void Reset() { Input.Close(); history.Lines.Clear(); }
        void Box(Rect r,Color color,float radius,float opacity) {
            GUI.color=Color.white;
            color.a*=opacity;
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        }
        void Label(Rect r,string value,Color color,float opacity,TextAnchor anchor) {
            GUI.color=new Color(1,1,1,opacity);
            style.alignment=anchor;
            style.normal.textColor=color;
            GUI.Label(r,value,style);
        }
        float Height(string text,float width) => Mathf.Max(style.fontSize+6,style.CalcHeight(new GUIContent(text),width));
        void Bubble(Vector3 head,string text,float alpha) {
            var cam=Camera.main;
            if(!cam) return;
            var p=cam.WorldToScreenPoint(head+Vector3.up*.33f);
            if(p.z<=.1f || p.x<0 || p.x>Screen.width || p.y<0 || p.y>Screen.height) return;
            float w=Mathf.Clamp(style.CalcSize(new GUIContent(text)).x+28*scale,70*scale,Mathf.Min(334*scale,Screen.width*.62f));
            float h=Height(text,w-24*scale)+14*scale;
            float y=Screen.height-p.y-28*scale;
            if(y-h<2) return;
            float x=Mathf.Clamp(p.x-w/2,4,Screen.width-w-4);
            var paper = new Color(.97f,1f,.99f,.96f);
            Box(new Rect(x,y-h,w,h),paper,12*scale,alpha);
            float tail=Mathf.Clamp(p.x,x+14*scale,x+w-14*scale);
            for(int i=0;i<8;i++) Box(new Rect(tail-(8-i)*scale,y+i*scale,(16-i*2)*scale,scale+0.2f),paper,0,alpha);
            Label(new Rect(x+12*scale,y-h,w-24*scale,h),text,new Color(.04f,.09f,.12f,1),alpha,TextAnchor.MiddleCenter);
        }
        readonly PresenceNotices notices=new PresenceNotices();
        public void Event(string text)=>notices.Push(text,Time.realtimeSinceStartup);
        public void ClearPresenceEvents()=>notices.Clear();
        public void Draw(Func<int,Vector3?> getHead,string nickname) {
            if(UnityEngine.Event.current.type!=EventType.Repaint) return;
            var lines=history.Lines;
            float now=Time.realtimeSinceStartup;string announcement=notices.Current(now,out float noticeAlpha);
            if(nickname.Length==0 && noticeAlpha<=0 && !Input.Active && (lines.Count==0 || now-lines[lines.Count-1].At>=7)) return;
            int oldDepth=GUI.depth;
            Color oldColor=GUI.color;
            try {
                GUI.depth=-140;
                scale=Mathf.Clamp(Screen.height/980f,.82f,1.8f);
                if(style==null || !font) {
                    font=Font.CreateDynamicFontFromOSFont("Microsoft YaHei",20);
                    style=new GUIStyle(); style.font=font; style.richText=false; style.wordWrap=true;
                }
                style.fontSize=Mathf.RoundToInt(19*scale);
                if(noticeAlpha>0)Label(new Rect(0,Screen.height*.12f,Screen.width,34*scale),announcement,Color.white,noticeAlpha,TextAnchor.MiddleCenter);
                if(nickname.Length>0){var pos=getHead(2);var cam=Camera.main;
                    if(pos.HasValue&&cam){var pt=cam.WorldToScreenPoint(pos.Value+Vector3.up*.12f);
                        if(pt.z>.1f&&pt.z<45&&pt.x>0&&pt.x<Screen.width)Label(new Rect(pt.x-160*scale,Screen.height-pt.y-20*scale,320*scale,26*scale),nickname,Color.white,1,TextAnchor.MiddleCenter);}}
                float left=20*scale, w=Mathf.Min(Screen.width*.48f,480*scale), bottom=Screen.height*.59f-28*scale;
                if(Input.Active) {
                    string text=Input.Display;
                    float h=Height(text,w-24*scale)+14*scale;
                    Box(new Rect(left,bottom-h,w,h),dark,8*scale,1);
                    Box(new Rect(left,bottom-h,4*scale,h),mint,2*scale,1);
                    Label(new Rect(left+12*scale,bottom-h,w-24*scale,h),text,Color.white,1,TextAnchor.MiddleLeft);
                    Label(new Rect(left,bottom,w,28*scale),"Enter 发送     Esc 取消",mint,1,TextAnchor.MiddleLeft);
                    bottom-=h+6*scale;
                }
                for(int i=lines.Count-1;i>=0;i--) {
                    var line=lines[i];
                    float age=now-line.At;
                    if(!Input.Active && age>=7) break;
                    if(line.Bubble && age<5) {
                        Vector3? head=getHead(line.Actor);
                        if(head.HasValue) Bubble(head.Value,line.Text,ChatLog.Alpha(age,5));
                    }
                    if(bottom<Screen.height*.19f) continue;
                    float opacity=Input.Active?1:ChatLog.Alpha(age,7);
                    string msg=line.Name+"  ·  "+line.Text;
                    float height=Height(msg,w-24*scale)+9*scale;
                    float width=Mathf.Min(w,style.CalcSize(new GUIContent(msg)).x+28*scale);
                    bottom-=height;
                    Box(new Rect(left,bottom,width,height),dark,7*scale,opacity);
                    Label(new Rect(left+12*scale,bottom,width-24*scale,height),msg,line.Actor==0?mint:Color.white,opacity,TextAnchor.MiddleLeft);
                    bottom-=4*scale;
                }
            } finally { GUI.depth=oldDepth; GUI.color=oldColor; }
        }
    }
}
