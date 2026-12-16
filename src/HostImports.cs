using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 // Diagnostic only. Read PE headers at explicit Windows paths, never LoadLibrary or PATH.
 // Presence is distinct from a loader binding, plugin choice, or deployment approval.
 internal sealed class HostImports {
  static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
  static readonly HashSet<string> Watch=new HashSet<string>(new[]{
   "concrt140.dll","OpenCL.dll","ze_loader.dll","MF.dll","MFPlat.dll","MFReadWrite.dll","WDFLDR.SYS","FLTMGR.SYS"
  },CI);
  readonly string system64,system32;
  readonly Dictionary<string,string> seen=new Dictionary<string,string>(CI);
  readonly List<Map> issues=new List<Map>(),focused=new List<Map>();
  readonly Dictionary<string,bool?> contracts=new Dictionary<string,bool?>(CI);
  readonly Func<string,bool?> probe;
  int apiSets,apiPresent,apiMissing,apiUnknown,external,matched,delayed;
  [DllImport("kernelbase.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
  [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
  [return:MarshalAs(UnmanagedType.Bool)]
  static extern bool IsApiSetImplemented([MarshalAs(UnmanagedType.LPStr)]string contract);
  static bool? ProbeContract(string name){
   try{return IsApiSetImplemented(name);}
   catch(EntryPointNotFoundException){return null;}
   catch(DllNotFoundException){return null;}
   catch(BadImageFormatException){return null;}
  }
  public HostImports():this(Environment.GetFolderPath(Environment.SpecialFolder.System),
   Environment.GetFolderPath(Environment.SpecialFolder.SystemX86),ProbeContract){}
  internal HostImports(string native,string wow,Func<string,bool?> apiProbe=null){system64=native;system32=wow;probe=apiProbe;}
  static string CheckHeader(string folder,string name,string arch,bool driver){
   if(string.IsNullOrWhiteSpace(folder)||!Path.IsPathRooted(folder))return "unknown-system-directory";
   try{
    string path=Path.Combine(folder,driver?"drivers":"",name);
    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return "redirected";
    using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
    using(var input=new BinaryReader(f)){
     if(f.Length<64||input.ReadUInt16()!=0x5a4d)return "invalid-header";
     f.Position=60;
     int pos=input.ReadInt32();
     if(pos<64||pos>f.Length-26)return "invalid-header";
     f.Position=pos;
     if(input.ReadUInt32()!=0x4550)return "invalid-header";
     ushort machine=input.ReadUInt16();
     f.Position=pos+24;
     ushort format=input.ReadUInt16();
     if(!((machine==0x8664&&format==0x20b)||(machine==0x14c&&format==0x10b)))return "unsupported-header";
     return (arch=="x64")==(machine==0x8664)?"header-match":"wrong-architecture";
    }
   }catch(FileNotFoundException){return "missing";}
    catch(DirectoryNotFoundException){return "missing";}
    catch(UnauthorizedAccessException){return "access-denied";}
    catch(IOException){return "unreadable";}
    catch(System.Security.SecurityException){return "access-denied";}
  }
  public void Add(string source,string arch,string name,string kind,string group){
   if((arch!="x64"&&arch!="x86")||string.IsNullOrEmpty(name)||name.Contains("..")||
     name.Any(c=>!(char.IsLetterOrDigit(c)||c=='.'||c=='_'||c=='-')))throw new InvalidDataException("Unexpected system library reference.");
   if(group=="windows-api-set"){
    if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"\A(?:api|ext)-ms-[a-z0-9_-]+\.dll\z",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant))
     throw new InvalidDataException("Invalid API set contract.");
    var contract=Path.GetFileNameWithoutExtension(name).ToLowerInvariant();
    bool? present;
    if(!contracts.TryGetValue(contract,out present)){
     present=probe==null?null:probe(contract);
     contracts.Add(contract,present);
    }
    apiSets++;
    if(!present.HasValue)apiUnknown++;else if(present.Value)apiPresent++;else apiMissing++;
    return;
   }
   if(group!="host-system-file"&&group!="host-driver-file")throw new InvalidDataException("Unknown external import classification.");
   bool driver=group=="host-driver-file";
   string key=arch+"/"+group+"/"+name;
   string value;
   if(!seen.TryGetValue(key,out value)){
    value=CheckHeader(arch=="x64"?system64:system32,name,arch,driver);
    seen.Add(key,value);
   }
   external++;
   if(kind=="PE-delay-import")delayed++;
   bool found=value=="header-match";
   if(found)matched++;
   if(!found||Watch.Contains(name)){
    var item=new Map{{"source",source},{"library",name},{"architecture",arch},{"kind",kind},{"class",group},{"status",value}};
    if(!found)issues.Add(item);
    if(Watch.Contains(name))focused.Add(item);
   }
  }
  public Map Report(){
   return new Map{
    {"scope","System PE file headers plus API set availability to this x64 process. Individual exports, WOW64 binding, runtime plugin use and activation remain separate checks."},
    {"state",external==0?"no-files-checked":issues.Count==0&&apiMissing==0?"headers-match":"review-required"},
    {"checkedEdges",external},{"matchingHeaderEdges",matched},{"uniqueFiles",seen.Count},
    {"delayedEdges",delayed},{"apiSetEdgesNotChecked",apiUnknown},{"apiSetEdges",apiSets},
    {"apiSetEdgesPresent",apiPresent},{"apiSetEdgesMissing",apiMissing},{"apiSets",contracts},
    {"apiSetState",apiSets==0?"not-applicable":apiMissing>0?"missing":apiUnknown>0?"unknown":"available"},
    {"issues",issues},{"selectedEdges",focused}
   };
  }
 }
}
