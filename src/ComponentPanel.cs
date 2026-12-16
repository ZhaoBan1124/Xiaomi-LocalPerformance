using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace LocalPerformance {
 public sealed partial class MainWindow {
  sealed class ComponentPanel : Border {
   readonly StackPanel rows=new StackPanel();
   readonly Button inspect;
   static TextBlock Paragraph(string text){
    var p=T(text,13,Ink);p.LineHeight=21;p.TextWrapping=TextWrapping.Wrap;
    return p;
   }
   void Display(string[] lines){
    rows.Children.Clear();
    foreach(string item in lines){
     string[] fields=item.Split(new[]{"    "},2,StringSplitOptions.None);
     var line=new Grid{Margin=new Thickness(0,3,0,3)};
     if(fields.Length==2){
      line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(91)});
      line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
      var label=Paragraph(fields[0]);label.FontWeight=FontWeights.SemiBold;
      line.Children.Add(label);
     }
     var content=Paragraph(fields[fields.Length-1]);
     Grid.SetColumn(content,fields.Length-1);line.Children.Add(content);
     rows.Children.Add(line);
    }
   }
   public ComponentPanel(Action close){
    Appearance.Link(this,BackgroundProperty,"Surface");
    Padding=new Thickness(24,21,24,22);
    var main=new StackPanel();Child=main;
    var title=T("本地性能调度",20,Ink);title.FontWeight=FontWeights.SemiBold;main.Children.Add(title);
    var build=T(ReleaseIdentity.Display+"    ·    内部构建 "+CandidateRuntime.BuildVersion,13,Muted);
    build.Margin=new Thickness(0,4,0,17);main.Children.Add(build);
    main.Children.Add(Paragraph("电池信息可独立显示。性能与 AI 需主动启用本机原厂组件。"));
    var card=new Border{Margin=new Thickness(0,14,0,13),Padding=new Thickness(15,10,15,10),CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(1),Child=rows};
    Appearance.Link(card,BackgroundProperty,"Page");Appearance.Link(card,BorderBrushProperty,"Divider");
    main.Children.Add(card);
    Display(new[]{"检查会读取本机原厂环境的版本、签名和服务。不会启动服务、安装驱动或保存连接选择。"});
    var note=T("关闭主窗口后仍在后台运行。外观及快捷键偏好自动保存。",12,Muted);
    note.LineHeight=19;main.Children.Add(note);
    var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,19,0,0)};
    inspect=Button("检查本地组件",async()=>{await RunCheck();});
    Appearance.Link(inspect,Control.BackgroundProperty,"MenuHover");
    Appearance.Link(inspect,Control.ForegroundProperty,"Accent");
    var cancel=Button("关闭",close);cancel.MinWidth=76;cancel.Margin=new Thickness(10,0,0,0);
    Appearance.Link(cancel,Control.BackgroundProperty,"Chrome");
    actions.Children.Add(inspect);actions.Children.Add(cancel);main.Children.Add(actions);
   }
   public async Task<Map> RunCheck(){
    if(!inspect.IsEnabled)return null;
    inspect.IsEnabled=false;
    try{
     Display(new[]{"正在核对安装文件、系统依赖与现有环境…"});
     var result=await Task.Run(()=>DeploymentReview.Run());
     Display(DeploymentReview.Summarize(result));return result;
    }catch{
     Display(new[]{"检查未能完成，暂时无法确认组件状态。"});return null;
    }finally{inspect.Content="重新检查";inspect.IsEnabled=true;}
   }
  }
  void ShowInfo(){
   if(infoDialog!=null){infoDialog.Activate();return;}
   var dialog=new Window{Owner=this,Title="组件与运行说明",Width=484,SizeToContent=SizeToContent.Height,
    MaxHeight=Math.Max(300,SystemParameters.WorkArea.Height-30),ResizeMode=ResizeMode.NoResize,
    WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=FontFamily,FontSize=14};
   Appearance.Fill(dialog.Resources);Appearance.Link(dialog,Control.BackgroundProperty,"Surface");
   var panel=new ComponentPanel(()=>dialog.Close());
   dialog.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   infoDialog=dialog;
   dialog.Closed+=(s,e)=>infoDialog=null;dialog.SourceInitialized+=(s,e)=>Appearance.ApplyFrame(dialog);dialog.ShowDialog();
  }
  internal async Task<object> CaptureComponentReview(string path){
   var panel=new ComponentPanel(()=>{}){Width=466};
   System.Windows.Documents.TextElement.SetFontFamily(panel,FontFamily);
   System.Windows.Documents.TextElement.SetFontSize(panel,14);
   Appearance.Fill(panel.Resources);
   var data=await panel.RunCheck();
   if(data==null)throw new InvalidOperationException("Inspection did not complete");
   panel.Measure(new Size(466,double.PositiveInfinity));panel.Arrange(new Rect(panel.DesiredSize));panel.UpdateLayout();
   var image=new RenderTargetBitmap((int)Math.Ceiling(panel.ActualWidth*1.5),(int)Math.Ceiling(panel.ActualHeight*1.5),144,144,PixelFormats.Pbgra32);
   image.Render(panel);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
   using(var file=File.Create(path))png.Save(file);
   return new{rows=DeploymentReview.Summarize(data),status=data["offlineInspection"],matched=data["matchedFiles"],native=data["nativeModulesStarted"],height=panel.ActualHeight};
  }
 }
}
