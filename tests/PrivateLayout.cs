// Standalone QA helper. Writes only to a new RegLoadAppKey file and closes it before the next reader.
// HKLM is overridden for reads only in this disposable process. Never start an OEM binary here.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

class PrivateLayout {
 const string prefix=@"SOFTWARE\Timi Personal Computing\Update\Clients\";
 const string planHash="C9F79C3E1E718536A1D4A571A01CA6DB276B64D3750A08909EEB7C97595974CC";
 const string manifestHash="945E9E2CAF1CA98A0B0723F5DC098E7F9966188609B06BBA49E34D732A4031E1";
 static readonly IntPtr HKLM=new IntPtr(unchecked((int)0x80000002));
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int RegLoadAppKeyW(string path,out SafeRegistryHandle key,int access,int options,int reserved);
 [DllImport("advapi32.dll",ExactSpelling=true)]
 static extern int RegOverridePredefKey(IntPtr predef,IntPtr replacement);
 [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int RegGetValueW(IntPtr h,string sub,string name,uint flags,out uint type,StringBuilder data,ref uint size);
 static string Digest(string path){
  using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
 }
 static void Need(bool ok,string name){if(!ok)throw new InvalidDataException(name);}
 const string ids=@"SOFTWARE\Classes\AppID\";
 static readonly string[] AppIds={"{8325D04D-65F4-4A30-A0BE-2772A4C10661}","{16B321D6-8D52-4FDE-BB47-64F887C33FC4}"};
 static readonly string[] Roles={"MiDeviceService","MiService"};
 static readonly string[] Products={"XiaomiPCManager","MiService"};
 static readonly string[] Versions={"5.8.1.140","4.1.1.778"};
 static readonly string[] Relatives={@"vendor\pcmanager",@"vendor\service"};
 static string Read(string product,string value,uint view,out int code){
  var text=new StringBuilder(1024);uint bytes=2048,type;
  code=RegGetValueW(HKLM,prefix+product,value,view|2,out type,text,ref bytes);
  return code==0&&type==1?text.ToString():null;
 }
 static string ViewResult(string hive,string runtime,uint view){
  SafeRegistryHandle h;int rc=RegLoadAppKeyW(hive,out h,0x20019,1,0);
  if(rc!=0)throw new InvalidDataException("Read hive "+rc);
  using(h){
   string result="match";
   Need(RegOverridePredefKey(HKLM,h.DangerousGetHandle())==0,"Scope override failed");
   try{
    for(int i=0;i<Products.Length;++i){
     int pathResult,versionResult;
     string path=Read(Products[i],"InstallPath",view,out pathResult);
     string version=Read(Products[i],"Version",view,out versionResult);
     if(pathResult==2||versionResult==2){result="missing";break;}
     if(pathResult!=0||versionResult!=0){result="read-error";break;}
     // Never follow a value from the registry. Compare it to the pinned private root.
     if(!String.Equals(path,Path.Combine(runtime,Relatives[i]),StringComparison.OrdinalIgnoreCase)){result="other-root";break;}
     if(version!=Versions[i]){result="wrong-version";break;}
    }
    if(result=="match")for(int i=0;i<Roles.Length;i++){
     var text=new StringBuilder(128);uint bytes=256,type;
     int rc2=RegGetValueW(HKLM,ids+AppIds[i],"LocalService",view|2,out type,text,ref bytes);
     if(rc2==2){result="missing-appid";break;}
     if(rc2!=0||type!=1){result="wrong-type";break;}
     if(text.ToString()!=Roles[i]){result="wrong-service";break;}
    }
   }finally{
    Need(RegOverridePredefKey(HKLM,IntPtr.Zero)==0,"Restore scope failed");
    GC.KeepAlive(h);
   }
   return result;
  }
 }
 static void Make(string file,string root,string variant){
  Need(!File.Exists(file)&&!Directory.Exists(file),"Existing hive");
  SafeRegistryHandle h;
  int rc=RegLoadAppKeyW(file,out h,0x2001F,1,0);
  if(rc!=0)throw new InvalidDataException("Create hive "+rc);
  using(h)using(var top=RegistryKey.FromHandle(h)){
   for(int i=0;i<Products.Length;i++){
    if(i==1&&variant=="missing")continue;
    using(var product=top.CreateSubKey(prefix+Products[i])){
     string path=Path.Combine(root,Relatives[i]);
     if(variant=="other-root"&&i==0)path=Path.Combine(root,"not-selected");
     product.SetValue("InstallPath",path,RegistryValueKind.String);
     product.SetValue("Version",variant=="wrong-version"&&i==1?"0.0.0.0":Versions[i],RegistryValueKind.String);
    }
   }
   for(int i=0;i<Roles.Length;i++){
    if(variant=="missing-appid"&&i==0)continue;
    using(var a=top.CreateSubKey(ids+AppIds[i])){
     if(variant=="wrong-type"&&i==1)a.SetValue("LocalService",1,RegistryValueKind.DWord);
     else a.SetValue("LocalService",variant=="wrong-service"?Roles[1-i]:Roles[i],RegistryValueKind.String);
    }
   }
   top.Flush();
  }
 }
 static int Main(string[] args){
  try{
   Need(args.Length==3,"arguments");
   string op=args[0],root=Path.GetFullPath(args[1]),variant=args[2];
   Need(new[]{"match","missing","other-root","wrong-version","missing-appid","wrong-service","wrong-type"}.Contains(variant),"fixture");
   var local=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
   Need(local.Name.StartsWith("private-layout-")&&local.Parent.Name=="artifacts","QA tree only");
   for(var p=local;p!=null;p=p.Parent)Need((p.Attributes&FileAttributes.ReparsePoint)==0,"redirected workspace");
   var hive=Path.Combine(local.FullName,variant+".dat");
   Need(Digest(Path.Combine(root,"vendor-manifest.json"))==manifestHash && Digest(Path.Combine(root,"deployment-plan.json"))==planHash,"Unknown inputs");
   if(op=="create"){
    Make(hive,root,variant);
    return 0;
   }
   Need(op=="measure"&&File.Exists(hive)&&(File.GetAttributes(hive)&FileAttributes.ReparsePoint)==0,"missing QA state");
   var report=new Map{{"bitness",IntPtr.Size*8},{"case",variant},{"explicit64",ViewResult(hive,root,0x10000)},
    {"explicit32",ViewResult(hive,root,0x20000)},{"nativeView",ViewResult(hive,root,0)}};
   Console.WriteLine(new JavaScriptSerializer().Serialize(report));
   return (string)report["explicit64"]==variant?0:4;
  }catch(Exception e){Console.Error.WriteLine(e.GetType().Name+" "+(e is InvalidDataException?e.Message:"projection failed"));return 3;}
 }
}
