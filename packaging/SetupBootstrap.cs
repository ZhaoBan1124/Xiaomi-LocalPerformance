using System;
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
class SetupBootstrap {
 const string Display=LocalPerformance.ReleaseIdentity.Display;
 const string Title="Xiaomi-LocalPerformance · "+Display;
 static string Quote(string input){
  if(input.Contains("\"")||input.Contains("\r")||input.Contains("\n"))throw new Exception("Invalid path.");
  return "\""+input.TrimEnd('\\')+"\"";
 }
 [STAThread] static int Main(string[] args){
  bool quiet=Array.Exists(args,x=>string.Equals(x,"/quiet",StringComparison.OrdinalIgnoreCase)),noShortcut=false,noStartup=false;
  bool upgradeOnly=false,restart=false,remember=false;
  string import="ask",check=null,inspect=null;
  string temp=Path.Combine(Path.GetTempPath(),"Xiaomi-LP-V2_Demo-"+Guid.NewGuid().ToString("N"));
  var created=new Stack<string>();var folders=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  try{
   string target=null;
   var flags=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   for(int i=0;i<args.Length;i++){
    string flag=args[i].ToLowerInvariant();
    if(!flags.Add(flag))throw new ArgumentException("Duplicate setup option.");
    if(flag=="/dir"&&i+1<args.Length)target=args[++i];
    else if(flag=="/check"&&i+1<args.Length){check=args[++i];quiet=true;}
    else if(flag=="/inspect"&&i+1<args.Length){inspect=args[++i];quiet=true;}
    else if(flag=="/upgrade")upgradeOnly=true;
    else if(flag=="/restart")restart=true;
    else if(flag=="/remember")remember=true;
    else if(flag=="/noshortcut")noShortcut=true;
    else if(flag=="/nostartup")noStartup=true;
    else if(flag=="/noimport"||flag=="/importv1"||flag=="/importcandidate"){
     if(import!="ask")throw new ArgumentException("Choose a single settings source.");
     import=flag=="/noimport"?"none":flag=="/importv1"?"v1":"candidate";
    }else if(flag!="/quiet")throw new ArgumentException("Use /dir <path>, /check <report.json>, /inspect <report.json>, /upgrade, /restart, /remember, /importv1, /importcandidate, /noimport, /quiet, /noshortcut, /nostartup.");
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
   if(Directory.Exists(temp))throw new IOException("Extraction path exists.");
   Directory.CreateDirectory(temp);
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("CandidatePayload")){
    using(var sha=SHA256.Create()){
     if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=PayloadPin.Digest)
      throw new InvalidDataException("Embedded payload SHA-256 mismatch.");
    }
    stream.Position=0;
    using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
     // The complete compressed payload has already passed its SHA-256 check.
     // /check only needs installer metadata. /inspect and actual deployment use all files.
     var checkFiles=new HashSet<string>(new[]{"LocalPerformance.exe","SHA256.json","version.txt","Install-Candidate.ps1","Ownership.ps1","Upgrade.ps1"},StringComparer.OrdinalIgnoreCase);
     var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
     foreach(var entry in zip.Entries){
      string path=Path.GetFullPath(Path.Combine(temp,entry.FullName.Replace('/',Path.DirectorySeparatorChar)));
      if(!path.StartsWith(temp+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||entry.FullName.Contains(":")||entry.FullName.Contains(".."))throw new Exception("Unsafe archive path.");
      if(entry.Name.Length==0)continue;
      if(!names.Add(path))throw new InvalidDataException("Duplicate payload file.");
      if(check!=null&&!checkFiles.Remove(entry.FullName))continue;
      for(var p=new DirectoryInfo(Path.GetDirectoryName(path));p!=null&&p.FullName.Length>temp.Length;p=p.Parent)folders.Add(p.FullName);
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created.Push(path);input.CopyTo(output);}
     }
     if(check!=null&&checkFiles.Count!=0)throw new InvalidDataException("Missing installation metadata.");
    }
   }
   if(inspect!=null){
    var probe=new ProcessStartInfo(Path.Combine(temp,"LocalPerformance.exe"),"--deployment-review "+Quote(inspect)){
     CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=temp};
    using(var audit=Process.Start(probe)){
     audit.WaitForExit();
     if(audit.ExitCode==0&&!File.Exists(inspect))throw new InvalidDataException("Missing offline inspection.");
     return audit.ExitCode;
    }
   }
   string ps=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","WindowsPowerShell","v1.0","powershell.exe");
   string options=(target!=null?" -InstallRoot "+Quote(target):"")+(noShortcut?" -NoShortcut":"")+(noStartup?" -NoStartup":"")
     +(upgradeOnly?" -UpgradeOnly":"")+(restart?" -Restart":"")+(remember?" -Remember":"")+(quiet?"":" -Interactive")
     +(check!=null?" -CheckOnly "+Quote(check):"")+" -ImportSettings "+import;
   var start=new ProcessStartInfo(ps,"-NoProfile -NonInteractive -STA -ExecutionPolicy RemoteSigned -File "+Quote(Path.Combine(temp,"Install-Candidate.ps1"))+options){
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=temp,
     StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   start.EnvironmentVariables.Remove("PSModulePath");
   string result=null;
   using(var process=Process.Start(start)){
    var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();process.WaitForExit();
    if(process.ExitCode!=0)throw new Exception("安装未完成。Installation failed.\n"+error.Result+"\n"+output.Result);
    foreach(string line in output.Result.Split('\r','\n'))if(line.StartsWith("V2_DEMO_RESULT=",StringComparison.Ordinal))result=line.Substring("V2_DEMO_RESULT=".Length);
   }
   if(result=="CANCEL")return 2;
   if(result=="CHECK"&&check!=null&&File.Exists(check))return 0;
   string status;
   switch(result){
    case "CURRENT":status="已安装相同版本 "+Display+"，文件校验通过，未改动设置或备份。\nThe same build is installed and verified. No changes made.";break;
    case "UPGRADE":status="升级完成，当前为 "+Display+"。已保留上一版本和用户设置。\nUpgrade complete. Previous build and settings retained.";break;
    case "INSTALL":status="已安装 "+Display+"。\n"+Display+" installed.";break;
    case "REOPEN":status="升级完成，请手动重新打开 "+Display+"。\nUpgrade complete. Please reopen the demo manually.";break;
    default:throw new Exception("No verified setup result was returned.");
   }
   if(!quiet)MessageBox.Show(status+"\n\n原生性能、充电及 AI 暂未启用。\nHardware and AI remain blocked.",Title,MessageBoxButtons.OK,MessageBoxIcon.Information);
   return result=="REOPEN"?3:0;
  }catch(Exception e){
   string report=temp+".error.txt";
   try{File.WriteAllText(report,e.Message);}catch{}
   if(!quiet)MessageBox.Show(e.Message+"\n"+report,Title,MessageBoxButtons.OK,MessageBoxIcon.Error);
   return 1;
  }finally{
   foreach(string f in created)try{File.Delete(f);}catch{}
   var dirs=new List<string>(folders);dirs.Sort((a,b)=>b.Length.CompareTo(a.Length));
   foreach(string p in dirs)try{Directory.Delete(p,false);}catch{}
   try{Directory.Delete(temp,false);}catch{}
  }
 }
}
