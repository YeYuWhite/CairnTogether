using System;
using System.Net.Sockets;
using TeamChat;
using UnityEngine;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;

public partial class Panel {
    public static string ChatName;
    public static BepInEx.Configuration.ConfigEntry<string> NameEntry;
    readonly PeerPresence presence=new PeerPresence();
    string peerName=>presence.Name;
    static string CleanName(string s)=>NicknameWire.Clean(s);
    string LocalName()=>NicknameWire.Display(ChatName);
    [Hide]void SendName(byte[] b)=>NicknameWire.Write(b,ChatName);
    [Hide]void ReadName(byte[] b){if(NicknameWire.TryRead(b,out var name)){var msg=presence.Observe(name);if(msg!=null)chatHud.Event(msg);}}
    void LeftRoom(){var msg=presence.Leave();if(msg!=null)chatHud.Event(msg);}
    readonly ChatHud chatHud=new ChatHud();
    readonly ChatChannel channel=new ChatChannel();
    bool chatError;
    [Hide] void ResetChat() { channel.Clear(); chatHud.Reset(); }
    [Hide] void ChatError(Exception e) {
        chatHud.Input.Close();
        if(!chatError) { chatError=true; Events.Log("TeamChat: "+e); }
    }
    [Hide] void TickChat() {
        try {
            bool online=connected && udp!=null && peer!=null && ticket!=0;
            chatHud.Input.Tick(online && linked && Time.realtimeSinceStartup-last<.7f && peerCoopScene==SceneKey() && ready && !camp && !theirCamp && Time.timeScale>0 && actor && !pauseMenu && !nativePanel && !movie && !theirMovie,QueueChat);
            if(online) channel.Tick(Time.realtimeSinceStartup,SendChatPacket,MissingAck);
        } catch(Exception e) { ChatError(e); }
    }
    [Hide] void MissingAck() => chatHud.Notice("队友未确认收到，请检查双方模组版本");
    [Hide] void QueueChat(string text) {
        string name=LocalName();
        if(channel.Enqueue(name,text,nonce,ticket,roomKey)) chatHud.Add(1,name,text);
        else chatHud.Notice("待发消息过多，请稍后再试");
    }
    [Hide] void SendChatPacket(byte[] packet) {
        try { udp.Send(packet,packet.Length,peer); } catch(SocketException) { /* Channel retries on timeout. */ }
    }
    [Hide] void ReceiveChat(byte[] b,float now) {
        try { channel.Receive(b,now,roomKey,SendChatPacket,IncomingChat); } catch(Exception e) { ChatError(e); }
    }
    [Hide] void IncomingChat(string name,string text) => chatHud.Add(2,name,text);
    [Hide] Vector3? ChatHead(int id) {
        if(!ready || !actor || movie || theirMovie || camp || theirCamp || !connected || !linked || Time.realtimeSinceStartup-last>=.7f || peerCoopScene!=SceneKey()) return null;
        if(id==1 && rig[2]) return rig[2].position;
        if(id==2 && linked && model!=null && model.root && model.root.activeInHierarchy && model.targets[2])
            return model.targets[2].position+Vector3.up*.27f;
        return null;
    }
    [Hide] void DrawChat() {
        if(pauseMenu) return;
        try { chatHud.Draw(ChatHead,linked&&peerCoopScene==SceneKey()?peerName:""); } catch(Exception e) { ChatError(e); }
    }
}
