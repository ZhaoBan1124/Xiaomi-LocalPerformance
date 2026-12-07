using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace LocalPerformance {
 public static class Appearance {
  static readonly object gate=new object();static string mode=Load();static bool dark=Resolve();static bool listening;
  public static event Action Changed;
  public static string Mode{get{return mode;}}public static bool Dark{get{return dark;}}
  public static int Value{get{return mode=="dark"?1:mode=="system"?2:0;}}
  static string FilePath{get{return Path.Combine(Program.Data,"appearance.json");}}
  static string Load(){try{var value=Convert.ToString(Json.Read(File.ReadAllText(FilePath,Encoding.UTF8))["mode"]);if(value=="light"||value=="dark"||value=="system")return value;}catch{}return "light";}
  public static bool ResolveSystem(){try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))return key!=null&&Convert.ToInt32(key.GetValue("AppsUseLightTheme",1))==0;}catch{return false;}}
  static bool Resolve(){return mode=="dark"||mode=="system"&&ResolveSystem();}
  public static void Start(){if(listening)return;listening=true;SystemEvents.UserPreferenceChanged+=SystemChanged;}
  public static void Stop(){if(!listening)return;listening=false;SystemEvents.UserPreferenceChanged-=SystemChanged;}
  static void SystemChanged(object sender,UserPreferenceChangedEventArgs args){RefreshSystem();}
  public static void RefreshSystem(){lock(gate){if(mode!="system")return;bool next=Resolve();if(next==dark)return;dark=next;}Raise();}
  static void Raise(){var handler=Changed;if(handler!=null)handler();}
  public static void Set(int value){if(value<0||value>2)throw new ArgumentOutOfRangeException("value");string next=value==1?"dark":value==2?"system":"light";Directory.CreateDirectory(Program.Data);string temp=FilePath+".tmp";File.WriteAllText(temp,Json.Write(new{schema=1,mode=next}),new UTF8Encoding(false));if(File.Exists(FilePath))File.Replace(temp,FilePath,null);else File.Move(temp,FilePath);lock(gate){mode=next;dark=Resolve();}Raise();}
  public static string Color(string name){return Palette()[name];}
  public static Dictionary<string,string> Palette(){bool d=Dark;return new Dictionary<string,string>{
   {"Page",d?"#151920":"#F7F8FC"},{"Chrome",d?"#1C222C":"#F0F4F9"},{"Surface",d?"#242C38":"#FFFFFF"},{"Ink",d?"#E8EDF6":"#282C35"},{"Muted",d?"#A5B1C3":"#9399A5"},{"Accent",d?"#9AB9FF":"#4D7CFE"},
   {"Border",d?"#414D60":"#E0E4EA"},{"Divider",d?"#384354":"#EDEFF3"},{"MenuHover",d?"#32415A":"#EFF4FE"},{"NavHover",d?"#2B374A":"#E5ECF7"},{"NavHoverBorder",d?"#435572":"#D5E0F0"},{"NavSelectedHover",d?"#303C50":"#F7FAFF"},{"NavSelectedBorder",d?"#597292":"#C9D9F5"},{"Focus",d?"#9AB9FF":"#B4CBF5"},{"Pressed",d?"#3A4B65":"#DCE6F5"},{"PressedBorder",d?"#637D9F":"#C3D4EF"}
  };}
  public static void Fill(ResourceDictionary resources){foreach(var pair in Palette())resources["Theme"+pair.Key]=MainWindow.B(pair.Value);}
  public static void Link(FrameworkElement element,DependencyProperty property,string name){element.SetResourceReference(property,"Theme"+name);}
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
  static void SetFrameColor(IntPtr handle,int attribute,string key){var c=(Color)ColorConverter.ConvertFromString(Color(key));int value=c.R|(c.G<<8)|(c.B<<16);DwmSetWindowAttribute(handle,attribute,ref value,4);}
  public static void ApplyFrame(Window window){var handle=new WindowInteropHelper(window).Handle;if(handle==IntPtr.Zero)return;try{int value=Dark?1:0;DwmSetWindowAttribute(handle,20,ref value,4);SetFrameColor(handle,35,"Chrome");SetFrameColor(handle,36,"Ink");SetFrameColor(handle,34,"Border");}catch{}}
 }
}
