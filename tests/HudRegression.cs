using System;
using System.Linq;
class HudRegression {
 static void Check(bool v,string n){if(!v)throw new Exception(n);Console.WriteLine("PASS "+n);}
 static void Main(){
  var b=new byte[WorldWire.Size];b[SharedAnchorWire.HistoryEnd-1]=91;b[WorldWire.Offset]=83;
  Check(RescueInputWire.Offset==SharedAnchorWire.HistoryEnd&&RescueInputWire.End<=WorldWire.Offset,"optional input hint occupies reserved protocol-16 bytes without overlapping original rope/world records");
  Check(!RescueInputWire.Read(b,out var f,out var bits)&&f==RescueInputFamily.Unknown&&bits==0,"old protocol-16 player without optional state is unknown");
  var all=RescueInputBits.Grip|RescueInputBits.Up|RescueInputBits.Reel;
  Check(RescueInputWire.Write(b,RescueInputFamily.PlayStation,all)&&RescueInputWire.Read(b,out f,out bits)&&f==RescueInputFamily.PlayStation&&bits==all,"exact peer playstation rescue state roundtrip");
  Check(b[SharedAnchorWire.HistoryEnd-1]==91&&b[WorldWire.Offset]==83,"optional state cannot overwrite existing authenticated records");
  b[RescueInputWire.Offset+2]=255;Check(!RescueInputWire.Read(b,out f,out bits)&&f==RescueInputFamily.Unknown&&bits==0,"invalid flags do not advertise a controller or affect rescue");
  Check(!RescueInputWire.Write(b,RescueInputFamily.Unknown,RescueInputBits.Up)&&!RescueInputWire.Read(b,out _,out _),"unknown device cannot claim pressed actions");
  Check(RescueInputWire.Write(b,RescueInputFamily.Keyboard,0)&&RescueInputWire.Read(b,out f,out bits)&&f==RescueInputFamily.Keyboard&&bits==0,"actual keyboard family survives idle without fictitious buttons");
  Check(RescuePromptModel.GamepadFamily("XInputControllerWindows Xbox") == RescueInputFamily.Xbox,"Xbox layout recognized");
  Check(RescuePromptModel.GamepadFamily("DualSenseGamepadHID PS5") == RescueInputFamily.PlayStation,"PlayStation controller family recognized");
  Check(RescuePromptModel.GamepadFamily("SwitchProControllerHID") == RescueInputFamily.Nintendo,"Switch controller family recognized");
  Check(RescuePromptModel.GamepadFamily("Gamepad") == RescueInputFamily.Gamepad,"unknown controller stays generic rather than guessed Xbox");
  Check(RescuePromptModel.KeyLabel(RescueHudKey.Grip,RescueInputFamily.Keyboard)=="Shift"&&RescuePromptModel.KeyLabel(RescueHudKey.Reel,RescueInputFamily.Keyboard)=="F3"&&RescuePromptModel.KeyLabel(RescueHudKey.Release,RescueInputFamily.Keyboard)=="F4","keyboard actions rendered with original actual binding keys");
  Check(RescuePromptModel.KeyLabel(RescueHudKey.Grip,RescueInputFamily.Xbox)=="RT"&&RescuePromptModel.KeyLabel(RescueHudKey.Grip,RescueInputFamily.PlayStation)=="R2"&&RescuePromptModel.KeyLabel(RescueHudKey.Grip,RescueInputFamily.Nintendo)=="ZR","native controller trigger family labels correct");
  Check(RescuePromptModel.NativePath(RescueHudKey.Reel,RescueInputFamily.Gamepad)=="dpad/up"&&RescuePromptModel.NativePath(RescueHudKey.Release,RescueInputFamily.Gamepad)=="dpad/down"&&RescuePromptModel.NativePath(RescueHudKey.Up,RescueInputFamily.Gamepad)=="leftstick/up","D-pad and stick native image paths agree with actual rescue controls");
  var note=RescuePromptModel.NoteTokens("队友按住Shift并按F3转接",RescueInputFamily.PlayStation,RescueInputBits.Grip);
  Check(note.Count(t=>t.IsKey)==2&&note.Any(t=>t.Key==RescueHudKey.Grip&&t.Family==RescueInputFamily.PlayStation&&t.Pressed)&&note.Any(t=>t.Key==RescueHudKey.Reel&&!t.Pressed),"transfer text becomes separate correct remote gamepad keycaps and active state");
  Check(RescuePromptModel.NoteTokens("OffBelay WASD 提示",RescueInputFamily.Keyboard).All(t=>!t.IsKey),"natural words are not falsely tokenized into controls");
  Check(RescuePromptModel.RemoteNote("已到岩钉附近，队友按住Shift并按F3转接",true)&&!RescuePromptModel.RemoteNote("按住Shift再按F3转接",false),"remote instructions use the recipient device instead of the local device");
  var status=RescuePromptModel.PeerStatus(RescueInputFamily.Keyboard,RescueInputFamily.Xbox,(RescueInputBits)127);
  Check(status.Count(t=>t.DeviceIcon)==2&&status.Count(t=>t.IsKey)==3&&status.Where(t=>t.IsKey).All(t=>t.Family==RescueInputFamily.Xbox&&t.Pressed),"device status uses two actual family icons and at most three active rescue actions");
  Check(RescuePromptModel.PeerStatus(RescueInputFamily.Keyboard,RescueInputFamily.Unknown,RescueInputBits.Grip).All(t=>!t.IsKey),"old-peer unknown state never invents remote pressed keys");
  Check(Math.Abs(RescuePromptModel.BottomReserve(360,0,.65f)-32.4f)<.01f&&RescuePromptModel.BottomReserve(360,46,.65f)>46&&RescuePromptModel.BottomReserve(1080,110,1.5f)>110,"bottom-center HUD leaves space above native prompt row at small and full resolution");
  Check(RescuePromptModel.BottomReserve(360,999,.65f)<=360*.34f,"malformed native geometry cannot place HUD offscreen");
 }
}
