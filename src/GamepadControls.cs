using UnityEngine;
using UnityEngine.InputSystem;
public partial class Panel {
 readonly RopeButtons ropeButtons=new();
 bool padInputFailed;
 void PollGamepad(){
  if(padInputFailed)return;
  try{
   var pad=Gamepad.current;
   bool enabled=Application.isFocused&&!chatHud.Input.Active&&CanCoop();
   if(pad==null){ropeButtons.Poll(false,false,false,false,false);return;}
   int command=ropeButtons.Poll(enabled,pad.dpad.up.isPressed,pad.dpad.down.isPressed,
    enabled&&NearPartner(),tow.Following||tow.Leading||offeringUntil>Time.realtimeSinceStartup);
   if(command!=0&&action==0)action=command;
  }catch(System.Exception e){padInputFailed=true;Events.Log("CT gamepad input unavailable: "+e.Message);}
 }
}
