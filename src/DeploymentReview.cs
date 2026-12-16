using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Diagnostics;
using Microsoft.Win32;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 // No service, driver or registry writes. The output contains relative managed paths only.
 internal static class DeploymentReview {
  internal const string PcKey=@"SOFTWARE\Timi Personal Computing\Update\Clients\XiaomiPCManager";
  internal const string ServiceKey=@"SOFTWARE\Timi Personal Computing\Update\Clients\MiService";
  static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
  static IEnumerable<Map> Rows(Map o,string key){return ((IEnumerable)o[key]).Cast<Map>();}
  static string Normalize(string path){return Path.GetFullPath(path).TrimEnd('\\');}
  static bool Same(string a,string b){return CI.Equals(Normalize(a),Normalize(b));}
  static Map ObserveProduct(RegistryView view,string key,string version,string relative,string stock){
   var result=new Map{{"view",view.ToString()},{"product",Path.GetFileName(key)},{"installRoot","absent"},{"expectedVersion",version},{"relativeRoot",relative},{"version","absent"}};
   try{
    using(var hive=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view))
    using(var product=hive.OpenSubKey(key,false)){
     if(product==null)return result;
     var path=product.GetValue("InstallPath",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
     var actual=product.GetValue("Version",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
     result["version"]=actual==null?"missing":version==actual?"match":"different";
     // A live value is classified, never used as a source of files.
     result["installRoot"]=Classify(path,Path.Combine(CandidateRuntime.Root,relative),stock);
    }
   }catch{result["installRoot"]="unavailable";result["version"]="unavailable";}
   return result;
  }
  internal static string Classify(string path,string managed,string stock){
   if(string.IsNullOrWhiteSpace(path))return "missing";
   if(path.Length<4||!Char.IsLetter(path[0])||path[1]!=':'||path[2]!='\\'||path.Substring(2).IndexOf(':')>=0||
      path.Any(c=>Char.IsControl(c)||c=='%'||c=='"')||path.Contains("/")||
      path.Split('\\').Any(s=>s=="."||s==".."||s.EndsWith(".")||s.EndsWith(" ")))return "invalid";
   try{return Same(path,managed)?"managed":Same(path,stock)?"stock":"other";}
   catch{return "invalid";}
  }
  internal static List<Map> ObserveData(){
   var observations=new List<Map>();
   string basePath=Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
   foreach(string name in new[]{"MiDeviceService","MiService","MiAIBrightness","MiScenarioRecognition","SvrCModule"}){
    string state="unavailable";
    try{
     if(String.IsNullOrEmpty(basePath))throw new IOException();
     string parent=Path.Combine(basePath,"MI");
     if((File.GetAttributes(parent)&FileAttributes.ReparsePoint)!=0)state="redirected";
     else{
      var a=File.GetAttributes(Path.Combine(parent,name));
      state=(a&FileAttributes.ReparsePoint)!=0?"redirected":(a&FileAttributes.Directory)!=0?"directory":"unexpected-file";
     }
    }catch(FileNotFoundException){state="absent";}catch(DirectoryNotFoundException){state="absent";}catch{}
    observations.Add(new Map{{"name",name},{"state",state}});
   }
   return observations;
  }
  static List<string> RunningNames(){
   var found=new List<string>();
   foreach(string name in new[]{"MiService","MiDeviceService","XiaomiPCManager","XiaomiPcHost","MiAIBrightness","MiScenarioRecognition","PerfWndHelper","OSDLauncher","OSDUtility"}){
    var processes=Process.GetProcessesByName(name);
    if(processes.Length>0)found.Add(name);
    foreach(var p in processes)p.Dispose();
   }
   return found;
  }
  internal static Map Describe(Map manifest,Map plan,Dictionary<string,Map> files){
   var paths=new List<Map>();var services=new List<Map>();var drivers=new List<Map>();var features=new Map();
   var links=new Dictionary<string,List<string>>(CI);
   foreach(var key in files.Keys)links.Add(key,new List<string>());
   foreach(var e in Rows(manifest,"edges"))if(e.ContainsKey("target"))links[(string)e["source"]].Add((string)e["target"]);
   foreach(var kv in (Map)plan["featureFiles"]){
    var pending=new Stack<string>(((IEnumerable)kv.Value).Cast<string>());
    var reached=new HashSet<string>(CI);
    while(pending.Count>0){
     string key=pending.Pop();if(!reached.Add(key))continue;
     foreach(var dependency in links[key])pending.Push(dependency);
    }
    features[kv.Key]=new Map{{"direct",((IEnumerable)kv.Value).Cast<string>().Count()},{"withPrivateImports",reached.Count},
      {"bytes",reached.Sum(n=>Convert.ToInt64(files[n]["bytes"]))},{"files",reached.OrderBy(n=>n,CI).ToArray()}};
   }
   foreach(var r in Rows(plan,"registryCandidates")){
    string k=(string)r["key"],version=(string)r["expectedVersion"],rel=(string)r["relativeRoot"];
    bool pc=k==PcKey;
    if((!pc&&k!=ServiceKey)||rel!=(pc?"vendor/pcmanager":"vendor/service")||(string)r["hive"]!="HKLM"||
       (string)r["view"]!="Registry64"||(string)r["valueName"]!="InstallPath"||(string)r["versionValue"]!="Version")
      throw new InvalidDataException("Invalid product binding.");
    var stock=(string)((Map)manifest["sourceRoots"])[pc?"pcmanager":"service"];
    foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32})paths.Add(ObserveProduct(view,k,version,rel,stock));
   }
   if(paths.Count!=4)throw new InvalidDataException("Expected two product registrations.");
   foreach(var s in Rows(plan,"serviceCandidates")){
    string name=(string)s["name"],exe=(string)s["binary"];
    if(!Equals(s["deployable"],false)||!files.ContainsKey(exe))throw new InvalidDataException("Invalid service approval or target.");
    services.Add(new Map{{"name",name},{"binary",exe},{"architecture",s["architecture"]},{"sha256",files[exe]["sha256"]},
     {"entryLibrary",s.ContainsKey("entryLibrary")?s["entryLibrary"]:null},{"dependenciesObserved",s["observedDependencies"]},
     {"accountObserved",s["observedAccount"]},{"installation","not-authorized"},{"ownership","none"}});
   }
   foreach(var d in Rows(plan,"driverCandidates")){
    if(!Equals(d["deployable"],false))throw new InvalidDataException("Unapproved driver operation.");
    var parts=((IEnumerable)d["files"]).Cast<string>().ToArray();
    drivers.Add(new Map{{"name",d["name"]},{"files",parts},{"hasInfCatalogAndSys",new[]{".inf",".cat",".sys"}.All(x=>parts.Any(p=>CI.Equals(Path.GetExtension(p),x)))},
     {"installation","not-authorized"},{"binding","unverified"}});
   }
   DriverInventory.Describe(drivers,files);
   var roots=ObserveData();
   var running=RunningNames();
   var policy=(Map)plan["diagnosticPolicy"];
   return new Map{{"callbackPolicy",policy["communication"]},{"brightnessPolicy",policy["brightness"]},{"systemBattery",policy["passiveBattery"]},{"registry",paths},{"services",services},{"drivers",drivers},{"observedProcessNames",running},{"machineData",roots},
    {"knownDataAbsent",roots.All(x=>Equals(x["state"],"absent"))},{"groups",features},
    {"pipeNames",plan["pipeNames"]},{"pipeOwnersVerified",false},{"scope","Read-only planning. Includes overlapping import closures, not proof of necessity or actual binding."},
    {"nativeWritesPermitted",false},{"machineStateChanged",false}};
  }
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
  static extern IntPtr LoadLibraryExW(string path,IntPtr file,uint flags);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
  static extern IntPtr FindResourceW(IntPtr module,IntPtr id,string type);
  [DllImport("kernel32.dll")]static extern uint SizeofResource(IntPtr module,IntPtr res);
  [DllImport("kernel32.dll")]static extern IntPtr LoadResource(IntPtr module,IntPtr res);
  [DllImport("kernel32.dll")]static extern IntPtr LockResource(IntPtr resource);
  [DllImport("kernel32.dll")]static extern bool FreeLibrary(IntPtr module);
  static Map InspectResources(){
   string path=Path.Combine(CandidateRuntime.Root,@"vendor\pcmanager\SvrCModule.dll");
   using(var hold=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
   using(var sha=SHA256.Create()){
    if(BitConverter.ToString(sha.ComputeHash(hold)).Replace("-","")!="178B026363C186871E36DFF7DC28232DE621319C03D6BE1844732C51CBC1C489")
     throw new InvalidDataException("Unexpected core image.");
    // Only data-file mapping. Never retry as executable code.
    var module=LoadLibraryExW(path,IntPtr.Zero,0x40);
    if(module==IntPtr.Zero)throw new IOException("Resource-only mapping failed.");
    try{
     if((module.ToInt64()&1L)==0)throw new InvalidDataException("Expected an exclusive data file handle.");
     var resource=FindResourceW(module,new IntPtr(109),"ZIPRES");
     if(resource==IntPtr.Zero||SizeofResource(module,resource)!=241884)throw new InvalidDataException("Missing or incompatible ZIPRES.");
     var start=LockResource(LoadResource(module,resource));
     if(start==IntPtr.Zero)throw new IOException("Resource storage is unavailable.");
     var bytes=new byte[241884];Marshal.Copy(start,bytes,0,bytes.Length);
     var hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
     if(hash!="41395BD0EABB97E94D2C51CA0419F59E1F6D38B5BFA0677D402261C335B84E23")throw new InvalidDataException("UI resource digest mismatch.");
     return new Map{{"id",109},{"type","ZIPRES"},{"sha256",hash},{"length",bytes.Length},{"mapping","data-file-only"}};
    }finally{FreeLibrary(module);}
   }
  }
  static bool NoVendorImages(){
   using(var self=Process.GetCurrentProcess())return !self.Modules.Cast<ProcessModule>().Any(m=>CI.Equals(m.ModuleName,"SvrCModule.dll")||CI.Equals(m.ModuleName,"NativeBridge.dll")||
       m.FileName.IndexOf(@"\runtime\vendor\",StringComparison.OrdinalIgnoreCase)>=0);
  }
  internal static Map Run(){
   var report=CandidateRuntime.Inspect();
   bool ok=Equals(report["packageIntegrity"],"verified");
   if(ok){
    try{
     if(!NoVendorImages())throw new InvalidDataException();
     report["resourceInspection"]=InspectResources();
     if(!NoVendorImages())throw new InvalidDataException();
     report["executableVendorImagesObserved"]=false;
    }catch(Exception e){ok=false;report["inspectionError"]=e.GetType().Name;}
   }
   report["offlineInspection"]=ok?"passed":"failed";
   return report;
  }
  internal static string[] Summarize(Map report){
   var lines=new List<string>();
   if(!Equals(report["packageIntegrity"],"verified")){
    lines.Add("未能确认原厂组件完整性");
    var errors=(List<string>)report["failures"];
    lines.Add(errors.Count==0?"请检查安装目录。":errors[0].StartsWith("Missing: runtime")?"此副本未附带运行组件。":errors[0]);
    lines.Add("请使用同版本的完整安装包进行核对。");
    return lines.ToArray();
   }
   lines.Add("原厂文件    "+report["matchedFiles"]+" / "+report["expectedFiles"]+" 份哈希匹配");
   lines.Add("界面资源    "+(Equals(report["offlineInspection"],"passed")?"原厂提示资源校验通过":"未能确认提示资源"));
   var scan=(Map)report["systemImports"];var issues=(List<Map>)scan["issues"];
   lines.Add("系统依赖    "+(issues.Count==0?scan["matchingHeaderEdges"]+" 项文件引用匹配":"需核对 "+issues[0]["library"]+" 等 "+issues.Count+" 项引用"));
   lines.Add("系统 API    "+(Equals(scan["apiSetState"],"available")?scan["apiSetEdgesPresent"]+" 项接口集引用可用":"有接口集缺失或无法确认"));
   var host=(Map)report["host"];
   var d=(Map)report["deployment"];
   var service=(Map)d["serviceInventory"];
   bool conflict=Equals(host["state"],"conflict")||Equals(service["observedConflict"],true)||((List<string>)d["observedProcessNames"]).Count!=0;
   int starting=(int)service["startingServices"];
   lines.Add("服务注册    "+(Equals(service["inventoryIncomplete"],true)?"部分状态无法读取":
    service["existingServiceNames"]+" 个服务，"+service["occupiedAppIds"]+" 个 AppID"+(starting>0?"，"+starting+" 个正在启动":"")));
   lines.Add("进程通信    "+(((List<Map>)service["endpoints"]).Any(p=>Equals(p["state"],"unavailable"))?"无法核对管道名称":
    (int)service["observedPipeNames"]==0?"未发现同名管道":"发现 "+service["observedPipeNames"]+" 条同名管道，未连接"));
   int complete=((List<Map>)d["drivers"]).Count(item=>Equals(item["hasInfCatalogAndSys"],true));
   var groups=(List<Map>)d["drivers"];
   int linked=groups.Count(r=>r["healthyDevices"]!=null&&Convert.ToInt32(r["healthyDevices"])>0);
   string pnp=groups.Any(r=>r["presentDevices"]==null)?"设备绑定未知":linked+" 组关联在用设备";
   lines.Add("驱动文件    "+complete+" / "+groups.Count+" 组齐全，"+pnp+"，未安装");
   lines.Add("现有环境    "+(conflict?"检测到已有组件或注册项，未接入":!Equals(host["state"],"no-known-names")||Equals(service["inventoryIncomplete"],true)?"检测范围不完整":!Equals(d["knownDataAbsent"],true)?"有原厂数据目录或无法确认":"未发现已知冲突"));
   var machine=(Map)report["notebook"];
   lines.Add("设备识别    "+(Equals(machine["eligible"],true)?machine["family"]+" · "+machine["board"]:"设备不支持或身份未知"));
   lines.Add("原生功能    "+(Equals(report["boardMatchesTarget"],true)?"独立部署待验证":Equals(machine["eligible"],true)?"机型仅支持有限试用":"设备型号不支持或未知"));
   return lines.ToArray();
  }
  internal static int Save(string destination,bool review){
   try{
    if(string.IsNullOrEmpty(destination)||destination.Length<8||!Char.IsLetter(destination[0])||destination[1]!=':'||
       destination[2]!='\\'||destination.Substring(2).Contains(":")||!CI.Equals(Path.GetExtension(destination),".json")||
       destination.Split('\\').Any(n=>n==".."||n=="."||n.EndsWith(" ")||n.EndsWith(".")))return 3;
    string full=Path.GetFullPath(destination);
    for(var d=new DirectoryInfo(Path.GetDirectoryName(full));d!=null;d=d.Parent)
     if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return 3;
    if(full.StartsWith(CandidateRuntime.Root+"\\",StringComparison.OrdinalIgnoreCase))return 3;
    var report=review?Run():CandidateRuntime.Inspect();
    bool ok=Equals(report[review?"offlineInspection":"packageIntegrity"],review?"passed":"verified");
    using(var f=new FileStream(full,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     byte[] bytes=new UTF8Encoding(false).GetBytes(Json.Write(report));f.Write(bytes,0,bytes.Length);
    }
    return ok?0:2;
   }catch{return 3;}
  }
 }
}
