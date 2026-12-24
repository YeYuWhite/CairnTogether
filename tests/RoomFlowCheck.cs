using System;
void E(RoomPhase got,RoomPhase want){if(got!=want)throw new Exception(got+" versus "+want);}
E(RoomFlow.Phase(false,false,false,false,false,0,false),RoomPhase.Home);
E(RoomFlow.Phase(false,true,false,false,false,1,false),RoomPhase.Create);
E(RoomFlow.Phase(false,false,false,false,false,2,false),RoomPhase.Join);
E(RoomFlow.Phase(true,true,false,false,false,1,false),RoomPhase.HostWaiting);
E(RoomFlow.Phase(true,true,true,false,false,1,false),RoomPhase.HostOnline);
E(RoomFlow.Phase(true,false,false,false,false,2,false),RoomPhase.GuestConnecting);
E(RoomFlow.Phase(true,false,true,false,false,2,false),RoomPhase.GuestOnline);
E(RoomFlow.Phase(true,false,false,true,false,2,false),RoomPhase.Reconnecting);
E(RoomFlow.Phase(false,false,false,false,false,2,true),RoomPhase.Error);
E(RoomFlow.Phase(true,false,true,false,true,2,false),RoomPhase.ConfirmLeave);
Console.WriteLine("PASS 10 room menu states");
