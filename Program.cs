using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Linq;
using System.Threading;

class Farm {
 public bool English {get;set;}
 public int Minutes {get;set;}=60;
 public int[] Rates {get;set;}=[12,14,24];
 public bool[] Enabled {get;set;}=[true,true,true];
 public DateTime? End {get;set;}
 public bool Floating {get;set;}=true;
 public int? X {get;set;}
 public int? Y {get;set;}
 public bool ControlModifier {get;set;}
 public int Key {get;set;}=(int)Keys.G;
 public int Bonus()=>Rates.Where((r,i)=>Enabled[i]).Sum();
 public int Duration()=> (int)Math.Ceiling(Minutes*6000d/(100+Bonus()));
 public int Left(DateTime now)=>End.HasValue?Math.Max(0,(int)Math.Ceiling((End.Value-now).TotalSeconds)):-1;
}
class FloatBar:Form {
 protected override bool ShowWithoutActivation => true;
 protected override CreateParams CreateParams
 {
  get
  {
   var parameters = base.CreateParams;
   parameters.ExStyle |= 0x08080080; // No activation, layered tool window.
   return parameters;
  }
 }
}
partial class PanelForm:Form {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,int key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 static readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FarmMate","settings.json");
 static Color ink=Color.FromArgb(19,25,31), card=Color.FromArgb(35,45,54), mint=Color.FromArgb(112,231,174);
 Farm f=new();
 FloatBar bar=new(){TopMost=true,ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Opacity=.94,BackColor=ink};
 NotifyIcon tray=new(){Text="FarmMate"};
 Label time,summary,status,shortcut;
 Button harvest,mini;
 Label shortcutBadge;
 Panel resetTrack, resetFill;
 const int FloatingWidth = 92;
 const int GripHeight = 20;
 const int CountdownHeight = 31;
 const int ShortcutHeight = 21;
 const int ProgressHeight = 4;
 Label dragGrip;
 readonly ToolTip overlayTip = new();
 readonly Font compactOverlayFont = new("Segoe UI", 8.25f, FontStyle.Bold);
 readonly Font countdownOverlayFont = new("Segoe UI", 12, FontStyle.Bold);
 Point? dragOffset;
 Point dragStart;
 const int FloatingHeight = GripHeight + CountdownHeight + ShortcutHeight + ProgressHeight;
 static readonly TimeSpan ResetDelay = TimeSpan.FromSeconds(3);
 Button[] tiles=new Button[3];
 CheckBox floating;
 Button growthSettings, adjustTime, aboutButton, languageButton;
 ContextMenuStrip menu;
 ToolStripMenuItem openItem, harvestItem, overlayItem, aboutItem, exitItem;
 string T(string persian, string english) => f.English ? english : persian;
 RightToLeft ReadingDirection => f.English ? RightToLeft.No : RightToLeft.Yes;
 string ModuleName(int index) => index switch
 {
  0 => T("فن", "Fan"),
  1 => T("واترپمپ", "Water pump"),
  _ => T("لامپ UV", "UV lamp")
 };
 DateTime? resetAt;
 const int HotkeyId=1;
 const int HotkeyMessage=0x0312;
 const uint Alt=0x0001, ControlModifier=0x0002, NoRepeat=0x4000;
 bool quitting,registered;
 readonly bool testMode;

