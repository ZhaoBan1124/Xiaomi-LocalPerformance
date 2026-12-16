using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace LocalPerformance {
 public static class Json {
  public static string Write(object o){return new JavaScriptSerializer().Serialize(o);}
  public static Dictionary<string,object> Read(string s){return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(s);}
  public static int Int(Dictionary<string,object> d,string k,int fallback=-1){object v;int n;if(d==null||!d.TryGetValue(k,out v)||v==null)return fallback;if(v is bool)return (bool)v?1:0;return int.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),NumberStyles.Integer,CultureInfo.InvariantCulture,out n)?n:fallback;}
 }
 public sealed partial class Hardware : IDisposable {
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Reply(IntPtr name,IntPtr value,long id);
  [DllImport("NativeBridge.dll",CharSet=CharSet.Unicode)] static extern int BridgeStart(string path,Reply callback,string profile);
  [DllImport("NativeBridge.dll")] static extern int BridgeSend(byte[] request,long id);
  [DllImport("NativeBridge.dll")] static extern void BridgeStop();
  [DllImport("NativeBridge.dll")] public static extern int BridgeCheckPowerNoticePolicy();
  readonly Reply callback; readonly Dispatcher dispatcher; readonly SemaphoreSlim serial=new SemaphoreSlim(1,1);readonly SemaphoreSlim refreshSerial=new SemaphoreSlim(1,1);
  sealed class Pending {
   public bool WindowOpen,Listen;
   public readonly TaskCompletionSource<Dictionary<string,object>> Signal=new TaskCompletionSource<Dictionary<string,object>>(TaskCreationOptions.RunContinuationsAsynchronously);
   public readonly string Method;public readonly long Id,PowerRevision,ModeRevision,SessionRevision;
   public readonly TaskCompletionSource<Dictionary<string,object>> Completion=new TaskCompletionSource<Dictionary<string,object>>(TaskCreationOptions.RunContinuationsAsynchronously);
   public Pending(string method,long id,long power,long mode,long session){Method=method;Id=id;PowerRevision=power;ModeRevision=mode;SessionRevision=session;}
  }
  readonly OemCallbackRouter routes=new OemCallbackRouter();
  long observedReads,observedNotices,unattributedWrites,unattributedFailures,foreignCallbacks,directedFailures,readPairs;
  public object CallbackDiagnostics(){lock(replies)return new{
   activeRegistrations=routes.Count,observedReads,observedNotices,unattributedWrites,unattributedFailures,foreignCallbacks,directedFailures,readPairs};}
  // Keep registration and session updates under the same lock as the pending operation.
  Pending BeginRequest(string method,long id){
   if(current!=null)throw new InvalidOperationException("设备请求尚未完成。");
   routes.Register(method,id,false);
   return current=new Pending(method,id,powerRevision,modeRevision,sessionRevision);
  }
  readonly object replies=new object();Pending current;bool bridgeAttempted;
  public readonly ConcurrentDictionary<string,Dictionary<string,object>> Latest=new ConcurrentDictionary<string,Dictionary<string,object>>();
  int suppressedPowerNotices;public int SuppressedPowerNotices {get{return Volatile.Read(ref suppressedPowerNotices);}} public bool UiResourcesReady {get;private set;} public string VendorPath {get;private set;} public int Modules {get;private set;} string coreError="";public readonly ConcurrentDictionary<string,string> Errors=new ConcurrentDictionary<string,string>();public string Error{get{return coreError.Length>0?coreError:string.Join("；",Errors.Values);}set{coreError=value;}} public DateTime LastReply=DateTime.MinValue; public DateTime LastCheck=DateTime.MinValue;DateTime lastCapacity=DateTime.MinValue; bool initialized;
  public event Action Changed;public event Action NativePowerChanged;public event Action NativePromptClosed; long sequence=100;
  public Hardware(Dispatcher d){dispatcher=d;callback=OnReply;}
  static string Utf8(IntPtr p){if(p==IntPtr.Zero)return "";int n=0;while(n<1024*1024&&Marshal.ReadByte(p,n)!=0)n++;byte[] b=new byte[n];Marshal.Copy(p,b,0,n);return Encoding.UTF8.GetString(b);}
  static readonly string[] Notifications={"register_battery_notify","register_workLoad_mode_change","register_turbo_engine_changed","is_support_longbatterylife_and_intelligent","register_intelligent_acceleration_status","register_close_powersave"};
  long turboRevision,powerRevision,modeRevision,sessionRevision;
  public long ModeRevision {get{return Interlocked.Read(ref modeRevision);}}
  sealed class Superseded : InvalidOperationException {
   public Superseded():base("供电或档位已改变，请等待原组件刷新后重试。"){}
  }
  void PowerEdge(){
   Interlocked.Increment(ref powerRevision);
   Interlocked.Increment(ref modeRevision);
   Invalidate("get_workLoad_mode_decepticon_enable");
   Invalidate("get_workLoad_mode");
   string prior;
   Errors.TryRemove("get_workLoad_mode_decepticon_enable",out prior);
  }
  // A Windows power edge can only invalidate native data. It cannot grant a mode.
  public void ObservePowerEdge(bool? online){
   lock(replies){
    bool? previous=OriginalDetection.Charging(this);
    if(previous==null||previous==online)return;
    Invalidate("register_battery_notify");PowerEdge();
   }
   Changed?.Invoke();
  }
  bool SupersededRead(Pending p){
   if(p.SessionRevision!=sessionRevision)return true;
   if(p.Method=="get_workLoad_mode_decepticon_enable")return p.PowerRevision!=powerRevision;
   if(p.Method=="get_workLoad_mode")return p.ModeRevision!=modeRevision;
   return false;
  }
  bool ModeStillAllowed(long revision,int target){
   return revision==modeRevision&&CoreReady&&OriginalDetection.AllowedModes(this).Contains(target)&&
    (target!=3||(OriginalDetection.Charging(this)==true&&Value("get_workLoad_mode_decepticon_enable","enable")==1));
  }
  public long TurboRevision {get{return Interlocked.Read(ref turboRevision);}}
  public bool NativeActive {get{return LocalActive;}}
  public bool CoreReady {get{
   return NativeActive&&Error.Length==0&&OriginalDetection.Model(this)=="TM2409"&&SupplyAgrees()&&
    OriginalDetection.AllowedModes(this).Contains(Value("get_workLoad_mode","mode"));
  }}
  // Setter errors remain visible until the corresponding native state is actually read again.
  void ClearReconciledChange(string method,Dictionary<string,object> data){
   string failed=null;
   switch(method){
    case "get_workLoad_mode":case "register_workLoad_mode_change":
     if(OriginalDetection.AllowedModes(this).Contains(Json.Int(data,"mode")))failed="set_workLoad_mode";break;
    case "get_aibrightness_state":if((uint)Json.Int(data,"state")<=1)failed="set_aibrightness";break;
    case "register_turbo_engine_changed":if((uint)Json.Int(data,"on_off")<=1)failed="set_turbo_engine";break;
   }
   if(failed!=null){string ignored;Errors.TryRemove(failed,out ignored);}
  }
  void RequireActive(){if(!NativeActive)throw new InvalidOperationException("请先启用并验证本机原厂组件。");}
  void Invalidate(string method){Dictionary<string,object> ignored;Latest.TryRemove(method,out ignored);}
  void Fail(string name,string message){
   Errors[name]=message;Invalidate(name);
   if(name=="register_workLoad_mode_change"||name=="get_workLoad_mode"){
    Interlocked.Increment(ref modeRevision);Invalidate("get_workLoad_mode");
   }
   if(name=="get_workLoad_mode_decepticon_enable")Interlocked.Increment(ref modeRevision);
   if(name=="register_battery_notify")PowerEdge();
  }
  public void InvalidateAfterResume(){
   lock(replies){
    Interlocked.Increment(ref sessionRevision);routes.Clear();PowerEdge();Latest.Clear();Errors.Clear();initialized=false;lastCapacity=DateTime.MinValue;
    if(current!=null){current.Completion.TrySetException(new Exception("从睡眠恢复，设备状态需重新读取。"));current=null;}
   }
  }
  void OnReply(IntPtr n,IntPtr v,long id){
   try{Receive(Utf8(n),Utf8(v),id);}catch(Exception ex){Program.Log("callback "+ex.GetType().Name);}
  }
  void Receive(string name,string raw,long id){
   if(name=="bridge_power_notice_suppressed")Interlocked.Increment(ref suppressedPowerNotices);
   if(name=="bridge_ui_resources")UiResourcesReady=Json.Int(Json.Read(raw),"ready",0)==1;
   const string failurePrefix="bridge_failure:";
   bool failure=name.StartsWith(failurePrefix,StringComparison.Ordinal);
   if(failure)name=name.Substring(failurePrefix.Length);
   else if(name.StartsWith("bridge_")||name.StartsWith("native_"))return;
   bool powerChanged=false,closed=false;
   lock(replies){
    var request=current;
    var route=routes.Resolve(name,id,failure);
    bool matched=route.Directed&&id>0&&request!=null&&name==request.Method&&request.Id==id;
    if(!matched){
     switch(route.Delivery){
      case OemDelivery.Notice:observedNotices++;break;
      case OemDelivery.Observation:
       observedReads++;RoutedObservation(request,route,name,raw,false);return;
      case OemDelivery.UnownedWrite:
       unattributedWrites++;RoutedObservation(request,route,name,raw,false);return;
      case OemDelivery.UnownedFailure:
       unattributedFailures++;RoutedObservation(request,route,name,raw,true);
       if(OemCallbackRouter.IsSubscription(name))Fail(name,"原厂通知通道返回错误："+name);
       return;
      default:foreignCallbacks++;return;
     }
    }
    if(matched)current=null;
    try{
     // A late error must not invalidate a more recent firmware notification either.
     if(matched&&SupersededRead(request)){request.Completion.TrySetException(new Superseded());return;}
     if(failure){
      directedFailures++;
      int error;
      if(!Int32.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out error))throw new Exception("原厂失败回调格式错误："+name);
      throw new Exception("原厂调用失败："+name+" ("+error.ToString(CultureInfo.InvariantCulture)+")");
     }
     var d=DecodePacket(name,raw,matched);
     if(matched&&OemCallbackRouter.IsWrite(name)){
      if(Json.Int(d,"result")!=1)throw new InvalidOperationException("原厂组件拒绝了设置。");
      request.Completion.TrySetResult(d);return;
     }
     if(name=="register_battery_notify"&&Value(name,"if_battery")!=Json.Int(d,"if_battery")){
      PowerEdge();powerChanged=true;
     }
     if(name=="register_workLoad_mode_change")Interlocked.Increment(ref modeNotices);
     if(name=="register_workLoad_mode_change"&&Value("get_workLoad_mode","mode")!=Json.Int(d,"mode")||
        name=="get_workLoad_mode"&&Value(name,"mode")!=Json.Int(d,"mode")||
        name=="get_workLoad_mode_decepticon_enable"&&Value(name,"enable")!=Json.Int(d,"enable"))
      Interlocked.Increment(ref modeRevision);
     string priorError;Latest[name]=d;Errors.TryRemove(name,out priorError);LastReply=DateTime.Now;
     if(matched&&OemCallbackRouter.IsRead(name))ClearReconciledChange(name,d);
     if(name=="register_workLoad_mode_change"){
      Latest["get_workLoad_mode"]=d;Errors.TryRemove("get_workLoad_mode",out priorError);
     }
     if(name=="register_turbo_engine_changed")Interlocked.Increment(ref turboRevision);
     closed=name=="register_close_powersave"&&Json.Int(d,"result")==1;
     if(matched){if(OemCallbackRouter.IsRead(name))readPairs++;request.Completion.TrySetResult(d);}
    }catch(Exception ex){
     Fail(name,ex.Message);
     if(matched)request.Completion.TrySetException(ex);
    }
   }
   if(powerChanged)NativePowerChanged?.Invoke();
   if(closed)NativePromptClosed?.Invoke();
   Changed?.Invoke();
  }
  public bool TryFresh(string method,out Dictionary<string,object> d){
   d=null;return !Errors.ContainsKey(method)&&Latest.TryGetValue(method,out d);
  }
  public int Value(string method,string field,int fallback=-1){Dictionary<string,object> d;return TryFresh(method,out d)?Json.Int(d,field,fallback):fallback;}
  public bool Has(string method){return Latest.ContainsKey(method)&&!Errors.ContainsKey(method);}
  public string Text(string method,string field){Dictionary<string,object> data;object value;return TryFresh(method,out data)&&data.TryGetValue(field,out value)?Convert.ToString(value):"";}
  public async Task Subscribe(string method){
   RequireActive();
   long id=Interlocked.Increment(ref sequence),session=Interlocked.Read(ref sessionRevision);
   string json=Json.Write(new{method=method,@params=(object)null});
   int accepted=await dispatcher.InvokeAsync(()=>{
    lock(replies){
     if(session!=sessionRevision)throw new Superseded();
     routes.Register(method,id,true);
    }
    try{return BridgeSend(Encoding.UTF8.GetBytes(json+"\0"),id);}
    catch{routes.Cancel(id);throw;}
   });
   if(accepted!=1){routes.Cancel(id);lock(replies)if(session==sessionRevision)Fail(method,"原组件未接受通知订阅："+method);}
  }
  async Task ReadMethod(string method){
   // The first power notice can invalidate a read during connection.
   // Discard it and issue a new read once. Never retry a setter.
   for(int pass=0;pass<2;pass++){
    try{await Query(method);return;}
    catch(Superseded){if(!NativeActive)return;}
    catch(Exception ex){Program.Log(ex.Message);return;}
   }
  }
  public async Task Refresh(){
   RequireActive();await refreshSerial.WaitAsync();try{
    RequireActive();var lease=verified;
    try{await Task.Run(()=>lease.Check(false));}catch{
     InvalidateAfterResume();Error="原厂服务状态已改变，请断开并重新验证。";throw;
    }
    if(!initialized){
     foreach(string method in Notifications)await Subscribe(method);
     initialized=true;
    }
    if(!Has("get_home_info"))await ReadMethod("get_home_info");
    foreach(string method in new[]{"get_workLoad_mode","get_first_set_powersave","is_support_ai_brightness","get_battery_health_status","get_battery_original_info"})await ReadMethod(method);
    if(!Has("get_battery_info")||DateTime.Now-lastCapacity>TimeSpan.FromMinutes(15)){await ReadMethod("get_battery_info");lastCapacity=DateTime.Now;}
    if(OriginalDetection.Charging(this)==true)await ReadMethod("get_workLoad_mode_decepticon_enable");
    if(Value("is_support_ai_brightness","enable")==1)await ReadMethod("get_aibrightness_state");
    await ReadMethod("get_turbo_engine_enable");
    LastCheck=DateTime.Now;Changed?.Invoke();
   }finally{refreshSerial.Release();}
  }
  public void Dispose(){Deactivate();}
 }
 public sealed class Controller {
  internal volatile SystemReading WindowsReading;
  public readonly Hardware Hw; public string LastAction="";
  public string StateFeedback {get{return LastOutcome==StateOutcome.Unconfirmed?"操作尚未确认。":LastOutcome==StateOutcome.DirectedAndReadBack?"原厂应答与两次读回一致。":LastOutcome==StateOutcome.AlreadyInState?"当前已是所选状态。":"已核对当前设备状态。";}}
  public StateOutcome LastOutcome {get;private set;}
  public string LastActionError="";
  public Controller(Hardware h){Hw=h;}
  public async Task Change(string action,int value,bool confirmed=false){
   if(!Hw.CoreReady)throw new InvalidOperationException("原生设备状态未就绪，未执行更改。");
   if(action!="mode"&&value!=0&&value!=1)throw new ArgumentOutOfRangeException("value");
   LastActionError="";LastAction="";LastOutcome=StateOutcome.Unconfirmed;
   try{
    if(action=="mode"){
     long modeRevision=Hw.ModeRevision;
     if(Hw.Value("get_workLoad_mode","mode")==value){LastOutcome=StateOutcome.AlreadyInState;return;}
     if(value==3){if(OriginalDetection.Charging(Hw)!=true)throw new OriginalPrompt("power","开启狂暴模式需要连接额定功率电源。");await Hw.Query("get_workLoad_mode_decepticon_enable");if(Hw.Value("get_workLoad_mode_decepticon_enable","enable")!=1)throw new OriginalPrompt("power","开启狂暴模式需要连接额定功率电源。");}
     if(!OriginalDetection.AllowedModes(Hw).Contains(value))throw new Exception("当前原生检测结果未提供此档位。");
     if(value==11&&!confirmed&&Hw.Value("get_first_set_powersave","result")!=1){var first=await Hw.Query("get_first_set_powersave");if(Json.Int(first,"result")!=1)throw new OriginalPrompt("powersave","开启省电模式后，仅支持连接同一WLAN网络的设备使用设备互联功能。小米互传、耳机快连将无法建立新的连接。");}
     if(value==3&&!confirmed){string model=OriginalDetection.Model(Hw);int percent=Hw.Value("register_battery_notify","battery_percentage");if(model=="TM2307"&&percent<20)throw new OriginalPrompt("battery20","你的设备电量低于20%，狂暴模式耗电较大，建议切换到极速模式使用！");if(model=="TM2307"&&percent<70)throw new OriginalPrompt("battery70","你的设备电量低于70%，狂暴模式耗电较大，建议切换到极速模式使用！");if(!new[]{"TM2411","TM2409","TM2424","TM2425","TM2426","TM2427","TM2428"}.Contains(model))throw new OriginalPrompt("risk","开启狂暴模式后您的笔记本可能会发热、风扇噪音增大，确定要开启吗？");}
     if(!Hw.CoreReady||!OriginalDetection.AllowedModes(Hw).Contains(value)||
       (value==3&&(OriginalDetection.Charging(Hw)!=true||Hw.Value("get_workLoad_mode_decepticon_enable","enable")!=1)))
       throw new Exception("供电或原厂支持条件发生变化，请重新选择档位。");
     LastOutcome=await Hw.Apply("set_workLoad_mode",value,new{mode=value},modeRevision);
    }else if(action=="turbo"){
     if(Hw.Value("get_turbo_engine_enable","enable")!=1)throw new Exception("当前机型未确认支持 AI 智能调度。");
     LastOutcome=await Hw.Apply("set_turbo_engine",value,new{on_off=value});
    }else if(action=="brightness"){
     if(Hw.Value("is_support_ai_brightness","enable")!=1)throw new Exception("当前机型未确认支持 AI 亮度。");
     LastOutcome=await Hw.Apply("set_aibrightness",value,new{state=value});
    }else throw new InvalidOperationException("未知操作。");
    LastAction=action+" "+LastOutcome.ToString();
    Program.Log("state "+LastAction);
   }catch(OriginalPrompt){throw;}catch(Exception ex){LastActionError=ex.Message;Program.Log("action failed "+ex.GetType().Name);throw;}
  }
  public Dictionary<string,object> Status(){return new Dictionary<string,object>{
   {"useLocalComponents",Program.LocalRequested},{"connecting",Program.Connecting},{"localVerified",Hw.LocalActive},
   {"localInputs",Hw.VerifiedFiles},{"verifiedSignatures",Hw.VerifiedPublishers},{"stateOutcome",LastOutcome.ToString()},
   {"commandAttributed",LastOutcome==StateOutcome.DirectedAndReadBack},{"localUserMode",true},
   {"systemBattery",Hw.NativeActive?null:WindowsReading},{"callbackDiagnostics",Hw.CallbackDiagnostics()},{"appVersion",CandidateRuntime.Version},{"releaseVersion",ReleaseIdentity.Release},{"channel",ReleaseIdentity.Channel},{"buildVersion",CandidateRuntime.BuildVersion},{"deploymentValidated",CandidateRuntime.DeploymentValidated},{"nativeActive",Hw.NativeActive},{"coreReady",Hw.CoreReady},{"readyForNativeFunctions",Hw.CoreReady&&Program.Shortcuts!=null},{"nativeUiResourcesReady",Hw.UiResourcesReady},{"suppressedPowerNotices",Hw.SuppressedPowerNotices},{"theme",Appearance.Mode},{"effectiveTheme",Appearance.Dark?"dark":"light"},{"modules",Hw.Modules},{"mode",Hw.Value("get_workLoad_mode","mode")},{"ac",OriginalDetection.Charging(Hw)},{"batteryPercent",Hw.Value("register_battery_notify","battery_percentage")},{"beastEnabled",Hw.Value("get_workLoad_mode_decepticon_enable","enable")},{"allowedModes",OriginalDetection.AllowedModes(Hw)},
   {"aiSchedulingText",NativeModelText.Scheduling(Hw)},{"aiScheduling",Hw.Value("register_turbo_engine_changed","on_off")},{"aiSchedulingSupport",Hw.Value("get_turbo_engine_enable","enable")},{"aiBrightness",Hw.Value("get_aibrightness_state","state")},{"aiBrightnessSupport",Hw.Value("is_support_ai_brightness","enable")},
   {"lastReply",Hw.LastReply.ToString("o")},{"error",Hw.Error},{"nativeErrors",new Dictionary<string,string>(Hw.Errors)},{"lastAction",LastAction},{"actionError",LastActionError},{"startup",Program.AutoStart},{"isolatedData",Program.IsolatedData},{"windowCreated",Program.Window!=null},{"visible",Program.Window!=null&&Program.Window.IsVisible},{"uiEngine","WebView2 native scrolling"},{"browserCreated",Program.Window!=null&&Program.Window.BrowserCreated},{"browserSuspended",Program.Window!=null&&Program.Window.BrowserSuspended},
   {"batteryHealthStatus",Hw.Value("get_battery_health_status","status")},{"batteryOriginalInfo",Hw.Value("get_battery_original_info","mode")},{"healthRatio",OriginalDetection.CapacityRatio(Hw)},{"fanControlSupported",null},{"nativeDetection",OriginalDetection.Evidence(Hw)},{"aiBrightnessEffective",null},{"shortcuts",Program.Shortcuts==null?Hotkeys.InactiveState():Program.Shortcuts.State()},{"backend",Hw.NativeActive?"本机原厂组件":"Windows 电池信息"}};}

 }
 public static class Program {
  public static string Data {get;private set;}=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LocalPerformance-V2_Demo");
  static readonly string sid=WindowsIdentity.GetCurrent().User.Value; public static readonly string PipeName="LocalPerformance.V2_Demo."+sid;
  static readonly object logLock=new object(); public static MainWindow Window; public static Controller Control; static Forms.NotifyIcon tray; static Mutex instance; public static bool exiting;static bool diagnostics;public static Hotkeys Shortcuts;
  public static void Log(string s){try{lock(logLock){Directory.CreateDirectory(Data);string p=Path.Combine(Data,"application.log");if(File.Exists(p)&&new FileInfo(p).Length>2097152)File.Move(p,p+"."+DateTime.Now.Ticks);File.AppendAllText(p,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+s+Environment.NewLine);}}catch{}}
  public static bool IsolatedData {get;private set;}
  const string StartupName="LocalPerformance-V2_Demo";
  static string RunCommand{get{return "\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\" --background";}}
  public static bool AutoStart {get{if(IsolatedData)return false;using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return k!=null&&string.Equals(Convert.ToString(k.GetValue(StartupName)),RunCommand,StringComparison.OrdinalIgnoreCase);}}
  public static void SetAutoStart(bool on){
   if(IsolatedData)throw new InvalidOperationException("隔离测试不会更改开机启动设置。");
   if(on&&!NotebookGate.Inspect().Eligible)throw new InvalidOperationException(NotebookDecision.Unsupported);
   using(var k=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
    var old=Convert.ToString(k.GetValue(StartupName));
    if(!string.IsNullOrEmpty(old)&&!string.Equals(old,RunCommand,StringComparison.OrdinalIgnoreCase))throw new Exception("其他副本占用 V2 启动项，未修改。");
    if(on)k.SetValue(StartupName,RunCommand);else k.DeleteValue(StartupName,false);
   }
  }
  [STAThread] public static int Main(string[] args){
   if(args.Length==1&&args[0]=="--check-notebook")return NotebookGate.Inspect().Eligible?0:NotebookDecision.Refused;
   if(args.Length==1&&args[0]=="--check-webview")return CandidateRuntime.HasWebView()?0:51;
   IsolatedData=args.Contains("--isolated-data");
   if(IsolatedData&&(args.Contains("--startup-on")||args.Contains("--startup-off")))return 2;
   if(IsolatedData)Data=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-data");
   if(args.Any(x=>x=="--dependency-report"||x=="--deployment-review")){
    if(args.Length!=2||!(args[0]=="--dependency-report"||args[0]=="--deployment-review"))return 3;
    return DeploymentReview.Save(args[1],args[0]=="--deployment-review");
   }
   bool cycleOnStart=args.Contains("--cycle-mode");if(cycleOnStart&&!LocalChoice.Selected)return 2;if(cycleOnStart){try{using(var probe=Mutex.OpenExisting(@"Local\LocalPerformance.V2_Demo."+sid)){}string reply=Client("{\"op\":\"cycle-mode\"}");return reply.Contains("\"ok\":true")?0:2;}catch{args=args.Concat(new[]{"--background"}).ToArray();}}
   if(args.Length>0&&args[0]=="--startup-on"){SetAutoStart(true);return 0;}
   if(args.Length>0&&args[0]=="--startup-off"){SetAutoStart(false);return 0;}
   if(args.Length>0&&(args[0]=="--status"||args[0]=="--rpc"||args[0]=="--quit")){
    try{string request=args[0]=="--status"?"{\"op\":\"status\"}":args[0]=="--quit"?"{\"op\":\"quit\"}":args[1];string response=Client(request);Console.WriteLine(response);if(args.Length>2)File.WriteAllText(args[2],response,Encoding.UTF8);return response.Contains("\"ok\":false")?2:0;}catch(Exception ex){Console.WriteLine(ex.Message);return 3;}
   }
   bool created;instance=new Mutex(true,@"Local\LocalPerformance.V2_Demo."+sid,out created);if(!created){if(!args.Contains("--background"))try{Client("{\"op\":\"show\"}");}catch{}return 0;}
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   app.DispatcherUnhandledException+=(s,e)=>{Log("ui "+e.Exception);e.Handled=true;if(Window!=null)Window.ShowMessage(e.Exception.Message,true);};
   AppDomain.CurrentDomain.UnhandledException+=(s,e)=>Log("fatal "+e.ExceptionObject);
   var hardware=new Hardware(app.Dispatcher);Control=new Controller(hardware);
   diagnostics=IsolatedData&&args.Contains("--ui-check");
   if(args.Contains("--ui-check")&&!IsolatedData){instance.ReleaseMutex();return 2;}
   LocalRequested=LocalChoice.Selected;
   SetupTray();Task.Run(()=>Server());
   app.Startup+=async(s,e)=>{
    if(diagnostics||!args.Contains("--background"))EnsureWindow();
    if(args.Contains("--ui-check")){Window.ShowActivated=false;Window.ShowInTaskbar=false;Window.WindowStartupLocation=WindowStartupLocation.Manual;Window.Left=-16000;Window.Top=-16000;Window.Show();}else if(!args.Contains("--background"))Window.Show();
    if(LocalRequested){
     try{await ConnectLocal(false);if(cycleOnStart&&hardware.CoreReady)await Window.CycleModeFromShortcut("命令");}
     catch(Exception ex){Log("本机组件未启用："+ex.GetType().Name);}
    }else if(Window!=null)Window.UpdateState();
   };
   app.Exit+=(s,e)=>{SaveState();if(Shortcuts!=null)Shortcuts.Dispose();if(Window!=null)Window.StopMonitoring();exiting=true;tray.Visible=false;tray.Dispose();hardware.Dispose();instance.ReleaseMutex();};
   app.Run();
   if(relaunch){
    string opts=diagnostics?"--isolated-data --ui-check":IsolatedData?"--isolated-data":"";
    using(var process=Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location,opts){
      WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory,UseShellExecute=false})){}
   }
   return 0;
  }
  static bool relaunch;
  public static bool LocalRequested{get;private set;}
  public static bool Connecting{get;private set;}
  internal static async Task ConnectLocal(bool fromChoice){
   if(Connecting||Control.Hw.NativeActive||(!fromChoice&&!LocalChoice.Selected))return;
   Connecting=true;Window?.UpdateState();bool entered=false;
   try{
    var environment=await Task.Run(()=>LocalEnvironment.Verify());
    if(exiting)return;
    if(fromChoice){LocalChoice.Set(true);LocalRequested=true;}
    entered=true;
    await Control.Hw.StartLocal(environment);
    if(exiting)return;
    EnsureWindow().StartMonitoring();
    Shortcuts=new Hotkeys(Window);Shortcuts.Start();
    Window.UpdateState();
   }catch(Exception ex){
    if(Shortcuts!=null){Shortcuts.Dispose();Shortcuts=null;}
    if(entered)Control.Hw.Deactivate();
    Control.Hw.Error=ex.Message;
    if(fromChoice&&entered){LocalChoice.Set(false);LocalRequested=false;}
    throw;
   }finally{Connecting=false;if(Window!=null)Window.SourceChanged();}
  }
  public static async Task SelectLocal(bool enabled){
   if(Connecting)return;
   if(enabled){
    if(Control.Hw.NeedsRestart){
     await Task.Run(()=>LocalEnvironment.Verify());
     LocalChoice.Set(true);relaunch=true;Quit();return;
    }
    await ConnectLocal(true);return;
   }
   LocalChoice.Set(false);LocalRequested=false;
   if(Control.Hw.NeedsRestart||Control.Hw.NativeActive){
    relaunch=true;Quit();
   }else{Control.Hw.Error="";Window?.SourceChanged();}
  }
  static MainWindow EnsureWindow(){
   Application.Current.Dispatcher.VerifyAccess();
   if(Window==null)Window=new MainWindow();
   return Window;
  }
  static void SetupTray(){
   tray=new Forms.NotifyIcon{Text="本地性能调度 · "+ReleaseIdentity.Display,Icon=MakeIcon(),Visible=true};
   tray.MouseUp+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)Toggle();else if(e.Button==Forms.MouseButtons.Right)Application.Current.Dispatcher.BeginInvoke(new Action(()=>EnsureWindow().OpenTrayMenu()));};
  }
  public static void Toggle(){Application.Current.Dispatcher.BeginInvoke(new Action(()=>{if(Window!=null&&Window.IsVisible)Window.Hide();else Show();}));}
  public static void SaveState(){try{if(Control==null||!Control.Hw.CoreReady||Control.LastOutcome!=StateOutcome.DirectedAndReadBack)return;Directory.CreateDirectory(Data);string dest=Path.Combine(Data,"last-confirmed-state.json"),temp=dest+".tmp";File.WriteAllText(temp,Json.Write(Control.Status()),new UTF8Encoding(false));if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);}catch(Exception ex){Log("save "+ex.Message);}}
  public static System.Drawing.Icon MakeIcon(){string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"App.ico");if(File.Exists(file))return new System.Drawing.Icon(file);return MakeFallbackIcon();}
  static System.Drawing.Icon MakeFallbackIcon(){using(var b=new System.Drawing.Bitmap(64,64))using(var g=System.Drawing.Graphics.FromImage(b)){g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.Clear(System.Drawing.Color.Transparent);using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.Rectangle(0,0,64,64),System.Drawing.Color.FromArgb(80,120,255),System.Drawing.Color.FromArgb(112,210,151),45)){g.FillEllipse(brush,2,2,60,60);}using(var p=new System.Drawing.Pen(System.Drawing.Color.White,5)){g.DrawArc(p,15,17,34,34,180,180);g.DrawLine(p,32,35,43,24);g.DrawEllipse(p,29,32,6,6);}return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(b.GetHicon()).Clone();}}
  public static void Show(){Application.Current.Dispatcher.BeginInvoke(new Action(()=>{EnsureWindow().Show();Window.WindowState=WindowState.Normal;if(!diagnostics)Window.Activate();}));}
  public static void Quit(){Application.Current.Dispatcher.BeginInvoke(new Action(()=>{SaveState();exiting=true;Application.Current.Shutdown();}));}
  static string Client(string request){using(var p=new NamedPipeClientStream(".",PipeName,PipeDirection.InOut)){p.Connect(8000);using(var w=new StreamWriter(p,new UTF8Encoding(false),1024,true)){w.AutoFlush=true;w.WriteLine(request);using(var r=new StreamReader(p,Encoding.UTF8,false,1024,true))return r.ReadLine();}}}
  static async Task Server(){
   while(!exiting){
    try{
     var security=new PipeSecurity();security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
     using(var pipe=new NamedPipeServerStream(PipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,security)){
      await pipe.WaitForConnectionAsync();using(var reader=new StreamReader(pipe,Encoding.UTF8,false,1024,true))using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),1024,true)){writer.AutoFlush=true;string line=await reader.ReadLineAsync();if(line==null||line.Length>4096)continue;string response;
       try{var q=Json.Read(line);string op=Convert.ToString(q["op"]);
        if(!diagnostics&&!new[]{"show","toggle","quit","status","refresh","cycle-mode"}.Contains(op))throw new Exception("此命令仅用于验收模式，日常操作请使用应用界面。");
        if(!Control.Hw.NativeActive&&new[]{"cycle-mode","refresh","power-notice-check","ui-bridge-check"}.Contains(op))throw new Exception(ReleaseIdentity.Display+" 原生后端未启动。");
        if(op=="cycle-mode"){bool changed=await Application.Current.Dispatcher.InvokeAsync(()=>Window.CycleModeFromShortcut("命令")).Task.Unwrap();response=Json.Write(new{ok=changed,state=Control.Status()});}
        else if(op=="power-notice-check"){int result=await Application.Current.Dispatcher.InvokeAsync(()=>Hardware.BridgeCheckPowerNoticePolicy());response=Json.Write(new{ok=result==1});}
        else if(op=="show"){Show();response=Json.Write(new{ok=true});}
        else if(op=="toggle"){Toggle();response=Json.Write(new{ok=true});}
        else if(op=="fan"){await Application.Current.Dispatcher.InvokeAsync(()=>{Window.ShowFan();});response=Json.Write(new{ok=true});}
        else if(op=="tray-preview"){await Application.Current.Dispatcher.InvokeAsync(()=>Window.OpenTrayMenu());response=Json.Write(new{ok=true});}
        else if(op=="quit"){response=Json.Write(new{ok=true});await writer.WriteLineAsync(response);Quit();continue;}
        else if(op=="small-layout-check"){string report=await Application.Current.Dispatcher.InvokeAsync(()=>Window.CheckSmallLayout()).Task.Unwrap();response=Json.Write(new{ok=true,surfaces=Json.Read(report)});}
        else if(op=="theme-surfaces"){string report=await Application.Current.Dispatcher.InvokeAsync(()=>Window.ThemeSurfaces()).Task.Unwrap();response=Json.Write(new{ok=true,surfaces=Json.Read(report)});}
        else if(op=="shortcut-surface"){string report=await Application.Current.Dispatcher.InvokeAsync(()=>Window.ShortcutSurface()).Task.Unwrap();response=Json.Write(new{ok=true,surface=Json.Read(report)});}
        else if(op=="theme-choice-check"){bool result=await Application.Current.Dispatcher.InvokeAsync(()=>Window.CheckThemeChoice(Json.Int(q,"value"))).Task.Unwrap();response=Json.Write(new{ok=result,state=Control.Status()});}
        else if(op=="shell-diagnostics"){var result=await Application.Current.Dispatcher.InvokeAsync(()=>Window.ShellDiagnostics());response=Json.Write(new{ok=true,shell=result});}
        else if(op=="shell-snapshot"){string dest=Path.Combine(Data,"shell-preview.png");await Application.Current.Dispatcher.InvokeAsync(()=>Window.RenderShell(dest));response=Json.Write(new{ok=true,path=dest});}
        else if(op=="component-review-snapshot"&&IsolatedData){string dest=Path.Combine(Data,"component-preview.png");var view=await Application.Current.Dispatcher.InvokeAsync(()=>Window.CaptureComponentReview(dest)).Task.Unwrap();response=Json.Write(new{ok=true,path=dest,view=view});}
        else if(op=="theme"){await Application.Current.Dispatcher.InvokeAsync(()=>Appearance.Set(Json.Int(q,"value")));response=Json.Write(new{ok=true,state=Control.Status()});}
        else if(op=="status")response=await Application.Current.Dispatcher.InvokeAsync(()=>Json.Write(new{ok=true,state=Control.Status()}));
        else if(op=="refresh"){await Control.Hw.Refresh();response=Json.Write(new{ok=Control.Hw.CoreReady,state=Control.Status()});}
        else if(op=="close-check"){await Application.Current.Dispatcher.InvokeAsync(()=>Window.Close());response=Json.Write(new{ok=true,state=Control.Status()});}
        else if(op=="menu-snapshot"){string dest=Path.Combine(Data,"tray-preview.png");await Application.Current.Dispatcher.InvokeAsync(()=>Window.RenderTray(dest));response=Json.Write(new{ok=true,path=dest});}
        else if(op=="browser-diagnostics"){string report=await Application.Current.Dispatcher.InvokeAsync(()=>Window.BrowserDiagnostics()).Task.Unwrap();response=Json.Write(new{ok=true,diagnostics=Json.Read(report)});}
        else if(op=="scroll-check"){string report=await Application.Current.Dispatcher.InvokeAsync(()=>Window.ScrollCheck()).Task.Unwrap();response=Json.Write(new{ok=true,scroll=Json.Read(report)});}
        else if(op=="ui-bridge-check"){bool passed=await Application.Current.Dispatcher.InvokeAsync(()=>Window.BridgeCheck()).Task.Unwrap();response=Json.Write(new{ok=passed,state=Control.Status()});}
        else if(op=="control-check"){if(!Control.Hw.NativeActive&&!new[]{"insert-hotkey","local-components"}.Contains(Convert.ToString(q["action"])))throw new Exception("设备未就绪。");bool passed=await Application.Current.Dispatcher.InvokeAsync(()=>Window.ControlCheck(Convert.ToString(q["action"]),Json.Int(q,"value"))).Task.Unwrap();response=Json.Write(new{ok=passed,state=Control.Status()});}
        else if(op=="snapshot"){string dest=Path.Combine(Data,"acceptance.png");await Application.Current.Dispatcher.InvokeAsync(()=>Window.Capture(dest)).Task.Unwrap();response=Json.Write(new{ok=true,path=dest});}
        else throw new Exception("未知命令");
       }catch(Exception ex){response=Json.Write(new{ok=false,error=ex.Message});}
       await writer.WriteLineAsync(response);
      }
     }
    }catch(Exception ex){Log("ipc "+ex.Message);await Task.Delay(1000);}
   }
  }
 }
}
