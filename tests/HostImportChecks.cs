using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using LocalPerformance;
using Map=System.Collections.Generic.Dictionary<string,object>;

class HostImportChecks {
 static List<string> assertions=new List<string>();
 static void Check(bool ok,string title){if(!ok)throw new Exception(title);assertions.Add(title);}
 static string Status(Map report,string lib){
  return (string)((List<Map>)report["issues"]).Single(x=>(string)x["library"]==lib)["status"];
 }
 static void Header(string p,bool wide){
  using(var w=new BinaryWriter(new FileStream(p,FileMode.CreateNew,FileAccess.Write))){
   w.Write((ushort)0x5a4d);w.BaseStream.Position=60;w.Write(96);
   w.BaseStream.Position=96;w.Write(0x4550);w.Write((ushort)(wide?0x8664:0x14c));
   w.BaseStream.Position=120;w.Write((ushort)(wide?0x20b:0x10b));
  }
 }
 static void Main(){
  string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pe-fixture-"+Guid.NewGuid().ToString("N"));
  string sys=Path.Combine(root,"native"),wow=Path.Combine(root,"wow"),drivers=Path.Combine(sys,"drivers");
  Directory.CreateDirectory(drivers);Directory.CreateDirectory(wow);
  string a=Path.Combine(sys,"same.dll"),b=Path.Combine(wow,"same.dll"),wrong=Path.Combine(sys,"wrong.dll"),
    malformed=Path.Combine(sys,"short.dll"),driver=Path.Combine(drivers,"device.sys");
  try{
   Header(a,true);Header(b,false);Header(driver,true);Header(wrong,false);File.WriteAllText(malformed,"tiny");
   var test=new HostImports(sys,wow);
   const string reg="PE-import",delay="PE-delay-import",host="host-system-file";
   Check((string)test.Report()["state"]=="no-files-checked","empty scan remains unknown");
   test.Add("sample","x64","api-ms-win-example.dll",reg,"windows-api-set");
   test.Add("a","x64","same.dll",reg,host);
   test.Add("b","x86","same.dll",delay,host);
   test.Add("c","x86","SAME.DLL",reg,host);
   test.Add("d","x64","device.sys",reg,"host-driver-file");
   var r=test.Report();
   Check((int)r["uniqueFiles"]==3,"separate x86/x64 and case-insensitive deduplication");
   Check((int)r["matchingHeaderEdges"]==4 &&(int)r["checkedEdges"]==4,"driver directory and both system directories");
   Check((int)r["apiSetEdgesNotChecked"]==1,"API set stays unverified");
   const string api="windows-api-set";int probes=0;
   var simulated=new HostImports(sys,wow,name=>{probes++;return name=="api-ms-win-file-test"?true:(bool?)false;});
   simulated.Add("a","x64","api-ms-win-file-test.dll",reg,api);
   simulated.Add("b","x86","API-MS-WIN-FILE-TEST.DLL",reg,api);
   simulated.Add("c","x64","api-ms-win-missing-test.dll",reg,api);
   var contracts=simulated.Report();
   Check(probes==2&&(int)contracts["apiSetEdgesPresent"]==2,"contract normalized across imports");
   Check((int)contracts["apiSetEdgesMissing"]==1&&(string)contracts["apiSetState"]=="missing","missing contract reported separately");
   Check((string)r["apiSetState"]=="unknown","no resolver never reports success");
   bool invalidApi=false;try{simulated.Add("d","x64","../api-ms-win-file-test.dll",reg,api);}catch(InvalidDataException){invalidApi=true;}
   Check(invalidApi&&probes==2,"invalid API-set pathname rejected before probe");
   Check((int)r["delayedEdges"]==1,"delay import distinguished");
   Check((string)r["state"]=="headers-match","all fixture headers readable");
   test.Add("npu","x64","ze_loader.dll",reg,host);
   test.Add("gpu","x64","OpenCL.dll",reg,host);
   test.Add("service","x86","CONCRT140.dll",delay,host);
   test.Add("a","x64","wrong.dll",reg,host);
   test.Add("b","x64","short.dll",reg,host);
   var review=test.Report();
   Check(Status(review,"ze_loader.dll")=="missing" && Status(review,"OpenCL.dll")=="missing","missing NPU and GPU dependencies");
   Check(Status(review,"CONCRT140.dll")=="missing","missing x86 delay dependency");
   Check(Status(review,"wrong.dll")=="wrong-architecture","wrong image architecture");
   Check(Status(review,"short.dll")=="invalid-header","malformed file");
   Check((string)review["state"]=="review-required"&&((List<Map>)review["issues"]).Count==5,"issues require review");
   Check(((List<Map>)review["selectedEdges"]).Count==3,"watched dependencies retain source and kind");
   bool rejected=false;
   try{test.Add("a","x64","../other.dll",reg,host);}catch(InvalidDataException){rejected=true;}
   Check(rejected,"non-leaf paths refused");
   var empty=new HostImports("","");
   empty.Add("a","x64","missing.dll",reg,host);
   Check(Status(empty.Report(),"missing.dll")=="unknown-system-directory","unknown root never falls back to working directory");
   Console.WriteLine(Json.Write(new{passed=true,checks=assertions.Count,assertions=assertions,scope="Synthetic PE headers only. No OS or vendor files are changed, no library loaded."}));
  }finally{
   foreach(string path in new[]{a,b,wrong,malformed,driver})if(File.Exists(path))File.Delete(path);
   foreach(string path in new[]{drivers,sys,wow,root})if(Directory.Exists(path))Directory.Delete(path,false);
  }
 }
}
