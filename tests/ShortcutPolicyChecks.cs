using System;
using System.Linq;
using LocalPerformance;
class ShortcutPolicyChecks {
 static int checks;
 static void Check(bool c){checks++;if(!c)throw new Exception("Check "+checks+" failed");}
 [STAThread]static void Main(){
  foreach(var modes in new[]{new[]{0,10,3},new[]{11,10,2},new[]{0,1,2},new[]{0,1,2,3},new[]{10}}){for(int i=0;i<modes.Length;i++)Check(MainWindow.NextMode(modes,modes[i])==modes[(i+1)%modes.Length]);Check(MainWindow.NextMode(modes,-1)==modes[0]);}
  Check(!Hotkeys.IsFnKPacket(null));Check(!Hotkeys.IsFnKPacket(new byte[31]));Check(!Hotkeys.IsFnKPacket(new byte[33]));Check(!Hotkeys.IsFnKPacket(new byte[32]));
  var packet=new byte[32];packet[0]=1;packet[1]=40;packet[2]=1;Check(Hotkeys.IsFnKPacket(packet));
  packet[1]=22;Check(!Hotkeys.IsFnKPacket(packet));packet[1]=40;packet[2]=0;Check(!Hotkeys.IsFnKPacket(packet));packet[2]=1;packet[0]=0;Check(!Hotkeys.IsFnKPacket(packet));
  Check(!typeof(MainWindow).Assembly.GetTypes().Any(t=>t.Name=="ModeNotification"));
  Console.WriteLine("{\"checks\":"+checks+",\"passed\":true}");
 }
}
