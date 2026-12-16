using System;
using System.Linq;
using Microsoft.Win32;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using LocalPerformance;
using System.IO;
using System.Text;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Security.Cryptography;

[assembly: AssemblyTitle("Xiaomi-LocalPerformance "+LocalPerformance.ReleaseIdentity.Display+" Setup")]
[assembly: AssemblyProduct("Xiaomi-LocalPerformance V2_Demo")]
[assembly: AssemblyVersion(LocalPerformance.ReleaseIdentity.Build)]
[assembly: AssemblyFileVersion(LocalPerformance.ReleaseIdentity.Build)]
[assembly: AssemblyInformationalVersion(LocalPerformance.ReleaseIdentity.Display)]
class SetupBootstrap : IDisposable {
 const string Display=LocalPerformance.ReleaseIdentity.Display;
 const string Title="Xiaomi-LocalPerformance · "+Display;
 static string Quote(string input){
  if(input.Contains("\"")||input.Contains("\r")||input.Contains("\n"))throw new Exception("Invalid path.");
  return "\""+input.TrimEnd('\\')+"\"";
 }
 [STAThread] static int Main(string[] args){
  bool quiet=Array.Exists(args,x=>string.Equals(x,"/quiet",StringComparison.OrdinalIgnoreCase)),noShortcut=false,noStartup=false;
  bool upgradeOnly=false,restart=false,remember=false;
  string import="ask",check=null,inspect=null,maintenance=null;
  try{
   string target=null;
   var flags=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   for(int i=0;i<args.Length;i++){
    string flag=args[i].ToLowerInvariant();
    if(!flags.Add(flag))throw new ArgumentException("Duplicate setup option.");
    if(flag=="/dir"&&i+1<args.Length)target=args[++i];
    else if(flag=="/check"&&i+1<args.Length){check=args[++i];quiet=true;}
    else if(flag=="/inspect"&&i+1<args.Length){inspect=args[++i];quiet=true;}
    else if(flag=="/uninstall"||flag=="/rollback"){
     if(maintenance!=null)throw new ArgumentException("Choose one maintenance action.");
     maintenance=flag.Substring(1);
    }
    else if(flag=="/upgrade")upgradeOnly=true;
    else if(flag=="/restart")restart=true;
    else if(flag=="/remember")remember=true;
    else if(flag=="/noshortcut")noShortcut=true;
    else if(flag=="/nostartup")noStartup=true;
    else if(flag=="/noimport"||flag=="/importv1"||flag=="/importcandidate"){
     if(import!="ask")throw new ArgumentException("Choose a single settings source.");
     import=flag=="/noimport"?"none":flag=="/importv1"?"v1":"candidate";
    }else if(flag!="/quiet")throw new ArgumentException("Use /dir <path>, /check <report.json>, /inspect <report.json>, /upgrade, /restart, /remember, /importv1, /importcandidate, /noimport, /quiet, /noshortcut, /nostartup, /uninstall or /rollback.");
   }
   if(check!=null&&(restart||remember||upgradeOnly||noStartup||noShortcut||import!="ask"))throw new ArgumentException("/check accepts only /dir and /quiet.");
   if(inspect!=null&&(flags.Count!=(flags.Contains("/quiet")?2:1)))throw new ArgumentException("/inspect accepts only an output JSON and optional /quiet.");
   foreach(string path in new[]{target,check,inspect}){
    if(path==null)continue;
    if(path.Length<4||!char.IsLetter(path[0])||path[1]!=':'||(path[2]!='\\'&&path[2]!='/')||path.IndexOfAny(new[]{'"','\r','\n','*','?','<','>','|'})!=-1||path.Substring(2).Contains(":"))
     throw new ArgumentException("Choose a plain absolute local path.");
    foreach(string part in path.Substring(3).Split('\\','/'))if(part.EndsWith(".")||part.EndsWith(" "))throw new ArgumentException("Invalid path component.");
   }
   if(target!=null)target=Path.GetFullPath(target);
   if(check!=null)check=Path.GetFullPath(check);
   if(inspect!=null){
    inspect=Path.GetFullPath(inspect);
    if(!string.Equals(Path.GetExtension(inspect),".json",StringComparison.OrdinalIgnoreCase)||File.Exists(inspect)||Directory.Exists(inspect))
     throw new ArgumentException("Choose a new .json file for the offline inspection.");
   }
   if(maintenance!=null){
    if(flags.Any(f=>f!="/"+maintenance&&f!="/quiet"&&f!="/dir"))
       throw new ArgumentException("Recovery accepts only /dir and /quiet.");
    if(!quiet){
     string confirm=maintenance=="rollback"?"恢复到已验证的备份版本？":"卸载当前 V2 应用？设置、备份和修改过的文件会保留。";
     if(MessageBox.Show(confirm,Title,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return 2;
    }
    using(var recovery=new SetupBootstrap{target=target}){
     recovery.Extract(true,null,true);
     if(recovery.Invoke(null,false,null,maintenance)!="RECOVERED")throw new InvalidDataException("无法核对恢复结果。");
    }
    if(!quiet)MessageBox.Show(maintenance=="rollback"?"已恢复备份版本。":"已卸载当前 V2 版本。",Title);
    return 0;
   }
   // Read-only /inspect writes only the caller's explicit JSON. All setup, check,
   // repair, custom-directory, quiet and upgrade paths pass this gate before extraction.
   var machine=NotebookGate.Inspect();
   if(!machine.Eligible&&inspect==null){
    ShowError(NotebookDecision.Unsupported,quiet);return NotebookDecision.Refused;
   }
   using(var runner=new SetupBootstrap{target=target,upgradeOnly=upgradeOnly,restart=restart,
             remember=remember,noShortcut=noShortcut,noStartup=noStartup,import=import,Device=machine}){
    if(inspect!=null)return runner.Inspect(inspect);
    if(check!=null){runner.Check(check);return 0;}
    if(quiet)return runner.Install(false,null);
    TryDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    using(var window=new SetupWindow(runner)){
     Application.Run(window);
     return window.ResultCode;
    }
   }
  }catch(Exception ex){ShowError(ex.Message,quiet);return 1;}
 }
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 static void TryDpi(){try{SetProcessDPIAware();}catch{}}
 static void ShowError(string reason,bool quiet){
  if(quiet){Console.Error.WriteLine(reason);return;}
  MessageBox.Show(reason,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
 }
 string target,import,expectedPlan,launchPath;
 bool upgradeOnly,restart,remember,noShortcut,noStartup;
 string temp;
 readonly Stack<string> created=new Stack<string>();
 readonly HashSet<string> folders=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 public NotebookDecision Device {get;private set;}
 public string ActionName{get;private set;}
 public bool Running{get;private set;}
 public bool UsesPreferences{get;private set;}
 public bool DefaultActions{get{return target==null&&!noStartup&&!noShortcut;}}
 public bool MissingWebView{get;private set;}
 public void Dispose(){
  // Never follow or recursively remove an unowned directory.
  foreach(string f in created)try{File.Delete(f);}catch{}
  var dirs=new List<string>(folders);dirs.Sort((a,b)=>b.Length.CompareTo(a.Length));
  foreach(string p in dirs)try{Directory.Delete(p,false);}catch{}
  if(temp!=null)try{Directory.Delete(temp,false);}catch{}
 }
 static void Plain(string dir){
  for(var part=new DirectoryInfo(dir);part!=null;part=part.Parent)
   if((part.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("不支持重定向的安装临时目录。");
 }
 void Extract(bool minimal,Action<int> progress,bool recovery=false){
  if(temp!=null)throw new InvalidOperationException("Duplicate extraction.");
  var parent=Path.GetFullPath(Path.GetTempPath());Plain(parent);
  var folder=Path.Combine(parent,"Xiaomi-LP-V2_Demo-"+Guid.NewGuid().ToString("N"));
  if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("Extraction path exists.");
  Directory.CreateDirectory(folder);temp=folder;Plain(temp);
  using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("CandidatePayload")){
   if(stream==null||Digest(stream)!=PayloadPin.Digest)throw new InvalidDataException("安装包完整性校验失败，请重新获取安装包。");
   if(progress!=null)progress(14);
   stream.Position=0;
   using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
    var checkFiles=new HashSet<string>(new[]{"LocalPerformance.exe","SHA256.json","version.txt","Install-Candidate.ps1","Ownership.ps1","Upgrade.ps1"},StringComparer.OrdinalIgnoreCase);
    if(recovery)checkFiles=new HashSet<string>(new[]{"Ownership.ps1","Upgrade.ps1","Recover-Demo.ps1","Rollback-Candidate.ps1","Uninstall-Candidate.ps1"},StringComparer.OrdinalIgnoreCase);
    var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    long total=0,done=0;int last=14;
    foreach(var e in zip.Entries)total=checked(total+e.Length);
    foreach(var entry in zip.Entries){
     string path=Path.GetFullPath(Path.Combine(temp,entry.FullName.Replace('/',Path.DirectorySeparatorChar)));
     if(!path.StartsWith(temp+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||entry.FullName.Contains(":")||entry.FullName.Contains(".."))throw new InvalidDataException("Unsafe archive path.");
     if(entry.Name.Length==0)continue;
     if(!names.Add(path))throw new InvalidDataException("Duplicate payload file.");
     if(minimal&&!checkFiles.Remove(entry.FullName))continue;
     for(var p=new DirectoryInfo(Path.GetDirectoryName(path));p!=null&&p.FullName.Length>temp.Length;p=p.Parent)folders.Add(p.FullName);
     Directory.CreateDirectory(Path.GetDirectoryName(path));
     using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created.Push(path);input.CopyTo(output);}
     done+=entry.Length;int percent=14+(int)(done*42/Math.Max(total,1));
     if(progress!=null&&last!=percent){progress(percent);last=percent;}
    }
    if(minimal&&checkFiles.Count!=0)throw new InvalidDataException("Missing installation metadata.");
   }
  }
 }
 static string Digest(Stream file){
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
 }
 static string Hash(string file){using(var input=File.OpenRead(file))return Digest(input);}
 int RunApp(string arguments){
  var check=new ProcessStartInfo(Path.Combine(temp,"LocalPerformance.exe"),arguments){CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=temp};
  using(var process=Process.Start(check)){process.WaitForExit();return process.ExitCode;}
 }
 int Inspect(string path){
  Extract(false,null);
  int rc=RunApp("--deployment-review "+Quote(path));
  if(rc==0&&!File.Exists(path))throw new InvalidDataException("Missing offline inspection.");
  return rc;
 }
 void Check(string output){
  Extract(true,null);
  if(Invoke(output,false,null)!="CHECK"||!File.Exists(output))throw new IOException("无法核对安装状态。");
 }
 void ClearPreview(){
  Dispose();created.Clear();folders.Clear();temp=null;
 }
 public void Preview(){
  try{
   Extract(true,null);
   var filename=Path.Combine(temp,"Xiaomi-LP-Check-"+Guid.NewGuid().ToString("N")+".json");
   created.Push(filename);
   if(Invoke(filename,false,null)!="CHECK"||!File.Exists(filename))throw new IOException("无法核对安装状态。");
   if(new FileInfo(filename).Length>65536)throw new InvalidDataException();
   var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(filename,Encoding.UTF8));
   if((string)data["product"]!=ReleaseIdentity.Product||(string)data["releaseVersion"]!=ReleaseIdentity.Release||
          (string)data["build"]!=ReleaseIdentity.Build||(bool)data["nativeActivationAllowed"])throw new InvalidDataException();
   ActionName=(string)data["action"];
   expectedPlan=(string)data["planHash"];
   if(!Regex.IsMatch(expectedPlan,"^[0-9A-F]{64}$")||!new[]{"install","upgrade","current"}.Contains(ActionName))throw new InvalidDataException();
   if(upgradeOnly&&ActionName=="install")throw new InvalidOperationException("未找到可升级的 V2 版本。");
   Running=(bool)data["running"];
   if(import=="ask"&&ActionName=="install"){
    import=(bool)data["legacyV111Present"]?"v1":(bool)data["candidatePresent"]?"candidate":"none";
   }
   UsesPreferences=import=="v1"||import=="candidate";
   MissingWebView=!BrowserInstalled();
  }finally{
   ClearPreview();
  }
 }
 static bool BrowserInstalled(){
  foreach(var hive in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser}){
   try{
    using(var root=RegistryKey.OpenBaseKey(hive,hive==RegistryHive.LocalMachine?RegistryView.Registry32:RegistryView.Registry64))
    using(var product=root.OpenSubKey(@"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}")){
     Version version;
     if(product!=null&&Version.TryParse(product.GetValue("pv","") as string,out version)&&version.Major>0)return true;
    }
   }catch{}
  }
  return false;
 }
 void ProvideWebView(){
  // Embedded, version-pinned Microsoft bootstrapper. Only the PowerShell installer
  // may run it, after a second independent eligibility and signer check.
  string to=Path.Combine(temp,"WebView2Bootstrapper.exe");
  using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("WebView2Bootstrapper")){
   if(source==null||Digest(source)!=PayloadPin.WebView)throw new InvalidDataException("WebView2 安装组件校验失败。");
   source.Position=0;
   using(var output=new FileStream(to,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created.Push(to);source.CopyTo(output);}
  }
 }
 string Invoke(string report,bool interactive,Action<int> progress,string maintenance=null){
  var script=Path.Combine(temp,maintenance==null?"Install-Candidate.ps1":"Recover-Demo.ps1");
  string ps=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","WindowsPowerShell","v1.0","powershell.exe");
  var options=(target!=null?" -InstallRoot "+Quote(target):"")+(noShortcut?" -NoShortcut":"")+(noStartup?" -NoStartup":"")
     +(upgradeOnly?" -UpgradeOnly":"")+(restart||interactive&&Running?" -Restart":"")+(remember||interactive?" -Remember":"")
     +(report!=null?" -CheckOnly "+Quote(report):"")+" -ImportSettings "+(report==null?import:"none")
     +(interactive?" -ExpectedPlan "+expectedPlan:"");
  if(maintenance!=null)options=" -Mode "+maintenance+(target==null?"":" -InstallRoot "+Quote(target));
  var start=new ProcessStartInfo(ps,"-NoProfile -NonInteractive -STA -ExecutionPolicy RemoteSigned -File "+Quote(script)+options){
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=temp,
    StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  start.EnvironmentVariables.Remove("PSModulePath");
  string result=null;string problem=null;
  using(var process=Process.Start(start)){
   var error=process.StandardError.ReadToEndAsync();string line;
   while((line=process.StandardOutput.ReadLine())!=null){
    if(line.StartsWith("V2_DEMO_RESULT=",StringComparison.Ordinal))result=line.Substring(15);
    else if(line.StartsWith("V2_DEMO_PATH=",StringComparison.Ordinal))launchPath=line.Substring(13);
    else if(line.StartsWith("V2_DEMO_ERROR=",StringComparison.Ordinal))problem=line.Substring(14);
    else if(line.StartsWith("V2_PROGRESS=",StringComparison.Ordinal)&&progress!=null){
     int n;if(Int32.TryParse(line.Substring(12),out n)&&n>=56&&n<100)progress(n);
    }
   }
   process.WaitForExit();
   if(process.ExitCode!=0){
    string text=problem??error.Result.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??"请检查文件完整性和安装权限。";
    if(text.Contains("Install-Candidate.ps1"))text="请检查安装权限及系统脚本策略。";
    throw new InvalidOperationException(text.Substring(0,Math.Min(text.Length,300)));
   }
  }
  return result;
 }
 public int Install(bool interactive,Action<int> progress){
  if(!Device.Eligible||!NotebookGate.Inspect().Eligible)throw new InvalidOperationException(NotebookDecision.Unsupported);
  Extract(false,progress);
  int browser=RunApp("--check-webview");
  if(browser==51)ProvideWebView();else if(browser!=0)throw new InvalidOperationException("无法检测 WebView2 运行环境。");
  string result=Invoke(null,interactive,progress);
  if(result=="CANCEL")return 2;
  if(result=="REOPEN")return 3;
  if(result!="CURRENT"&&result!="INSTALL"&&result!="UPGRADE")throw new InvalidOperationException("安装未返回可核对的结果。");
  if(interactive){
   if(!Path.IsPathRooted(launchPath??"")||!String.Equals(Path.GetFileName(launchPath),"LocalPerformance.exe",StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("安装位置未确认。");
   if(Hash(launchPath)!=Hash(Path.Combine(temp,"LocalPerformance.exe")))throw new InvalidDataException("已安装程序校验失败。");
  }
  return 0;
 }
 public void Launch(){
  Plain(Path.GetDirectoryName(launchPath));
  if(Hash(launchPath)!=Hash(Path.Combine(temp,"LocalPerformance.exe")))throw new InvalidDataException("应用已变更，请重新检查安装。");
  Process.Start(new ProcessStartInfo(launchPath){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(launchPath)});
 }
}
