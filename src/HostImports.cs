using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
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
  int apiSets,external,matched,delayed;
  public HostImports():this(Environment.GetFolderPath(Environment.SpecialFolder.System),
   Environment.GetFolderPath(Environment.SpecialFolder.SystemX86)){}
  internal HostImports(string native,string wow){system64=native;system32=wow;}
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
   if(group=="windows-api-set"){apiSets++;return;}
   if(group!="host-system-file"&&group!="host-driver-file")throw new InvalidDataException("Unknown external import classification.");
   if((arch!="x64"&&arch!="x86")||string.IsNullOrEmpty(name)||name.Contains("..")||
     name.Any(c=>!(char.IsLetterOrDigit(c)||c=='.'||c=='_'||c=='-')))throw new InvalidDataException("Unexpected system library reference.");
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
    {"scope","Windows PE file and architecture inventory. API sets, symbols, runtime binding and plugin selection are unverified."},
    {"state",external==0?"no-files-checked":issues.Count==0?"headers-match":"review-required"},
    {"checkedEdges",external},{"matchingHeaderEdges",matched},{"uniqueFiles",seen.Count},
    {"delayedEdges",delayed},{"apiSetEdgesNotChecked",apiSets},{"issues",issues},{"selectedEdges",focused}
   };
  }
 }
}
