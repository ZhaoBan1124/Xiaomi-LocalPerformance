using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 public static class CandidateRuntime {
  // No configuration file or command-line flag grants native deployment approval.
  public static readonly bool DeploymentValidated=false;
  public const string Version=ReleaseIdentity.Product;
  public static string BuildVersion{get{return typeof(CandidateRuntime).Assembly.GetName().Version.ToString();}}
  const string CatalogHash="4182AA57DC00AB46054E2142382F1F69C281A6126ED1E408BA19BDA252CF8364";
  const string PlanHash="FA2D63433F1390057E43048F90E0479B28EBEC2C3C10D14A53E44932A156831E";
  public static string Root {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime");}}
  static readonly StringComparer IgnoreCase=StringComparer.OrdinalIgnoreCase;
  static string Hash(string p){
   using(var h=SHA256.Create())using(var s=File.OpenRead(p))
    return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");
  }
  static void Plain(string path){
   if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
    throw new InvalidDataException("Runtime redirection refused.");
  }
  static Map Pinned(string name,string expected){
   string file=Path.Combine(Root,name);
   if(!File.Exists(file))throw new InvalidDataException("Missing: "+name);
   Plain(file);
   using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
   using(var h=SHA256.Create()){
    if(!IgnoreCase.Equals(BitConverter.ToString(h.ComputeHash(stream)).Replace("-",""),expected))
     throw new InvalidDataException("Catalog hash mismatch: "+name);
    stream.Position=0;
    using(var reader=new StreamReader(stream)){
     var data=Json.Read(reader.ReadToEnd());
     if(Json.Int(data,"schemaVersion")!=2 || (string)data["candidate"]!=Version)
      throw new InvalidDataException("Unsupported catalog version.");
     return data;
    }
   }
  }
  static IEnumerable<Map> Rows(Map data,string key){return ((IEnumerable)data[key]).Cast<Map>();}
  static HashSet<string> Inventory(){
   var files=new HashSet<string>(IgnoreCase);
   var pending=new Stack<string>();pending.Push(Root);
   while(pending.Count!=0){
    string folder=pending.Pop();
    foreach(string file in Directory.EnumerateFileSystemEntries(folder)){
     Plain(file);
     if(Directory.Exists(file)){pending.Push(file);continue;}
     string relative=file.Substring(Root.Length+1).Replace('\\','/');
     if(!files.Add(relative))throw new InvalidDataException("Duplicate file path.");
    }
   }
   return files;
  }
  static void RequireEntry(Dictionary<string,Map> files,string relative,string architecture=null){
   Map row;
   if(!files.TryGetValue(relative,out row)||(architecture!=null&&(string)row["architecture"]!=architecture))
    throw new InvalidDataException("Unresolved deployment reference: "+relative);
  }
  static void CheckPlan(Map plan,Dictionary<string,Map> files){
   foreach(string key in new[]{"approved","automaticServiceRegistration","automaticDriverInstallation","reuseExistingVendorServices","writeVendorRegistry"})
    if(!object.Equals(plan[key],false))throw new InvalidDataException("Refusing unapproved operation.");
   foreach(Map service in Rows(plan,"serviceCandidates")){
    RequireEntry(files,(string)service["binary"],(string)service["architecture"]);
    if(service.ContainsKey("entryLibrary"))RequireEntry(files,(string)service["entryLibrary"],(string)service["architecture"]);
   }
   foreach(Map driver in Rows(plan,"driverCandidates"))
    foreach(string file in (IEnumerable)driver["files"])RequireEntry(files,file);
   foreach(var group in (Map)plan["featureFiles"])
    foreach(string file in (IEnumerable)group.Value)RequireEntry(files,file);
   foreach(Map reg in Rows(plan,"registryCandidates")){
    string prefix=(string)reg["relativeRoot"]+"/";
    if(!files.Any(x=>x.Key.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)&&(string)x.Value["sourceVersion"]==(string)reg["expectedVersion"]))
     throw new InvalidDataException("Deployment root version mismatch.");
   }
  }
  // Observe names only. Do not follow a registry path, open an existing pipe or call a service.
  public static Map ObserveHost(){
   var collisions=new List<string>();var unknown=new List<string>();
   string[] products={"XiaomiPCManager","MiService"};
   foreach(RegistryView view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
    try{using(var h=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view)){
     foreach(string product in products)foreach(string parent in new[]{@"SOFTWARE\Timi Personal Computing\Update\Clients\",@"SOFTWARE\MI\Update\Clients\",@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\"}){
      using(var k=h.OpenSubKey(parent+product)){
       if(k!=null)collisions.Add(view+"/"+parent+product+(k.GetValueNames().Contains("InstallPath",IgnoreCase)?"/InstallPath":""));
      }
     }
     foreach(string product in new[]{"MiDeviceService","MiService"})
      using(var k=h.OpenSubKey(@"SOFTWARE\MI\"+product))if(k!=null)collisions.Add(view+"/MI/"+product);
    }}catch{unknown.Add(view.ToString());}
   }
   foreach(string name in new[]{"MiDeviceService","MiService","MiServiceDaemon","XiaomiBusEnumerator","XiaomiEcIo","xiaomisysmon","VirtualControlHID"}){
    try{using(var k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+name))
     if(k!=null)collisions.Add("SCM/"+name);
    }catch{unknown.Add("SCM/"+name);}
   }
   try{
    var all=Directory.GetFiles(@"\\.\pipe\").Select(p=>p.Substring(p.LastIndexOf('\\')+1)).ToArray();
    foreach(string name in new[]{"E09DF953-5B84-4CB7-A23B-969218E24781","miperf_helper_share_data"})
     if(all.Contains(name,IgnoreCase))collisions.Add("Pipe/"+name);
   }catch{unknown.Add("pipe list");}
   return new Map{{"conflicts",collisions},{"observationUnavailable",unknown},
    {"cleanHostProven",false},{"state",collisions.Count>0?"conflict":unknown.Count>0?"incomplete":"no-known-names"}};
  }
  public static Map Inspect(){return Inspect(true);}
  static Map Inspect(bool includeSystemFiles){
   var failures=new List<string>();int checkedFiles=0,matches=0,imports=0;
   var report=new Map{{"candidateVersion",Version},{"releaseVersion",ReleaseIdentity.Release},{"channel",ReleaseIdentity.Channel},{"buildVersion",BuildVersion},{"checkedUtc",DateTime.UtcNow.ToString("o")}};
   try{
    Plain(AppDomain.CurrentDomain.BaseDirectory);
    if(!Directory.Exists(Root))throw new InvalidDataException("Missing: runtime");
    Plain(Root);
    var manifest=Pinned("vendor-manifest.json",CatalogHash);
    var plan=Pinned("deployment-plan.json",PlanHash);
    if(!object.Equals(manifest["runtimeApproved"],false))throw new InvalidDataException("Unapproved catalog.");
    var actual=Inventory();actual.Remove("vendor-manifest.json");actual.Remove("deployment-plan.json");
    var files=new Dictionary<string,Map>(IgnoreCase);
    foreach(var row in Rows(manifest,"files")){
     string key=(string)row["destination"];
     if(!key.StartsWith("vendor/")||key.Contains("..")||key.Contains(":")||key.Contains("\\")||files.ContainsKey(key))
      throw new InvalidDataException("Invalid catalog path.");
     files.Add(key,row);
     if(!actual.Remove(key)){failures.Add("Missing: "+key);continue;}
     string path=Path.Combine(Root,key.Replace('/','\\'));checkedFiles++;
     if(new FileInfo(path).Length!=Convert.ToInt64(row["bytes"])||!IgnoreCase.Equals(Hash(path),(string)row["sha256"]))
      failures.Add("Hash mismatch: "+key);
     else matches++;
    }
    if(files.Count==0||actual.Count>0)failures.Add("Empty catalog or unexpected files: "+actual.Count);
    CheckPlan(plan,files);
    var systemImports=includeSystemFiles?new HostImports():null;
    foreach(var edge in Rows(manifest,"edges")){
     if((string)edge["resolution"]=="unknown")throw new InvalidDataException("Unknown import.");
     if(!edge.ContainsKey("target")){
      string source=(string)edge["source"];
      RequireEntry(files,source);
      if(systemImports!=null)systemImports.Add(source,(string)files[source]["architecture"],(string)edge["name"],(string)edge["kind"],(string)edge["resolution"]);
      continue;
     }
     string from=(string)edge["source"],to=(string)edge["target"];
     RequireEntry(files,to,(string)files[from]["architecture"]);
     if(!IgnoreCase.Equals(Path.GetDirectoryName(from),Path.GetDirectoryName(to))||!IgnoreCase.Equals(Path.GetFileName(to),(string)edge["name"]))
      throw new InvalidDataException("Import layout mismatch.");
     imports++;
    }
    report["expectedFiles"]=files.Count;
    if(systemImports!=null)report["systemImports"]=systemImports.Report();
   }catch(InvalidDataException ex){failures.Add(ex.Message);}
    catch(Exception ex){failures.Add("Cannot validate runtime: "+ex.GetType().Name);}
   bool? boardMatch=null;string webview=null;
   try{using(var query=new ManagementObjectSearcher("SELECT Product FROM Win32_BaseBoard"))
    using(var results=query.Get())foreach(ManagementObject item in results){
     string board=Convert.ToString(item["Product"]);if(board.Length>0)boardMatch=IgnoreCase.Equals(board,"TM2409");break;
    }}catch{}
   try{webview=CoreWebView2Environment.GetAvailableBrowserVersionString();}catch{}
   report["webView2Version"]=webview;report["webView2Detected"]=!string.IsNullOrEmpty(webview);
   report["host"]=ObserveHost();report["packageIntegrity"]=failures.Count==0?"verified":"failed";
   report["integrityScope"]="Pinned plan, catalog, vendor bytes, relative layout and private PE import edges only";
   report["checkedFiles"]=checkedFiles;report["matchedFiles"]=matches;report["localImportEdges"]=imports;
   report["failures"]=failures;report["boardMatchesTarget"]=boardMatch;report["deploymentValidated"]=DeploymentValidated;
   report["readyForNativeFunctions"]=false;report["nativeModulesStarted"]=false;report["existingVendorServicesReused"]=false;
   report["originalInstallationFallback"]=false;report["modelsLoadedByCandidate"]=false;report["hardwareChangedByCandidate"]=false;
   report["inference"]="not-tested";report["networkRequirement"]="unknown";report["hardwareEffects"]="not-tested";
   report["blockingReason"]=failures.Count>0?"Managed files failed verification.":boardMatch!=true?"Hardware unsupported or unknown. Native deployment blocked.":"Deployment blocked. Service, driver, global registry and IPC relocation are unverified.";
   return report;
  }
  public static string RequireNativeRuntime(){
   // The full system file inventory belongs to setup and explicit diagnostics. Avoid repeating it at every login.
   var result=Inspect(DeploymentValidated);
   if(!Directory.Exists(Root))throw new Exception("此副本缺少原厂运行组件，仅可测试界面。");
   if((string)result["packageIntegrity"]!="verified")throw new Exception("组件缺失或校验失败，请查看 --dependency-report 报告。");
   if(!object.Equals(result["boardMatchesTarget"],true))throw new Exception("当前设备不受支持或型号未知，仅可检查应用界面和文件。");
   if(!DeploymentValidated || !object.Equals(result["readyForNativeFunctions"],true))
    throw new Exception("原厂服务、驱动和通信路径尚未完成独立部署验证，性能、充电与 AI 暂不可用。");
   return Path.Combine(Root,"vendor","pcmanager");
  }
 }
}
