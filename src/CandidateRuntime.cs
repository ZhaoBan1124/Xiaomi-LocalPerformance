using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 public static class CandidateRuntime {
  // No standalone OEM stack is distributed or activated in the public product.
  public static readonly bool DeploymentValidated=false;
  public const string Version=ReleaseIdentity.Product;
  public static string BuildVersion{get{return typeof(CandidateRuntime).Assembly.GetName().Version.ToString();}}
  public static bool HasWebView(){
   try{return !String.IsNullOrWhiteSpace(Microsoft.Web.WebView2.Core.CoreWebView2Environment.GetAvailableBrowserVersionString());}
   catch{return false;}
  }
 }
 internal static class LocalChoice {
  static string FileName{get{return Path.Combine(Program.Data,"local-components.json");}}
  const string mode="installed-oem";
  internal static bool Selected {
   get{
    try{
     string path=FileName;
     if(!File.Exists(path)||new FileInfo(path).Length>1024)return false;
     LocalEnvironment.Plain(path);
     var o=Json.Read(File.ReadAllText(path,Encoding.UTF8));
     return o.Count==3&&Equals(o["selection"],mode)&&Equals(o["catalog"],LocalEnvironment.CatalogHash)&&Equals(o["optIn"],true);
    }catch{return false;}
   }
  }
  internal static void Set(bool yes){
   var f=FileName;
   if(!yes){if(File.Exists(f)){LocalEnvironment.Plain(f);File.Delete(f);}return;}
   Directory.CreateDirectory(Program.Data);LocalEnvironment.Plain(Program.Data);
   var temp=f+"."+Guid.NewGuid().ToString("N");
   try{
    using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     var bytes=Encoding.UTF8.GetBytes(Json.Write(new{selection=mode,catalog=LocalEnvironment.CatalogHash,optIn=true}));
     stream.Write(bytes,0,bytes.Length);stream.Flush(true);
    }
    if(File.Exists(f)){LocalEnvironment.Plain(f);File.Replace(temp,f,null);}else File.Move(temp,f);
   }finally{if(File.Exists(temp))File.Delete(temp);}
  }
 }
 internal static class Authenticode {
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
  struct Subject {internal uint size;[MarshalAs(UnmanagedType.LPWStr)]public string file;internal IntPtr handle,subject;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
  struct Request {
   internal uint size;internal IntPtr policy,sip;internal uint ui,revocation,kind;internal IntPtr file;
   internal uint action;internal IntPtr state,url;internal uint flags,context;internal IntPtr settings;
  }
  [DllImport("wintrust.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
  static extern int WinVerifyTrust(IntPtr hwnd,ref Guid action,ref Request data);
  internal static bool TrustedXiaomi(string name){
   var action=new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
   var file=new Subject{size=(uint)Marshal.SizeOf(typeof(Subject)),file=name};
   var data=new Request{size=(uint)Marshal.SizeOf(typeof(Request)),ui=2,kind=1,flags=0x1000,action=1};
   var p=Marshal.AllocHGlobal((int)file.size);bool written=false;
   try{
    Marshal.StructureToPtr(file,p,false);written=true;data.file=p;
    if(WinVerifyTrust(new IntPtr(-1),ref action,ref data)!=0)return false;
    using(var cert=new X509Certificate2(X509Certificate.CreateFromSignedFile(name)))
     return cert.GetNameInfo(X509NameType.SimpleName,false)=="Xiaomi Communications Co., Ltd.";
   }finally{
    if(data.state!=IntPtr.Zero){data.action=2;WinVerifyTrust(new IntPtr(-1),ref action,ref data);}
    if(written)Marshal.DestroyStructure(p,typeof(Subject));Marshal.FreeHGlobal(p);
   }
  }
 }
 internal sealed class LocalEnvironment {
  internal const string CatalogHash="891C7288ECEF7C6AA65A56576AC790AA3E636C11E133F76AB934221D5A467519";
  internal const string PcVersion="5.8.1.140",SvcVersion="4.1.1.778";
  const string DevicePipe="E09DF953-5B84-4CB7-A23B-969218E24781";
  static readonly StringComparer Eq=StringComparer.OrdinalIgnoreCase;
  internal readonly string PC;
  readonly string support,device;
  readonly Dictionary<string,long> stamps=new Dictionary<string,long>(Eq);
  readonly uint devicePid,servicePid;
  internal readonly int Files,Signatures;
  internal static void Plain(string path){
   for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p))
    if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("本机组件路径有重定向，已停止连接。");
  }
  static string Fingerprint(Stream data){
   using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");
  }
  static string Fingerprint(string file){
   Plain(file);
   using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))return Fingerprint(f);
  }
  static void Require(bool value,string reason){if(!value)throw new InvalidDataException(reason);}
  internal static void VerifyAppFiles(){
   var app=AppDomain.CurrentDomain.BaseDirectory;
   Require(Fingerprint(Path.Combine(app,"NativeBridge.dll"))==ReleasePins.Bridge,"本地桥接文件校验失败，请重新安装。");
   VerifyInterface();
  }
  internal static void VerifyInterface(){
   var app=AppDomain.CurrentDomain.BaseDirectory;
   foreach(var pair in ReleasePins.Web)
     Require(Fingerprint(Path.Combine(app,"ui",pair.Key))==pair.Value,"本地界面文件校验失败，请重新安装。");
  }
  static string Locate(string name,string version,string expected){
   using(var machine=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))
   using(var key=machine.OpenSubKey(@"SOFTWARE\Timi Personal Computing\Update\Clients\"+name,false)){
    Require(key!=null,"未找到 "+name+"，请保留 Windows 模式或安装匹配的原厂环境。");
    var path=key.GetValue("InstallPath",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    Require(!String.IsNullOrWhiteSpace(path)&&Eq.Equals(path.TrimEnd('\\'),expected)&&Equals(key.GetValue("Version"),version),
      name+" 路径或版本不匹配，需要 "+version+"。");
   }
   Plain(expected);return expected;
  }
  [StructLayout(LayoutKind.Sequential)]struct State{public uint type,state,controls,win32,specific,checkpoint,hint,pid,flags;}
  [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern IntPtr OpenSCManagerW(string host,string db,uint rights);
  [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern IntPtr OpenServiceW(IntPtr scm,string service,uint rights);
  [DllImport("advapi32.dll")]static extern bool CloseServiceHandle(IntPtr obj);
  [DllImport("advapi32.dll",ExactSpelling=true)]static extern bool QueryServiceStatusEx(IntPtr obj,int level,out State info,int size,out int bytes);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out uint pid);
  static uint Service(string name,string path){
   using(var machine=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))
   using(var sub=machine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+name,false)){
    Require(sub!=null,"未安装 "+name+"。");
    var image=sub.GetValue("ImagePath",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    Require((Eq.Equals(image,path)||Eq.Equals(image,"\""+path+"\""))&&Equals(sub.GetValue("Type"),16)&&
      Eq.Equals(sub.GetValue("ObjectName") as string,"LocalSystem"),name+" 服务身份不匹配。");
   }
   IntPtr scm=IntPtr.Zero,svc=IntPtr.Zero;State state;int bytes;
   try{
    scm=OpenSCManagerW(null,null,1);
    if(scm!=IntPtr.Zero)svc=OpenServiceW(scm,name,4);
    if(svc==IntPtr.Zero||!QueryServiceStatusEx(svc,0,out state,Marshal.SizeOf(typeof(State)),out bytes)||state.state!=4||state.pid==0)
     throw new InvalidOperationException(name+" 未就绪。请检查原厂服务后重新连接。");
    return state.pid;
   }finally{if(svc!=IntPtr.Zero)CloseServiceHandle(svc);if(scm!=IntPtr.Zero)CloseServiceHandle(scm);}
  }
  void Endpoint(){
   using(var p=new NamedPipeClientStream(".",DevicePipe,PipeDirection.In,PipeOptions.Asynchronous,TokenImpersonationLevel.Anonymous)){
    p.Connect(1200);uint pid;
    Require(GetNamedPipeServerProcessId(p.SafePipeHandle,out pid)&&pid==devicePid,"本机设备通信端点归属不符。");
   }
  }
  static Map Catalog(){
   using(var src=typeof(LocalEnvironment).Assembly.GetManifestResourceStream("LocalCatalog")){
    Require(src!=null&&Fingerprint(src)==CatalogHash,"本机版本清单校验失败。");src.Position=0;
    using(var r=new StreamReader(src,Encoding.UTF8))return Json.Read(r.ReadToEnd());
   }
  }
  static string PcRoot(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"MI","XiaomiPCManager",PcVersion);}
  static string SvcRoot(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Timi Personal Computing","MiService",SvcVersion);}
  internal static LocalEnvironment Verify(){
   VerifyAppFiles();
   Require(NotebookGate.Inspect().Reference,"当前机型暂不支持原厂控制，可继续使用 Windows 电池信息。");
   return new LocalEnvironment();
  }
  private LocalEnvironment(){
   PC=Locate("XiaomiPCManager",PcVersion,PcRoot());support=Locate("MiService",SvcVersion,SvcRoot());device=Path.Combine(support,"MiDeviceService");
   var c=Catalog();Require(Equals(c["board"],"TM2409")&&Equals(c["pcVersion"],PcVersion)&&Equals(c["serviceVersion"],SvcVersion),"本机组件配置不匹配。");
   foreach(Map f in (System.Collections.IEnumerable)c["files"]){
    string area=(string)f["area"],name=(string)f["name"];
    Require(Path.GetFileName(name)==name&&!name.Contains(":")&&new[]{"pcmanager","device","service"}.Contains(area),"非法目录。");
    string path=Path.Combine(area=="pcmanager"?PC:area=="service"?support:device,name);
    if(!File.Exists(path))throw new FileNotFoundException("缺少原厂组件 "+name+"。");
    var file=new FileInfo(path);
    Require(file.Length==Convert.ToInt64(f["length"])&&Fingerprint(path)==(string)f["sha256"],"原厂文件版本或哈希不符："+name);
    if((bool)f["signature"]){Require(Authenticode.TrustedXiaomi(path),"原厂签名校验未通过："+name);Signatures++;}
    stamps.Add(path,file.LastWriteTimeUtc.Ticks);Files++;
   }
   Require(Files==103&&Signatures==12,"原厂组件清单不完整。");
   devicePid=Service("MiDeviceService",Path.Combine(device,"MiDeviceService.exe"));
   servicePid=Service("MiService",Path.Combine(support,"MiService.exe"));
   Endpoint();Check(false);
  }
  internal void Check(bool write){
   Require(Service("MiDeviceService",Path.Combine(device,"MiDeviceService.exe"))==devicePid&&Service("MiService",Path.Combine(support,"MiService.exe"))==servicePid,
       "服务已经重启，请重新连接本机原厂组件。");
   if(write){
    Require(LocalChoice.Selected,"尚未授权本机原厂组件。");
    Locate("XiaomiPCManager",PcVersion,PC);Locate("MiService",SvcVersion,support);
    foreach(var item in stamps)Require(File.GetLastWriteTimeUtc(item.Key).Ticks==item.Value,"原厂文件已更新，请重新校验。");
    Endpoint();
   }
  }
 }
}
