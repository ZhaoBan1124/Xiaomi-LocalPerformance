using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using LocalPerformance;

// One window. Progress changes only when a verified setup stage moves forward.
internal sealed class SetupWindow:Form {
 readonly SetupBootstrap setup;
 readonly bool zh=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh";
 readonly Label headline,detail,note,percent;
 readonly Button primary;
 sealed class StageBar:Control {
  int value;
  public int Value{get{return value;}set{this.value=Math.Max(0,Math.Min(value,100));AccessibleDescription=this.value+"%";Invalidate();}}
  public StageBar(){DoubleBuffered=true;AccessibleRole=AccessibleRole.ProgressBar;TabStop=false;Name="install-progress";}
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   var track=new Rectangle(0,0,Width-1,Height-1);
   using(var path=Round(track,track.Height/2))
   using(var muted=new SolidBrush(Color.FromArgb(231,237,244)))
   using(var ink=new SolidBrush(value==100?Positive:Accent)){
    e.Graphics.FillPath(muted,path);
    if(value>0){
     var clip=e.Graphics.Save();
     if(value<100)e.Graphics.SetClip(new Rectangle(0,0,Math.Max(1,Width*value/100),Height));
     e.Graphics.FillPath(ink,path);e.Graphics.Restore(clip);
    }
   }
  }
 }
 static GraphicsPath Round(Rectangle r,int radius){
  int d=Math.Max(2,Math.Min(radius*2,Math.Min(r.Width,r.Height)));
  var path=new GraphicsPath();
  path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
  path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
  path.CloseFigure();return path;
 }
 sealed class PrimaryButton:Button{
  bool hovered,down;
  protected override void OnMouseEnter(EventArgs e){hovered=true;base.OnMouseEnter(e);Invalidate();}
  protected override void OnMouseLeave(EventArgs e){hovered=down=false;base.OnMouseLeave(e);Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){down=true;base.OnMouseDown(e);Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   if(SystemInformation.HighContrast){base.OnPaint(e);return;}
   var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=Round(new Rectangle(0,0,Width-1,Height-1),Math.Max(5,Height/5)))
   using(var b=new SolidBrush(!Enabled?Color.FromArgb(91,116,158):down?FlatAppearance.MouseDownBackColor:hovered?FlatAppearance.MouseOverBackColor:Accent))
     g.FillPath(b,path);
   TextRenderer.DrawText(g,Text,Font,ClientRectangle,Color.White,TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(6,6,Width-12,Height-12),Color.White,Accent);
  }
 }
 readonly StageBar bar;
 readonly PictureBox logo;
 bool busy,done,failed;
 static readonly Color Ink=Color.FromArgb(27,37,55),Muted=Color.FromArgb(74,90,109),
   Accent=Color.FromArgb(27,93,212),Positive=Color.FromArgb(9,122,90),Warning=Color.FromArgb(151,85,0);
 public int ResultCode{get;private set;}
 string Lang(string cn,string en){return zh?cn:en;}
 Label TextAt(string label,int x,int y,int w,int h,float size,bool bold,Color color){
  var l=new Label{Text=label,Location=new Point(x,y),Size=new Size(w,h),ForeColor=color,
    Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),
    BackColor=Color.Transparent,UseMnemonic=false,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
  Controls.Add(l);return l;
 }
 protected override void Dispose(bool disposing){
  if(disposing&&logo!=null&&logo.Image!=null){logo.Image.Dispose();logo.Image=null;}
  base.Dispose(disposing);
 }
 public SetupWindow(SetupBootstrap runner){
  setup=runner;ResultCode=2;
  SuspendLayout();
  AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
  Font=new Font(zh?"Microsoft YaHei UI":"Segoe UI",10f);
  Text="Xiaomi-LocalPerformance  ·  "+Lang("安装","Setup");
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  ClientSize=new Size(522,345);FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false;MinimizeBox=true;StartPosition=FormStartPosition.CenterScreen;
  BackColor=Color.White;DoubleBuffered=true;
  Bitmap logoImage;
  using(var input=typeof(SetupWindow).Assembly.GetManifestResourceStream("SetupImage"))
  using(var original=Image.FromStream(input))logoImage=new Bitmap(original);
  logo=new PictureBox{Image=logoImage,SizeMode=PictureBoxSizeMode.Zoom,Location=new Point(29,27),Size=new Size(56,56)};
  Controls.Add(logo);
  TextAt("Xiaomi-LocalPerformance",101,23,398,35,16,true,Ink);
  TextAt(ReleaseIdentity.Display+"   ·   Windows x64",103,57,380,24,9.5f,false,Muted);
  Controls.Add(new Panel{BackColor=Color.FromArgb(231,235,242),Location=new Point(30,105),Size=new Size(462,1)});
  headline=TextAt(Lang("正在检查设备兼容性…","Checking compatibility…"),30,119,461,32,12,true,Ink);
  detail=TextAt("",30,153,461,58,9.4f,false,Muted);
  bar=new StageBar{Value=0,Visible=false,Location=new Point(32,222),Size=new Size(407,9),AccessibleName=Lang("安装进度","Progress")};
  Controls.Add(bar);
  percent=TextAt("",439,213,53,26,9.5f,false,Muted);percent.TextAlign=ContentAlignment.MiddleRight;
  note=TextAt(Lang("性能与 AI 功能需启用本机小米组件。","Performance and AI require optional local Xiaomi components."),30,255,300,60,9f,false,Muted);
  primary=new PrimaryButton{Location=new Point(346,265),Size=new Size(146,44),BackColor=Accent,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,
     Text=Lang("正在检查","Checking"),Enabled=false,UseVisualStyleBackColor=false,Cursor=Cursors.Hand,Font=new Font(Font.FontFamily,10.5f,FontStyle.Bold)};
  primary.FlatAppearance.BorderSize=0;
  primary.FlatAppearance.MouseOverBackColor=Color.FromArgb(18,74,180);
  primary.FlatAppearance.MouseDownBackColor=Color.FromArgb(10,58,151);
  Controls.Add(primary);
  AcceptButton=primary;primary.Click+=Proceed;
  Shown+=Prepare;FormClosing+=(s,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
  ResumeLayout(false);
 }
 void Status(string heading,string body,string caption,Color color){
  headline.Text=heading;headline.ForeColor=color;detail.Text=body;primary.Text=caption;
  primary.Enabled=!busy;
 }
 void Progress(int n){
  if(IsDisposed||Disposing)return;
  if(InvokeRequired){BeginInvoke(new Action<int>(Progress),n);return;}
  bar.Value=n;percent.Text=n+"%";
  if(n<100)headline.Text=n<15?Lang("正在校验安装包","Checking setup integrity"):
    n<58?Lang("正在准备应用文件","Preparing application files"):
    n<70?Lang("正在检查系统依赖","Checking dependencies"):
    n<87?Lang("正在验证新版本","Verifying the new build"):Lang("正在完成安装","Finishing setup");
 }
 void Failure(Exception ex){
  busy=false;failed=true;ResultCode=done?3:1;bar.Visible=percent.Visible=false;
  Status(done?Lang("已安装，启动未完成","Installed, launch failed"):Lang("未能完成安装","Could not complete setup"),ex.Message,Lang("关闭","Close"),Color.FromArgb(176,48,42));
  if(done)note.Text=Lang("请从已安装的应用重新启动。","Reopen the installed application.");
 }
 async void Prepare(object sender,EventArgs args){
  busy=true;
  try{
   await Task.Run((Action)setup.Preview);
   if(IsDisposed)return;
   busy=false;
   bool upgrade=setup.ActionName=="upgrade",current=setup.ActionName=="current",known=setup.Device.Reference;
   string caption=current?Lang("检查并打开","Verify and open"):upgrade?Lang("升级","Upgrade"):Lang("安装","Install");
   string summary=known?Lang("已识别 Redmi 笔记本","Redmi notebook detected"):Lang("已确认品牌，当前机型尚未完整适配","Brand recognized. Limited model support");
   string description=current?Lang("当前已安装相同版本。将先校验文件。","This version is already installed. Files will be checked."):
    upgrade?Lang("保留设置并备份旧版。","Keeps settings and the previous build."):
    setup.DefaultActions?Lang("将创建桌面快捷方式，登录后在后台运行。","Adds a desktop shortcut and starts in the background at sign-in."):
       Lang("将按指定的安装选项配置。","Applies the selected installation options.");
   if(upgrade&&setup.Running)description+=Lang(" 升级时会重新打开 V2。"," V2 will reopen.");
   if(setup.UsesPreferences&&!current)description+=Lang(" 仅迁移缺少的主题与 Insert 设置。"," Imports missing theme and Insert preferences.");
   if(setup.MissingWebView)description+=Lang(" 需要联网安装微软 WebView2。"," Needs internet for Microsoft WebView2.");
   bar.Value=0;bar.Visible=false;percent.Visible=false;
   Status(summary,description,caption,known?Positive:Warning);
   if(!known)note.Text=Lang("此机型的硬件控制未适配，可使用 Windows 电池信息。","Windows battery information only. Hardware controls are unavailable on this model.");
   primary.Focus();
  }catch(Exception e){Failure(e);}
 }
 async void Proceed(object sender,EventArgs args){
  if(busy)return;
  if(failed){Close();return;}
  try{
   if(done){setup.Launch();Close();return;}
   busy=true;primary.Enabled=false;primary.Text=Lang("请稍候","Working");
   bar.Visible=percent.Visible=true;headline.ForeColor=Ink;Progress(1);
   detail.Text=Lang("完成前请勿关闭安装程序。","Keep setup open while these steps finish.");
   int result=await Task.Run(()=>setup.Install(true,Progress));
   busy=false;ResultCode=result;
   if(result==2){Close();return;}
   if(result==3){done=true;Failure(new Exception(Lang("应用未自动重新启动。","The app did not reopen.")));return;}
   if(result!=0)throw new InvalidOperationException(Lang("未能确认安装结果。","Unconfirmed setup result."));
   Progress(100);done=true;
   if(setup.ActionName=="current"){setup.Launch();Close();return;}
   Status(setup.ActionName=="upgrade"?Lang("升级完成","Upgrade complete"):Lang("安装完成","Installation complete"),
    Lang("已核对应用文件，可以开始使用。","Application files verified. Ready to open."),
    Lang("启动应用","Open app"),Positive);
  }catch(Exception e){Failure(e);}
 }
}
