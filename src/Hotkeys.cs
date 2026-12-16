using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Interop;

namespace LocalPerformance {
 public sealed class Hotkeys:IDisposable {
  const int InsertId=0x4C50;
  [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr handle,int id,uint modifiers,uint key);
  [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr handle,int id);
  readonly MainWindow window;readonly IntPtr handle;readonly HwndSource source;
  ManagementEventWatcher watcher;bool disposed,insertEnabled,insertRegistered,fnkReady;string error="",fnkError="",lastSource="";long lastNativeTick;int count;
  static string SettingsPath{get{return Path.Combine(Program.Data,"hotkeys.json");}}
  static bool? savedPreference;
  public static bool SavedInsert {
   get{
    if(!savedPreference.HasValue)try{savedPreference=Json.Int(Json.Read(File.ReadAllText(SettingsPath,Encoding.UTF8)),"insertEnabled",0)==1;}catch{savedPreference=false;}
    return savedPreference.Value;
   }
  }
  public static Dictionary<string,object> InactiveState(){
   return new Dictionary<string,object>{{"fnKReady",false},{"insertEnabled",SavedInsert},{"insertRegistered",false},{"error","仅保存偏好。原生后端未启动，Fn+K 与 Insert 均未接管。"}};
  }
  public static void SavePreference(bool enabled){
   Directory.CreateDirectory(Program.Data);
   string temp=SettingsPath+".tmp";
   File.WriteAllText(temp,Json.Write(new{schema=1,insertEnabled=enabled?1:0}),new UTF8Encoding(false));
   if(File.Exists(SettingsPath))File.Replace(temp,SettingsPath,null);else File.Move(temp,SettingsPath);
   savedPreference=enabled;
  }
  public Hotkeys(MainWindow owner){window=owner;handle=new WindowInteropHelper(owner).EnsureHandle();source=HwndSource.FromHwnd(handle);source.AddHook(WindowMessage);insertEnabled=SavedInsert;}
  // V1 owns this per-session mutex for the lifetime of its controller.
  // Never start two firmware listeners if the daily app is already handling keys.
  bool deferred;
  static bool LegacyRunning(){
   try{
    Mutex other;
    if(!Mutex.TryOpenExisting(@"Local\LocalPerformance."+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value,out other))return false;
    other.Dispose();return true;
   }catch(UnauthorizedAccessException){return true;}
  }
  public void Start(){
   deferred=LegacyRunning();
   if(deferred){fnkError="V1 正在运行，快捷键由 V1 管理。退出 V1 后请重新启动本应用。";window.UpdateState();return;}
   try{watcher=new ManagementEventWatcher(new ManagementScope(@"\\.\root\wmi"),new WqlEventQuery("SELECT * FROM HID_EVENT20"));watcher.EventArrived+=NativeEvent;watcher.Start();fnkReady=true;}
   catch(Exception ex){fnkError="Fn+K 事件连接失败："+ex.Message;Program.Log(fnkError);}
   if(insertEnabled)RegisterInsert();window.UpdateState();
  }
  // This is the same firmware packet discriminator used by the stock service's
  // PerfOperatorManager::HandleRegResult: EventDetail[1]==0x28 && [2]==1.
  public static bool IsFnKPacket(byte[] packet){return packet!=null&&packet.Length==32&&packet[0]==1&&packet[1]==0x28&&packet[2]==1;}
  void NativeEvent(object sender,EventArrivedEventArgs args){try{var packet=args.NewEvent["EventDetail"] as byte[];if(IsFnKPacket(packet))AcceptNativePacket(packet);}catch(Exception ex){Program.Log("Fn+K event "+ex.Message);}}
  public bool AcceptNativePacket(byte[] packet){
   if(disposed||!IsFnKPacket(packet))return false;
   long tick=Stopwatch.GetTimestamp(),prior=Interlocked.Read(ref lastNativeTick);
   if(prior!=0&&(tick-prior)*1000/Stopwatch.Frequency<350)return false;
   if(Interlocked.CompareExchange(ref lastNativeTick,tick,prior)!=prior)return false;
   window.Dispatcher.BeginInvoke(new Action(()=>{
    if(disposed)return;
    // Avoid a second mode change if the original PC Manager UI is also running.
    if(LegacyRunning()||OriginalManagerRunning()){Program.Log("Fn+K handled by another controller");return;}
    Trigger("Fn+K");
   }));return true;
  }
  static bool OriginalManagerRunning(){using(var current=Process.GetCurrentProcess()){int session=current.SessionId;bool found=false;foreach(string name in new[]{"XiaomiPcManager","XiaomiPcHost"})foreach(var process in Process.GetProcessesByName(name)){using(process){try{if(process.SessionId==session)found=true;}catch(InvalidOperationException){}}}return found;}}
  public async void Trigger(string origin){if(disposed)return;lastSource=origin;count++;try{await window.CycleModeFromShortcut(origin);}catch(Exception ex){Program.Log("shortcut "+ex);window.ShowMessage("快捷切档失败："+ex.Message,true);}window.UpdateState();}
  IntPtr WindowMessage(IntPtr h,int message,IntPtr wParam,IntPtr lParam,ref bool handled){if(message==0x312&&wParam.ToInt32()==InsertId){handled=true;if(insertEnabled&&insertRegistered)Trigger("Insert");}return IntPtr.Zero;}
  void RegisterInsert(){insertRegistered=RegisterHotKey(handle,InsertId,0x4000,0x2D);error=insertRegistered?"":"Insert 快捷键不可用，可能已被其他程序占用（"+Marshal.GetLastWin32Error()+"）。";}
  public void SetInsert(bool enabled){
   if(deferred){SavePreference(enabled);insertEnabled=enabled;return;}
   if(enabled==insertEnabled&&(!enabled||insertRegistered))return;
   bool wasRegistered=insertRegistered;
   if(enabled&&!insertRegistered){RegisterInsert();if(!insertRegistered)throw new Exception(error);}
   try{SavePreference(enabled);}
   catch{if(!wasRegistered&&insertRegistered){UnregisterHotKey(handle,InsertId);insertRegistered=false;}throw;}
   if(!enabled&&insertRegistered){UnregisterHotKey(handle,InsertId);insertRegistered=false;}insertEnabled=enabled;error="";
  }
  public Dictionary<string,object> State(){return new Dictionary<string,object>{{"fnKReady",fnkReady},{"fnKError",fnkError},{"insertEnabled",insertEnabled},{"insertRegistered",insertRegistered},{"error",error},{"lastSource",lastSource},{"triggerCount",count}};}
  public void Dispose(){disposed=true;if(insertRegistered)UnregisterHotKey(handle,InsertId);source.RemoveHook(WindowMessage);if(watcher!=null){watcher.EventArrived-=NativeEvent;try{watcher.Stop();}catch{}watcher.Dispose();}}
 }
}
