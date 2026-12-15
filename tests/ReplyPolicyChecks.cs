using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Threading;
using LocalPerformance;
using Map=System.Collections.Generic.Dictionary<string,object>;
class ReplyPolicyChecks {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 static Hardware hw;
 static List<string> passed=new List<string>();
 static void Check(bool condition,string name){if(!condition)throw new Exception(name);passed.Add(name);}
 static void Receive(string method,string raw,long id){
  typeof(Hardware).GetMethod("Receive",Hidden).Invoke(hw,new object[]{method,raw,id});
 }
 static Task<Map> Pending(string method,long id){
  var field=typeof(Hardware).GetField("current",Hidden);
  var value=Activator.CreateInstance(field.FieldType,new object[]{method,id,typeof(Hardware).GetField("powerRevision",Hidden).GetValue(hw)});
  field.SetValue(hw,value);
  return ((TaskCompletionSource<Map>)field.FieldType.GetField("Completion").GetValue(value)).Task;
 }
 [STAThread]static void Main(){
  hw=new Hardware(Dispatcher.CurrentDispatcher);
  const string mode="get_workLoad_mode",power="register_battery_notify",rated="get_workLoad_mode_decepticon_enable",turbo="register_turbo_engine_changed";
  const string ok="{\"code\":0,\"data\":{\"mode\":10}}",bad="{\"code\":100}";
  Check(!hw.NativeActive&&!hw.CoreReady&&!CandidateRuntime.DeploymentValidated,"blocked deployment");
  Check(hw.Query(mode).IsFaulted&&hw.Refresh().IsFaulted,"blocked query and refresh");
  Check(new Controller(hw).Change("mode",3).IsFaulted,"blocked write");
  Check(!System.Diagnostics.Process.GetCurrentProcess().Modules.Cast<System.Diagnostics.ProcessModule>().Any(m=>m.ModuleName=="NativeBridge.dll"||m.ModuleName=="SvrCModule.dll"),"no bridge loaded");
  var first=Pending(mode,101);
  Receive(mode,ok,102);Check(!first.IsCompleted&&!hw.Has(mode),"foreign success ignored");
  Receive(mode,bad,202);Check(!first.IsCompleted&&!hw.Errors.ContainsKey(mode),"foreign failure ignored");
  Receive("unrelated",ok,101);Check(!first.IsCompleted&&!hw.Has("unrelated"),"wrong method ignored");
  Receive(mode,ok,101);Check(first.IsCompleted&&first.Result!=null&&hw.Value(mode,"mode")==10,"matching reply");
  Receive(mode,bad,101);Check(hw.Value(mode,"mode")==10,"duplicate rejected");
  var next=Pending(mode,102);Receive(mode,ok,101);Check(!next.IsCompleted,"late reply ignored");
  Receive(mode,bad,102);Check(next.IsFaulted&&!hw.Has(mode)&&hw.Value(mode,"mode")==-1,"error invalidates mode");
  Receive("register_workLoad_mode_change",ok,0);Check(hw.Value(mode,"mode")==10&&!hw.Errors.ContainsKey(mode),"external mode change");
  var malformed=Pending(mode,103);Receive(mode,"{}",103);Check(malformed.IsFaulted&&!hw.Has(mode),"missing data rejected");
  var parse=Pending(mode,104);Receive(mode,"{malformed",104);Check(parse.IsFaulted,"invalid JSON rejected");
  Check(Json.Int(new Map{{"x",null}},"x")==-1&&Json.Int(new Map{{"x","bad"}},"x")==-1,"null and invalid integer remain unknown");
  hw.Latest[mode]=new Map{{"mode",3}};hw.Errors[mode]="timeout";
  Check(!hw.Has(mode)&&hw.Value(mode,"mode")==-1&&!OriginalDetection.Evidence(hw).ContainsKey(mode),"errored cache suppressed");
  hw.Latest["get_home_info"]=new Map{{"pc_model","TM2409"}};hw.Errors["get_home_info"]="timeout";
  Check(OriginalDetection.Model(hw)=="","errored model suppressed");hw.Errors.Clear();
  Receive(power,"{\"data\":{\"if_battery\":0}}",0);
  Check(OriginalDetection.AllowedModes(hw).Length==0,"AC missing rating fails closed");
  var old=Pending(rated,108);Receive(power,"{\"data\":{\"if_battery\":1}}",0);
  Receive(rated,"{\"data\":{\"enable\":1}}",108);
  Check(old.IsFaulted&&hw.Value(rated,"enable")==-1,"rating invalidated by unplug during request");
  Check(OriginalDetection.AllowedModes(hw).SequenceEqual(new[]{11,10,2}),"DC group after unplug");
  Receive(power,"{\"data\":{\"if_battery\":0}}",0);
  Check(!hw.Has(rated)&&OriginalDetection.AllowedModes(hw).Length==0,"reconnect requires new rating");
  var ac=Pending(rated,109);Receive(rated,"{\"data\":{\"enable\":0}}",109);
  Check(ac.IsCompleted&&OriginalDetection.AllowedModes(hw).SequenceEqual(new[]{11,10,2}),"under-rated AC group");
  Receive(turbo,"{\"data\":{\"on_off\":1}}",0);long seq=hw.TurboRevision;
  Receive(turbo,"{\"data\":{\"on_off\":1}}",0);Check(seq>0&&hw.TurboRevision>seq,"turbo confirmation revision advances");
  hw.Latest["get_battery_info"]=new Map{{"items",new object[]{new Map{{"design_capacity",100},{"full_charged_capacity",93}}}}};
  hw.Errors["get_battery_info"]="timeout";Check(OriginalDetection.CapacityRatio(hw)==""&&!OriginalDetection.Evidence(hw).ContainsKey("get_battery_info"),"invalidated capacity hidden");
  var pending=Pending(mode,111);hw.InvalidateAfterResume();Receive(mode,ok,111);
  Check(pending.IsFaulted&&hw.Latest.Count==0&&hw.Errors.Count==0,"resume clears outstanding request and cache");
  Check(!hw.CoreReady&&OriginalDetection.Charging(hw)==null&&OriginalDetection.AllowedModes(hw).Length==0,"unknown after resume");
  Console.WriteLine(Json.Write(new{scope="Synthetic callbacks only. No native invocation.",checks=passed.Count,assertions=passed,passed=true}));
 }
}
