using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using U=UnityEngine.Object;
using Hide=Il2CppInterop.Runtime.Attributes.HideFromIl2CppAttribute;
public partial class Panel {
 TimeManager clock; float remoteTime,worldAt,applyAt,worldReadySince;
 int remoteWeather=-1; uint remoteScene; bool gotWorld,remoteBusy,forceWorld,worldError,weatherApplied;
 string worldNote="";
 TimeManager Clock(){if(!clock)clock=U.FindObjectOfType<TimeManager>();return clock;}
 uint SceneKey()=>WorldWire.SceneId(SceneManager.GetActiveScene().name);
 [Hide]void WriteWorld(byte[] data){
  WorldWire.Clear(data);if(!host||!actor||movie)return;
  var tm=Clock();if(!tm)return;
  int weather=WeatherManager.Instance?(int)WeatherManager.WeatherType:-1;
  WorldWire.Write(data,tm.GameTime,weather,SceneKey(),tm.IsSpendingTimeCinematically||tm.IsFastForwardingTimeCinematically);
 }
 [Hide]void ReadWorld(byte[] data,float t){if(host)return;
  if(!WorldWire.Read(data,out var time,out var weather,out var scene,out var busy)){gotWorld=false;return;}
  remoteTime=time;remoteWeather=weather;remoteScene=scene;remoteBusy=busy;worldAt=t;gotWorld=true;
 }
 void RequestWorld(){if(host){worldNote="房主时间权威";return;}if(!connected){worldNote="尚未连接";return;}worldError=false;forceWorld=true;worldNote="等待房主状态";}
 void ClearWorld(){gotWorld=forceWorld=worldError=false;worldAt=applyAt=worldReadySince=0;remoteScene=0;remoteWeather=-1;worldNote="";
  if(weatherApplied){try{var wm=WeatherManager.Instance;if(wm&&wm.forcedInifiniteStateDefOrigin==WeatherManager.ForcedInifiniteStateOrigin.NetPlay)
   wm.ForceInfiniteWeatherState(null,WeatherManager.ForcedInifiniteStateOrigin.NetPlay,0);}catch(Exception e){Events.Log("CT weather release "+e.Message);}weatherApplied=false;}
 }
 void WorldTick(float t){
  if(host||!actor||!ready||!linked||!connected||movie||theirMovie||!gotWorld||worldError||t-worldAt>2||remoteScene!=SceneKey()){worldReadySince=0;return;} if(worldReadySince==0){worldReadySince=t;return;}if(t-worldReadySince<1.5f)return;
  if(t<applyAt)return;applyAt=t+.25f;
  var tm=Clock();if(!tm)return;
  bool busy=remoteBusy||tm.IsSpendingTimeCinematically||tm.IsFastForwardingTimeCinematically||WeatherManager.IsFastForwardingTimeCinematically;
  if(busy){worldNote="休息或过场中，延后校准";return;}
  try{
   if(WorldWire.ShouldSync(tm.GameTime,remoteTime,t-worldAt,true,false,forceWorld)){
    float before=tm.GameTime;
    tm.SetGameTime(remoteTime,0,0);
    float after=tm.GameTime;
    Events.Log("CT world clock "+before+" -> "+after+" host="+remoteTime);
    if(Math.Abs(after-remoteTime)>5){worldError=true;worldNote="时间接口未通过校准";return;}
    worldNote="时间已跟随房主";
   }
   var wm=WeatherManager.Instance;
   if(wm&&remoteWeather>0&&Enum.IsDefined(typeof(WeatherZoneData.WeatherType),remoteWeather)&&(int)WeatherManager.WeatherType!=remoteWeather&&(wm.forcedInifiniteStateDef==null||wm.forcedInifiniteStateDefOrigin==WeatherManager.ForcedInifiniteStateOrigin.NetPlay)){
    var zone=wm.CurrentWeatherZoneData;
    if(zone){var def=zone.GetWeatherStateDefinitionFor((WeatherZoneData.WeatherType)remoteWeather);
     if(def!=null){wm.ForceInfiniteWeatherState(def,WeatherManager.ForcedInifiniteStateOrigin.NetPlay,.35f);weatherApplied=true;Events.Log("CT weather host="+remoteWeather+" effective="+(int)WeatherManager.WeatherType);}}
   }
   forceWorld=false;
  }catch(Exception e){worldError=true;worldNote="世界同步异常，已暂停";Events.Log("CT world "+e);}
 }
 string WorldLabel(){
  var tm=Clock();if(!tm)return "等待世界";
  int minute=(int)(tm.GameTime/60)%1440;
  return (host?"房主时间 ":"本地时间 ")+$"{minute/60:D2}:{minute%60:D2}"+(!host&&gotWorld?"  Δ "+Math.Abs(tm.GameTime-remoteTime).ToString("F0")+"s":"");
 }
}
