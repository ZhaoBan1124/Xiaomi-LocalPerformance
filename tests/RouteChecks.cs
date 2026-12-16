using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Threading;
using LocalPerformance;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal static class RouteChecks {
 const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
 const string Query="get_workLoad_mode",Notice="register_workLoad_mode_change",Write="set_charging_protect";
 const string Mode="{\"code\":0,\"data\":{\"mode\":10}}",Done="{\"code\":0,\"data\":{\"result\":1}}";
 static List<string> log=new List<string>();
 static void Check(bool condition,string label){if(!condition)throw new Exception(label);log.Add(label);}
 static bool Throws(Action f){try{f();}catch(ArgumentException){return true;}catch(InvalidOperationException){return true;}return false;}
 static Hardware hw;
 static void Receive(string method,string json,long id){
  typeof(Hardware).GetMethod("Receive",Hidden).Invoke(hw,new object[]{method,json,id});
 }
 static Task<Map> Begin(string method,long id){
  var p=typeof(Hardware).GetMethod("BeginRequest",Hidden).Invoke(hw,new object[]{method,id});
  return ((TaskCompletionSource<Map>)p.GetType().GetField("Completion").GetValue(p)).Task;
 }
 static void Test(){
  var router=new OemCallbackRouter();
  Check(router.Resolve(Query,-1,false).Delivery==OemDelivery.Foreign,"no implicit listener");
  Check(Throws(()=>router.Register(Write,1,true)),"persistent writes refused");
  Check(Throws(()=>router.Register(Query,1,true)),"mixed lifetimes refused");
  Check(Throws(()=>router.Register(Notice,1,false)),"notification contract");
  Check(Throws(()=>router.Register("set_unrecognized",1,false)),"unknown method");
  Check(Throws(()=>router.Register(Query,-1,false)),"reserved sentinel");
  router.Register(Query,0,false);router.Register(Query,4294967301,false);
  Check(Throws(()=>router.Register(Write,0,false)),"no duplicate listener ID");
  var route=router.Resolve(Query,-1,false);
  Check(route.Destinations.SequenceEqual(new long[]{0,4294967301})&&!route.Directed&&route.NativeId==-1,"OEM fanout keeps 64-bit logical IDs");
  Check(router.Resolve(Query,-1,false).Delivery==OemDelivery.Foreign,"one-shot list consumed");
  Check(!router.Resolve(Query,5,false).Directed,"no truncation to 32 bits");
  Check(router.Resolve(Query,4294967301,false).Directed,"later directed reply may still settle the native request");
  Check(!router.Resolve(Query,4294967301,false).Directed,"no repeated settlement");
  router.Cancel(0);Check(router.Count==0,"explicit cancel");
  router.Register(Notice,31,true);
  Check(router.Resolve(Notice,31,false).Delivery==OemDelivery.Notice,"directed persistent event");
  Check(router.Resolve(Notice,-1,false).Delivery==OemDelivery.Notice&&router.Resolve(Notice,-1,false).Delivery==OemDelivery.Notice,"persistent repeats");
  Check(router.Resolve(Notice,36,false).Delivery==OemDelivery.Foreign,"foreign notification id");
  Check(router.Resolve(Notice,-2,false).Delivery==OemDelivery.Invalid,"reject other negative IDs");
  router.Cancel(31);Check(router.Resolve(Notice,-1,false).Delivery==OemDelivery.Foreign,"no delivery after cancel");
  router.Register(Write,32,false);
  Check(router.Resolve(Write,-1,false).Delivery==OemDelivery.UnownedWrite,"default setter not ACK");
  Check(router.Resolve(Write,32,true).Delivery==OemDelivery.DirectedFailure,"error channel kept");
  router.Clear();
  hw=new Hardware(Dispatcher.CurrentDispatcher);
  var routes=(OemCallbackRouter)typeof(Hardware).GetField("routes",Hidden).GetValue(hw);
  var p=Begin(Query,55);
  Receive(Query,Mode,-1);
  Check(!p.IsCompleted&&!hw.Has(Query)&&!hw.CoreReady,"no broadcast read success or authority cache");
  Receive(Query,Mode,55);
  Check(p.IsCompleted&&!p.IsFaulted&&hw.Value(Query,"mode")==10,"exact reply still required");
  var q=Begin(Write,56);
  Receive(Write,Done,-1);
  Check(!q.IsCompleted&&!hw.Has(Write),"setter broadcast never completes");
  Receive("bridge_failure:"+Query,"34",56);
  Receive("bridge_failure:"+Write,"35",57);
  Check(!q.IsCompleted&&!hw.Errors.ContainsKey(Write),"unrelated failure ignored");
  Receive("bridge_failure:"+Write,"0",56);
  Check(q.IsFaulted&&hw.Errors.ContainsKey(Write)&&!hw.Has(Write),"even failure callback with zero fails");
  var r=Begin(Query,58);
  Receive("bridge_failure:"+Query,"77",-1);
  Check(!r.IsCompleted,"unattributed error cannot settle query");
  Receive("bridge_failure:"+Query,"77",58);
  Check(r.IsFaulted&&r.Exception.InnerException.Message.Contains("77")&&!hw.Has(Query),"attributable error invalidates cached record");
  var noCode=Begin(Query,59);Receive(Query,"{\"data\":{\"mode\":3}}",59);
  Check(noCode.IsFaulted&&!hw.Has(Query),"missing reply code");
  var boolCode=Begin(Query,60);Receive(Query,"{\"code\":false,\"data\":{\"mode\":3}}",60);
  Check(boolCode.IsFaulted&&!hw.Has(Query),"boolean is not code zero");
  hw.Errors["set_workLoad_mode"]="unconfirmed";
  routes.Register(Notice,65,true);
  Receive(Notice,Mode,-1);
  Check(hw.Has(Query)&&hw.Errors.ContainsKey("set_workLoad_mode"),"state changes never clear write uncertainty");
  var lost=Begin(Query,66);hw.InvalidateAfterResume();
  Receive(Query,Mode,66);Receive(Notice,Mode,-1);
  Check(lost.IsFaulted&&routes.Count==0&&!hw.Has(Query),"resume retires subscriptions and requests");
  Check(!CandidateRuntime.DeploymentValidated&&!hw.NativeActive&&!hw.CoreReady,"independent activation remains locked");
  Check(!System.Diagnostics.Process.GetCurrentProcess().Modules.Cast<System.Diagnostics.ProcessModule>().Any(m=>m.ModuleName=="NativeBridge.dll"||m.ModuleName=="SvrCModule.dll"),"no native dispatch in fixtures");
 }
 [STAThread]static int Main(){
  try{Test();Console.WriteLine(Json.Write(new{passed=true,checks=log.Count,assertions=log,scope="Synthetic parser, replay and rejection tests, no OEM activity."}));return 0;}
  catch(Exception e){Console.Error.WriteLine(e.GetBaseException().Message);return 1;}
 }
}
