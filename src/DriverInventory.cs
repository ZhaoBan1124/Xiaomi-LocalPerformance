using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Management;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 // Explicit inventory only. Read from the fixed driver store and approved package,
 // never follow an image path read from an untrusted registration.
 internal static class DriverInventory {
  static readonly string[] Known={"XiaomiBusEnumerator","XiaomiEcIo","xiaomisysmon","MiServiceDaemon"};
  static readonly StringComparer Eq=StringComparer.OrdinalIgnoreCase;
  internal static bool KnownName(string name){return Known.Contains(name,StringComparer.Ordinal);}
  static bool Match(string file,string digest){
   if(!File.Exists(file)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
   using(var s=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
   using(var sha=SHA256.Create())return Eq.Equals(BitConverter.ToString(sha.ComputeHash(s)).Replace("-",""),digest);
  }
  static int? Store(string name,string[] parts,Dictionary<string,Map> files){
   try{
    var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"DriverStore","FileRepository");
    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return null;
    int matches=0;
    foreach(var dir in Directory.EnumerateDirectories(path,name+".inf_*",SearchOption.TopDirectoryOnly)){
     if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)return null;
     if(parts.All(k=>Match(Path.Combine(dir,Path.GetFileName(k)),(string)files[k]["sha256"])))matches++;
    }
    return matches;
   }catch{return null;}
  }
  static Dictionary<string,int[]> QueryDevices(){
   var result=Known.ToDictionary(k=>k,k=>new int[2],Eq);
   string filter=String.Join(" OR ",Known.Select(s=>"Service='"+s+"'"));
   try{
    using(var query=new ManagementObjectSearcher("SELECT Service,Present,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE "+filter)){
     query.Options.Timeout=TimeSpan.FromSeconds(4);
     using(var devices=query.Get())foreach(ManagementBaseObject obj in devices)using(obj){
      int[] bucket;
      if(!result.TryGetValue(Convert.ToString(obj["Service"]),out bucket))continue;
      if(Equals(obj["Present"],true)){
       bucket[0]++;
       if(obj["ConfigManagerErrorCode"]!=null&&Convert.ToInt32(obj["ConfigManagerErrorCode"])==0)bucket[1]++;
      }
     }
    }
    return result;
   }catch{return null;}
  }
  internal static void Describe(List<Map> rows,Dictionary<string,Map> files){
   if(rows.Count!=Known.Length||rows.Select(r=>(string)r["name"]).Distinct(StringComparer.Ordinal).Count()!=Known.Length)
    throw new InvalidDataException("Missing or duplicate driver candidate.");
   var devices=QueryDevices();
   foreach(var row in rows){
    string name=(string)row["name"];
    if(!KnownName(name))throw new InvalidDataException("Unrecognized driver record.");
    var parts=(string[])row["files"];
    if(parts.Any(k=>!files.ContainsKey(k)||!Eq.Equals(Path.GetFileNameWithoutExtension(k),name)))
     throw new InvalidDataException("Driver identity mismatch.");
    string inf=parts.FirstOrDefault(k=>Eq.Equals(Path.GetExtension(k),".inf"));
    bool? declaration=null;
    if(inf!=null){
     string path=Path.Combine(CandidateRuntime.Root,inf);
     if(!Match(path,(string)files[inf]["sha256"]))throw new InvalidDataException("Driver input changed.");
     declaration=File.ReadLines(path).Any(l=>Regex.IsMatch(l,@"^\s*AddService\s*=",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
    }
    row["infAddService"]=declaration;
    row["matchingStoreGroups"]=(bool)row["hasInfCatalogAndSys"]?Store(name,parts,files):null;
    row["scm"]=ServiceInventory.DriverState(name);
    row["presentDevices"]=devices!=null?(int?)devices[name][0]:null;
    row["healthyDevices"]=devices!=null?(int?)devices[name][1]:null;
    row["packageClassification"]=inf==null?"image-only":declaration==true?"has-service-directive":"files-without-service-directive";
    row["binding"]="unverified";
    row["sufficientForInstall"]=false;
   }
  }
 }
}
