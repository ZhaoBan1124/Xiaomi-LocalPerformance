using System;
using System.Linq;
using LocalPerformance;

class StateChecks {
 static int count;
 static void Check(bool ok,string name) {
  if(!ok)throw new Exception(name);
  count++;
 }
 static bool Bit(int i,int bit){return (i&(1<<bit))!=0;}
 static int Main() {
  // All combinations of local dispatch, return, ID type, two read-backs,
  // subscription, session, and conflicting state. Never call the bridge.
  for(int i=0;i<512;i++){
   bool sent=Bit(i,0),accepted=Bit(i,1),exact=Bit(i,2),first=Bit(i,3),second=Bit(i,4);
   bool needsNotice=Bit(i,5),matched=Bit(i,6),stable=Bit(i,7),consistent=Bit(i,8);
   var actual=StateEvidence.Evaluate(sent,accepted,exact,1,0,first?0:1,second?0:1,needsNotice,matched,stable,consistent);
   var required=StateOutcome.Unconfirmed;
   if(sent&&accepted&&first&&second&&(!needsNotice||matched)&&stable&&consistent)
    required=exact?StateOutcome.DirectedAndReadBack:StateOutcome.ObservedOnly;
   Check(actual==required,"Unexpected attribution for combination "+i);
  }
  Check(StateEvidence.Evaluate(false,false,false,10,10,10,10,true,false,true,true)==StateOutcome.AlreadyInState,"no-op");
  Check(StateEvidence.Evaluate(true,true,true,10,10,10,10,true,true,true,true)==StateOutcome.Unconfirmed,"unchanged pre-state");
  Check(StateEvidence.Evaluate(true,true,true,-1,10,10,10,true,true,true,true)==StateOutcome.Unconfirmed,"unknown pre-state");
  Check(StateEvidence.Evaluate(true,true,true,10,0,-1,0,true,true,true,true)==StateOutcome.Unconfirmed,"missing first read");
  Check(StateEvidence.Evaluate(true,true,false,10,0,0,-1,true,true,true,true)==StateOutcome.Unconfirmed,"missing second read");
  Check(!CandidateRuntime.DeploymentValidated,"no self-deployed OEM stack");
  foreach(string setter in new[]{"set_workLoad_mode","set_turbo_engine","set_aibrightness"})
   Check(OemCallbackRouter.IsWrite(setter)&&!OemCallbackRouter.IsRead(setter),"write list "+setter);
  Check(!OemCallbackRouter.IsWrite("set_other")&&!OemCallbackRouter.IsWrite("Set_WorkLoad_Mode"),"case-sensitive allowlist");
  Console.WriteLine(Json.Write(new{passed=true,checks=count,scope="Dispatcher decision table only. No device access."}));
  return 0;
 }
}
