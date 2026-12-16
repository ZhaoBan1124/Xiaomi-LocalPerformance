using System;
using System.Collections.Generic;
using System.Linq;

namespace LocalPerformance {
 // A destination in the PC Manager WebView is different from the origin of a reply.
 // Only methods used by this application are eligible. No caller can send an operation here.
 public enum OemDelivery { Unknown, Foreign, Invalid, Observation, Notice, UnownedWrite, UnownedFailure, Directed, DirectedFailure }
 public sealed class OemRoute {
  public readonly OemDelivery Delivery;
  public readonly long NativeId;
  public readonly long[] Destinations;
  public bool Directed {get{return Delivery==OemDelivery.Directed||Delivery==OemDelivery.DirectedFailure;}}
  internal OemRoute(OemDelivery kind,long id,params long[] destinations){
   Delivery=kind;NativeId=id;Destinations=destinations;
  }
 }
 public sealed class OemCallbackRouter {
  // Based on the signed XiaomiPcManager.dll v5.8.1.140 WebViewService and
  // JsCallbackManager. Only the routing rules are represented. This adapter does
  // not start that UI, widen native privileges or accept method-only replies.
  sealed class Registration {
   internal string Name;
   internal long Id;
   internal bool Persistent,Write,Listening=true;
  }
  static readonly HashSet<string> subscriptions=new HashSet<string>(StringComparer.Ordinal){
   "register_battery_notify","register_workLoad_mode_change","register_turbo_engine_changed",
   "is_support_longbatterylife_and_intelligent","register_intelligent_acceleration_status","register_close_powersave"};
  static readonly HashSet<string> reads=new HashSet<string>(StringComparer.Ordinal){
   "get_home_info","get_workLoad_mode","get_first_set_powersave","get_charging_protect",
   "is_support_hyper_charging","is_support_ai_brightness","get_battery_health_status","get_battery_original_info",
   "get_battery_info","get_workLoad_mode_decepticon_enable","get_charging_threshold","get_aibrightness_state","get_turbo_engine_enable"};
  static readonly HashSet<string> writes=new HashSet<string>(StringComparer.Ordinal){
   "set_workLoad_mode","set_charging_protect","set_charging_threshold","set_aibrightness","set_turbo_engine"};
  readonly List<Registration> registered=new List<Registration>();
  readonly object sync=new object();
  public static bool IsSubscription(string name){return name!=null&&subscriptions.Contains(name);}
  public static bool IsRead(string name){return name!=null&&reads.Contains(name);}
  public static bool IsWrite(string name){return name!=null&&writes.Contains(name);}
  public int Count {get{lock(sync)return registered.Count;}}
  public void Register(string name,long id,bool persistent){
   if(id<0||persistent!=IsSubscription(name)||!persistent&&!IsRead(name)&&!IsWrite(name))
     throw new ArgumentException("Invalid OEM callback registration.");
   lock(sync){
    if(registered.Count>=128||registered.Any(r=>r.Id==id))
       throw new InvalidOperationException("Too many outstanding calls or duplicate ID.");
    registered.Add(new Registration{Name=name,Id=id,Persistent=persistent,Write=IsWrite(name)});
   }
  }
  public void Cancel(long id){lock(sync)registered.RemoveAll(r=>r.Id==id);}
  public void Clear(){lock(sync)registered.Clear();}
  public OemRoute Resolve(string name,long id,bool failure){
   if(!IsRead(name)&&!IsWrite(name)&&!IsSubscription(name))return new OemRoute(OemDelivery.Unknown,id);
   if(id < -1)return new OemRoute(OemDelivery.Invalid,id);
   lock(sync){
    if(id>=0){
     var own=registered.Find(r=>r.Id==id&&String.Equals(r.Name,name,StringComparison.Ordinal));
     if(own==null)return new OemRoute(OemDelivery.Foreign,id);
     if(!own.Persistent)registered.Remove(own);
     var kind=own.Persistent?(failure?OemDelivery.UnownedFailure:OemDelivery.Notice):
                          (failure?OemDelivery.DirectedFailure:OemDelivery.Directed);
     return new OemRoute(kind,id,id);
    }
    // Default (-1) uses the OEM list of listeners for this method. Delivery
    // consumes a one-shot listener, never the separate pending native call.
    var listeners=registered.Where(r=>r.Listening&&r.Name==name).ToArray();
    if(listeners.Length==0)return new OemRoute(OemDelivery.Foreign,id);
    foreach(var row in listeners)if(!row.Persistent)row.Listening=false;
    var delivery=failure?OemDelivery.UnownedFailure:
      listeners[0].Persistent?OemDelivery.Notice:
      listeners[0].Write?OemDelivery.UnownedWrite:OemDelivery.Observation;
    return new OemRoute(delivery,id,listeners.Select(r=>r.Id).ToArray());
   }
  }
 }
}
