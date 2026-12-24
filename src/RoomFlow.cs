using System;
enum RoomPhase { Home, Create, Join, HostWaiting, HostOnline, GuestConnecting, GuestOnline, Reconnecting, Error, ConfirmLeave }
static class RoomFlow {
 public static RoomPhase Phase(bool opened,bool host,bool connected,bool reconnecting,bool confirm,int setup,bool error){
  if(confirm&&opened)return RoomPhase.ConfirmLeave;
  if(!opened){if(error)return RoomPhase.Error;return setup==1?RoomPhase.Create:setup==2?RoomPhase.Join:RoomPhase.Home;}
  if(connected)return host?RoomPhase.HostOnline:RoomPhase.GuestOnline;
  if(reconnecting)return RoomPhase.Reconnecting;
  return host?RoomPhase.HostWaiting:RoomPhase.GuestConnecting;
 }
}
