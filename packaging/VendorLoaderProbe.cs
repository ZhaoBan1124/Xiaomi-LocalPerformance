using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Diagnostics;
using System.Runtime.InteropServices;
using LocalPerformance;
class VendorLoaderProbe {
 [DllImport("kernel32",SetLastError=true)]static extern bool SetDefaultDllDirectories(uint flags);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr AddDllDirectory(string path);
 [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryEx(string file,IntPtr reserved,uint flags);
 [DllImport("kernel32",CharSet=CharSet.Ansi)]static extern IntPtr GetProcAddress(IntPtr module,string name);
 [DllImport("kernel32")]static extern bool FreeLibrary(IntPtr module);
 static int Main(string[] args){
  string output=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-loader-report.json");
  var report=new System.Collections.Generic.Dictionary<string,object>{{"factoryInvoked",false},{"nativeFeatureModulesStarted",false},{"hardwareMethodsInvoked",false},{"originalDirectoryModulesObserved",false},{"coreLoaded",false}};
  if(File.Exists(output)||Directory.Exists(output))return 5;
  IntPtr module=IntPtr.Zero;
  var before=CandidateRuntime.ObserveMachineData();
  report["machineDataBefore"]=before;
  report["startedUtc"]=DateTime.UtcNow.ToString("o");
  int outcome=3;
  try{
   string machine="";using(var query=new ManagementObjectSearcher("SELECT Manufacturer,Model FROM Win32_ComputerSystem"))foreach(ManagementObject value in query.Get())machine=Convert.ToString(value["Manufacturer"])+" "+Convert.ToString(value["Model"]);
   if(args.Length!=2||args[0]!="--vm-only"||args[1]!="--allow-initializers"||machine.IndexOf("VMware",StringComparison.OrdinalIgnoreCase)<0)throw new Exception("This probe requires a dedicated clean guest and explicit initializer consent.");
   if(before.Any(x=>!Equals(x["state"],"absent")))throw new Exception("Unexpected machine state. No executable mapping performed.");
   var integrity=CandidateRuntime.Inspect();if(Convert.ToString(integrity["packageIntegrity"])!="verified")throw new Exception("Managed component integrity failed.");
   var host=CandidateRuntime.ObserveHost();report["host"]=host;
   var deployment=(System.Collections.Generic.Dictionary<string,object>)integrity["deployment"];
   if((string)host["state"]!="no-known-names"||!Equals(deployment["knownDataAbsent"],true)||
      ((System.Collections.Generic.List<string>)deployment["observedProcessNames"]).Count!=0)
      throw new Exception("Conflicting stock names or incomplete inventory. Do not load.");
   string folder=Path.Combine(CandidateRuntime.Root,"vendor","pcmanager");
   if(!SetDefaultDllDirectories(0x800|0x400)||AddDllDirectory(folder)==IntPtr.Zero)throw new Exception("Could not constrain DLL search directories.");
   module=LoadLibraryEx(Path.Combine(folder,"SvrCModule.dll"),IntPtr.Zero,0x100|0x800|0x400);
   int error=Marshal.GetLastWin32Error();report["coreLoaded"]=module!=IntPtr.Zero;report["loaderWin32Error"]=module==IntPtr.Zero?error:0;
   if(module!=IntPtr.Zero)report["factoryExportPresent"]=GetProcAddress(module,"?CreateModule@ModuleFactory@sc@@SAPEAVIModule@2@W4ModuleType@2@PEAVIModuleCallback@2@PEAVIConfig@2@@Z")!=IntPtr.Zero;
   var loaded=Process.GetCurrentProcess().Modules.Cast<ProcessModule>().Where(m=>m.FileName.IndexOf("\\runtime\\vendor\\",StringComparison.OrdinalIgnoreCase)>=0).Select(m=>m.FileName.Substring(CandidateRuntime.Root.Length+1)).ToArray();report["managedVendorModules"]=loaded;
   report["originalDirectoryModulesObserved"]=Process.GetCurrentProcess().Modules.Cast<ProcessModule>().Any(m=>m.FileName.IndexOf("\\MI\\XiaomiPCManager\\",StringComparison.OrdinalIgnoreCase)>=0||m.FileName.IndexOf("\\Timi Personal Computing\\MiService\\",StringComparison.OrdinalIgnoreCase)>=0);
   report["scope"]="Loader-only VM observation. DllMain may run; no module factory, service, driver or hardware API was invoked by this probe. File/registry path tracing is still required.";
   outcome=module!=IntPtr.Zero&&Convert.ToBoolean(report["factoryExportPresent"])&&loaded.Length>0&&!Convert.ToBoolean(report["originalDirectoryModulesObserved"])?0:2;
  }catch(Exception e){report["error"]=e.GetType()==typeof(Exception)?e.Message:e.GetType().Name;outcome=3;}
  finally{
   if(module!=IntPtr.Zero)FreeLibrary(module);
   var after=CandidateRuntime.ObserveMachineData();
   report["machineDataAfter"]=after;
   var changed=after.Where((row,i)=>!Equals(row["state"],before[i]["state"])).Select(row=>row["name"]).ToArray();
   report["changedMachineRoots"]=changed;
   report["cleanSystemProven"]=false;
   if(changed.Length!=0)outcome=4;
   report["exitCode"]=outcome;report["finishedUtc"]=DateTime.UtcNow.ToString("o");
   using(var stream=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None))
    using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false)))writer.Write(Json.Write(report));
  }
  return outcome;
 }
}
