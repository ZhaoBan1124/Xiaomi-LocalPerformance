using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Runtime.InteropServices;
using Map=System.Collections.Generic.Dictionary<string,object>;
using Forms=System.Windows.Forms;

namespace LocalPerformance {
 public enum StateOutcome { Unconfirmed, AlreadyInState, ObservedOnly, DirectedAndReadBack }
 public static class StateEvidence {
  // The default-ID channel is never an ACK. Evaluate the state independently,
  // using two post-dispatch reads and the relevant notification if available.
  public static StateOutcome Evaluate(bool sent,bool resultOk,bool directed,int before,int target,
        int first,int second,bool notificationNeeded,bool noticeMatched,bool unchangedSession,bool unambiguous){
   if(!unchangedSession||!unambiguous||before<0||target<0)return StateOutcome.Unconfirmed;
   if(!sent)return before==target?StateOutcome.AlreadyInState:StateOutcome.Unconfirmed;
   if(!resultOk||before==target||first!=target||second!=target||(notificationNeeded&&!noticeMatched))
     return StateOutcome.Unconfirmed;
   return directed?StateOutcome.DirectedAndReadBack:StateOutcome.ObservedOnly;
  }
 }
 public sealed partial class Hardware {
  LocalEnvironment verified;
  bool closing;
  internal bool NeedsRestart{get{return bridgeAttempted||closing;}}
  public bool LocalActive{get{return !closing&&verified!=null&&Modules==5&&UiResourcesReady;}}
  public long Session{get{return Interlocked.Read(ref sessionRevision);}}
  public long SupplyRevision{get{return Interlocked.Read(ref powerRevision);}}
  public long ModeNoticeRevision{get{return Interlocked.Read(ref modeNotices);}}
  long modeNotices;
  public StateOutcome Outcome{get;private set;}
  public bool DirectReceipt{get;private set;}
  public string SourceNote{get;private set;}
  public int VerifiedFiles {get{return verified==null?0:verified.Files;}}
  public int VerifiedPublishers {get{return verified==null?0:verified.Signatures;}}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
  static extern IntPtr LoadLibraryExW(string path,IntPtr file,uint flags);
  static bool? Online(){
   try{var status=Forms.SystemInformation.PowerStatus.PowerLineStatus;
    return status==Forms.PowerLineStatus.Online?true:status==Forms.PowerLineStatus.Offline?(bool?)false:null;
   }catch{return null;}
  }
  internal bool SupplyAgrees(){
   var ac=Online();return ac.HasValue&&ac==OriginalDetection.Charging(this);
  }
  internal async Task StartLocal(LocalEnvironment environment){
   if(environment==null||!LocalChoice.Selected||bridgeAttempted||closing)throw new InvalidOperationException("请先选择并验证本机原厂组件。");
   await Task.Run(()=>environment.Check(true));
   VendorPath=environment.PC;
   LocalEnvironment.VerifyAppFiles();
   if(LoadLibraryExW(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"NativeBridge.dll"),IntPtr.Zero,0x900)==IntPtr.Zero)
     throw new InvalidOperationException("未能加载已核验的应用桥接。");
   bridgeAttempted=true;
   Modules=BridgeStart(VendorPath,callback,Program.Data);
   if(Modules!=5||!UiResourcesReady)throw new InvalidOperationException("原厂模块或提示资源未就绪。");
   verified=environment;coreError="";
   SourceNote="本机原厂组件";
   await Refresh();
   if(!CoreReady)throw new InvalidOperationException("本机状态尚未完整读回。"+Error);
  }
  public void Deactivate(){
   closing=true;verified=null;InvalidateAfterResume();
   if(bridgeAttempted){
    try{BridgeStop();}catch(Exception ex){Program.Log("stop "+ex.GetType().Name);}
    finally{bridgeAttempted=false;GC.KeepAlive(callback);}
   }
   VendorPath=null;Modules=0;UiResourcesReady=false;Outcome=StateOutcome.Unconfirmed;DirectReceipt=false;
  }
  internal sealed class Signal {
   public readonly bool Directed;public readonly Map Data;
   public Signal(bool direct,Map data){Directed=direct;Data=data;}
  }
  static bool ValidScalar(Map d,string key,int min,int max){
   object v;if(!d.TryGetValue(key,out v)||(!(v is int)&&!(v is long)&&!(v is bool)))return false;
   long n=Convert.ToInt64(v,CultureInfo.InvariantCulture);return n>=min&&n<=max;
  }
  internal static void ValidateReading(string method,Map data){
   bool valid=false;
   switch(method){
    case "get_home_info":valid=data.ContainsKey("pc_model")&&Equals(data["pc_model"],"TM2409");break;
    case "get_workLoad_mode":case "register_workLoad_mode_change":
     valid=ValidScalar(data,"mode",0,11)&&new[]{0,1,2,3,10,11}.Contains(Json.Int(data,"mode"));break;
    case "get_workLoad_mode_decepticon_enable":case "get_turbo_engine_enable":case "is_support_ai_brightness":
     valid=ValidScalar(data,"enable",0,1);break;
    case "get_aibrightness_state":valid=ValidScalar(data,"state",0,1);break;
    case "register_turbo_engine_changed":valid=ValidScalar(data,"on_off",0,1);break;
    case "get_first_set_powersave":case "is_support_longbatterylife_and_intelligent":case "register_close_powersave":
     valid=ValidScalar(data,"result",0,1);break;
    case "register_battery_notify":
     valid=ValidScalar(data,"if_battery",0,1)&&(!data.ContainsKey("battery_percentage")||ValidScalar(data,"battery_percentage",0,100));break;
    case "get_battery_health_status":valid=ValidScalar(data,"status",0,3);break;
    case "get_battery_original_info":valid=ValidScalar(data,"mode",0,1);break;
    case "get_battery_info":valid=data.ContainsKey("items")&&data["items"] is object[]&&((object[])data["items"]).Length>0;break;
    case "register_intelligent_acceleration_status":valid=data.Count>0;break;
    default:valid=OemCallbackRouter.IsWrite(method)&&ValidScalar(data,"result",0,1);break;
   }
   if(!valid)throw new InvalidDataException("原厂状态数据不完整："+method);
  }
  static Map DecodePacket(string name,string raw,bool requireCode){
   var envelope=Json.Read(raw);object code;
   if(envelope==null)throw new InvalidDataException("原厂应答为空。");
   if(!envelope.TryGetValue("code",out code)){
    if(requireCode)throw new InvalidDataException("原厂应答缺少状态码。");
   }else if((!(code is int)&&!(code is long))||Convert.ToInt64(code)!=0)throw new InvalidDataException("原厂组件返回错误："+name);
   object data;
   if(!envelope.TryGetValue("data",out data)||data==null)throw new InvalidDataException("原厂应答缺少数据。");
   var d=data as Map;
   if(d==null){
    var list=data as System.Collections.IList;
    if(list==null||name!="get_battery_info")throw new InvalidDataException("原厂应答格式错误。");
    var items=list.Cast<object>().ToArray();
    // Preserve only the capacity fields. Never pass pack IDs into renderer or snapshots.
    d=new Map{{"items",items.OfType<Map>().Select(x=>x.Where(p=>p.Key=="design_capacity"||p.Key=="full_charged_capacity").ToDictionary(p=>p.Key,p=>p.Value)).Cast<object>().ToArray()}};
   }
   ValidateReading(name,d);
   if(name=="get_home_info")return new Map{{"pc_model",d["pc_model"]}};
   return d;
  }
  // Completion is deliberately reserved for a directed native reply. Signals
  // carry the original default ID semantics, including on the write path.
  void RoutedObservation(Pending request,OemRoute route,string name,string raw,bool failure){
   if(request==null||!request.WindowOpen||name!=request.Method||!request.Listen||
      !route.Destinations.Contains(request.Id)||!LocalActive)return;
   if(SupersededRead(request)){request.Signal.TrySetException(new Superseded());return;}
   try{
    if(failure)throw new InvalidOperationException("收到无法归属的原厂错误，操作未确认。");
    var data=DecodePacket(name,raw,true);
    if(OemCallbackRouter.IsWrite(name)&&Json.Int(data,"result")!=1)
     throw new InvalidOperationException("原厂未接受设置。");
    request.Signal.TrySetResult(data);
   }catch(Exception ex){request.Signal.TrySetException(ex);}
  }
  // A read observation is a separate outcome. It cannot make Completion succeed.
  async Task<Signal> Transfer(string name,object args,int timeout,long? modeStamp,int target,bool writing){
   RequireActive();if(writing?!OemCallbackRouter.IsWrite(name):!OemCallbackRouter.IsRead(name))throw new ArgumentException("不支持的操作。");
   long session=Session;long power=SupplyRevision;
   await serial.WaitAsync();
   Pending request=null;
   try{
    if(writing){
     var lease=verified;
     if(lease==null||!CoreReady||!SupplyAgrees())throw new Superseded();
     await Task.Run(()=>lease.Check(true));
    }
    lock(replies){
     if(session!=Session||power!=SupplyRevision||!LocalActive||modeStamp.HasValue&&!ModeStillAllowed(modeStamp.Value,target))throw new Superseded();
     request=BeginRequest(name,Interlocked.Increment(ref sequence));request.Listen=true;
    }
    string json=Json.Write(new Map{{"method",name},{"params",args}});
    var bytes=Encoding.UTF8.GetBytes(json+"\0");
    var dispatched=await dispatcher.InvokeAsync(()=>{
     lock(replies){
      if(!LocalActive||current!=request||SupersededRead(request)||session!=Session||power!=SupplyRevision||
            writing&&(!SupplyAgrees()||!LocalChoice.Selected)||modeStamp.HasValue&&!ModeStillAllowed(modeStamp.Value,target))throw new Superseded();
      request.WindowOpen=true;
     }
     return BridgeSend(bytes,request.Id);
    });
    if(dispatched!=1)throw new InvalidOperationException("原厂组件未接受请求："+name);
    var exact=request.Completion.Task;
    var notice=request.Signal.Task;
    using(var delay=new CancellationTokenSource()){
     var expired=Task.Delay(timeout,delay.Token);
     var completed=await Task.WhenAny(exact,notice,expired);
     if(completed==expired)throw new TimeoutException("设备状态未在限时内返回："+name);
     delay.Cancel();
    }
    lock(replies){
     if(!LocalActive||Session!=session||power!=SupplyRevision)throw new Superseded();
     if(exact.IsCompleted)return new Signal(true,exact.GetAwaiter().GetResult());
     if(SupersededRead(request))throw new Superseded();
     var data=notice.GetAwaiter().GetResult();
     if(!writing){
      // This is a fresh, allowlisted observation. Never reconcile a pending write here.
      if((name=="get_workLoad_mode"&&Value(name,"mode")!=Json.Int(data,"mode"))||
         (name=="get_workLoad_mode_decepticon_enable"&&Value(name,"enable")!=Json.Int(data,"enable")))
         Interlocked.Increment(ref modeRevision);
      Latest[name]=data;string ignored;Errors.TryRemove(name,out ignored);LastReply=DateTime.Now;
     }
     return new Signal(false,data);
    }
   }catch(Exception ex){
    lock(replies){
     if(request!=null&&!(ex is Superseded)&&!SupersededRead(request)&&!writing)Fail(name,ex.Message);
    }
    throw;
   }finally{
    lock(replies){if(current==request)current=null;if(request!=null){request.WindowOpen=false;routes.Cancel(request.Id);}}
    serial.Release();
   }
  }
  public async Task<Map> Query(string method,object args=null,int timeout=5000){
   if(!OemCallbackRouter.IsRead(method)||args!=null)throw new InvalidOperationException("仅允许固定只读查询。");
   return (await Transfer(method,null,timeout,null,-1,false)).Data;
  }
  async Task<int> CurrentValue(string name){
   if(name=="set_workLoad_mode")return Json.Int(await Query("get_workLoad_mode"),"mode");
   if(name=="set_aibrightness")return Json.Int(await Query("get_aibrightness_state"),"state");
   if(name!="set_turbo_engine")throw new InvalidOperationException("未知操作。");
   long prior=TurboRevision;
   var support=await Query("get_turbo_engine_enable");
   if(Json.Int(support,"enable")!=1)throw new InvalidOperationException("当前机型不支持 AI 智能调度。");
   for(int i=0;i<70&&prior==TurboRevision;i++)await Task.Delay(30);
   if(prior==TurboRevision)throw new InvalidOperationException("原厂调度状态未刷新。");
   return Value("register_turbo_engine_changed","on_off");
  }
  internal async Task<StateOutcome> Apply(string method,int target,object args,long? expectedModeRevision=null){
   RequireActive();
   if(!OemCallbackRouter.IsWrite(method))throw new ArgumentException("不支持的指令。");
   bool mode=method=="set_workLoad_mode",scheduler=method=="set_turbo_engine";
   if(mode?(!expectedModeRevision.HasValue||!OriginalDetection.AllowedModes(this).Contains(target)):(target!=0&&target!=1))throw new InvalidOperationException("不支持的设备设置。");
   await refreshSerial.WaitAsync();
   Outcome=StateOutcome.Unconfirmed;DirectReceipt=false;
   try{
    long session=Session,power=SupplyRevision;
    int before=await CurrentValue(method);
    if(before<0||!CoreReady||Session!=session||power!=SupplyRevision||!SupplyAgrees())throw new Superseded();
    if(before==target)return Outcome=StateOutcome.AlreadyInState;
    if(mode){
     if(expectedModeRevision!=ModeRevision)throw new Superseded();
     if(OriginalDetection.Charging(this)==true){
      await Query("get_workLoad_mode_decepticon_enable");
      if(!ModeStillAllowed(expectedModeRevision.Value,target))throw new Superseded();
     }
     if(!ModeStillAllowed(expectedModeRevision.Value,target))throw new Superseded();
    }
    long notification=mode?ModeNoticeRevision:TurboRevision;
    var signal=await Transfer(method,args,5000,expectedModeRevision,target,true);
    DirectReceipt=signal.Directed;
    bool accepts=Json.Int(signal.Data,"result")==1;
    if(!accepts)throw new InvalidOperationException("原厂组件拒绝了设置。");
    bool observed=!(mode||scheduler);
    for(int i=0;i<85&&!observed;i++){
     if(session!=Session||power!=SupplyRevision||!LocalActive)throw new Superseded();
     observed=mode?ModeNoticeRevision>notification&&Value("register_workLoad_mode_change","mode")==target:
           TurboRevision>notification&&Value("register_turbo_engine_changed","on_off")==target;
     if(!observed)await Task.Delay(25);
    }
    if(!observed)throw new InvalidOperationException("尚未收到对应的原厂状态变化。");
    await Task.Delay(120);
    int first=await CurrentValue(method);
    if(first!=target)throw new InvalidOperationException("设置后首次读回与所选值不同。");
    await Task.Delay(240);
    int second=await CurrentValue(method);
    bool stable=LocalActive&&Session==session&&SupplyRevision==power&&SupplyAgrees()&&CoreReady;
    bool consistent=mode?Value("get_workLoad_mode","mode")==target&&OriginalDetection.AllowedModes(this).Contains(target):
       scheduler?Value("register_turbo_engine_changed","on_off")==target:Value("get_aibrightness_state","state")==target;
    Outcome=StateEvidence.Evaluate(true,accepts,signal.Directed,before,target,first,second,mode||scheduler,observed,stable,consistent);
    if(Outcome==StateOutcome.Unconfirmed)throw new InvalidOperationException("原厂状态未稳定，操作未确认。");
    return Outcome;
   }finally{refreshSerial.Release();}
  }
 }
}
