using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace LocalPerformance {
 public sealed class BrowserPanel:Grid,IDisposable {
  const string Origin="https://local-performance.invalid/";
  readonly MainWindow owner; WebView2 view;Task initializing;bool ready,disposed;string latest="",sent="",page="performance";readonly TextBlock loading=new TextBlock{Text="正在加载界面…",Margin=new Thickness(38),Foreground=MainWindow.B("#9399A5")};
  public BrowserPanel(MainWindow window){owner=window;Background=MainWindow.B(Appearance.Color("Page"));Children.Add(loading);}
  public bool Ready{get{return ready;}}
  public bool Created{get{return view!=null;}}public bool Suspended{get;private set;}
  public async Task Initialize(){if(disposed)return;if(initializing==null)initializing=InitializeCore();await initializing;}
  async Task InitializeCore(){
   try{
    view=new WebView2{DefaultBackgroundColor=System.Drawing.ColorTranslator.FromHtml(Appearance.Color("Page"))};Children.Add(view);
    var environment=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.Data,"WebView"));
    await view.EnsureCoreWebView2Async(environment);if(disposed)return;
    var core=view.CoreWebView2;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;core.Settings.AreHostObjectsAllowed=false;core.Settings.IsStatusBarEnabled=false;core.Settings.IsZoomControlEnabled=false;core.Settings.IsPinchZoomEnabled=false;core.Settings.IsWebMessageEnabled=true;
    ApplyAppearance();
    core.SetVirtualHostNameToFolderMapping("local-performance.invalid",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ui"),CoreWebView2HostResourceAccessKind.DenyCors);
    core.NavigationStarting+=(s,e)=>{if(e.Uri!=Origin+"index.html")e.Cancel=true;};
    core.NewWindowRequested+=(s,e)=>e.Handled=true;core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
    core.WebMessageReceived+=async(s,e)=>{
     try{if(e.Source!=Origin+"index.html")return;var data=Json.Read(e.WebMessageAsJson);string type=Convert.ToString(data["type"]);
      if(type=="ready"){ready=true;loading.Visibility=Visibility.Collapsed;Push(true);SetPage(page);if(!owner.IsVisible)await SetVisible(false);}
      else if(type=="action"){await owner.ApplyBrowserAction(Convert.ToString(data["action"]),Json.Int(data,"value",0));}
     }catch(Exception ex){Program.Log("browser message "+ex.Message);owner.ShowMessage(ex.Message,true);}
    };
    core.ProcessFailed+=(s,e)=>{ready=false;loading.Text="界面进程异常，请关闭后重新打开应用。";loading.Visibility=Visibility.Visible;Program.Log("WebView process "+e.ProcessFailedKind);};
    core.Navigate(Origin+"index.html");
   }catch(Exception ex){if(view!=null)view.Visibility=Visibility.Hidden;loading.Visibility=Visibility.Visible;loading.Text="界面加载失败，请检查 Microsoft Edge WebView2 Runtime。"+ex.Message;Program.Log("webview "+ex);}
  }
  public void ApplyAppearance(){Background=MainWindow.B(Appearance.Color("Page"));loading.Foreground=MainWindow.B(Appearance.Color("Muted"));if(view!=null){view.DefaultBackgroundColor=System.Drawing.ColorTranslator.FromHtml(Appearance.Color("Page"));if(view.CoreWebView2!=null)view.CoreWebView2.Profile.PreferredColorScheme=Appearance.Dark?CoreWebView2PreferredColorScheme.Dark:CoreWebView2PreferredColorScheme.Light;}}
  public void Update(Dictionary<string,object> state){latest=Json.Write(new{type="state",state=state});Push(false);}
  void Push(bool force){if(!ready||view==null||!owner.IsVisible)return;if(force||latest!=sent){view.CoreWebView2.PostWebMessageAsJson(latest);sent=latest;}}
  public void SetPage(string next){page=next;if(ready)view.CoreWebView2.PostWebMessageAsJson(Json.Write(new{type="page",page=next}));}
  public async Task SetVisible(bool visible){
   if(visible){await Initialize();if(disposed||!owner.IsVisible||view==null||view.CoreWebView2==null)return;view.CoreWebView2.Resume();Suspended=false;try{view.CoreWebView2.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Normal;}catch{}view.Visibility=Visibility.Visible;Push(true);}
   else if(view!=null&&view.CoreWebView2!=null){view.Visibility=Visibility.Hidden;try{view.CoreWebView2.MemoryUsageTargetLevel=CoreWebView2MemoryUsageTargetLevel.Low;}catch{}try{Suspended=await view.CoreWebView2.TrySuspendAsync();if(owner.IsVisible){view.CoreWebView2.Resume();Suspended=false;}}catch(Exception ex){Program.Log("webview suspend "+ex.Message);}}
  }
  public async Task Capture(string path){if(!ready)throw new Exception("请先打开窗口，等待界面加载完成。");using(var stream=File.Create(path))await view.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);}
  public async Task<string> Diagnose(){if(!ready)throw new Exception("界面尚未加载。");return await view.CoreWebView2.ExecuteScriptAsync("window.localDiagnostics()");}
  public async Task<bool> CheckDropdown(int value){if(!ready)throw new Exception("界面尚未加载。");await view.CoreWebView2.ExecuteScriptAsync("closeLimitMenu();openLimitMenu();document.querySelector('#limit-menu [data-value=\""+value+"\"]').click()");for(int i=0;i<50;i++){await Task.Delay(50);if(Program.Control.Hw.Value("get_charging_threshold","mode")==value)return true;}return false;}
  public async Task PreviewSurface(int value){if(!ready)throw new Exception("界面尚未加载。");if(value==1)await view.CoreWebView2.ExecuteScriptAsync("openLimitMenu()");else if(value==2)await view.CoreWebView2.ExecuteScriptAsync("updatePrompt({kind:'power',mode:3,message:'开启狂暴模式需要连接额定功率电源。'})");else await view.CoreWebView2.ExecuteScriptAsync("closeLimitMenu();updatePrompt(null)");}
  public async Task<string> ThemeSurfaces(){if(!ready)throw new Exception("界面尚未加载。");return await view.CoreWebView2.ExecuteScriptAsync("window.themeSurfaceDiagnostics()");}
  public async Task<string> ShortcutSurface(){if(!ready)throw new Exception("界面尚未加载。");return await view.CoreWebView2.ExecuteScriptAsync("(()=>{const e=document.getElementById('insert-hotkey'),c=e.closest('.card');c.scrollIntoView({block:'end'});const r=c.getBoundingClientRect();return {lastCard:[...document.querySelectorAll('#performance .card')].pop()===c,inViewport:r.top>=0&&r.bottom<=innerHeight,checked:e.checked,disabled:e.disabled,title:c.querySelector('h2').textContent,background:getComputedStyle(c).backgroundColor,textColor:getComputedStyle(c).color,theme:document.documentElement.dataset.theme};})()");}
  public async Task<bool> CheckThemeChoice(int value){if(!ready)throw new Exception("界面尚未加载。");await view.CoreWebView2.ExecuteScriptAsync("document.querySelector('#performance [data-action=theme][data-value=\""+value+"\"]').click()");for(int i=0;i<50;i++){await Task.Delay(50);if(Appearance.Value==value)return true;}return false;}
  public async Task<bool> CheckBridge(){if(!ready)throw new Exception("界面尚未加载。");int mode=Program.Control.Hw.Value("get_workLoad_mode","mode"),before=owner.BrowserActionCount;await view.CoreWebView2.ExecuteScriptAsync("document.querySelector('#modes .mode.active').click()");for(int i=0;i<50;i++){await Task.Delay(100);if(owner.BrowserActionCount>before)return Program.Control.Hw.Value("get_workLoad_mode","mode")==mode;}return false;}
  public async Task<bool> CheckControl(string action,int value){
   if(!ready)throw new Exception("界面尚未加载。");
   string field;switch(action){case "mode":field="mode";break;case "turbo":field="aiScheduling";break;case "brightness":field="aiBrightness";break;case "charging":field="chargingProtect";break;case "startup":field="startup";break;case "insert-hotkey":field="insert";break;default:throw new Exception("不支持的验收操作。");}
   string selector=action=="mode"?"#modes button[data-value='"+value+"']":"input[data-action='"+action+"']";
   int before=owner.BrowserActionCount;
   string clicked=await view.CoreWebView2.ExecuteScriptAsync("(()=>{const e=document.querySelector("+Json.Write(selector)+");if(!e||e.disabled)return false;if(e.type==='checkbox'&&Number(e.checked)==="+value+")return false;e.click();return true;})()");
   if(clicked!="true")throw new Exception("控件未执行点击："+action);
   for(int i=0;i<80;i++){await Task.Delay(75);if(owner.BrowserActionCount>before&&owner.ActionIdle)return (field=="insert"?Convert.ToInt32(Hotkeys.SavedInsert):Convert.ToInt32(Program.Control.Status()[field]))==value;}
   return false;
  }
  public async Task<string> CheckScrolling(){
   if(!ready)throw new Exception("界面尚未加载。");var core=view.CoreWebView2;
   string coordinates=await core.ExecuteScriptAsync("(()=>{const e=document.getElementById('settings-scroll'),r=e.getBoundingClientRect();window.scrollCheck={saved:e.scrollTop,samples:[],start:performance.now()};e.scrollTop=0;function frame(t){scrollCheck.samples.push({t:Math.round(t-scrollCheck.start),top:e.scrollTop});if(t-scrollCheck.start<1000)requestAnimationFrame(frame);}requestAnimationFrame(frame);return {x:r.x+r.width/2,y:r.y+r.height/2};})()");
   var xy=Json.Read(coordinates);double x=Convert.ToDouble(xy["x"]),y=Convert.ToDouble(xy["y"]);
   await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Json.Write(new{type="mouseWheel",x=x,y=y,deltaX=0,deltaY=120}));await Task.Delay(350);
   string down=await core.ExecuteScriptAsync("document.getElementById('settings-scroll').scrollTop");
   await core.CallDevToolsProtocolMethodAsync("Input.dispatchMouseEvent",Json.Write(new{type="mouseWheel",x=x,y=y,deltaX=0,deltaY=-120}));await Task.Delay(750);
   return await core.ExecuteScriptAsync("(()=>{const e=document.getElementById('settings-scroll'),r={down:"+down+",up:e.scrollTop,max:e.scrollHeight-e.clientHeight,samples:scrollCheck.samples};e.scrollTop=scrollCheck.saved;delete window.scrollCheck;return r;})()");
  }
  public void Dispose(){disposed=true;ready=false;if(view!=null)view.Dispose();}
 }
}
