using System;
using System.IO;using System.Windows.Documents;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using F=System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

partial class Widget {
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string name="CodexWeeklyWidget";
 static string command="\""+F.Application.ExecutablePath+"\"";
 static string home=Environment.GetEnvironmentVariable("CODEX_HOME")??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
 static string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),name,"settings.json");
 static JavaScriptSerializer json=new JavaScriptSerializer();
 public class Sample { public double used_percent; public long resets_at; public int window_minutes; public DateTime stamp; }
 public class Limits {public string limit_id; public Sample primary,secondary;}
 public class Payload {public string type; public Limits rate_limits;}
 public class Record {public string timestamp; public Payload payload;}
 public class Options {public bool pin,alerts,skipUpdates; public double x=-99999,y; public long cycle; public int warned; public Sample last;}
 static Options opt=new Options();
 static Window w;
 static F.NotifyIcon tray;
 static F.ContextMenuStrip menu;
 static bool busy,error;
 static string status="Looking for local usage";
 static T Find<T>(string id) where T:class {return w.FindName(id) as T;}
 static TextBlock Label(string id){return Find<TextBlock>(id);}
 static Sample Parse(string line){
 if(!line.Contains("\"token_count\"")||!line.Contains("\"rate_limits\""))return null;
 try{
 var r=new JavaScriptSerializer().Deserialize<Record>(line);
 if(r.payload.type!="token_count" || r.payload.rate_limits.limit_id!="codex")return null;
 var l=r.payload.rate_limits;
 var s=new[]{l.primary,l.secondary}.FirstOrDefault(a=>a!=null&&a.window_minutes==10080&&a.resets_at>0&&a.used_percent>=0&&a.used_percent<=100);
 if(s!=null){s.stamp=DateTimeOffset.Parse(r.timestamp).UtcDateTime;DateTimeOffset.FromUnixTimeSeconds(s.resets_at);}
 return s;
 }catch{return null;}
 }
 static Sample ReadLatest(DateTime since){
 Sample best=null;
 var root=new DirectoryInfo(Path.Combine(home,"sessions"));
 var days=root.GetDirectories("20??").OrderByDescending(d=>d.Name).Take(2).SelectMany(y=>y.GetDirectories()).OrderByDescending(d=>d.FullName).Take(3).SelectMany(m=>m.GetDirectories()).OrderByDescending(d=>d.FullName).Take(10);
 foreach(var f in days.SelectMany(d=>d.GetFiles("rollout-*.jsonl")).OrderByDescending(a=>a.LastWriteTimeUtc).Take(24)){
 if(f.LastWriteTimeUtc.AddSeconds(2)<since)break;
 using(var stream=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 long end=stream.Length;
 string carry="";
 while(end>0 && stream.Length-end<4194304){
 int n=(int)Math.Min(end,65536);end-=n;stream.Position=end;
 byte[] buf=new byte[n];int got=stream.Read(buf,0,n);
 var lines=(Encoding.UTF8.GetString(buf,0,got)+carry).Split('\n');
 carry=lines[0];
 for(int i=lines.Length-1;i>=(end==0?0:1);i--){
 var s=Parse(lines[i]);if(s==null)continue;
 if(s.stamp>since){best=s;since=s.stamp;}
 end=0;break;
 }
 }
 }
 }
 return best;
 }
 static void Save(){
 try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllText(settings,json.Serialize(opt));}
 catch{status="Could not save preferences";error=true;}
 }
 static int Level(double p){return p>=95?95:p>=90?90:p>=75?75:0;}
 static void Check(){
 if(busy)return;busy=true;
 var since=opt.last==null?DateTime.MinValue:opt.last.stamp;
 Task.Run(()=>ReadLatest(since)).ContinueWith(t=>w.Dispatcher.BeginInvoke(new Action(()=>{
 busy=false;error=t.IsFaulted;
 if(error){var ex=t.Exception;status="Cannot read logs - showing last report";}
 else if(t.Result!=null){
 var a=t.Result;opt.last=a;
 int level=Level(a.used_percent);
 if(opt.cycle!=a.resets_at){opt.cycle=a.resets_at;opt.warned=0;}
 if(level>opt.warned){
 opt.warned=level;
 if(opt.alerts&&a.resets_at>DateTimeOffset.UtcNow.ToUnixTimeSeconds())
 tray.ShowBalloonTip(5000,"Codex weekly usage",a.used_percent+"% used. "+(100-a.used_percent)+"% remaining.",F.ToolTipIcon.Info);
 }
 Save();
 }
 Draw();
 })));
 }
 static void Draw(){
 var a=opt.last;
 bool valid=a!=null&&a.resets_at>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
 string pct=valid?a.used_percent.ToString("0.##")+"%":"--";
 var color=(Brush)new BrushConverter().ConvertFromString(!valid?"#8995A9":a.used_percent>=90?"#FF797E":a.used_percent>=75?"#FFB45F":"#58DEB0");
 Label("pct").Text=pct;Label("pct").Foreground=color;
 var fill=Find<Border>("fill");fill.Background=color;fill.Width=valid?252*a.used_percent/100:0;
 Label("left").Text=valid?(100-a.used_percent).ToString("0.##")+"% left":"Awaiting report";
 Label("stamp").Text=error?status:a==null?"Waiting for Codex usage": "Reported "+a.stamp.ToLocalTime().ToString("MMM d, h:mm tt");
 Label("stamp").Foreground=error?Brushes.Orange:Brushes.LightSlateGray;
 if(valid){
 var reset=DateTimeOffset.FromUnixTimeSeconds(a.resets_at).LocalDateTime;
 var t=DateTimeOffset.FromUnixTimeSeconds(a.resets_at)-DateTimeOffset.Now;
 Label("clock").Text=String.Format("{0}d {1:00}h {2:00}m {3:00}s",t.Days,t.Hours,t.Minutes,t.Seconds);
 Label("date").Text=reset.ToString("ddd, MMM d  ·  h:mm tt");
 }else{Label("clock").Text="--";Label("date").Text="Next Codex report will update usage";}
 tray.Text="Codex weekly usage · "+pct+(valid?" used":"");
 }
 static F.ToolStripMenuItem Add(string title,Action action){
 var item=new F.ToolStripMenuItem(title);item.Click+=(s,e)=>action();menu.Items.Add(item);return item;
 }
 static bool Startup(){using(var k=Registry.CurrentUser.OpenSubKey(run)){return k!=null&&(string)k.GetValue(name)==command;}}
 static void Show(){w.Show();w.Activate();Check();}
 static void Position(){
 var area=SystemParameters.WorkArea;
 w.Left=area.Right-w.Width-18;w.Top=area.Top+18;
 }
 static void Setup(){
 menu=new F.ContextMenuStrip();
 tray=new F.NotifyIcon{Icon=System.Drawing.SystemIcons.Application,ContextMenuStrip=menu,Visible=true};
 tray.MouseClick+=(s,e)=>{if(e.Button==F.MouseButtons.Left)Show();};
 Add("Show widget",Show);
 Add("Refresh",Check);
 var update=Add("Check for updates (v"+Current+")",()=>UpdateCheck(true));
 var auto=Add("Check on startup",()=>{opt.skipUpdates=!opt.skipUpdates;Save();});
 Add("Move to primary screen",()=>{Position();Show();});
 menu.Items.Add(new F.ToolStripSeparator());
 var pin=Add("Always on top",()=>{w.Topmost=opt.pin=!opt.pin;Save();});
 var alerts=Add("Alerts at 75%, 90%, 95%",()=>{opt.alerts=!opt.alerts;Save();});
 var start=Add("Start with Windows",()=>{
 try{bool on=Startup();using(var k=Registry.CurrentUser.CreateSubKey(run)){if(on)k.DeleteValue(name,false);else k.SetValue(name,command);}}
 catch(Exception ex){MessageBox.Show(ex.Message);}
 });
 menu.Opening+=(s,e)=>{auto.Checked=!opt.skipUpdates;update.Enabled=!checking;pin.Checked=opt.pin;alerts.Checked=opt.alerts;start.Checked=Startup();};
 menu.Items.Add(new F.ToolStripSeparator());Add("Hide to tray",()=>w.Hide());Add("Exit",()=>w.Close());
 Label("more").MouseLeftButtonDown+=(s,e)=>{e.Handled=true;menu.Show(F.Cursor.Position);};
 Label("hide").MouseLeftButtonDown+=(s,e)=>{e.Handled=true;w.Hide();};
 w.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed){w.DragMove();opt.x=w.Left;opt.y=w.Top;Save();}};
 w.Closed+=(s,e)=>{closed=true;tray.Visible=false;tray.Dispose();menu.Dispose();};
 }
 const string layout=@"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Title='Codex Weekly' Width='292' Height='222' AllowsTransparency='True' Background='Transparent' WindowStyle='None' ResizeMode='NoResize' ShowInTaskbar='False' Foreground='#F4F7FF' FontFamily='Segoe UI' UseLayoutRounding='True'>
 <Border Background='#F2141923' BorderBrush='#454F61' BorderThickness='1' CornerRadius='18' Padding='19,13'>
 <StackPanel>
 <Grid Height='24'>
 <TextBlock FontWeight='SemiBold' FontSize='14' VerticalAlignment='Center'><Run Foreground='#79CBFF'>❯_ </Run> Codex weekly</TextBlock>
 <StackPanel Orientation='Horizontal' HorizontalAlignment='Right'>
 <TextBlock Name='hide' ToolTip='Hide to tray' Background='Transparent' Cursor='Hand' Width='30' TextAlignment='Center' FontSize='16'>−</TextBlock>
 <TextBlock Name='more' ToolTip='Settings' Background='Transparent' Cursor='Hand' Width='24' TextAlignment='Center' FontSize='16'>•••</TextBlock>
 </StackPanel></Grid>
 <Grid Margin='0,4,0,0'><StackPanel Orientation='Horizontal'><TextBlock Name='pct' FontSize='32' FontWeight='SemiBold'/><TextBlock Margin='6,0,0,6' VerticalAlignment='Bottom' Foreground='#BCC7D9'>used</TextBlock></StackPanel>
 <TextBlock Name='left' HorizontalAlignment='Right' VerticalAlignment='Bottom' Margin='0,0,0,6' FontSize='14'/></Grid>
 <Border Background='#333D50' Height='7' CornerRadius='4' Margin='0,6,0,17'><Border Name='fill' HorizontalAlignment='Left' CornerRadius='4'/></Border>
 <Grid><TextBlock Foreground='#BCC7D9' VerticalAlignment='Center' FontSize='13'>Resets in</TextBlock><TextBlock Name='clock' FontFamily='Consolas' FontSize='17' HorizontalAlignment='Right'/></Grid>
 <TextBlock Name='date' Margin='0,5,0,12' Foreground='#D0DAEA' FontSize='13'/>
 <Border Height='1' Background='#333D50'/>
 <TextBlock Name='stamp' Margin='0,9,0,0' FontSize='11'/>
 </StackPanel></Border></Window>";
 [STAThread] static int Main(string[] args){
 w=(Window)XamlReader.Parse(layout);
 if(args.Contains("--test")){
 if(!TestUpdates())return 3;
 var a=Parse(@"{""timestamp"":""2025-01-01T12:00:00Z"",""payload"":{""type"":""token_count"",""rate_limits"":{""limit_id"":""codex"",""secondary"":{""window_minutes"":10080,""used_percent"":42,""resets_at"":2000000000}}}}");
 if(a==null||a.used_percent!=42||Level(74)!=0||Level(75)!=75||Level(90)!=90||Level(95)!=95)return 1;
 a.stamp=DateTime.Now.Date.AddHours(9).ToUniversalTime();a.resets_at=DateTimeOffset.Now.AddDays(3).AddHours(4).ToUnixTimeSeconds();opt.last=a;tray=new F.NotifyIcon();Draw();
 Label("clock").Text="3d 04h 00m 00s";Label("date").Text="Thu, Jan 9  ·  1:00 PM";Label("stamp").Text="Reported Jan 6, 9:00 AM";var panel=(Border)w.Content;w.Content=null;TextElement.SetForeground(panel,Brushes.White);TextElement.SetFontFamily(panel,w.FontFamily);panel.Measure(new Size(292,222));panel.Arrange(new Rect(0,0,292,222));panel.UpdateLayout();
 var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(292,222,96,96,PixelFormats.Pbgra32);bmp.Render(panel);w.Content=panel;
 var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var file=File.Create("preview.png"))png.Save(file);
 a.resets_at=1;Draw();return Label("pct").Text=="--"?0:2;
 }
 bool first;
 using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\CodexWidgetShow",out first)){
 if(!first && args.Contains("--updated")){
 signal.Dispose();
 for(int attempt=0;attempt<100;attempt++){
 System.Threading.Thread.Sleep(100);
 EventWaitHandle old;
 if(!EventWaitHandle.TryOpenExisting("Local\\CodexWidgetShow",out old))return Main(new string[0]);
 old.Dispose();
 }
 return 4;
 }
 if(!first){signal.Set();return 0;}
 try{opt=json.Deserialize<Options>(File.ReadAllText(settings))??new Options();}catch{}
 Position();
 if(opt.x>=SystemParameters.VirtualScreenLeft&&opt.x+292<=SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth&&opt.y>=SystemParameters.VirtualScreenTop&&opt.y+222<=SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight){w.Left=opt.x;w.Top=opt.y;}
 w.Topmost=opt.pin;Setup();Draw();
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};int ticks=0;
 timer.Tick+=(s,e)=>{if(signal.WaitOne(0))Show();Draw();if(++ticks%15==0)Check();};timer.Start();
 w.Loaded+=(s,e)=>{Check();if(!opt.skipUpdates)UpdateCheck(false);};
 return new Application().Run(w);
 }
 }
}
