using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
namespace LocalPerformance {
 public sealed partial class MainWindow:Window {
  readonly SystemBattery systemBattery;
  readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
  readonly Button performanceNav=new Button(),fanNav=new Button();readonly BrowserPanel browser;ContextMenu openMenu;Window infoDialog;
  static readonly Brush Ink=B("#282C35"),Muted=B("#9399A5"),Blue=B("#4D7CFE");
  bool busy,refreshing,dirty=true;volatile bool visibleFlag;int queued;string feedback="",promptKind="",promptText="";int promptMode=-1,promptBaseMode=-1;public int BrowserActionCount;bool feedbackError;
  public static Brush B(string value){var brush=(SolidColorBrush)new BrushConverter().ConvertFromString(value);brush.Freeze();return brush;}
  static TextBlock T(string text,double size,Brush color){var t=new TextBlock{Text=text,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap};if(object.ReferenceEquals(color,Ink))Appearance.Link(t,TextBlock.ForegroundProperty,"Ink");else if(object.ReferenceEquals(color,Muted))Appearance.Link(t,TextBlock.ForegroundProperty,"Muted");else if(object.ReferenceEquals(color,Blue))Appearance.Link(t,TextBlock.ForegroundProperty,"Accent");return t;}
  static object Parse(string x){return System.Windows.Markup.XamlReader.Parse(x);}
  const string Ns=" xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' ";
  static ControlTemplate RoundedButton(){return (ControlTemplate)Parse("<ControlTemplate"+Ns+" TargetType='Button'><Border x:Name='surface' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='12' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='Opacity' Value='0.84'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='{DynamicResource ThemeFocus}'/><Setter TargetName='surface' Property='BorderThickness' Value='1'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.48'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");}
  static ControlTemplate NavigationButton(){return (ControlTemplate)Parse("<ControlTemplate"+Ns+" TargetType='Button'><Border x:Name='surface' CornerRadius='12' BorderThickness='1' BorderBrush='{TemplateBinding BorderBrush}' Background='{TemplateBinding Background}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='surface' Property='Background' Value='{DynamicResource ThemeNavHover}'/><Setter TargetName='surface' Property='BorderBrush' Value='{DynamicResource ThemeNavHoverBorder}'/></Trigger><MultiTrigger><MultiTrigger.Conditions><Condition Property='IsMouseOver' Value='True'/><Condition Property='Tag' Value='selected'/></MultiTrigger.Conditions><Setter TargetName='surface' Property='Background' Value='{DynamicResource ThemeNavSelectedHover}'/><Setter TargetName='surface' Property='BorderBrush' Value='{DynamicResource ThemeNavSelectedBorder}'/></MultiTrigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='surface' Property='BorderBrush' Value='{DynamicResource ThemeFocus}'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='surface' Property='Background' Value='{DynamicResource ThemePressed}'/><Setter TargetName='surface' Property='BorderBrush' Value='{DynamicResource ThemePressedBorder}'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");}
  static Button Button(string label,Action click){var b=new Button{Content=label,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(14,9,14,9),Foreground=Ink,Cursor=Cursors.Hand,Template=RoundedButton(),HorizontalContentAlignment=HorizontalAlignment.Center};Appearance.Link(b,Control.ForegroundProperty,"Ink");b.Click+=(s,e)=>click();return b;}
  public MainWindow(){
   Appearance.Fill(Resources);
   Title="本地性能调度 · "+ReleaseIdentity.Display;Width=1180;Height=880;MinWidth=980;MinHeight=680;WindowStartupLocation=WindowStartupLocation.CenterScreen;FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=14;Background=B("#F7F8FC");Foreground=Ink;
   WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=48,ResizeBorderThickness=new Thickness(6),CornerRadius=new CornerRadius(12),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
   using(var icon=Program.MakeIcon())Icon=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
   var root=new Grid{Background=Background};Appearance.Link(root,Panel.BackgroundProperty,"Page");root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(48)});root.RowDefinitions.Add(new RowDefinition());Content=root;
   var titlebar=new Grid{Background=B("#F0F4F9")};Appearance.Link(titlebar,Panel.BackgroundProperty,"Chrome");titlebar.ColumnDefinitions.Add(new ColumnDefinition());titlebar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});root.Children.Add(titlebar);
   var title=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(19,0,0,0)};title.Children.Add(new Image{Source=Icon,Width=25,Height=25,Margin=new Thickness(0,0,10,0)});title.Children.Add(T(Title,15,Ink));titlebar.Children.Add(title);
   var caption=new StackPanel{Orientation=Orientation.Horizontal};Grid.SetColumn(caption,1);titlebar.Children.Add(caption);
   foreach(var spec in new[]{new{Label="−",Action=(Action)(()=>SystemCommands.MinimizeWindow(this))},new{Label="□",Action=(Action)(()=>{if(WindowState==WindowState.Maximized)SystemCommands.RestoreWindow(this);else SystemCommands.MaximizeWindow(this);})},new{Label="×",Action=(Action)(()=>Hide())}}){var cb=Button(spec.Label,spec.Action);cb.Width=48;cb.Height=40;cb.FontSize=21;cb.ToolTip=spec.Label=="×"?"隐藏至系统托盘":spec.Label=="−"?"最小化":"最大化 / 还原";WindowChrome.SetIsHitTestVisibleInChrome(cb,true);caption.Children.Add(cb);}
   var main=new Grid();Grid.SetRow(main,1);root.Children.Add(main);main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(82)});main.ColumnDefinitions.Add(new ColumnDefinition());
   var rail=new StackPanel{Background=B("#F0F4F9")};Appearance.Link(rail,Panel.BackgroundProperty,"Chrome");main.Children.Add(rail);rail.Children.Add(new Border{Height=26});
   SetupNav(performanceNav,"性能",ModeAssets.Smart,()=>ShowPerformance());SetupNav(fanNav,"风扇",null,()=>ShowFan());rail.Children.Add(performanceNav);rail.Children.Add(fanNav);

   browser=new BrowserPanel(this);Grid.SetColumn(browser,1);main.Children.Add(browser);
   Appearance.Changed+=AppearanceChanged;Appearance.Start();SourceInitialized+=(s,e)=>{Appearance.ApplyFrame(this);HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(ThemeWindowMessage);};InstallToolTipStyle();ApplyAppearance();
   Closing+=(s,e)=>{if(!Program.exiting){e.Cancel=true;Hide();}};
   Program.Control.Hw.Changed+=QueueUpdate;Program.Control.Hw.NativePowerChanged+=PowerChanged;Program.Control.Hw.NativePromptClosed+=CloseNativePrompt;
   systemBattery=new SystemBattery(Dispatcher,QueueUpdate);
   StateChanged+=(s,e)=>systemBattery.Visible(IsVisible&&WindowState!=WindowState.Minimized&&!Program.Control.Hw.NativeActive);
   IsVisibleChanged+=async(s,e)=>{visibleFlag=IsVisible;systemBattery.Visible(IsVisible&&WindowState!=WindowState.Minimized&&!Program.Control.Hw.NativeActive);SetMonitorInterval();await browser.SetVisible(IsVisible);if(IsVisible){UpdateState();await Refresh();}};
   timer.Tick+=async(s,e)=>{await Refresh();};SetMonitorInterval();ShowPerformance();UpdateState();
  }
  void SetupNav(Button nav,string label,string geometry,Action action){var content=new StackPanel();if(geometry!=null)content.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Fill=Blue,Width=24,Height=24,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center});else {var fanIcon=new Grid{Width=26,Height=26};for(int a=0;a<3;a++)fanIcon.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M13 12 C6 12 4 8 6 5 C8 1 13 3 14 7 C14 9 14 11 13 12 Z"),Fill=Blue,RenderTransform=new RotateTransform(a*120,13,13)});fanIcon.Children.Add(new System.Windows.Shapes.Ellipse{Width=5,Height=5,Fill=Blue,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});content.Children.Add(fanIcon);}var name=T(label,12,Blue);name.TextAlignment=TextAlignment.Center;name.Margin=new Thickness(0,10,0,0);content.Children.Add(name);ApplyAccent(content);nav.Content=content;nav.Margin=new Thickness(7,6,7,6);nav.Height=92;nav.Background=Brushes.Transparent;nav.BorderThickness=new Thickness(0);nav.BorderBrush=Brushes.Transparent;nav.Template=NavigationButton();nav.Cursor=Cursors.Hand;nav.Click+=(s,e)=>action();}
  void ShowPerformance(){performanceNav.Tag="selected";fanNav.Tag="";Appearance.Link(performanceNav,Control.BackgroundProperty,"Surface");fanNav.Background=Brushes.Transparent;browser.SetPage("performance");}
  public void ShowFan(){fanNav.Tag="selected";performanceNav.Tag="";Appearance.Link(fanNav,Control.BackgroundProperty,"Surface");performanceNav.Background=Brushes.Transparent;browser.SetPage("fan");}
  void QueueUpdate(){dirty=true;if(!visibleFlag||Interlocked.Exchange(ref queued,1)!=0)return;Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{Interlocked.Exchange(ref queued,0);if(IsVisible)UpdateState();}));}
  bool refreshAfterPower;
  long promptGeneration;
  void PowerChanged(){
   if(Dispatcher.HasShutdownStarted)return;
   Dispatcher.BeginInvoke(new Action(()=>{
    promptKind="";refreshAfterPower=true;UpdateState();DrainPowerRefresh();
   }));
  }
  async void DrainPowerRefresh(){
   if(!refreshAfterPower||busy||refreshing||Dispatcher.HasShutdownStarted||!Program.Control.Hw.NativeActive)return;
   refreshAfterPower=false;
   try{await Refresh();}catch(Exception ex){ShowMessage(ex.Message,true);}
  }
  void CloseNativePrompt(){if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(()=>{promptKind="";UpdateState();}));}
  void SetMonitorInterval(){timer.Interval=TimeSpan.FromSeconds(IsVisible?15:60);}
  public void SourceChanged(){
   if(Program.Control.Hw.NativeActive)systemBattery.Visible(false);
   else systemBattery.Visible(IsVisible&&WindowState!=WindowState.Minimized);
   UpdateState();
  }
  public void StartMonitoring(){if(Program.Control.Hw.NativeActive)timer.Start();}
  public void StopMonitoring(){systemBattery.Dispose();Appearance.Changed-=AppearanceChanged;Appearance.Stop();timer.Stop();Program.Control.Hw.NativePowerChanged-=PowerChanged;Program.Control.Hw.NativePromptClosed-=CloseNativePrompt;browser.Dispose();}
  public async Task ApplyBrowserAction(string action,int value){
   BrowserActionCount++;
   if(action=="theme"){try{Appearance.Set(value);}catch(Exception ex){ShowMessage("外观设置保存失败："+ex.Message,true);}return;}
   if(action=="cancel-native-prompt"){promptKind="";UpdateState();return;}
   bool confirmed=false;
   if(action=="confirm-native-prompt"){
    if(promptKind.Length==0)return;
    if(promptGeneration!=Program.Control.Hw.ModeRevision){promptKind="";UpdateState();return;}
    if(promptKind=="power"){promptKind="";UpdateState();return;}
    if(promptKind=="powersave"&&value!=11||promptKind=="risk"&&value!=3||(promptKind=="battery20"||promptKind=="battery70")&&value!=2&&value!=3)return;
    confirmed=true;action="mode";promptKind="";
   }
   if(action=="startup"){Program.SetAutoStart(value==1);Program.SaveState();UpdateState();return;}
   if(action=="insert-hotkey"){try{if(Program.Shortcuts==null)Hotkeys.SavePreference(value==1);else Program.Shortcuts.SetInsert(value==1);Program.SaveState();}catch(Exception ex){ShowMessage(ex.Message,true);}UpdateState();return;}
   if(action=="about"){ShowInfo();return;}

   if(action=="local-components"){
    if(busy||Program.Connecting||(value!=1&&value!=0))return;
    busy=true;feedback="";UpdateState();
    try{await Program.SelectLocal(value==1);if(value==1&&Program.Control.Hw.CoreReady)ShowMessage("本机原厂组件已连接。",false);}
    catch(Exception e){ShowMessage(e.Message,true);}
    finally{busy=false;UpdateState();}
    return;
   }
   if(!new[]{"mode","turbo","brightness"}.Contains(action)||busy||Program.Connecting)return;
   busy=true;UpdateState();try{await Program.Control.Change(action,value,confirmed);ShowMessage(Program.Control.StateFeedback,false);}catch(OriginalPrompt ex){promptGeneration=Program.Control.Hw.ModeRevision;promptKind=ex.Kind;promptText=ex.Message;promptMode=value;promptBaseMode=Program.Control.Hw.Value("get_workLoad_mode","mode");}catch(Exception ex){ShowMessage(ex.Message,true);}finally{busy=false;UpdateState();DrainPowerRefresh();}
  }
  public async Task<bool> CycleModeFromShortcut(string origin){
   if(busy||promptKind.Length>0||!Program.Control.Hw.NativeActive)return false;
   busy=true;UpdateState();int target=-1;
   try{
    await Program.Control.Hw.Refresh();var hw=Program.Control.Hw;
    if(!hw.CoreReady)throw new Exception("原组件尚未确认当前供电与档位。");
    int[] allowed=OriginalDetection.AllowedModes(hw);if(allowed.Length==0)throw new Exception("当前没有可切换档位。");
    int current=hw.Value("get_workLoad_mode","mode");target=NextMode(allowed,current);
    await Program.Control.Change("mode",target);ShowMessage(Program.Control.StateFeedback,false);
    Program.Log("shortcut "+origin+" "+current+" -> "+target);
    return true;
   }catch(OriginalPrompt ex){promptGeneration=Program.Control.Hw.ModeRevision;promptKind=ex.Kind;promptText=ex.Message;promptMode=target;promptBaseMode=Program.Control.Hw.Value("get_workLoad_mode","mode");Program.Show();return false;}
   catch(Exception ex){ShowMessage("快捷切档失败："+ex.Message,true);Program.Log("shortcut failed "+ex.Message);return false;}
   finally{busy=false;UpdateState();DrainPowerRefresh();}
  }
  public static int NextMode(int[] allowed,int current){if(allowed==null||allowed.Length==0)throw new ArgumentException("没有可用档位。");int index=Array.IndexOf(allowed,current);return allowed[(index+1)%allowed.Length];}
  async Task Refresh(){if(refreshing||busy||Program.Connecting||!Program.Control.Hw.NativeActive)return;refreshing=true;try{await Program.Control.Hw.Refresh();}catch(Exception ex){ShowMessage(ex.Message,true);}finally{refreshing=false;if(IsVisible||dirty)UpdateState();DrainPowerRefresh();}}
  public void ShowMessage(string text,bool error){feedback=text;feedbackError=error;UpdateState();}
  public void UpdateState(){
   dirty=false;var h=Program.Control.Hw;var state=Program.Control.Status();bool? charging=OriginalDetection.Charging(h);int percent=h.Value("register_battery_notify","battery_percentage"),mode=h.Value("get_workLoad_mode","mode");
   if(promptKind.Length>0&&(mode!=promptBaseMode||promptGeneration!=h.ModeRevision))promptKind="";
   state["connected"]=h.CoreReady;state["busy"]=busy;state["batteryTitle"]=OriginalDetection.BatteryTitle(h);
   // Preserve the raw callback for diagnostics, but do not label an unconfirmed mode as current.
   if(!OriginalDetection.AllowedModes(h).Contains(mode)){mode=-1;state["mode"]=-1;}
   state["batteryDetail"]=charging.HasValue?(charging.Value?"ϟ 预计充满时间":"可用时长")+"｜剩余电量 "+(percent>=0?percent.ToString():"—")+"%":h.NativeActive?"等待原厂电池通知":"等待系统电池信息";
   state["modeColor"]=ModeColor(mode);state["modeDescription"]=h.NativeActive?ModeDescription(mode):Program.Connecting?"正在验证本机组件…":string.IsNullOrEmpty(h.Error)?"启用本机原厂组件后，可在此切换性能档位。":h.Error;state["batteryColor"]=OriginalDetection.BatteryColor(percent,ModeColor(mode));state["checkedAt"]=h.LastCheck==DateTime.MinValue?"":h.LastCheck.ToString("HH:mm:ss");state["feedback"]=feedback;state["feedbackError"]=feedbackError;
   state["nativePrompt"]=promptKind.Length==0?null:new{kind=promptKind,message=promptText,mode=promptMode};browser.Update(state);
  }
  public Task Capture(string path){return browser.Capture(path);}
  public async Task<string> CheckSmallLayout(){
   double w=Width,h=Height;
   try{Width=MinWidth;Height=MinHeight;await Task.Delay(250);return await browser.ThemeSurfaces();}
   finally{Width=w;Height=h;}
  }
  public Task<string> ThemeSurfaces(){return browser.ThemeSurfaces();}
  public Task<string> ShortcutSurface(){return browser.ShortcutSurface();}
  public Task<bool> CheckThemeChoice(int value){return browser.CheckThemeChoice(value);}
  public Task<string> BrowserDiagnostics(){return browser.Diagnose();}
  public Task<string> ScrollCheck(){return browser.CheckScrolling();}
  public Task<bool> BridgeCheck(){return browser.CheckBridge();}
  public bool ActionIdle{get{return !busy;}}
  public Task<bool> ControlCheck(string action,int value){return browser.CheckControl(action,value);}
  public bool BrowserCreated{get{return browser.Created;}}public bool BrowserSuspended{get{return browser.Suspended;}}
  public static string ModeName(int v){switch(v){case 0:return "静谧模式";case 1:return "均衡模式";case 2:return "极速模式";case 3:return "狂暴模式";case 10:return "智能模式";case 11:return "省电模式";default:return "正在读取";}}
  public static string ModeColor(int v){switch(v){case 0:return "#FFA83F";case 2:return "#5799F9";case 3:return "#8482FF";case 11:return "#FFB21D";default:return "#36D167";}}
  static string ModeDescription(int v){switch(v){case 0:return "静谧模式：低噪音，低发热，为您提供更静谧的使用体验。";case 1:return "均衡模式：办公娱乐，均衡释放，满足您的日常需求。";case 2:return "极速模式：提高性能释放，以满足您的高负载需求。";case 3:return "狂暴模式：CPU将满载释放，为您提供极致的性能体验。移除电源连接或重启后将退出此模式。";case 11:return "省电模式：调节设备电源模式和背光从而降低功耗延长续航，连接原装适配器后将退出此模式；此模式下，附近设备可以通过连接同一WLAN网络使用设备互联功能。";case 10:return "智能模式：根据使用场景智能调节性能释放，为您提供更友好的使用体验。";default:return "等待设备返回实际档位。";}}
  static void ApplyAccent(UIElement element){var shape=element as System.Windows.Shapes.Shape;if(shape!=null)Appearance.Link(shape,System.Windows.Shapes.Shape.FillProperty,"Accent");var panel=element as Panel;if(panel!=null)foreach(UIElement child in panel.Children)ApplyAccent(child);}
  void InstallToolTipStyle(){Resources[typeof(ToolTip)]=(Style)Parse("<Style"+Ns+" TargetType='ToolTip'><Setter Property='Background' Value='{DynamicResource ThemeSurface}'/><Setter Property='Foreground' Value='{DynamicResource ThemeInk}'/><Setter Property='BorderBrush' Value='{DynamicResource ThemeBorder}'/><Setter Property='Padding' Value='11,7'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ToolTip'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='7' Padding='{TemplateBinding Padding}'><ContentPresenter/></Border></ControlTemplate></Setter.Value></Setter></Style>");}
  IntPtr ThemeWindowMessage(IntPtr handle,int message,IntPtr wParam,IntPtr lParam,ref bool handled){if(message==0x1A||message==0x31A)Appearance.RefreshSystem();
   if(message==0x218&&!Program.Control.Hw.NativeActive&&systemBattery!=null){
    if(wParam.ToInt32()==18||wParam.ToInt32()==7)systemBattery.Resume();
    else if(wParam.ToInt32()==10)systemBattery.Sample();
   }
   if(message==0x218&&wParam.ToInt32()==10&&Program.Control.Hw.NativeActive){
    var line=Forms.SystemInformation.PowerStatus.PowerLineStatus;
    if(line!=Forms.PowerLineStatus.Unknown)Program.Control.Hw.ObservePowerEdge(line==Forms.PowerLineStatus.Online);
   }
   if(message==0x218&&(wParam.ToInt32()==18||wParam.ToInt32()==7)&&Program.Control.Hw.NativeActive){
    Program.Control.Hw.InvalidateAfterResume();feedback="";PowerChanged();
   }
   return IntPtr.Zero;}
  void AppearanceChanged(){if(Dispatcher.HasShutdownStarted)return;if(Dispatcher.CheckAccess())ApplyAppearance();else Dispatcher.BeginInvoke(new Action(ApplyAppearance));}
  void ApplyAppearance(){Appearance.Fill(Resources);Appearance.Link(this,Control.BackgroundProperty,"Page");Appearance.Link(this,Control.ForegroundProperty,"Ink");if(openMenu!=null)Appearance.Fill(openMenu.Resources);if(infoDialog!=null){Appearance.Fill(infoDialog.Resources);Appearance.ApplyFrame(infoDialog);}Appearance.ApplyFrame(this);if(browser!=null){browser.ApplyAppearance();UpdateState();}}
  ContextMenu ThemedMenu(){var menu=new ContextMenu{Placement=PlacementMode.AbsolutePoint,HorizontalOffset=Forms.Cursor.Position.X/VisualTreeHelper.GetDpi(this).DpiScaleX,VerticalOffset=Forms.Cursor.Position.Y/VisualTreeHelper.GetDpi(this).DpiScaleY,FontFamily=FontFamily,FontSize=13,Padding=new Thickness(6),BorderThickness=new Thickness(1),HasDropShadow=true};Appearance.Fill(menu.Resources);Appearance.Link(menu,Control.BackgroundProperty,"Surface");Appearance.Link(menu,Control.ForegroundProperty,"Ink");Appearance.Link(menu,Control.BorderBrushProperty,"Border");menu.Template=(ControlTemplate)Parse("<ControlTemplate"+Ns+" TargetType='ContextMenu'><Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='12' Padding='{TemplateBinding Padding}'><StackPanel IsItemsHost='True'/></Border></ControlTemplate>");return menu;}
  void MenuEntry(ContextMenu menu,string symbol,string label,Action action){var item=new MenuItem{Header=label,Icon=T(symbol,15,Blue),Padding=new Thickness(10,9,12,9),MinWidth=210};Appearance.Link(item,Control.ForegroundProperty,"Ink");item.Template=(ControlTemplate)Parse("<ControlTemplate"+Ns+" TargetType='MenuItem'><Border x:Name='row' Background='Transparent' CornerRadius='7' Padding='{TemplateBinding Padding}'><Grid><Grid.ColumnDefinitions><ColumnDefinition Width='28'/><ColumnDefinition Width='*'/></Grid.ColumnDefinitions><ContentPresenter Content='{TemplateBinding Icon}' VerticalAlignment='Center'/><ContentPresenter Grid.Column='1' ContentSource='Header' VerticalAlignment='Center'/></Grid></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='row' Property='Background' Value='{DynamicResource ThemeMenuHover}'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");item.Click+=(s,e)=>action();menu.Items.Add(item);}
  void MenuDivider(ContextMenu menu){var line=new Separator{Margin=new Thickness(8,4,8,4)};Appearance.Link(line,Control.BackgroundProperty,"Divider");line.Template=(ControlTemplate)Parse("<ControlTemplate"+Ns+" TargetType='Separator'><Border Height='1' Background='{TemplateBinding Background}'/></ControlTemplate>");menu.Items.Add(line);}
  public void OpenTrayMenu(){openMenu=CreateTrayMenu();openMenu.IsOpen=true;}
  ContextMenu CreateTrayMenu(){var menu=ThemedMenu();MenuEntry(menu,IsVisible?"−":"▣",IsVisible?"隐藏窗口":"显示窗口",()=>Program.Toggle());MenuEntry(menu,Program.AutoStart?"✓":"○","开机后台运行",()=>{Program.SetAutoStart(!Program.AutoStart);UpdateState();Program.SaveState();});
   if(Program.IsolatedData){var entry=(MenuItem)menu.Items[menu.Items.Count-1];entry.IsEnabled=false;entry.Opacity=0.55;}
   MenuDivider(menu);MenuEntry(menu,"×","退出应用",()=>Program.Quit());return menu;}
  public Dictionary<string,object> ShellDiagnostics(){var root=(Grid)Content;var titlebar=(Grid)root.Children[0];var main=(Grid)root.Children[1];var rail=(StackPanel)main.Children[0];var menu=CreateTrayMenu();return new Dictionary<string,object>{{"setting",Appearance.Mode},{"effective",Appearance.Dark?"dark":"light"},{"window",Background.ToString()},{"root",root.Background.ToString()},{"titlebar",titlebar.Background.ToString()},{"sidebar",rail.Background.ToString()},{"menuBackground",menu.Background.ToString()},{"menuForeground",menu.Foreground.ToString()},{"menuItems",menu.Items.Count},{"captionButtonCount",((StackPanel)titlebar.Children[1]).Children.Count},{"systemDark",Appearance.ResolveSystem()}};}
  public void RenderShell(string path){var root=(FrameworkElement)Content;root.UpdateLayout();var image=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth),(int)Math.Ceiling(root.ActualHeight),96,96,PixelFormats.Pbgra32);image.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var f=File.Create(path))encoder.Save(f);}
  public void RenderTray(string path){var menu=CreateTrayMenu();menu.Visibility=Visibility.Visible;menu.ApplyTemplate();menu.Measure(new Size(260,500));menu.Arrange(new Rect(menu.DesiredSize));menu.UpdateLayout();var bitmap=new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth),(int)Math.Ceiling(menu.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(menu);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var f=File.Create(path))encoder.Save(f);}
 }
}
