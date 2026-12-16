// Offline replay of local physical observations, never a live control path.
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows.Threading;
using LocalPerformance;
using Map=System.Collections.Generic.Dictionary<string,object>;
class ReplayPower {
 static string Hash(string path){using(var sha=SHA256.Create())using(var file=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");}
 static bool NoBridge(){return !Process.GetCurrentProcess().Modules.Cast<ProcessModule>().Any(m=>m.ModuleName=="SvrCModule.dll"||m.ModuleName=="NativeBridge.dll");}
 static void Need(bool test,string item){if(!test)throw new InvalidDataException(item);}
 static int[] Numbers(object array){return ((IList)array).Cast<object>().Select(Convert.ToInt32).ToArray();}
 static Hardware Empty(){return new Hardware(Dispatcher.CurrentDispatcher);}
 static readonly MethodInfo receive=typeof(Hardware).GetMethod("Receive",BindingFlags.Instance|BindingFlags.NonPublic);
 static void Push(Hardware h,string method,object data){
  receive.Invoke(h,new object[]{method,Json.Write(new{data=data}),-1L});
 }
 [STAThread]static int Main(string[] a){
  try{
   Need(a.Length==4&&!File.Exists(a[3]),"Expected two input files, application hash and new output");
   var image=typeof(Hardware).Assembly.Location;
   Need(!CandidateRuntime.DeploymentValidated&&NoBridge()&&Hash(image)==a[2]&&CandidateRuntime.BuildVersion=="2.0.5.0","Unapproved image");
   int offline=0,qualified=0,insufficient=0;
   foreach(var s in File.ReadLines(a[0])){
    var sample=Json.Read(s);var data=(Map)sample["observations"];var hw=Empty();
    foreach(var m in data){
     if(m.Key=="get_battery_info")hw.Latest[m.Key]=new Map{{"items",((IList)m.Value).Cast<object>().ToArray()}};
     else hw.Latest[m.Key]=(Map)m.Value;
    }
    bool ac=(bool)sample["windowsOnline"];
    var set=OriginalDetection.AllowedModes(hw);
    Need(OriginalDetection.Charging(hw)==ac&&Numbers(sample["modes"]).SequenceEqual(set)&&set.Contains(Json.Int(sample,"mode"))&&
     hw.Value("get_workLoad_mode","mode")==Json.Int(sample,"mode")&&hw.Value("get_battery_health_status","status")==Json.Int(sample,"health")&&
     OriginalDetection.CapacityRatio(hw)==(string)sample["ratio"]&&!hw.NativeActive,"Input disagreed: "+sample["label"]);
    if(!ac)offline++;else if(hw.Value("get_workLoad_mode_decepticon_enable","enable")==1)qualified++;else insufficient++;
   }
   // Treat host samples as an ordered event stream. The probes below exercise the managed callback handlers only.
   var live=Empty();
   var routes=(OemCallbackRouter)typeof(Hardware).GetField("routes",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(live);
   routes.Register("register_battery_notify",1,true);routes.Register("register_workLoad_mode_change",2,true);
   live.Latest["get_home_info"]=new Map{{"pc_model","TM2409"}};
   int total=0,disagreements=0,reconnects=0,powerEdges=0,incompatible=0;
   bool? previous=null,lastNative=null;
   foreach(string s in File.ReadLines(a[1])){
    var r=Json.Read(s);total++;
    bool windows=(string)r["power"]=="Online";bool vendor=(bool)r["ac"];
    if(previous.HasValue&&previous!=windows){
     powerEdges++;live.ObservePowerEdge(windows);
     Need(live.Value("get_workLoad_mode_decepticon_enable","enable")==-1&&OriginalDetection.AllowedModes(live).Length==0,"Old group survived an OS edge");
    }
    previous=windows;
    if(windows!=vendor){disagreements++;Need(!OriginalDetection.Charging(live).HasValue,"Stale OEM signal should not authorize a new selection");continue;}
    Push(live,"register_battery_notify",new{if_battery=vendor?0:1});
    if(vendor){
     if(lastNative==false){reconnects++;Need(OriginalDetection.AllowedModes(live).Length==0,"Rating required on reconnect");}
     int flag=Json.Int(r,"rated");Need(flag==0||flag==1,"Unexpected AC input");
     live.Latest["get_workLoad_mode_decepticon_enable"]=new Map{{"enable",flag}};
    }
    lastNative=vendor;
    var offered=OriginalDetection.AllowedModes(live);
    Need(offered.SequenceEqual(Numbers(r["offered"])),"Reported group mismatch");
    int current=Json.Int(r,"mode");
    Push(live,"register_workLoad_mode_change",new{mode=current});
    if(!offered.Contains(current))incompatible++;
   }
   Need(offline==5&&qualified==11&&insufficient==7&&total==204&&disagreements==2&&powerEdges==8&&reconnects==4&&incompatible==1&&NoBridge(),"Coverage changed");
   var doc=new{passed=true,capturedInputs=offline+qualified+insufficient,battery=offline,rated=qualified,insufficient,transitionRows=total,observedOSEdges=powerEdges,reconnects,
    osAndNativeDisagreements=disagreements,incompatibleTransientMode=incompatible,assemblySha256=Hash(image),inputsSha256=Hash(a[0]),transitionsSha256=Hash(a[1]),
    observedUtc=DateTime.UtcNow.ToString("o"),hardwareChanged=false,nativeBridgeLoaded=false,scope="Previous-day hardware samples. Managed replay of stable values and selected callback ordering. A stale OEM response arriving as a fresh rating still needs separate firmware validation."};
   using(var f=new FileStream(a[3],FileMode.CreateNew,FileAccess.Write))using(var writer=new StreamWriter(f,new UTF8Encoding(false)))writer.Write(Json.Write(doc));
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e.Message);return 2;}
 }
}
