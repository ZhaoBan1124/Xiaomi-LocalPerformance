using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using LocalPerformance;
class NativePolicyChecks {
 static Hardware Fixture(string model,int battery,int rated,int support){var h=new Hardware(Dispatcher.CurrentDispatcher);h.Latest["get_home_info"]=new Dictionary<string,object>{{"pc_model",model}};h.Latest["register_battery_notify"]=new Dictionary<string,object>{{"if_battery",battery},{"battery_percentage",80},{"remain_time",0}};h.Latest["get_workLoad_mode_decepticon_enable"]=new Dictionary<string,object>{{"enable",rated}};h.Latest["is_support_longbatterylife_and_intelligent"]=new Dictionary<string,object>{{"result",support}};return h;}
 static void Check(bool value,string name){if(!value)throw new Exception(name);}
 [STAThread]static void Main(string[] args){
  var results=new List<object>();
  var seen=new HashSet<string>();
  foreach(string line in File.ReadAllLines(args[0])){
   var a=line.Split('|');string model=a[0];int battery=int.Parse(a[1]),rated=int.Parse(a[2]),support=int.Parse(a[3]);
   Check(seen.Add(string.Join("|",a.Take(4))),"duplicate input");
   var h=Fixture(model,battery,rated,support);
   var modes=OriginalDetection.AllowedModes(h);
   Check(string.Join(",",modes)==a[4],"factory mismatch "+line+" observed "+string.Join(",",modes));
   results.Add(new{model,battery,rated,support,modes});
  }
  Check(seen.Count==296,"incomplete factory matrix");
  var empty=new Hardware(Dispatcher.CurrentDispatcher);Check(OriginalDetection.Charging(empty)==null,"unknown power stays unknown");Check(OriginalDetection.AllowedModes(empty).Length==0,"no OS power fallback");
  Check(OriginalDetection.BatteryColor(20,"#8482FF")=="#FA311B","20 percent red");Check(OriginalDetection.BatteryColor(21,"#8482FF")=="#8482FF","21 percent mode color");
  var full=Fixture("TM2409",0,1,0);full.Latest["register_battery_notify"]["battery_percentage"]=100;Check(OriginalDetection.BatteryTitle(full)=="已充满","full battery text");full.Latest["register_battery_notify"]["battery_percentage"]=80;full.Latest["get_charging_protect"]=new Dictionary<string,object>{{"mode",1}};Check(OriginalDetection.BatteryTitle(full)=="养护充电生效中","protect text");full.Latest["get_charging_protect"]["mode"]=0;Check(OriginalDetection.BatteryTitle(full)=="智能充电生效中","charge text");full.Latest["register_battery_notify"]["remain_time"]=3605;Check(OriginalDetection.BatteryTitle(full)=="1 时 0 分","native estimate");
  full.Latest["get_battery_info"]=new Dictionary<string,object>{{"items",new object[]{new Dictionary<string,object>{{"design_capacity",95.989},{"full_charged_capacity",99.475}}}}};Check(OriginalDetection.CapacityRatio(full)=="103.6%","native capacity ratio");
  Console.WriteLine(Json.Write(new{groupCases=results,additionalChecks=9,passed=true}));
 }
}
