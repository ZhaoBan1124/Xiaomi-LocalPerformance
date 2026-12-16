using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 // This file is used by explicit local inspection and the installer preflight.
 // It never creates a service object, opens an OEM pipe or executes an observed path.
 internal static class ServiceInventory {
  internal const string Device="MiDeviceService",Support="MiService";
  const string Key=@"SOFTWARE\Classes\AppID\";
  const uint Connect=1, QueryStatus=4;
  static readonly Dictionary<string,string> Ids=new Dictionary<string,string>{
   {Device,"{8325D04D-65F4-4A30-A0BE-2772A4C10661}"},
   {Support,"{16B321D6-8D52-4FDE-BB47-64F887C33FC4}"}
  };
  [StructLayout(LayoutKind.Sequential)]
  struct State {internal uint type,state,controls,win32,specific,checkpoint,hint,pid,flags;}
  [DllImport("advapi32.dll",ExactSpelling=true,SetLastError=true,CharSet=CharSet.Unicode)]
  static extern IntPtr OpenSCManagerW(string machine,string database,uint desired);
  [DllImport("advapi32.dll",ExactSpelling=true,SetLastError=true,CharSet=CharSet.Unicode)]
  static extern IntPtr OpenServiceW(IntPtr scm,string service,uint desired);
  [DllImport("advapi32.dll",ExactSpelling=true,SetLastError=true)]
  static extern bool QueryServiceStatusEx(IntPtr service,int level,out State state,int length,out int needed);
  [DllImport("advapi32.dll",ExactSpelling=true)]
  static extern bool CloseServiceHandle(IntPtr handle);

  internal static void Validate(Map plan) {
   var bindings=((IEnumerable)plan["serviceAppIds"]).Cast<Map>().ToArray();
   if(bindings.Length!=2||bindings.Select(b=>b["service"]).Distinct().Count()!=2)throw new InvalidDataException("Conflicting AppID list.");
   foreach(var b in bindings){
    var role=b["service"] as string;string id;
    if(role==null||!Ids.TryGetValue(role,out id)||!Equals(b["id"],id)||!Equals(b["value"],"LocalService")||
       !Equals(b["kind"],"REG_SZ")||!Equals(b["writeAllowed"],false))
      throw new InvalidDataException("Unexpected AppID policy.");
   }
   var services=((IEnumerable)plan["serviceCandidates"]).Cast<Map>().ToArray();
   if(services.Length!=2||services.Select(item=>item["name"]).Distinct().Count()!=2)throw new InvalidDataException("Unexpected service set.");
   foreach(var service in services){
    string role=service["name"] as string;
    if(role==null||!Ids.ContainsKey(role)||!Equals(service["binary"],role==Device?"vendor/service/MiDeviceService/MiDeviceService.exe":"vendor/service/MiService.exe")||
       !Equals(service["architecture"],role==Device?"x64":"x86"))throw new InvalidDataException("Service target not pinned.");
   }
   var names=((IEnumerable)plan["pipeNames"]).Cast<string>().ToArray();
   if(!names.SequenceEqual(new[]{"E09DF953-5B84-4CB7-A23B-969218E24781","miperf_helper_share_data"}))throw new InvalidDataException("Unknown IPC name.");
  }

  internal static string Status(uint state) {
   switch(state){
    case 1:return "stopped";
    case 2:return "start-pending";
    case 3:return "stop-pending";
    case 4:return "running";
    case 5:return "continue-pending";
    case 6:return "pause-pending";
    case 7:return "paused";
    default:return "unavailable";
   }
  }
  internal static string DriverState(string name){
   if(!DriverInventory.KnownName(name))throw new InvalidDataException("Unexpected driver.");
   return QueryState(name);
  }
  static string InspectScm(string name){
   if(!Ids.ContainsKey(name))throw new InvalidDataException("Unexpected service.");
   return QueryState(name);
  }
  static string QueryState(string name){
   IntPtr scm=IntPtr.Zero,svc=IntPtr.Zero;
   try{
    scm=OpenSCManagerW(null,null,Connect);
    if(scm==IntPtr.Zero)return "unavailable";
    svc=OpenServiceW(scm,name,QueryStatus);
    if(svc==IntPtr.Zero)return Marshal.GetLastWin32Error()==1060?"absent":"unavailable";
    State state;int n;
    return QueryServiceStatusEx(svc,0,out state,Marshal.SizeOf(typeof(State)),out n)?Status(state.state):"unavailable";
   }catch{return "unavailable";}
   finally{if(svc!=IntPtr.Zero)CloseServiceHandle(svc);if(scm!=IntPtr.Zero)CloseServiceHandle(scm);}
  }
  internal static string ImageClass(string command,string managed,string stock){
   if(string.IsNullOrEmpty(command))return "missing";
   if(command.Length>2&&command[0]=='"'&&command[command.Length-1]=='"')command=command.Substring(1,command.Length-2);
   if(command.IndexOf('"')>=0||!command.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return "invalid";
   var category=DeploymentReview.Classify(command,managed,stock);
   return category=="managed"?"per-user-copy":category;
  }
  static string ConfiguredImage(string role,string file,string stockRoot){
   try{
    using(var machine=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))
    using(var entry=machine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+role,false)){
     if(entry==null)return "absent";
     var image=entry.GetValue("ImagePath",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
     return ImageClass(image,Path.Combine(CandidateRuntime.Root,file),Path.Combine(stockRoot,file.Substring("vendor/service/".Length)));
    }
   }catch{return "unavailable";}
  }
  internal static string BindingClass(bool present,bool valuePresent,RegistryValueKind kind,string observed,string role,bool extra){
   if(!present)return "absent";
   if(!valuePresent)return "missing-value";
   if(kind!=RegistryValueKind.String||!String.Equals(observed,role,StringComparison.Ordinal))return "mismatch";
   return extra?"additional-entries":"matches-name";
  }
  static Map InspectAppId(RegistryHive scope,RegistryView view,string role){
   string status="unavailable";
   try{
    using(var root=RegistryKey.OpenBaseKey(scope,view))
    using(var sub=root.OpenSubKey(Key+Ids[role],false)){
     if(sub==null)status="absent";
     else{
      bool has=sub.GetValueNames().Contains("LocalService",StringComparer.OrdinalIgnoreCase);
      var kind=has?sub.GetValueKind("LocalService"):RegistryValueKind.Unknown;
      var value=has?sub.GetValue("LocalService",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string:null;
      status=BindingClass(true,has,kind,value,role,sub.ValueCount!=1||sub.SubKeyCount!=0);
     }
    }
   }catch{status="unavailable";}
   return new Map{{"scope",scope==RegistryHive.LocalMachine?"HKLM":"HKCU"},{"view",view.ToString()},{"role",role},{"appId",Ids[role]},{"state",status}};
  }
  internal static List<Map> ReadBindings(){
   var result=new List<Map>();
   foreach(var scope in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser})
   foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})
   foreach(string role in new[]{Device,Support})result.Add(InspectAppId(scope,view,role));
   return result;
  }
  internal static void AddConflicts(List<Map> bindings,List<string> occupied,List<string> unknown){
   foreach(var item in bindings){
    string key="AppID/"+item["role"]+"/"+item["scope"]+"/"+item["view"];
    if(Equals(item["state"],"unavailable"))unknown.Add(key);
    else if(!Equals(item["state"],"absent"))occupied.Add(key);
   }
  }
  internal static Map Describe(Map plan,Map manifest,Map host,List<Map> bindings){
   var services=new List<Map>();var pipes=new List<Map>();
   var collisions=(List<string>)host["conflicts"];var unknown=(List<string>)host["observationUnavailable"];
   var stock=(string)((Map)manifest["sourceRoots"])["service"];
   foreach(Map entry in (IEnumerable)plan["serviceCandidates"]){
    string role=(string)entry["name"],local=(string)entry["binary"];
    string state=InspectScm(role),image=ConfiguredImage(role,local,stock);
    services.Add(new Map{{"service",role},{"scm",state},{"configuredImage",image},
      {"observedRunning",state=="running"},{"ownerVerified",false},{"candidateMayReuse",false}});
   }
   foreach(string pipe in (IEnumerable)plan["pipeNames"]){
    string status=unknown.Contains("pipe list")?"unavailable":collisions.Contains("Pipe/"+pipe)?"name-present":"absent";
    pipes.Add(new Map{{"name",pipe},{"state",status},{"ownerVerified",false},{"opened",false}});
   }
   int serviceCount=services.Count(s=>!Equals(s["scm"],"absent")&&!Equals(s["scm"],"unavailable"));
   int pending=services.Count(s=>Equals(s["scm"],"start-pending"));
   int idCount=bindings.Where(b=>!Equals(b["state"],"absent")&&!Equals(b["state"],"unavailable")).Select(b=>b["role"]).Distinct().Count();
   bool partial=unknown.Count!=0||services.Any(s=>Equals(s["scm"],"unavailable")||Equals(s["configuredImage"],"unavailable"));
   int pipeCount=pipes.Count(p=>Equals(p["state"],"name-present"));
   bool occupied=collisions.Count!=0||serviceCount!=0||services.Any(s=>!Equals(s["configuredImage"],"absent")&&!Equals(s["configuredImage"],"unavailable"));
   return new Map{{"appIdViews",bindings},{"serviceStates",services},{"endpoints",pipes},{"existingServiceNames",serviceCount},
     {"startingServices",pending},{"occupiedAppIds",idCount},{"observedPipeNames",pipeCount},{"inventoryIncomplete",partial},
     {"observedConflict",occupied},{"activationAllowed",false},{"machineChanges",false},{"protocolVerified",false},
     {"meaning","Explicit local observations only. A matching key, a running process and a pipe name do not establish ownership or a working native backend."}};
  }
 }
}
