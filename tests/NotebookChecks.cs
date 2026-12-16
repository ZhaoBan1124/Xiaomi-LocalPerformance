using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using LocalPerformance;
using F=LocalPerformance.NotebookGate.Facts;
internal static class NotebookChecks {
 static List<string> tested=new List<string>();
 static F Reference(){return new F{Make="XIAOMI",Product="REDMI Book Pro 16 2025",Family="Mi Laptop",Sku="TM2409-TEST",BoardMake="XIAOMI",Board="TM2409",BiosMake="XIAOMI",Bios="RMAAR6B0P0808",CaseMake="XIAOMI",Type=10};}
 static F Older(string board,string marketing,string bios){
  return new F{Make="Timi",Product=marketing,Family="Timibook",Sku="",BoardMake="TIMI",Board=board,
      BiosMake="Insyde Corp.",Bios=bios,CaseMake="Timi",Type=10};
 }
 static void Check(bool value,string name){if(!value)throw new InvalidOperationException(name);tested.Add(name);}
 static void Trial(string name,Action<F> edit,string result="unsupported"){
  var f=Reference();edit(f);var decision=NotebookGate.Evaluate(f);
  Check((string)decision.Describe()["profile"]==result&&!(bool)decision.Describe()["nativeWritesPermitted"],name);
 }
 static void Record(List<byte> dst,int kind,int size,byte[] fields,params string[] strings){
  var b=new byte[size];b[0]=(byte)kind;b[1]=(byte)size;Array.Copy(fields,0,b,4,fields.Length);dst.AddRange(b);
  foreach(string s in strings){dst.AddRange(Encoding.ASCII.GetBytes(s));dst.Add(0);}
  if(strings.Length==0)dst.Add(0);dst.Add(0);
 }
 static byte[] Table(){
  var b=new List<byte>(new byte[]{0,3,3,0,0,0,0,0});
  Record(b,0,24,new byte[]{1,2},"XIAOMI","RMAAR6B0P0808");
  var sys=new byte[23];sys[0]=1;sys[1]=2;sys[21]=3;sys[22]=4;
  Record(b,1,27,sys,"XIAOMI","REDMI Book Pro 16 2025","TM2409-TEST","Mi Laptop");
  Record(b,2,15,new byte[]{1,2},"XIAOMI","TM2409");
  Record(b,3,22,new byte[]{1,138},"XIAOMI");
  Record(b,127,4,new byte[0]);byte[] data=b.ToArray();Array.Copy(BitConverter.GetBytes(data.Length-8),0,data,4,4);return data;
 }
 static bool Reject(byte[] b){try{return !NotebookGate.Evaluate(NotebookGate.Decode(b)).Eligible;}catch(InvalidDataException){return true;}}
 static void Main(){
  Trial("matched reference",f=>{},"reference");
  Trial("normalized spaces and case",f=>{f.Product=" redmi Book    Pro 16 2025 ";f.Make="Xiaomi";},"reference");
  foreach(var f in new[]{Older("TM1701","TM1701","XMAKB5R0P0502"),Older("TM1612","TM1612","XMA0000012"),Older("TM2121","Xiaomi Book Pro 16 2022","XMAAD6B0P1717")}){
   var d=NotebookGate.Evaluate(f);Check(d.Eligible&&!d.Reference&&d.Line=="Xiaomi","legacy limited "+f.Board);
  }
  Trial("coherent Redmi model without a profile",f=>{f.Make="REDMI";f.Board="TM2901";f.Sku="TM2901-TEST";f.Product="RedmiBook Pro 15";},"limited");
  Trial("coherent Xiaomi model without a profile",f=>{f.Board="TM2903";f.Sku="TM2903-TEST";f.Product="Xiaomi Book Pro 14";f.Bios="XMA1234567";},"limited");
  Trial("board string alone",f=>{f.Product="TM2409";f.Family="";});
  Trial("name substring",f=>f.Make="Not Xiaomi Corp.");
  Trial("other manufacturer",f=>f.Make="LENOVO");
  Trial("unknown OEM",f=>f.Make=null);
  Trial("missing SKU",f=>f.Sku="");
  Trial("conflicting SKU",f=>f.Sku="TM1901-other");
  Trial("missing family",f=>f.Family="");
  Trial("conflicting board maker",f=>f.BoardMake="OTHER");
  Trial("conflicting BIOS",f=>f.BiosMake="VMware, Inc.");
  Trial("missing BIOS",f=>f.Bios="");
  Trial("unrecognized board",f=>f.Board="RANDOM");
  Trial("board suffix",f=>f.Board="TM2409-PC");
  Trial("wrong product on reference board",f=>f.Product="Xiaomi Phone");
  Trial("virtual SMBIOS flag",f=>f.Virtual=true);
  Trial("virtual BIOS string",f=>f.Bios="RMAAVirtual");
  Trial("virtual workstation",f=>{f.Make=f.BoardMake=f.CaseMake="VMware, Inc.";f.Product="VMware20,1";});
  Trial("no confirmed chassis",f=>f.CaseMake="");
  Trial("desktop chassis",f=>f.Type=3);
  Trial("tablet",f=>f.Type=30);
  Trial("unknown type",f=>f.Type=2);
  Trial("name with embedded nul",f=>f.Product+="\0");
  Trial("confusable prefix",f=>f.Product="ＲEDMI Book Pro 16 2025");
  Trial("unconfirmed future model",f=>{f.Board="TM2901";f.Product="RedmiBook Pro 15";f.Sku="";});
  Trial("unknown desktop claiming brand",f=>{f.Board="TM2901";f.Product="RedmiBook Desktop 15";f.Sku="TM2901-A";});
  Trial("no OEM BIOS marker",f=>{f.Board="TM2901";f.Product="RedmiBook Pro 15";f.Sku="TM2901-A";f.Bios="FOOBIOS";});
  var table=Table();
  var raw=NotebookGate.Decode(table);
  Check(raw.Type==10&&NotebookGate.Evaluate(raw).Reference,"raw SMBIOS with lock bit");
  Check(Enumerable.Range(0,table.Length).All(n=>Reject(table.Take(n).ToArray())),"all truncations refused");
  byte[] test=Table();test[8+19]=16;Check(Reject(test),"guest bit in raw data");
  test=Table();test[9]=0;Check(Reject(test),"zero length structure");
  test=Table();test[12]=99;Check(Reject(test),"bad string index");
  test=Table();test[test.Length-1]=42;Check(Reject(test),"bad double terminator");
  test=Table();test[test.Length-6]=0;Check(Reject(test),"duplicate type");
  Check(NotebookDecision.Unsupported=="当前设备不受支持，本应用仅适用于小米及 Redmi 笔记本电脑。","exact rejection text");
  Console.WriteLine(new JavaScriptSerializer().Serialize(new{passed=true,checks=tested.Count,assertions=tested,scope="Synthetic discovery records and pure policy only. No installer override and no device write."}));
 }
}
