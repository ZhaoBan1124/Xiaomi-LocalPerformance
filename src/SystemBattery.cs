using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Devices.Power;
using Windows.System.Power;

namespace LocalPerformance {
 // A separate, read-only system source. Nothing in this class feeds the OEM
 // authority cache, rated power decision, mode group, protection or health grade.
 public sealed class SystemReading {
  public string source {get;private set;}
  public string status {get;private set;}
  public bool? online {get;private set;}
  public int percent {get;private set;}
  public int? dischargeSeconds {get;private set;}
  public string capacityRatio {get;private set;}
  public string title {get;private set;}
  public string detail {get;private set;}
  internal static SystemReading Make(string status,bool? ac,int pct,int? full,int? design,TimeSpan? remaining) {
   if(pct<0||pct>100||(status!="Charging"&&status!="Discharging"&&status!="Idle"))return null;
   if(status=="Charging"&&ac==false)return null;
   int? seconds=null;
   if(status=="Discharging"&&remaining.HasValue&&remaining.Value>TimeSpan.Zero&&remaining.Value!=TimeSpan.MaxValue&&
      remaining.Value.TotalSeconds<=Int32.MaxValue)seconds=(int)remaining.Value.TotalSeconds;
   var state=status=="Charging"?"正在充电":status=="Discharging"?"正在放电":
             ac==true?"已接电，未充电":"未充放电";
   var heading=seconds.HasValue?(seconds.Value/3600).ToString()+" 时 "+((seconds.Value%3600)/60).ToString()+" 分":state;
   return new SystemReading{source="Windows",status=status,online=ac,percent=pct,dischargeSeconds=seconds,
      capacityRatio=full.HasValue&&design.HasValue?OriginalDetection.FormatCapacity(full.Value,design.Value):"",
      title=heading,detail="Windows · "+(seconds.HasValue?"可用时长｜":"")+"剩余电量 "+pct.ToString(CultureInfo.InvariantCulture)+"%"};
  }
 }
 internal sealed class SystemBattery:IDisposable {
  [StructLayout(LayoutKind.Sequential)]
  struct NativePower {public byte online,flags,percent,saver;public uint remaining,full;}
  [DllImport("kernel32.dll")]static extern bool GetSystemPowerStatus(out NativePower result);
  static readonly Lazy<bool> Supported=new Lazy<bool>(()=>NotebookGate.Inspect().Reference);
  readonly Dispatcher ui;
  readonly Action publish;
  Battery battery;
  int generation,queued;
  bool active,disposed;
  internal SystemBattery(Dispatcher ui,Action publish){this.ui=ui;this.publish=publish;}
  internal static SystemReading Read(Battery battery){
   if(battery==null)return null;
   try{
    NativePower power;
    if(!GetSystemPowerStatus(out power)||power.flags==255||(power.flags&128)!=0||power.percent>100)return null;
    var report=battery.GetReport();
    if(report==null||report.Status==BatteryStatus.NotPresent)return null;
    bool? ac=power.online==0?false:power.online==1?(bool?)true:null;
    TimeSpan? remaining=null;
    if(report.Status==BatteryStatus.Discharging){
     try{remaining=PowerManager.RemainingDischargeTime;}catch{}
     if((!remaining.HasValue||remaining==TimeSpan.MaxValue||remaining<=TimeSpan.Zero)&&power.remaining!=UInt32.MaxValue)
      remaining=TimeSpan.FromSeconds(power.remaining);
    }
    return SystemReading.Make(report.Status.ToString(),ac,power.percent,report.FullChargeCapacityInMilliwattHours,
           report.DesignCapacityInMilliwattHours,remaining);
   }catch{return null;}
  }
  internal async void Visible(bool show){
   ui.VerifyAccess();
   if(disposed||active==show)return;
   active=show;int epoch=++generation;
   if(!show){Disconnect();return;}
   try{
    bool eligible=await Task.Run(()=>Supported.Value);
    if(!eligible||!active||disposed||epoch!=generation||Program.Control.Hw.NativeActive)return;
    battery=Battery.AggregateBattery;
    if(battery!=null)battery.ReportUpdated+=Changed;
    Sample();
   }catch{if(epoch==generation)Disconnect();}
  }
  void Changed(Battery sender,object args){
   if(ui.HasShutdownStarted||Interlocked.Exchange(ref queued,1)!=0)return;
   try{
    ui.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
     Interlocked.Exchange(ref queued,0);
     if(!disposed&&active&&battery==sender)Sample();
    }));
   }catch(InvalidOperationException){Interlocked.Exchange(ref queued,0);}
  }
  internal void Sample(){
   if(!active||disposed||Program.Control.Hw.NativeActive)return;
   var next=Read(battery);
   var previous=Program.Control.WindowsReading;
   if(next==null&&previous==null)return;
   if(next!=null&&previous!=null&&next.status==previous.status&&next.percent==previous.percent&&
      next.online==previous.online&&next.title==previous.title&&next.capacityRatio==previous.capacityRatio)return;
   Program.Control.WindowsReading=next;publish();
  }
  void Disconnect(){
   if(battery!=null)try{battery.ReportUpdated-=Changed;}catch{}
   battery=null;Program.Control.WindowsReading=null;
  }
  internal void Resume(){
   if(!active||disposed)return;
   Visible(false);publish();Visible(true);
  }
  public void Dispose(){disposed=true;active=false;generation++;Disconnect();}
 }
}
