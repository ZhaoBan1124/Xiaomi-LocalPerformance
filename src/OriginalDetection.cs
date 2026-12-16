using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LocalPerformance {
 // Original PC Manager 5.8.1.140: vB/PM/TM/XH/rD/xB/CB/oB.
 // Inputs exclusively come from the same SvrCModule APIs and notifications.
 public static class OriginalDetection {
  public static string Model(Hardware h){return h.Text("get_home_info","pc_model");}
  public static bool? Charging(Hardware h){int value=h.Value("register_battery_notify","if_battery");return value==0?true:value==1?(bool?)false:null;}
  public static int[] AllowedModes(Hardware h){
   string model=Model(h);if(model.Length==0)return new int[0];
   if(!Charging(h).HasValue||Charging(h)==true&&!new[]{0,1}.Contains(h.Value("get_workLoad_mode_decepticon_enable","enable")))return new int[0];
   bool charging=Charging(h)==true,rated=h.Value("get_workLoad_mode_decepticon_enable","enable")==1;
   bool smart=h.Value("is_support_longbatterylife_and_intelligent","result")==1||new[]{"TM2409","TM2411","TM2424","TM2425","TM2426","TM2427","TM2428"}.Contains(model);
   if(!smart&&h.Value("is_support_longbatterylife_and_intelligent","result")!=0)return new int[0];
   if(smart)return charging&&rated?new[]{0,10,3}:new[]{11,10,2};
   if(new[]{"TM2421","TM2420"}.Contains(model))return charging&&rated?new[]{0,1,2}:new[]{11,1,2};
   if(new[]{"TM2422","TM2423"}.Contains(model))return charging&&rated?new[]{0,10,2}:new[]{11,10,2};
   bool excludeBeast=new[]{"TM2417","TM2420","TM2421","TM2422","TM2423"}.Contains(model);
   return excludeBeast?new[]{0,1,2}:new[]{0,1,2,3};
  }
  public static string BatteryColor(int percent,string modeColor){return percent>=0&&percent<=20?"#FA311B":modeColor;}
  public static string BatteryTitle(Hardware h){int percent=h.Value("register_battery_notify","battery_percentage"),time=h.Value("register_battery_notify","remain_time");if(!Charging(h).HasValue||percent<0||percent>100)return "电池状态未知";if(Charging(h)==true&&time==0&&percent<100&&h.Value("get_charging_protect","mode")<0)return "充电状态未知";if(Charging(h)==true&&time==0)return percent==100?"已充满":h.Value("get_charging_protect","mode")==1?"养护充电生效中":"智能充电生效中";return (time>=0?(time/3600).ToString():"-")+" 时 "+(time>=0?((time%3600)/60).ToString():"-")+" 分";}
  public static string CapacityRatio(Hardware h){
   Dictionary<string,object> data;if(!h.TryFresh("get_battery_info",out data))return "";object raw;if(!data.TryGetValue("items",out raw))return "";
   var items=raw as object[];if(items==null||items.Length==0)return "";var battery=items[0] as Dictionary<string,object>;if(battery==null)return "";object full,design;if(!battery.TryGetValue("full_charged_capacity",out full)||!battery.TryGetValue("design_capacity",out design))return "";
   double fullValue,designValue;if(!double.TryParse(Convert.ToString(full,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out fullValue)||!double.TryParse(Convert.ToString(design,CultureInfo.InvariantCulture),NumberStyles.Float,CultureInfo.InvariantCulture,out designValue)||double.IsInfinity(fullValue)||double.IsInfinity(designValue))return "";return FormatCapacity(fullValue,designValue);
  }
  internal static string FormatCapacity(double fullValue,double designValue){
   return designValue>0&&fullValue>0?(100*fullValue/designValue).ToString("0.0",CultureInfo.InvariantCulture)+"%":"";
  }
  public static Dictionary<string,object> Evidence(Hardware h){
   var result=new Dictionary<string,object>();foreach(var method in new[]{"register_battery_notify","get_workLoad_mode","get_workLoad_mode_decepticon_enable","is_support_ai_brightness","get_aibrightness_state","get_turbo_engine_enable","register_turbo_engine_changed","is_support_hyper_charging","get_charging_protect","get_charging_threshold","get_battery_health_status","get_battery_original_info","get_first_set_powersave","is_support_longbatterylife_and_intelligent","register_intelligent_acceleration_status"}){Dictionary<string,object> data;if(h.TryFresh(method,out data))result[method]=data;}
   Dictionary<string,object> battery;if(h.TryFresh("get_battery_info",out battery)&&battery.ContainsKey("items"))result["get_battery_info"]=battery["items"];result["get_home_info"]=new{pc_model=Model(h)};return result;
  }
 }
 public sealed class OriginalPrompt:Exception {
  public readonly string Kind;public OriginalPrompt(string kind,string message):base(message){Kind=kind;}
 }
}