 System.Windows.Forms.Timer timer=new(){Interval=250};
 static string Clock(int seconds)=>$"{seconds/60:00}:{seconds%60:00}";
 static T Put<T>(Form host,T item,string caption,int x,int y,int w,int h,float size=11) where T:Control{
  item.SetBounds(x,y,w,h);item.Text=caption;item.Font=new Font("Segoe UI",size,FontStyle.Bold);
  item.ForeColor=Color.WhiteSmoke;
  if(item is Label label)label.TextAlign=ContentAlignment.MiddleCenter;
  if(item is Button b){b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=card;b.Cursor=Cursors.Hand;}
  host.Controls.Add(item);return item;
 }
 Button ActionButton(string title,int x,int y,int w,Action action){
  var b=Put(this,new Button(),title,x,y,w,42);b.Click+=(_,_)=>action();return b;
 }
 public PanelForm(bool testMode=false){
  this.testMode=testMode;
  using var iconStream=typeof(Farm).Assembly.GetManifestResourceStream("FarmMate.FarmMate.ico");
  Icon=new Icon(iconStream);
  tray.Icon=Icon;
  BackColor=ink;ClientSize=new Size(404,570);
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  bool first=!File.Exists(file);
  if(!first&&!testMode)try{f=JsonSerializer.Deserialize<Farm>(File.ReadAllText(file));if(f.Rates?.Length!=3||f.Enabled?.Length!=3)throw new Exception();}
  catch{f=new();first=true;MessageBox.Show("تنظیمات خوانده نشد. مقادیر اولیه بارگذاری شدند.\nCould not load settings. Defaults were restored.");}
  status=Put(this,new Label(),"",12,10,380,30);
  time=Put(this,new Label(),"",12,40,380,74,36);
  harvest=ActionButton("",22,126,360,Record);harvest.BackColor=mint;harvest.ForeColor=ink;
  summary=Put(this,new Label(),"",10,183,384,32);
  using var stream=typeof(Farm).Assembly.GetManifestResourceStream("FarmMate.modules.png");
  using var source=new Bitmap(stream);
  for(int i=0;i<3;i++){
   int index=i;
   var tile=tiles[i]=Put(this,new Button(),"",22+i*122,224,116,132,10);
   using var crop=source.Clone(new Rectangle(1+i*130,0,122,121),source.PixelFormat);
   tile.Image=new Bitmap(crop,84,84);tile.TextImageRelation=TextImageRelation.ImageAboveText;
   tile.FlatAppearance.BorderSize=2;
   tile.Click+=(_,_)=>{f.Enabled[index]=!f.Enabled[index];Save();RefreshView();};
  }
  growthSettings=ActionButton("",22,374,174,Settings);
  adjustTime=ActionButton("",208,374,174,Adjust);
  floating=Put(this,new CheckBox{Checked=f.Floating},"",22,428,360,36);
  floating.CheckedChanged+=(_,_)=>{f.Floating=floating.Checked;Save();RefreshView();};
  shortcut=Put(this,new Label(),"",6,477,392,34,10);
  aboutButton=ActionButton("",22,515,248,ShowAbout);
  languageButton=ActionButton("",282,515,100,()=>{
   f.English=!f.English;
   Save();
   ApplyLanguage();
  });
  mini = Put(bar, new Button { Padding = Padding.Empty }, "", 0, GripHeight, FloatingWidth, CountdownHeight, 12);
  shortcutBadge = Put(bar, new Label(), "", 0, GripHeight + CountdownHeight, FloatingWidth, ShortcutHeight, 8);
  shortcutBadge.RightToLeft = RightToLeft.No;
  shortcutBadge.ForeColor = Color.Gainsboro;
  resetTrack = Put(bar, new Panel { BackColor = card }, "", 0, FloatingHeight - ProgressHeight, FloatingWidth, ProgressHeight);
  resetFill = new Panel { BackColor = mint, Height = resetTrack.Height };
  resetTrack.Controls.Add(resetFill);
  bar.ClientSize = new Size(FloatingWidth, FloatingHeight);
  dragGrip = Put(bar, new Label
  {
   BackColor = card,
   ForeColor = mint,
   Cursor = Cursors.SizeAll,
   AccessibleRole = AccessibleRole.Grip
  }, "", 0, 0, FloatingWidth, GripHeight);
  dragGrip.Paint += DrawDragGrip;
  dragGrip.MouseDown += BeginBarDrag;
  dragGrip.MouseMove += MoveBarWithPointer;
  dragGrip.MouseUp += (_, e) =>
  {
   if (e.Button == MouseButtons.Left && dragGrip.Capture)
    dragGrip.Capture = false;
  };
  dragGrip.MouseCaptureChanged += (_, _) =>
  {
   if (!dragGrip.Capture)
    FinishBarDrag();
  };
  mini.Click += (_, _) =>
  {
   if (resetAt.HasValue || f.Left(DateTime.UtcNow) == 0)
    Record();
  };
  resetTrack.Click += (_, _) => Record();
  resetFill.Click += (_, _) => Record();
  if (f.X is int savedX && f.Y is int savedY)
  {
   var savedLocation = new Point(savedX, savedY);
   bar.Location = ClampBarLocation(savedLocation, Screen.FromRectangle(new Rectangle(savedLocation, bar.Size)).WorkingArea);
  }
  else
  {
   var workArea = Screen.FromPoint(MousePosition).WorkingArea;
   bar.Location = ClampBarLocation(new Point(workArea.Right - bar.Width - 12, workArea.Top + 96), workArea);
  }
  menu = new ContextMenuStrip();
  tray.ContextMenuStrip = menu;
  mini.ContextMenuStrip = menu;
  shortcutBadge.ContextMenuStrip = menu;
  dragGrip.ContextMenuStrip = menu;
  bar.ContextMenuStrip = menu;
  openItem = AddMenuItem(Open);
  harvestItem = AddMenuItem(Record);
  overlayItem = AddMenuItem(() => floating.Checked = !floating.Checked);
  menu.Items.Add(new ToolStripSeparator());
  aboutItem = AddMenuItem(() => { Open(); ShowAbout(); });
  exitItem = AddMenuItem(() => { quitting = true; Close(); });
  tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)Open();};tray.Visible=!testMode;
  FormClosing+=(_,e)=>{if(!testMode&&!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
  FormClosed+=(_,_)=>{timer.Stop();tray.Dispose();overlayTip.Dispose();bar.Dispose();compactOverlayFont.Dispose();countdownOverlayFont.Dispose();menu.Dispose();};
  Bind();ApplyLanguage();timer.Tick+=(_,_)=>RefreshView();timer.Start();RefreshView();
  if(first&&!testMode)Open();
 }
 ToolStripMenuItem AddMenuItem(Action action)
 {
  var item = new ToolStripMenuItem();
  item.Click += (_, _) => action();
  menu.Items.Add(item);
  return item;
 }
 void ApplyLanguage()
 {
  Text = T("FarmMate  •  گلخانه", "FarmMate  •  Greenhouse");
  growthSettings.Text = T("تنظیمات رشد", "Growth settings");
  adjustTime.Text = T("اصلاح زمان", "Adjust timer");
  floating.Text = T("نمایش روی بازی", "Show floating timer");
  floating.RightToLeft = ReadingDirection;
  dragGrip.AccessibleName = T("دستگیرهٔ جابه‌جایی تایمر", "Timer drag handle");
  overlayTip.SetToolTip(dragGrip, T("برای جابه‌جایی پنل بکشید", "Drag to move the timer"));
  aboutButton.Text = T("راهنما و درباره", "Help and About");
  languageButton.Text = T("English", "فارسی");
  menu.RightToLeft = ReadingDirection;
  openItem.Text = T("پنل اصلی", "Open dashboard");
  overlayItem.Text = T("نمایش تایمر شناور", "Show floating timer");
  aboutItem.Text = aboutButton.Text;
  exitItem.Text = T("خروج", "Exit");
  RefreshView();
 }
 void Open(){Show();WindowState=FormWindowState.Normal;Activate();}
 void Save(){
  if(testMode)return;
  try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file+".tmp",JsonSerializer.Serialize(f));File.Move(file+".tmp",file,true);}
  catch(IOException){MessageBox.Show(T("ذخیرهٔ تنظیمات انجام نشد.", "Could not save settings."));}
 }
 void Bind()
 {
  if (registered)
   UnregisterHotKey(Handle, HotkeyId);

  uint modifiers = Alt | NoRepeat;
  if (f.ControlModifier)
   modifiers |= ControlModifier;

  registered = f.Key != 0 && RegisterHotKey(Handle, HotkeyId, modifiers, f.Key);
 }
 string HotkeyChord => (f.ControlModifier ? "Ctrl + Alt + " : "Alt + ") + (Keys)f.Key;
 void RefreshHotkeyLabel()
 {
  string chord = HotkeyChord;
  shortcut.Text = f.Key == 0 ? T("میان‌بر خاموش است", "Shortcut disabled") : registered
   ? $"{chord}   •   {T("ثبت برداشت", "Log harvest")}"
   : T($"ثبت نشد ({chord})؛ کلید دیگری انتخاب کنید", $"{chord} unavailable. Choose another shortcut.");
 }
 protected override void WndProc(ref Message message)
 {
  if (message.Msg == HotkeyMessage && message.WParam.ToInt64() == HotkeyId)
  {
   if (registered && Enabled && !resetAt.HasValue)
    Record();
   return;
  }

  base.WndProc(ref message);
 }
 void Record()
 {
  resetAt = resetAt.HasValue ? null : DateTime.UtcNow + ResetDelay;
  RefreshView();
 }

 void FinishPendingReset(DateTime now)
 {
  if (resetAt is not DateTime deadline || now < deadline)
   return;

  resetAt = null;
  f.End = deadline.AddSeconds(f.Duration());
  Save();
 }

 void RefreshView(){
  var now = DateTime.UtcNow;
  FinishPendingReset(now);
  int left = f.Left(now);
  bool pending = resetAt.HasValue;
  status.Text = left < 0
   ? T("بعد از برداشت آخرین گل، تایمر را شروع کنید", "Start the timer after harvesting the last plant")
   : left == 0
    ? T("آمادهٔ برداشت", "Ready to harvest")
    : $"{T("برداشت بعدی", "Next harvest")}   {f.End.Value.ToLocalTime():HH:mm:ss}";
  time.Text = left < 0 ? Clock(f.Duration()) : Clock(left);
  time.ForeColor = left > 0 && left <= 60 ? Color.Gold : mint;
  harvest.Text = pending ? T("برای لغو ریست تایمر کلیک کنید", "Click to cancel timer reset") : T("برداشت کردم", "Log harvest");
  harvestItem.Text = harvest.Text;
  overlayItem.Checked = f.Floating;
  var percent = T("٪", "%");
  summary.Text = $"{T("دورهٔ بعد", "Next cycle")}   {Clock(f.Duration())}     •     {T("افزایش سرعت", "Growth bonus")}   {f.Bonus()}{percent}";
  for(int i=0;i<3;i++){
   tiles[i].Text=(f.Enabled[i]?"✓ ":"")+ModuleName(i)+" "+f.Rates[i]+percent;
   tiles[i].FlatAppearance.BorderColor=f.Enabled[i]?mint:card;
  }
  RefreshHotkeyLabel();
  tray.Text = "FarmMate  " + (left <= 0 ? status.Text : time.Text);
  mini.Text = pending ? T("برای لغو\nریست تایمر\nکلیک کنید", "Click to cancel\ntimer reset")
   : left == 0 ? T("برداشت کردم", "Log harvest") : time.Text;
  mini.AccessibleName = pending ? harvest.Text : mini.Text;
  bool showShortcut = registered && !pending;
  int contentHeight = CountdownHeight + ShortcutHeight;
  mini.Height = showShortcut ? CountdownHeight : contentHeight;
  mini.Font = pending || left == 0 ? compactOverlayFont : countdownOverlayFont;
  shortcutBadge.Text = showShortcut ? HotkeyChord : "";
  shortcutBadge.Visible = showShortcut;
  mini.ForeColor = pending || left == 0 ? ink : time.ForeColor;
  mini.BackColor = pending || left == 0 ? mint : ink;
  resetTrack.Visible = pending;
  if (resetAt is DateTime deadline)
  {
   double progress = 1 - (deadline - now).TotalMilliseconds / ResetDelay.TotalMilliseconds;
   resetFill.Width = (int)Math.Round(resetTrack.Width * Math.Clamp(progress, 0, 1));
   resetFill.Left = f.English ? 0 : resetTrack.Width - resetFill.Width;
  }

  if (!f.Floating || (left < 0 && !pending) || !Enabled)
   bar.Hide();
  else if (!bar.Visible)
   bar.Show();
 }
 static void DrawDragGrip(object sender, PaintEventArgs e)
 {
  var grip = (Label)sender;
  var graphics = e.Graphics;
  graphics.TranslateTransform(grip.Width / 2f, grip.Height / 2f);
  graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using var pen = new Pen(grip.ForeColor, 1.5f);
  for (int direction = 0; direction < 4; direction++)
  {
   graphics.DrawLine(pen, 0, 0, 0, -8);
   graphics.DrawLines(pen, [new Point(-3, -5), new Point(0, -8), new Point(3, -5)]);
   graphics.RotateTransform(90);
  }
 }

 void BeginBarDrag(object sender, MouseEventArgs e)
 {
  if (e.Button != MouseButtons.Left)
   return;

  dragStart = bar.Location;
  dragOffset = new Point(MousePosition.X - dragStart.X, MousePosition.Y - dragStart.Y);
  dragGrip.Capture = true;
 }

 void MoveBarWithPointer(object sender, MouseEventArgs e)
 {
  if (!dragGrip.Capture || dragOffset is not Point offset)
   return;

  var pointer = MousePosition;
  var desired = new Point(pointer.X - offset.X, pointer.Y - offset.Y);
  bar.Location = ClampBarLocation(desired, Screen.FromPoint(pointer).WorkingArea);
 }

 Point ClampBarLocation(Point desired, Rectangle workArea)
 {
  return new Point(
   Math.Clamp(desired.X, workArea.Left, Math.Max(workArea.Left, workArea.Right - bar.Width)),
   Math.Clamp(desired.Y, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - bar.Height)));
 }

 void FinishBarDrag()
 {
  if (!dragOffset.HasValue)
   return;

  dragOffset = null;
  if (bar.Location == dragStart)
   return;

  f.X = bar.Left;
  f.Y = bar.Top;
  Save();
 }

 Form Dialog(string title,int height){
  bar.Hide();
  var d=new Form{Text=title,ClientSize=new Size(340,height),BackColor=ink,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
  var ok=Put(d,new Button(),T("ذخیره", "Save"),20,height-56,300,40);
  ok.DialogResult=DialogResult.OK;d.AcceptButton=ok;return d;
 }
 NumericUpDown Field(Form d,string name,int row,int value,int max,int min=0){
  int y=16+row*44;
  Put(d,new Label(),name,145,y,178,30);
  var n=Put(d,new NumericUpDown{Minimum=min,Maximum=max,BackColor=card},"",20,y,110,32);
  n.Value=Math.Clamp(value,min,max);return n;
 }
 void Settings(){
  using var d=Dialog(T("تنظیمات دورهٔ بعد", "Next cycle settings"),350);
  var minutes=Field(d,T("زمان پایه (دقیقه)", "Base time (minutes)"),0,f.Minutes,1440,1);
  var rates=Enumerable.Range(0,3).Select(i=>Field(d,ModuleName(i)+T(" (درصد)", " (%)"),i+1,f.Rates[i],500)).ToArray();
  Put(d,new Label(),T("میان‌بر برداشت", "Harvest shortcut"),145,192,178,30);
  var keys=Put(d,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,BackColor=card},"",20,192,110,32);
  keys.Items.Add(T("خاموش", "Off"));for(int i=65;i<=90;i++)keys.Items.Add("Alt + "+(char)i);
  keys.SelectedIndex = f.Key is >= 65 and <= 90 ? f.Key - 64 : 0;
  var ctrl = Put(d, new CheckBox { Checked = f.ControlModifier, RightToLeft = ReadingDirection },
   T("همراه با Ctrl", "Include Ctrl"), 146, 226, 176, 32);
  if(d.ShowDialog(this)!=DialogResult.OK)return;
  f.Minutes=(int)minutes.Value;f.Rates=rates.Select(n=>(int)n.Value).ToArray();
  f.Key=keys.SelectedIndex==0?0:64+keys.SelectedIndex;f.ControlModifier=ctrl.Checked;Bind();Save();RefreshView();
 }
 void Adjust(){
  using var d=Dialog(T("زمان باقی‌مانده", "Time remaining"),170);
  int left=f.Left(DateTime.UtcNow);if(left<0)left=f.Duration();
  var m=Field(d,T("دقیقه", "Minutes"),0,left/60,1440);var s=Field(d,T("ثانیه", "Seconds"),1,left%60,59);
  if(d.ShowDialog(this)!=DialogResult.OK)return;
  resetAt=null;f.End=DateTime.UtcNow.AddSeconds((int)(60*m.Value+s.Value));Save();RefreshView();
 }
 [STAThread] static void Main(string[] args){
  ApplicationConfiguration.Initialize();
  if(args.Contains("--test")){
   var model=new Farm();var now=DateTime.UtcNow;
   if(model.Duration()!=2400)throw new Exception();
   model.Enabled=[false,false,false];if(model.Duration()!=3600)throw new Exception();
   model.End=now.AddMinutes(1);if(model.Left(now)!=60||model.Left(now.AddHours(1))!=0)throw new Exception();
   using var test = new PanelForm(true);
   test.f.Floating = false;
   if (test.bar.Width >= 100 || test.shortcutBadge.Top <= test.mini.Top ||
       test.dragGrip.Bottom != test.mini.Top || test.resetTrack.Bottom != test.bar.ClientSize.Height)
    throw new Exception("The overlay should stack its controls in a narrow vertical panel.");
   var workArea = new Rectangle(-1600, 0, 1600, 900);
   var edge = test.ClampBarLocation(new Point(0, 920), workArea);
   if (edge != new Point(workArea.Right - test.bar.Width, workArea.Bottom - test.bar.Height))
    throw new Exception("Floating timer must remain within the monitor work area.");
   test.dragStart = test.bar.Location;
   test.dragOffset = Point.Empty;
   test.bar.Location = edge;
   test.FinishBarDrag();
   if (test.f.X != edge.X || test.f.Y != edge.Y)
    throw new Exception("Releasing the drag did not save the floating timer position.");
   test.f.End = now.AddMinutes(2);
   // Exercise the window message handler while the timer is already running.
   test.f.Key = (int)Keys.F10;
   test.f.ControlModifier = true;
   test.Bind();
   if (!test.registered) throw new Exception("Windows rejected the test hotkey.");
   var hotkey = Message.Create(test.Handle, HotkeyMessage, (IntPtr)HotkeyId, IntPtr.Zero);
   DateTime? originalDeadline = test.f.End;
   test.WndProc(ref hotkey);
   DateTime? confirmationDeadline = test.resetAt;
   if (confirmationDeadline is null || test.f.End != originalDeadline)
    throw new Exception("The hotkey should queue the reset without changing the timer.");
   test.WndProc(ref hotkey);
   test.FinishPendingReset(confirmationDeadline.Value.AddMilliseconds(-1));
   if (test.resetAt != confirmationDeadline || test.f.End != originalDeadline)
    throw new Exception("The timer reset before the confirmation deadline.");
   test.Record();
   test.FinishPendingReset(confirmationDeadline.Value);
   if (test.resetAt != null || test.f.End != originalDeadline)
    throw new Exception("Cancellation did not preserve the previous deadline.");
   test.WndProc(ref hotkey);
   var commitAt = test.resetAt ?? throw new Exception("No reset was queued.");
   test.FinishPendingReset(commitAt);
   if (test.resetAt != null || test.f.End != commitAt.AddSeconds(2400))
    throw new Exception("The timer did not restart after the confirmation delay.");
   using var about = test.CreateAbout();
   if (about.Icon == null) throw new Exception("Application icon is missing.");
   if (test.f.English || !about.RightToLeftLayout || test.mini.ContextMenuStrip != test.tray.ContextMenuStrip)
    throw new Exception("Default language or floating timer menu is incorrect.");
   test.f.English = true;
   test.ApplyLanguage();
   using var englishAbout = test.CreateAbout();
   if (englishAbout.RightToLeftLayout || test.openItem.Text != "Open dashboard" || englishAbout.Text != "FarmMate Help and About")
    throw new Exception("English translations did not apply.");
   test.Close();
   return;
  }
  using var mutex=new Mutex(true,"Local\\FarmMateRobRun",out bool created);
  if(!created){MessageBox.Show("برنامه باز است. روی آیکون FarmMate کنار ساعت کلیک کنید.\nFarmMate is already running. Click its tray icon to open it.");return;}
  using var form=new PanelForm();
  form.FormClosed+=(_,_)=>Application.ExitThread(); Application.Run();
 }
}
