using System;
using System.Collections.Generic;
using System.Reflection;
using LocalPerformance;

internal static class SystemBatteryChecks {
 static readonly List<string> items=new List<string>();
 static void Verify(bool condition,string name){if(!condition)throw new InvalidOperationException(name);items.Add(name);}
 static SystemReading Value(string status,bool? line,int pct,int? full=50000,int? design=55000,TimeSpan? time=null){
  var m=typeof(SystemReading).GetMethod("Make",BindingFlags.NonPublic|BindingFlags.Static);
  return (SystemReading)m.Invoke(null,new object[]{status,line,pct,full,design,time});
 }
 static int Main(){
  try{
   Verify(Value("NotPresent",true,0)==null,"no battery");
   Verify(Value("Idle",true,255)==null,"unknown percent");
   Verify(Value("Idle",true,-1)==null,"negative percent");
   Verify(Value("Charging",false,80)==null,"transitional mismatch");
   Verify(Value("Unknown",true,42)==null,"unknown Windows status");
   var start=Value("Charging",true,58,time:TimeSpan.FromMinutes(56));
   Verify(start.source=="Windows"&&start.dischargeSeconds==null&&start.title=="正在充电","do not invent time to full");
   var hold=Value("Idle",true,80);
   Verify(hold.title=="已接电，未充电"&&!hold.title.Contains("养护"),"idle cannot establish the active protection setting");
   Verify(Value("Idle",null,80).online==null,"unknown power remains unknown");
   Verify(Value("Discharging",false,40,time:TimeSpan.MaxValue).dischargeSeconds==null,"infinite time");
   Verify(Value("Discharging",false,40,time:TimeSpan.Zero).dischargeSeconds==null,"zero estimate");
   Verify(Value("Discharging",false,40,time:TimeSpan.FromSeconds(-1)).dischargeSeconds==null,"negative estimate");
   var dis=Value("Discharging",false,40,time:TimeSpan.FromSeconds(7310));
   Verify(dis.dischargeSeconds==7310&&dis.title=="2 时 1 分"&&dis.detail.Contains("Windows"),"OS discharge time");
   Verify(Value("Discharging",false,0,null,42000).capacityRatio=="","missing full capacity");
   Verify(Value("Idle",true,100,42000,0).capacityRatio=="","no divide by zero");
   Verify(Value("Idle",true,100,98432,95989).capacityRatio=="102.5%","original formula without grade or clamping");
   Verify(typeof(SystemReading).GetProperty("rated")==null&&typeof(SystemReading).GetProperty("healthStatus")==null,
    "no OEM capability or health grade in Windows data");
   Console.WriteLine(Json.Write(new{passed=true,checks=items.Count,assertions=items,scope="Synthetic Windows input boundaries. Not a hardware run."}));
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e.GetBaseException().Message);return 1;}
 }
}
