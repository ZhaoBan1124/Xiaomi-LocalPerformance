// Read-only Restart Manager resource queries. Never request shutdown, restart or a lock release.
using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

class ObserveFileUsers {
 [StructLayout(LayoutKind.Sequential)]
 struct UniqueProcess {public uint pid;public System.Runtime.InteropServices.ComTypes.FILETIME start;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Info {
  public UniqueProcess process;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string application;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string service;
  public int type;public uint status;public uint session;
  [MarshalAs(UnmanagedType.Bool)]public bool restartable;
 }
 [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]
 static extern int RmStartSession(out uint handle,uint flags,StringBuilder key);
 [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]
 static extern int RmRegisterResources(uint handle,uint count,string[] files,uint appCount,IntPtr apps,uint serviceCount,IntPtr names);
 [DllImport("rstrtmgr.dll",CharSet=CharSet.Unicode)]
 static extern int RmGetList(uint handle,out uint needed,ref uint supplied,[In,Out]Info[] list,ref uint reasons);
 [DllImport("rstrtmgr.dll")]
 static extern int RmEndSession(uint handle);
 static readonly string[] allowed={"LocalPerformance","MiAIBrightness","MiDeviceService","MiService","MiScenarioRecognition","OSDLauncher","OSDUtility","PerfWndHelper","XiaomiPCManager","XiaomiPcHost","MiUserLogon"};
 const string expected="4182AA57DC00AB46054E2142382F1F69C281A6126ED1E408BA19BDA252CF8364";
 static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");}
 class Item{public string sourceRoot{get;set;} public string sourceRelativePath{get;set;} public string destination{get;set;}public string sha256{get;set;}}
 class Inventory{public Dictionary<string,string> sourceRoots{get;set;}public Item[] files{get;set;}}
 class Observation {
  public string file{get;set;} public int status{get;set;} public bool sessionClosed{get;set;}
  public string[] observed{get;set;} public string[] serviceNames{get;set;} public int unattributed{get;set;}
 }
 static Observation Query(string file,string[] paths){
  var names=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
  var services=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
  int unknown=0,rc,closed=-1;uint handle;
  rc=RmStartSession(out handle,0,new StringBuilder(33));
  if(rc==0){
   try{
    rc=RmRegisterResources(handle,(uint)paths.Length,paths,0,IntPtr.Zero,0,IntPtr.Zero);
    if(rc==0){
     uint count=32,needed=0,reason=0;
     Info[] processes=new Info[count];
     rc=RmGetList(handle,out needed,ref count,processes,ref reason);
     if(rc==234&&needed>0&&needed<=512){
      count=needed;processes=new Info[count];
      rc=RmGetList(handle,out needed,ref count,processes,ref reason);
     }
     if(rc==0)for(int n=0;n<count;n++){
      var info=processes[n];
      if(info.service=="MiService"||info.service=="MiDeviceService")services.Add(info.service);
      try{
       using(var p=Process.GetProcessById((int)info.process.pid)){
        string name=p.ProcessName;
        if(!allowed.Contains(name,StringComparer.OrdinalIgnoreCase)){unknown++;continue;}
        try{
         long started=((long)info.process.start.dwHighDateTime<<32)|(uint)info.process.start.dwLowDateTime;
         if(p.StartTime.ToFileTimeUtc()!=started){unknown++;continue;}
        }catch(System.ComponentModel.Win32Exception){
         // Keep an explicit service match. Do not substitute an unverified PID for a process name.
         unknown++;continue;
        }
        names.Add(name);
       }
      }catch{unknown++;}
     }
    }
   }finally{closed=RmEndSession(handle);}
  }
  return new Observation{file=file,status=rc,sessionClosed=closed==0,observed=names.ToArray(),serviceNames=services.ToArray(),unattributed=unknown};
 }
 static int queries=0,empty=0,unresolved=0;
 static List<object> matches=new List<object>();
 static void Other(string prefix,string[] paths){
  if(paths.Length==0)return;
  var r=Query("",paths);queries++;
  if(r.status!=0||!r.sessionClosed){unresolved+=paths.Length;return;}
  if(r.observed.Length+r.serviceNames.Length+r.unattributed==0){empty+=paths.Length;return;}
  if(paths.Length>1){
   int mid=paths.Length/2;Other(prefix,paths.Take(mid).ToArray());Other(prefix,paths.Skip(mid).ToArray());return;
  }
  if(r.observed.Length+r.serviceNames.Length==0){unresolved++;return;}
  string name=Path.GetFileName(paths[0]);
  if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"\A[\w .-]+\.(exe|dll)\z",System.Text.RegularExpressions.RegexOptions.IgnoreCase)){unresolved++;return;}
  matches.Add(new{file=prefix+name,sha256=Hash(File.ReadAllBytes(paths[0])),holders=r.observed,services=r.serviceNames});
 }
 static int Main(string[] a){
  if(a.Length<1||a.Length>2||(a.Length==2&&a[1]!="--review-neighbors"))return 2;
  byte[] data=File.ReadAllBytes(a[0]);var digest=Hash(data);if(digest!=expected&&digest!="945E9E2CAF1CA98A0B0723F5DC098E7F9966188609B06BBA49E34D732A4031E1")return 3;
  var js=new JavaScriptSerializer();
  var m=js.Deserialize<Inventory>(Encoding.UTF8.GetString(data).TrimStart('\uFEFF'));
  if(a.Length==2){
   var known=new HashSet<string>(m.files.Select(x=>x.destination),StringComparer.OrdinalIgnoreCase);
   int candidates=0;
   foreach(string key in new[]{"device","service","pcmanager"}){
    string prefix=key=="device"?"vendor/service/MiDeviceService/":"vendor/"+key+"/";
    string dir=m.sourceRoots[key];
    if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("Redirected installation");
    var add=Directory.GetFiles(dir).Where(x=>new[]{".exe",".dll"}.Contains(Path.GetExtension(x),StringComparer.OrdinalIgnoreCase)&&
       (File.GetAttributes(x)&FileAttributes.ReparsePoint)==0&&!known.Contains(prefix+Path.GetFileName(x))).OrderBy(x=>x).ToArray();
    candidates+=add.Length;
    for(int i=0;i<add.Length;i+=16)Other(prefix,add.Skip(i).Take(16).ToArray());
   }
   Console.WriteLine(js.Serialize(new{utc=DateTime.UtcNow.ToString("o"),candidates,queries,empty,unresolved,matches,
    scope="Unlisted top-level vendor images in the three known source roots. Batch queries split only on observed use. A negative sample never proves dispensability."}));
   return 0;
  }
  var items=new List<object>();
  foreach(var r in m.files){
   if(!r.destination.EndsWith(".dll",StringComparison.OrdinalIgnoreCase)&&!r.destination.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&
       !r.destination.EndsWith(".xml",StringComparison.OrdinalIgnoreCase)&&!r.destination.EndsWith(".bin",StringComparison.OrdinalIgnoreCase)&&
       !r.destination.EndsWith(".ini",StringComparison.OrdinalIgnoreCase)&&!r.destination.EndsWith(".7z",StringComparison.OrdinalIgnoreCase))continue;
   if(r.destination.IndexOf("/api-ms-win-",StringComparison.OrdinalIgnoreCase)>=0)continue;
   string path=Path.Combine(m.sourceRoots[r.sourceRoot],r.sourceRelativePath);
   if(!String.Equals(Hash(File.ReadAllBytes(path)),r.sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Mismatched source file");
   items.Add(Query(r.destination,new[]{path}));
  }
  Console.WriteLine(js.Serialize(new{utc=DateTime.UtcNow.ToString("o"),manifest=digest,files=items,
   scope="Restart Manager live file users on the stock host. Only approved process or service labels. This is not proof of DLL mapping, inference, necessity or IPC ownership."}));
  return 0;
 }
}
