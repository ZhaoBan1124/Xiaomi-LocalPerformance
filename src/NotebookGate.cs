using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 // The bootstrap and application compile this same file and embed the same catalog.
 // There is deliberately no command-line provider, environment flag or disk override.
 internal sealed class NotebookDecision {
  public const string Unsupported="当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。";
  public const int Refused=50;
  internal string Reason {get;private set;}
  internal string Line {get;private set;}
  internal string Board {get;private set;}
  internal bool Reference {get;private set;}
  internal bool Eligible {get{return Line.Length!=0;}}
  public NotebookDecision(string reason,string line="",string board="",bool reference=false){
   Reason=reason;Line=line;Board=board;Reference=reference;
  }
  internal Map Describe(){
   return new Map{{"eligible",Eligible},{"family",Line},{"board",Board},{"profile",Reference?"reference":Eligible?"limited":"unsupported"},
      {"reason",Reason},{"source","SMBIOS+WMI"},{"nativeWritesPermitted",false}};
  }
 }
 internal static class NotebookGate {
  const uint RawSmbios=0x52534d42;
  [DllImport("kernel32.dll",ExactSpelling=true,SetLastError=true)]
  static extern uint GetSystemFirmwareTable(uint provider,uint table,[Out] byte[] data,uint length);
  internal sealed class Facts {
   internal string Make,Product,Family,Sku,BoardMake,Board,BiosMake,Bios,CaseMake;
   internal int Type;
   internal bool Virtual;
  }
  sealed class Rules {
   public int schema{get;set;}
   public string[] manufacturers{get;set;}
   public string[] families{get;set;}
   public int[] types{get;set;}
   public Model[] profiles{get;set;}
  }
  sealed class Model {
   public string manufacturer{get;set;}
   public string product{get;set;}
   public string board{get;set;}
   public string biosPrefix{get;set;}
   public string family{get;set;}
   public string line{get;set;}
   public string tier{get;set;}
  }
  static readonly Lazy<Rules> Catalog=new Lazy<Rules>(()=>{
   using(var input=typeof(NotebookGate).Assembly.GetManifestResourceStream("NotebookCatalog")){
    if(input==null)throw new InvalidDataException("Missing notebook catalog");
    using(var reader=new StreamReader(input,Encoding.UTF8,true)){
     var r=new JavaScriptSerializer().Deserialize<Rules>(reader.ReadToEnd());
     if(r==null||r.schema!=1||r.profiles==null||r.profiles.Length==0||r.profiles.Select(v=>v.board).Distinct().Count()!=r.profiles.Length)
        throw new InvalidDataException("Invalid notebook catalog");
     return r;
    }
   }
  });
  internal static string Normalize(string word){
   if(String.IsNullOrWhiteSpace(word)||word.Length>128||word.Any(c=>c<32||c>126))return "";
   return Regex.Replace(word.Trim()," +"," ").ToUpperInvariant();
  }
  // Keep only identity fields. Do not serialize the table, UUID, serial or asset tags.
  static string Field(byte[] b,int row,int size,int offset,int strings,int end){
   if(size<=offset||b[row+offset]==0)return "";
   int i=strings,number=b[row+offset];
   for(int n=1;n<=number&&i<end;n++){
    int j=i;while(j<end&&b[j]!=0)j++;
    if(n==number){
     if(j-i>128)return "";
     for(int a=i;a<j;a++)if(b[a]<32||b[a]>126)return "";
     return Normalize(Encoding.ASCII.GetString(b,i,j-i));
    }
    i=j+1;
   }
   throw new InvalidDataException("Bad SMBIOS string index");
  }
  internal static Facts Decode(byte[] b){
   if(b==null||b.Length<14||b.Length>4194304||BitConverter.ToUInt32(b,4)!=b.Length-8||b[1]<2)
     throw new InvalidDataException("SMBIOS header");
   var f=new Facts();int seen=0;bool ended=false;
   for(int i=8;i<b.Length;){
    if(i+4>b.Length)throw new InvalidDataException("SMBIOS record");
    int kind=b[i],size=b[i+1],strings=i+size;
    if(size<4||strings+2>b.Length)throw new InvalidDataException("SMBIOS length");
    int end=strings;
    while(end+1<b.Length&&(b[end]!=0||b[end+1]!=0))end++;
    if(end+1>=b.Length)throw new InvalidDataException("SMBIOS terminator");
    if(kind==127){ended=true;break;}
    if(kind<4){
     int bit=1<<kind;
     if((seen&bit)!=0)throw new InvalidDataException("Ambiguous SMBIOS records");
     seen|=bit;
     Func<int,string> read=offset=>Field(b,i,size,offset,strings,end);
     switch(kind){
      case 0:
       f.BiosMake=read(4);f.Bios=read(5);f.Virtual=size>19&&(b[i+19]&16)!=0;break;
      case 1:
       f.Make=read(4);f.Product=read(5);f.Sku=read(25);f.Family=read(26);break;
      case 2:
       f.BoardMake=read(4);f.Board=read(5);break;
      case 3:
       if(size<6)throw new InvalidDataException("SMBIOS enclosure");
       f.CaseMake=read(4);f.Type=b[i+5]&127;break;
     }
    }
    i=end+2;
   }
   if(seen!=15||!ended)throw new InvalidDataException("Incomplete SMBIOS");
   return f;
  }
  internal static NotebookDecision Evaluate(Facts f){
   if(f==null)return new NotebookDecision("missing");
   var c=Catalog.Value;
   string make=Normalize(f.Make),board=Normalize(f.Board),model=Normalize(f.Product),bm=Normalize(f.BoardMake),
      cm=Normalize(f.CaseMake),vendor=Normalize(f.BiosMake),bios=Normalize(f.Bios),sku=Normalize(f.Sku),family=Normalize(f.Family);
   if(f.Virtual||!c.types.Contains(f.Type))return new NotebookDecision("form-factor");
   if(!c.manufacturers.Contains(make)||!c.manufacturers.Contains(bm)||!c.manufacturers.Contains(cm))
     return new NotebookDecision("manufacturer");
   if(!Regex.IsMatch(board,@"^TM[12][0-9]{3}$")||model.Length==0)return new NotebookDecision("model");
   if(!c.manufacturers.Contains(vendor)&&!new[]{"INSYDE CORP.","INSYDE CORP","INSYDE","AMERICAN MEGATRENDS INC.","AMERICAN MEGATRENDS INTERNATIONAL, LLC."}.Contains(vendor))
     return new NotebookDecision("firmware-vendor");
   if(!Regex.IsMatch(bios,@"^[A-Z0-9][A-Z0-9_. -]{3,63}$")||Regex.IsMatch(bios,@"VMWARE|VIRTUAL|OVMF|QEMU|BOCHS|VBOX|HYPER-V|KVM|PARALLELS|UNKNOWN|DEFAULT"))
     return new NotebookDecision("firmware");
   if(Regex.IsMatch(sku,@"^TM\d{4}")&&!Regex.IsMatch(sku,"^"+board+"(?:$|[-_ ])"))
     return new NotebookDecision("sku-conflict");
   var entry=c.profiles.FirstOrDefault(p=>p.board==board);
   if(entry!=null){
    if(make!=entry.manufacturer||model!=entry.product||(entry.family!=null&&entry.family!=family)||
       (entry.biosPrefix!=null&&!bios.StartsWith(entry.biosPrefix,StringComparison.Ordinal)))
      return new NotebookDecision("profile-conflict");
    if(entry.tier=="reference"&&(!c.families.Contains(family)||!sku.StartsWith(board+"-",StringComparison.Ordinal)||bm!=make||cm!=make||vendor!=make))
      return new NotebookDecision("profile-incomplete");
    return new NotebookDecision("known-profile",entry.line,board,entry.tier=="reference");
   }
   // Future models need a coherent marketing name, board SKU, family and OEM BIOS.
   // No TM string alone and no name substring grants access.
   var familyName=Regex.Match(model,@"^(REDMI|XIAOMI|MI) ?(?:BOOK|NOTEBOOK|GAMING LAPTOP)(?: (?:PRO|AIR|ULTRA|G|X|S|E|MAX|GAMING|SE|ENHANCED|[0-9]{1,4}(?:\.[0-9])?[A-Z]{0,2})){1,6}$");
   if(!familyName.Success||!c.families.Contains(family)||!Regex.IsMatch(sku,"^"+board+"[-_ ][A-Z0-9-]{1,24}$")||
        !Regex.IsMatch(bios,@"^(?:XMA|RMA)[A-Z0-9]{5,20}$")||!model.Any(Char.IsDigit))
     return new NotebookDecision("unconfirmed");
   bool redmi=familyName.Groups[1].Value=="REDMI";
   if((make=="REDMI"&&!redmi)||(make!=bm&&make!="REDMI")||(make!=cm&&make!="REDMI"))return new NotebookDecision("conflict");
   return new NotebookDecision("verified-brand-only",redmi?"Redmi":"Xiaomi",board);
  }
  static bool Consistent(Facts f){
   using(var search=new ManagementObjectSearcher("SELECT Manufacturer,Model,PCSystemType FROM Win32_ComputerSystem"))
   using(var objects=search.Get()){
    if(objects.Count!=1)return false;
    foreach(ManagementObject m in objects)using(m){
     if(Normalize(Convert.ToString(m["Manufacturer"]))!=f.Make||Normalize(Convert.ToString(m["Model"]))!=f.Product||
        Convert.ToInt32(m["PCSystemType"])!=2)return false;
    }
   }
   using(var search=new ManagementObjectSearcher("SELECT Manufacturer,Product FROM Win32_BaseBoard"))
   using(var objects=search.Get()){
    if(objects.Count!=1)return false;
    foreach(ManagementObject m in objects)using(m){
     if(Normalize(Convert.ToString(m["Manufacturer"]))!=f.BoardMake||Normalize(Convert.ToString(m["Product"]))!=f.Board)return false;
    }
   }
   return true;
  }
  public static NotebookDecision Inspect(){
   byte[] data=null;
   try{
    uint size=GetSystemFirmwareTable(RawSmbios,0,null,0);
    if(size<14||size>4194304)return new NotebookDecision("firmware-unavailable");
    data=new byte[size];
    if(GetSystemFirmwareTable(RawSmbios,0,data,size)!=size)return new NotebookDecision("firmware-incomplete");
    var f=Decode(data);
    var decision=Evaluate(f);
    if(decision.Eligible&&!Consistent(f))return new NotebookDecision("inconsistent-wmi");
    return decision;
   }catch(Exception){return new NotebookDecision("identity-unavailable");}
   finally{if(data!=null)Array.Clear(data,0,data.Length);}
  }
 }
}
